using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.NET.Common;
using BepInExResoniteShim;
using BepisModSettings.ConfigAttributes;
using Elements.Core;
using FrooxEngine;
using HarmonyLib;
using SkyFrost.Base;

namespace LocalStuff;

[ResonitePlugin(PluginMetadata.GUID, PluginMetadata.NAME, PluginMetadata.VERSION, PluginMetadata.AUTHORS,
    PluginMetadata.REPOSITORY_URL)]
[BepInDependency(BepInExResoniteShim.PluginMetadata.GUID, BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(BepisResoniteWrapper.PluginMetadata.GUID, BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(BepisModSettings.PluginMetadata.GUID, BepInDependency.DependencyFlags.HardDependency)]
public class Plugin : BasePlugin
{
#nullable disable
    internal static new ManualLogSource Log;
    internal static ConfigEntry<bool> BlockWorkspaceSave;
#nullable enable

    public static string ModDir => Path.Combine(Engine.Current.LocalDB.PermanentPath, "LocalStuff");
    public static string WorkspaceDir => Path.Combine(ModDir, "Workspaces");
    public static string EntityDir => Path.Combine(ModDir, "Entities");

    public override void Load()
    {
        Log = base.Log;

        BlockWorkspaceSave = Config.Bind("General", "BlockWorkspaceSave", true,
            "Prevents saving of the dashboard and facet anchors.");
        Config.Bind<dummy>("Workspaces", "Workspaces", default,
            new ConfigDescription("", null,
                new CustomDataFeed(ModSettings.EnumerateWorskpaceDataFeed)
            )
        );
        Config.Bind<dummy>("Entity Interfaces", "Entity Interfaces", default,
            new ConfigDescription("", null,
                new CustomDataFeed(ModSettings.EnumerateEntityInterfaceDataFeed)
            )
        );

        HarmonyInstance.PatchAll();

        BepisResoniteWrapper.ResoniteHooks.OnEngineReady += () =>
        {
            if (!Directory.Exists(ModDir)) Directory.CreateDirectory(ModDir);
            if (!Directory.Exists(WorkspaceDir)) Directory.CreateDirectory(WorkspaceDir);
            if (!Directory.Exists(EntityDir)) Directory.CreateDirectory(EntityDir);
        };
    }

    [HarmonyPatch(typeof(Workspace), nameof(Workspace.SaveChanges))]
    class DisableAutosavePatch
    {
        public static bool Prefix(ref Task __result)
        {
            __result = Task.CompletedTask;
            return !BlockWorkspaceSave.Value;
        }
    }

    public static string GetWorkspaceFilePath(string workspacePath)
    {
        return Path.Combine(WorkspaceDir, workspacePath.Replace('/', '_') + ".bin");
    }

    [HarmonyPatch(typeof(Workspace), "OnChanges")]
    class LocalWorkspacePatch
    {
        public static bool Prefix(Workspace __instance)
        {
            var filePath = GetWorkspaceFilePath(__instance.WorkspacePath.Value);
            // We don't know this workspace, skip
            if (!File.Exists(filePath)) return true;

            var traverse = Traverse.Create(__instance);

            if (__instance.World != Userspace.UserspaceWorld || __instance.User.Target != __instance.LocalUser ||
                __instance.IsLoadingWorkspace || __instance.SuspendUpdates.Value) return false;
            // If the user id changes don't reload the dashboard, but update this value because there is something with instrumenting facets that waits for this to happen
            if (!string.IsNullOrEmpty(__instance.CurrentWorkspacePath) &&
                __instance.CurrentWorkspaceOwnerId != __instance.Cloud.CurrentUserID)
            {
                traverse.Field("_currentOwnerId").SetValue(__instance.Cloud.CurrentUserID);
            }

            var path = __instance.WorkspacePath.Value;
            // path is the same so don't reset dash
            if (path == __instance.CurrentWorkspacePath) return false;

            __instance.StartTask(async () =>
            {
                traverse.Field("_loadingWorkspace").SetValue(true);
                traverse.Method("Clear").GetValue();
                await default(ToBackground);
                using FileStream stream = File.OpenRead(filePath);
                DataTreeDictionary node = DataTreeConverter.LoadAuto(stream);
                await default(ToWorld);
                // why this guy need a record xd
                __instance.Slot.LoadObject(node, null!);

                // og func does this i guess
                traverse.Field("_currentPath").SetValue(path);
                traverse.Field("_currentRecord").SetValue(null);
                traverse.Field("_currentOwnerId").SetValue(__instance.Cloud.CurrentUserID);
                traverse.Field("_loadingWorkspace").SetValue(false);

                // probably don't need this but original method does it so I will too.
                __instance.MarkChangeDirty();
            });
            return false;
        }
    }

    public static string GetEntityFilePath(FavoriteEntity entity)
    {
        return Path.Combine(EntityDir, entity.ToString() + ".bin");
    }

    public static void SaveWorkspaceLocally(Workspace space, Action onDone)
    {
        space.StartGlobalTask(async delegate
        {
            var filePath = GetWorkspaceFilePath(space.WorkspacePath.Value);

            var persistent = space.Persistent;
            space.Persistent = false;
            var graph = space.Slot.SaveObject(DependencyHandling.CollectAssets);
            space.Persistent = persistent;
            await default(ToBackground);
            await using var f = File.OpenWrite(filePath);
            DataTreeConverter.ToBRSON(graph.Root, f);
            await default(ToWorld);
            onDone();
        });
    }

    public static void SaveFavoriteEntityLocally(FavoriteEntity entity, Action onDone)
    {
        Userspace.UserspaceWorld.RootSlot.StartGlobalTask(async delegate
        {
            var filePath = GetEntityFilePath(entity);

            var uri = Engine.Current.Cloud.Profile.GetCurrentFavorite(entity);
            if (uri == null) return;
            await default(ToBackground);
            Record? record = null;
            if (uri != null && uri.Scheme == Engine.Current.Cloud.Platform.RecordScheme)
            {
                CloudResult<Record> cloudResult = await Engine.Current.Cloud.Records
                    .GetRecordCached<SkyFrost.Base.Record>(uri).ConfigureAwait(continueOnCapturedContext: false);
                if (cloudResult.IsError)
                {
                    return;
                }

                record = cloudResult.Entity;
            }

            if (record != null)
            {
                uri = new Uri(record.AssetURI);
            }

            string text = await Engine.Current.AssetManager.GatherAssetFile(uri, 0f);
            if (text == null || !File.Exists(text))
            {
                return;
            }

            // not using File.Copy because those files are hidden. yes it's a waste of ram but also it's only a few kb
            File.WriteAllBytes(filePath, File.ReadAllBytes(text));

            await default(ToWorld);
            onDone();
        });
    }
    
    
    
    // SIG async Task<object> EntityHelper.LocalStuff_SpawnEntityPatch(Slot slot, FavoriteEntity favorite, Delegate fallback, Type type)
    [HarmonyPatch(typeof(EntityHelper), "LocalStuff_SpawnEntityPatch")]
    class LocalEntityPatch
    {
        public static bool Prefix(ref Task<object> __result, Slot slot, FavoriteEntity favorite, Delegate fallback, Type type)
        {
            var filePath = GetEntityFilePath(favorite);
            var exist = File.Exists(filePath);
            if (!exist)
            {
                return true;
            }
            __result = (Task<object>)typeof(LocalEntityPatch).GetMethod(nameof(SpawnEntityPatched))!.MakeGenericMethod(type).Invoke(null, [slot, filePath, fallback])!;
            return false;
        }
        
        public static async Task<object> SpawnEntityPatched<T>(Slot slot, string filePath, Delegate _fallback) where T : class
        {
            await default(ToBackground);
            using FileStream stream = File.OpenRead(filePath);
            DataTreeDictionary node = DataTreeConverter.LoadAuto(stream);
            await default(ToWorld);

            float3 localPosition = slot.LocalPosition;
            floatQ localRotation = slot.LocalRotation;
            float3 localScale = slot.LocalScale;
            slot.LoadObject(node, null);
            slot.LocalPosition = localPosition;
            slot.LocalRotation = localRotation;
            slot.LocalScale = localScale;
            slot = slot.UnpackInventoryItem(true);
            var comp = slot.GetComponentInChildren<T>();

            if (comp is EntityInterface face)
                face.MarkInstance();

            return comp;
        }
    }
}
