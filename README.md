# LocalStuff

A [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader) mod for [Resonite](https://resonite.com/) that allows you to make different things such as dashboard, keyboard etc. stored locally instead of in the cloud.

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

## Installation
1. Install [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader).
1. Place [LocalStuff.dll](https://github.com/art0007i/LocalStuff/releases/latest/download/LocalStuff.dll) into your `rml_mods` folder. This folder should be at `C:\Program Files (x86)\Steam\steamapps\common\Resonite\rml_mods` for a default install. You can create it if it's missing, or if you launch the game once with ResoniteModLoader installed it will create the folder for you.
1. Start the game. If you want to verify that the mod is working you can check your Resonite logs.