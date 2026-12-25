# mods tab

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

that. in the flea market. that's the whole mod.

**DISCLAIMER: this is vibecoded slop.** if it adds anything other than a tab, that's a bug, and i probably won't know why.

## setup
1. extract the zip from releases into your SPT 5.0 folder.
2. restart the **server**, not just the game. the tab gets built when the server starts.
3. there is no step 3. new item mods show up by themselves after a server restart.

no mods that add items, no tab.

want different names? they're in `SPT_Runtime/user/mods/ModsTab/config.json`. restart the server after.

# why?
i've got over 1,100 modded items installed and they were all mixed in with the normal ones.
good luck finding the one handguard you wanted in that.

## before you ask
**where did my modded stuff go?** an item can only be in one category, so it gets **moved** to the tab, not copied. same thing in the handbook.

**did you break searching?** normal searches and linked searches should still find everything.

**why is my shotgun not where the mod put it?** if it fires shotgun shells, it goes in shotguns. if it doesn't, it doesn't. some mods think a 12 gauge is an assault rifle.

**did you break the prices?** no. flea levels are the same too, except for guns that got put in the right category.

**one of my mods is missing.** if it can't tell which mod an item came from, it leaves that item where it was. mods that add their items really late while the server starts might get missed too.

**why are there two DLLs?** you need both. the server one builds the tab. the client one stops modded guns from vanishing out of the weapon preset list, because the game only checks its own weapon categories.

**does it work?** the sorting was tested on real mod files, but the tab itself hasn't been confirmed in game yet. good luck!

## compiling
.NET 10 SDK, and an SPT install that's been launched at least once. run this in `Server` and again in `Client`:

`dotnet build -c Release -p:SPTPath=<your SPT folder>`

## license
[GPL-3.0](LICENSE), copyright (C) 2026 adoreramenn.
