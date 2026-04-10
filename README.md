# Larger Cable Spools

This mod adds custom cable spool lengths to Data Center, configurable per cable type.

[![](https://dcbadge.limes.pink/api/server/r3mg4g8Cbg)](https://discord.gg/r3mg4g8Cbg)
## Features

- Additional spool lengths available in the shop
- Each length is offered as a **regular** and an **RGB** (custom colour) variant

## Requirements

- [MelonLoader](https://melonwiki.xyz/) v0.7.2 or newer

## Installation

1. Install MelonLoader for Data Center if you haven't already
2. Drop `larger-spools.dll` into your `Data Center/Mods/` folder
3. Launch the game — the new spool sizes appear in the shop immediately

## Configuration

Lengths are defined in `SpinnerDefinitions.cs` inside `LengthList.ByType`.  
The key is the vanilla `CableSpinner.cableType` value.

```csharp
internal static readonly Dictionary<int, LengthDef[]> ByType =
    new Dictionary<int, LengthDef[]>
    {
        // cableType 0: one extra length at 500m, 1.5× base price
        { 0, new[] { new LengthDef(500f, 1.5f, "500m") } },

        // cableType 1: two extra lengths
        { 1, new[] { new LengthDef(1000f, 3.0f, "1000m"),
                     new LengthDef(2000f, 5.0f, "2000m") } },
    };
```

`LengthDef(lengthMeters, priceMultiplier, guidSuffix)`

| Parameter        | Description                                      |
|------------------|--------------------------------------------------|
| `lengthMeters`   | Spool length in metres                           |
| `priceMultiplier`| Price relative to the vanilla spool of that type |
| `guidSuffix`     | Unique string appended to the save GUID — **never change after first use** |

Cable types not listed in `ByType` receive no additional lengths.

> **Important:** Do not reorder or remove existing entries after a save has been created.  
> PrefabIDs are computed from the position in the dictionary and the `MaxPerType` constant (16).

## Notes

- Vanilla already ships 100 m, 200 m, and 500 m spools — only add lengths not already covered by vanilla for the relevant cable types
- The RGB variant lets players pick a custom hex colour via the vanilla colour picker
