using Elements.Core;
using FrooxEngine;
using FrooxEngine.UIX;
using ResoniteModLoader;
using SkyFrost.Base;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LocalStuff
{
    public partial class LocalStuff
    {
        /// <summary>
        /// Gives you a UIBuilder which allows you to create custom ui within your page.<br/>
        /// It's setup with default RadiantUI styles (<see cref="RadiantUI_Constants.SetupDefaultStyle"/>)<br/>
        /// The PreferredHeight is set to <see cref="ModSettings_GetHeight"/>, please respect this value when building your UI.<br/>
        /// The UI builder is located within a VerticalLayout with a spacing of 4 with ForceExpandWidth set to true.<br/>
        /// The vertical layout also has a ContentSizeFitter with VerticalFit set to PreferredSize
        /// </summary>
        /// <param name="ui"></param>
        public void ModSettings_BuildModUi(UIBuilder ui)
        {
            ModSettings_BuildDefaultFields(this, ui);
            var spaces = Userspace.UserspaceWorld.RootSlot.GetComponentsInChildren<Workspace>();
            var workspaceToggle = ui.Button("Workspaces").Slot.AttachComponent<ButtonToggle>();
            ui.PushStyle();
            ui.Style.Height = -1;
            var workspaceRoot = ui.VerticalLayout();
            ui.PopStyle();
            foreach (var space in spaces)
            {
                var spacePath = GetWorkspaceFilePath(space.WorkspacePath.Value);
                var getStatus = (bool b) => "Status: " + (b ? "<alpha=green>Saved!</alpha>" : "<alpha=red>Not saved.</alpha>");
                ui.Text($"<b>{space.WorkspacePath.Value}</b>");
                ui.HorizontalLayout();
                ui.PushStyle();
                ui.Style.FlexibleWidth = 1;
                var txt = ui.Text(getStatus(File.Exists(spacePath)));
                ui.Style.FlexibleWidth = 0.2f;
                ui.Button("Save").LocalPressed += (b,e)=>
                {
                    space.StartGlobalTask(async delegate
                    {
                        var persistent = space.Persistent;
                        space.Persistent = false;
                        var graph = space.Slot.SaveObject(DependencyHandling.CollectAssets);
                        space.Persistent = persistent;
                        await default(ToBackground);
                        using var f = File.OpenWrite(spacePath);
                        DataTreeConverter.ToBRSON(graph.Root, f);
                        await default(ToWorld);
                        txt.Content.Value = getStatus(true);
                    });
                };
                ui.PopStyle();
                ui.NestOut();
            }
            ui.NestOut();
            workspaceToggle.TargetValue.Target = workspaceRoot.Slot.ActiveSelf_Field;
            workspaceRoot.Slot.ActiveSelf = false;

            var entityToggle = ui.Button("Entity Interfaces").Slot.AttachComponent<ButtonToggle>();
            ui.PushStyle();
            ui.Style.Height = -1;
            var entityRoot = ui.VerticalLayout();
            ui.PopStyle();
            foreach (var fav in Enum.GetValues(typeof(FavoriteEntity)))
            {
                var entity = (FavoriteEntity)fav;

                // skip these bcs they get never get spawned the normal way
                // Avatar I can't fix because host has to spawn it anyway
                // Home could be fixed by patching whatever func actually loads your home, but I don't care :)
                // NamePlate is totally unused for now...
                if (entity == FavoriteEntity.Avatar || entity == FavoriteEntity.Home || entity == FavoriteEntity.NamePlate) continue;

                var filePath = GetEntityFilePath(entity);

                
                var getStatus = (bool b) => "Status: " + 
                // to anyone reading the code: I am very sorry about the unholy construct that is this ternary, but I was too lazy to do it otherwise
                (b ? "<alpha=green>Saved!</alpha>" : 
                    (Engine.Current.Cloud.Profile.GetCurrentFavorite(entity) == null ?
                        "<alpha=yellow>Not favorited.</alpha>" :
                        "<alpha=red>Not saved.</alpha>"));
                ui.Text($"<b>{entity.ToString()}</b>");
                ui.HorizontalLayout();
                ui.PushStyle();
                ui.Style.FlexibleWidth = 0.75f;
                var txt = ui.Text(getStatus(File.Exists(filePath)));
                ui.Style.FlexibleWidth = 0.25f;
                ui.Button("Save").LocalPressed += (b, e) =>
                {
                    Userspace.UserspaceWorld.RootSlot.StartGlobalTask(async delegate
                    {
                        var uri = Engine.Current.Cloud.Profile.GetCurrentFavorite(entity);
                        if (uri == null) return;
                        await default(ToBackground);
                        Record record = null;
                        if (uri != null && uri.Scheme == Engine.Current.Cloud.Platform.RecordScheme)
                        {
                            CloudResult<SkyFrost.Base.Record> cloudResult = await Engine.Current.Cloud.Records.GetRecordCached<SkyFrost.Base.Record>(uri).ConfigureAwait(continueOnCapturedContext: false);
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
                        txt.Content.Value = getStatus(true);
                    });
                };
                ui.PopStyle();
                ui.NestOut();
            }
            ui.NestOut();
            entityToggle.TargetValue.Target = entityRoot.Slot.ActiveSelf_Field;
            entityRoot.Slot.ActiveSelf = false;
        }

        /// <summary>
        /// Gets the height that a single config item should be in your settings page.<br/>
        /// This value can be changed on a per user basis in the ModSettings config.
        /// </summary>
        /// <returns></returns>
        public static float ModSettings_GetHeight()
        {
            throw new NotImplementedException("It's a stub.");
        }
        /// <summary>
        /// Gets the color that every other item should have, null if items shouldn't be highlighted.
        /// </summary>
        public static colorX? ModSettings_GetHighlightColor()
        {
            throw new NotImplementedException("It's a stub.");
        }
        /// <summary>
        /// Builds all of the fields present in the config menu by default.<br/>
        /// Use this method when you want to add something to the page before/after the default UI.
        /// </summary>
        public static void ModSettings_BuildDefaultFields(ResoniteModBase mod, UIBuilder ui)
        {
            throw new NotImplementedException("It's a stub.");
        }

        /// <summary>
        /// Builds a singular field using the provided <see cref="ModConfigurationKey"/><br/>
        /// When building multiple fields you are expected to add a highlight to every other field with the color obtained using <see cref="ModSettings_GetHighlightColor"/><br/>
        /// If the highlight color is null then you don't have to add highlighting
        /// </summary>
        public static Slot ModSettings_BuildDefaultField(ResoniteModBase mod, UIBuilder ui, ModConfigurationKey key)
        {
            throw new NotImplementedException("It's a stub.");
        }
    }
}
