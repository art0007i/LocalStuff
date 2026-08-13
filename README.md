# LocalStuff
[![Thunderstore Badge](https://modding.resonite.net/assets/available-on-thunderstore.svg)](https://thunderstore.io/c/resonite/)

A [Resonite](https://resonite.com/) mod that allows you to make different things such as dashboard, keyboard etc. stored locally instead of in the cloud.

> [!WARNING]
> I made this mod for myself, and so if anything goes wrong it's not my fault.

The mod works by loading these objects from disk whenever they change so they can be loaded quickly, and without an internet connection.
Because all workspaces automatically save themselves sometimes I've added a config option to disable autosaves on them.

A full list of things that can be made local:
- Workspaces (Dashboard, TopBar, Facet Anchors)
- Keyboard
- Camera
- Audio Player
- Video Player
- Text Display
- Url Display
- Audio Stream Player
- Progress Bar (the one used for importing 3d models)
- World Loading Indicator
- Notice Display (the thing that says your world has been migrated to a new color space)
- Color Dialog
- Document Display (pdf viewer)

## Installation (Manual)
1. Install [BepisLoader](https://github.com/ResoniteModding/BepisLoader) for Resonite.
2. Download the latest release ZIP file (e.g., `art0007i-LocalStuff-1.0.0.zip`) from the [Releases](https://github.com/art0007i/LocalStuff/releases) page.
3. Extract the ZIP and copy the `plugins` folder to your BepInEx folder in your Resonite installation directory:
   - **Default location:** `C:\Program Files (x86)\Steam\steamapps\common\Resonite\BepInEx\`
4. Start the game. If you want to verify that the mod is working you can check your BepInEx logs.
