using FrooxEngine;
using FrooxEngine.UIX;
using SkyFrost.Base;
using static LocalStuff.Plugin;

namespace LocalStuff;

public static class ModSettings
{
    enum SaveState
    {
        NotSaved,
        Saved,
        Saving,
        NotSavable
    }

    static string GetStatusText(SaveState state)
    {
        var str = "<align=right>";
        str += state switch
        {
            SaveState.NotSaved => "<alpha=hero.red>Not saved.",
            SaveState.Saved => "<alpha=hero.green>Saved!",
            SaveState.Saving => "<alpha=hero.orange>Saving...",
            SaveState.NotSavable => "<alpha=hero.yellow>Not favorited.",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };
        str += "</align></alpha>";
        return str;
    }
    
    // ReSharper disable once AsyncMethodWithoutAwait
    public static async IAsyncEnumerable<DataFeedItem> EnumerateWorskpaceDataFeed(IReadOnlyList<string> path,
        IReadOnlyList<string> groupingKeys)
    {
        var spaces = Userspace.UserspaceWorld.RootSlot.GetComponentsInChildren<Workspace>();
        foreach (var space in spaces)
        {
            var spacePath = space.WorkspacePath.Value;
            var spaceFilePath = GetWorkspaceFilePath(space.WorkspacePath.Value);
            var txt = GetStatusText(File.Exists(spaceFilePath) ? SaveState.Saved : SaveState.NotSaved);
            DataFeedIndicator<string> indicator = new DataFeedIndicator<string>();
            IField<string> label = null!;
            indicator.InitBase(spacePath + "_Label", path, groupingKeys, $"{spacePath}");
            indicator.InitSetupValue(field =>
            {
                field.Value = txt;
                label = field;
            });
            yield return indicator;

            var button = new DataFeedAction();
            IField<bool> enabled = null!;
            button.InitBase(spacePath + "_Button", path, groupingKeys, $"Save '{spacePath}'");
            button.InitEnabled(x =>
            {
                enabled = x;
            });
            button.InitAction(x =>
            {
                var btn = x.Slot.GetComponent<Button>();
                btn.LocalPressed += (_, _) =>
                {
                    label.Value = GetStatusText(SaveState.Saving);
                    enabled.Value = false;
                    
                    SaveWorkspaceLocally(space, () =>
                    {
                        label.Value = GetStatusText(SaveState.Saved);
                        enabled.Value = true;
                    });
                };
            });
            yield return button;
        }
    }

    // ReSharper disable once AsyncMethodWithoutAwait
    public static async IAsyncEnumerable<DataFeedItem> EnumerateEntityInterfaceDataFeed(IReadOnlyList<string> path,
        IReadOnlyList<string> groupingKeys)
    {
        // TODO: also include SpecialItemsLib maybe
        foreach (var fav in Enum.GetValues(typeof(FavoriteEntity)))
        {
            var entity = (FavoriteEntity)fav;
            
            // skip these bcs they get never get spawned the normal way
            // Avatar I can't fix because host has to spawn it anyway
            // Home could be fixed by patching whatever func actually loads your home, but I don't care :)
            // NamePlate is totally unused for now...
            if (entity == FavoriteEntity.Avatar || entity == FavoriteEntity.Home || entity == FavoriteEntity.NamePlate) continue;
            
            var spacePath = entity.ToString();
            var filePath = GetEntityFilePath(entity);
            var status = SaveState.Saved;
            if (!File.Exists(filePath))
            {
                if (Engine.Current.Cloud.Profile.GetCurrentFavorite(entity) == null)
                {
                    status = SaveState.NotSavable;
                }
                else
                {
                    status = SaveState.NotSaved;
                }
            }
            var txt = GetStatusText(status);
            DataFeedIndicator<string> indicator = new DataFeedIndicator<string>();
            IField<string> label = null!;
            indicator.InitBase(spacePath + "_Label", path, groupingKeys, $"{spacePath}");
            indicator.InitSetupValue(field =>
            {
                field.Value = txt;
                label = field;
            });
            yield return indicator;
            
            var button = new DataFeedAction();
            IField<bool> enabled = null!;
            button.InitBase(spacePath + "_Button", path, groupingKeys, $"Save '{spacePath}'");
            button.InitEnabled(x =>
            {
                x.Value = status != SaveState.NotSavable;
                enabled = x;
            });
            button.InitAction(x =>
            {
                var btn = x.Slot.GetComponent<Button>();
                btn.LocalPressed += (_, _) =>
                {
                    label.Value = GetStatusText(SaveState.Saving);
                    enabled.Value = false;
                    
                    SaveFavoriteEntityLocally(entity, () =>
                    {
                        label.Value = GetStatusText(SaveState.Saved);
                        enabled.Value = true;
                    });
                };
            });
            yield return button;
        }
    }
}