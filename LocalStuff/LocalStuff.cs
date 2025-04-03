using HarmonyLib;
using ResoniteModLoader;
using FrooxEngine;
using System.Threading.Tasks;
using System.IO;
using Elements.Core;
using System.Reflection;
using SkyFrost.Base;
using System;
using System.Reflection.Emit;
using System.Collections.Generic;

namespace LocalStuff;

public partial class LocalStuff : ResoniteMod
{
    public override string Name => "LocalStuff";
    public override string Author => "art0007i";
    public override string Version => "1.0.0";
    public override string Link => "https://github.com/art0007i/LocalStuff/";
    static ModConfiguration config;

    [AutoRegisterConfigKey]
    public static ModConfigurationKey<bool> KEY_BLOCK_WORKSPACE_SAVE = new("block_workspace_save", "Prevents saving of the dashboard and facet anchors", () => true);

    public static string ModDir => Path.Combine(Engine.Current.LocalDB.PermanentPath, "LocalStuff");
    public static string WorkspaceDir => Path.Combine(ModDir, "Workspaces");
    public static string EntityDir => Path.Combine(ModDir, "Entities");

    static DynamicMethod reentrantMethod;

    public override void OnEngineInit()
    {
        config = GetConfiguration();
        Harmony harmony = new Harmony("me.art0007i.LocalStuff");

        LocalEntityPatch.SpawnEntityFromFavorite = AccessTools.Method(typeof(EntityHelper), "SpawnEntityFromFavorite");
        LocalEntityPatch.SpawnPlatformEntity = AccessTools.Method(typeof(EntityHelper), "SpawnPlatformEntity");
        LocalEntityPatch.SpawnUniverseEntity = AccessTools.Method(typeof(EntityHelper), "SpawnUniverseEntity");

        reentrantMethod = (DynamicMethod)harmony.Patch(LocalEntityPatch.TargetMethod());
        harmony.PatchAll();

        Engine.Current.OnReady += () =>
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
            return !config.GetValue(KEY_BLOCK_WORKSPACE_SAVE);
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

            if (__instance.World != Userspace.UserspaceWorld || __instance.User.Target != __instance.LocalUser || __instance.IsLoadingWorkspace || __instance.SuspendUpdates.Value) return false;
            // If the user id changes don't reload the dashboard, but update this value because there is something with instrumenting facets that waits for this to happen
            if (!string.IsNullOrEmpty(__instance.CurrentWorkspacePath) && __instance.CurrentWorkspaceOwnerId != __instance.Cloud.CurrentUserID)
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
                __instance.Slot.LoadObject(node, null);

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

    [HarmonyPatch]
    class LocalEntityPatch
    {
        public static MethodInfo TargetMethod() => AccessTools.FirstMethod(typeof(EntityHelper),
            mi => mi.Name == nameof(EntityHelper.SpawnEntity)
            && mi.ContainsGenericParameters
            && mi.GetGenericArguments().Length == 1).MakeGenericMethod(typeof(Component));

        static readonly Dictionary<FavoriteEntity, Type> _favoriteEntityTypes = new Dictionary<FavoriteEntity, Type>()
        {
            { FavoriteEntity.ColorDialog, typeof(ColorDialogInterface) } // this is the only edgecase, but in case there is more I am ready!
        };

        public static bool Prefix(ref Task __result, Slot slot, FavoriteEntity favorite, Delegate fallback)
        {
            var param = fallback != null ? fallback.GetType().GetGenericArguments()[1] : _favoriteEntityTypes[favorite];
            var filePath = GetEntityFilePath(favorite);
            var exist = File.Exists(filePath);
            var func = exist ? "SpawnEntityPatched" : "SpawnEntity";
                                                                                                                                 // Cursed ternary :)
            __result = (Task)typeof(LocalEntityPatch).GetMethod(func).MakeGenericMethod(param).Invoke(null, new object[] { slot, exist ? filePath : favorite, fallback });

            return false;
        }


        public static async Task<T> SpawnEntityPatched<T>(Slot slot, string filePath, Delegate _fallback) where T : class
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

        #region COPYPASTED DECOMP
        static EntitySpawner<I> MkDelegate<I>(MethodInfo mi)
        {
            return AccessTools.MethodDelegate<EntitySpawner<I>>(mi.MakeGenericMethod(typeof(I)));
        }
        // method stubs
        internal static MethodInfo SpawnUniverseEntity;
        internal static MethodInfo SpawnPlatformEntity;
        internal static MethodInfo SpawnEntityFromFavorite;
        private delegate Task<I> EntitySpawner<I>(Slot slot, FavoriteEntity favorite);
        public static async Task<I> SpawnEntity<I>(Slot slot, FavoriteEntity favorite, Func<Slot, I> fallback) where I : class
        {
            _ = slot.Engine;
            I val = null;
            EntityInterfacePreference universeEntityPreference = Engine.Config.UniverseEntityPreference;
            EntitySpawner<I>[] array = null;
            if (slot.Engine.InUniverse)
            {
                switch (universeEntityPreference)
                {
                    case EntityInterfacePreference.UniverseOnly:
                        array = new EntitySpawner<I>[2] { MkDelegate<I>(SpawnUniverseEntity), MkDelegate<I>(SpawnPlatformEntity) };
                        break;
                    case EntityInterfacePreference.UniversePreferred:
                        array = new EntitySpawner<I>[3] { MkDelegate<I>(SpawnUniverseEntity), MkDelegate<I>(SpawnEntityFromFavorite), MkDelegate<I>(SpawnPlatformEntity) };
                        break;
                    case EntityInterfacePreference.UserPreferred:
                        array = new EntitySpawner<I>[3] { MkDelegate<I>(SpawnEntityFromFavorite), MkDelegate<I>(SpawnUniverseEntity), MkDelegate<I>(SpawnPlatformEntity) };
                        break;
                }
            }
            if (!slot.Engine.InUniverse || array == null)
            {
                array = new EntitySpawner<I>[2] { MkDelegate<I>(SpawnEntityFromFavorite), MkDelegate<I>(SpawnPlatformEntity) };
            }
            EntitySpawner<I>[] array2 = array;
            for (int i = 0; i < array2.Length; i++)
            {
                val = await array2[i](slot, favorite);
                if (val != null)
                {
                    break;
                }
            }
            if (val == null)
            {
                val = fallback(slot);
            }
            if (val is EntityInterface entityInterface)
            {
                entityInterface.MarkInstance();
            }
            return val;
        }
        #endregion
    }
}
