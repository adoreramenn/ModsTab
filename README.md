# mods tab
# DISCLAIMER: this is a vibecoded slop tarkov mod
it adds a tab to the flea market. if it adds anything else, that's a bug, and i probably won't know why.

# Why the fuck did you make this?
i've got over 1,100 modded items installed and they were all mixed in with the normal ones.
good luck finding the one handguard you wanted in that.

so now there's a **Mods** tab, sorted like this:

```
Mods
├── Eco's Attachment Emporium
│   ├── Assault rifles
│   ├── Handguards
│   └── ...
└── Epics AIO
    ├── Assault rifles
    ├── Suppressors
    └── ...
```

## Features
- every mod that adds items gets its own category
- finds new item mods by itself, just restart the server
- normal searches and linked searches still find modded items
- modded guns still show up when you make a weapon preset
- prices and flea levels stay the same

## How it works
there are two halves and you need both.

1. **the server half** works out which mod each item came from and builds the categories.
2. **the client half** stops modded guns from vanishing out of the weapon preset list, because the game only checks its own weapon categories.

an item can only be in one category, so modded stuff gets **moved** to the tab, not copied. same thing in the handbook.

## Requirements
- SPT 5.0
- some mods that add items. no mods, no tab

## Getting started
1. grab the zip from releases.
2. extract it into your SPT folder.
3. restart the **server**, not just the game. the tab gets built when the server starts.

## Changing the names
open `SPT_Runtime/user/mods/ModsTab/config.json`. you can rename the tab, or any mod in it. restart the server after.

## Known issues
* the sorting was tested on real mod files, but the tab itself hasn't been confirmed in game yet. good luck!
* if it can't tell which mod an item came from, it leaves that item in its normal category
* mods that add their items really late while the server starts might get missed

## Building it yourself
you need the .NET 10 SDK, and an SPT install that's been launched at least once. run this in `Server` and again in `Client`:

`dotnet build -c Release -p:SPTPath=<your SPT folder>`
