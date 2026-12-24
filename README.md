# Mods Tab

For SPT 5.0. Adds a "Mods" category to the flea market that lists every mod that adds items:
Mods > Epics AIO > Assault rifles, and so on.

- `Server`: builds the categories when the server starts, and makes flea searches find the moved items. Items also keep counting for the category they came from.
- `Client`: keeps modded guns in the weapon preset list, which only looks in the game's own weapon categories.

## Install

- `ModsTab.dll` goes to `BepInEx/plugins/ModsTab/`
- `ModsTab.Server.dll` and `config.json` go to `SPT_Runtime/user/mods/ModsTab/`

Change the tab's name or a mod's name in `config.json`, then restart the server.

## Build

`dotnet build -c Release -p:SPTPath=<your SPT folder>` in `Server` and in `Client`, with the .NET 10 SDK. SPT must have been launched once.
