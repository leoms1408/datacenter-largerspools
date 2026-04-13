# Larger Cable Spools

This mod adds custom cable spool lengths to Data Center, configurable per cable type via a JSON file — no recompile needed.

[![](https://dcbadge.limes.pink/api/server/r3mg4g8Cbg)](https://discord.gg/r3mg4g8Cbg)

## Features

- Additional spool lengths available in the shop
- Each length is offered as a **regular** and an **RGB** (custom colour) variant
- Lengths are fully configurable in `UserData/LargerSpools.json`

## Requirements

- [MelonLoader](https://melonwiki.xyz/) v0.7.2 or newer

## Installation

1. Install MelonLoader for Data Center if you haven't already
2. Drop `larger-spools.dll` into your `Data Center/Mods/` folder
3. Launch the game — `UserData/LargerSpools.json` is created automatically on first run
4. Edit the JSON to add or change lengths, then restart the game

## Configuration

On first launch the mod writes `UserData/LargerSpools.json` with default values:

```json
{
  "cable_types": {
    "0": [
      { "length_m": 500,  "price_multiplier": 2.0 },
      { "length_m": 1000, "price_multiplier": 3.0 },
      { "length_m": 2000, "price_multiplier": 5.0 }
    ]
  }
}
```

The key is the vanilla `CableSpinner.cableType` value.  
You can add entries for other cable types the same way:

```json
{
  "cable_types": {
    "0": [
      { "length_m": 500,  "price_multiplier": 2.0 },
      { "length_m": 1000, "price_multiplier": 3.0 }
    ],
    "1": [
      { "length_m": 500,  "price_multiplier": 2.0 },
      { "length_m": 2000, "price_multiplier": 5.0 }
    ]
  }
}
```

| Field              | Description                                                        |
|--------------------|--------------------------------------------------------------------|
| `length_m`         | Spool length in metres (must be > 0)                               |
| `price_multiplier` | Price relative to the vanilla spool of that cable type             |

Each cable type supports up to **16** custom lengths.  
Cable types not listed in the JSON receive no additional lengths.

> **Important:** Once a save has been created, **do not change existing `length_m` values**.  
> The save GUID is derived from the length; changing it will break existing saves for that spool.  
> To add new lengths, append entries — never reorder or remove existing ones.

## Notes

- Vanilla already ships 100 m, 200 m, and 500 m spools — only add lengths not already covered by vanilla for the relevant cable types
- The RGB variant lets players pick a custom hex colour via the vanilla colour picker
