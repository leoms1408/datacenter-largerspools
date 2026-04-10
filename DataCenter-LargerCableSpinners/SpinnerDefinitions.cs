using System.Collections.Generic;

namespace LargerCableSpinners
{
    // -----------------------------------------------------------------------
    // Describes one length variant that is added for EVERY vanilla cable type.
    // -----------------------------------------------------------------------
    internal class LengthDef
    {
        internal readonly float  LengthMeters;
        internal readonly float  PriceMultiplier;  // relative to vanilla base price
        internal readonly string GuidSuffix;       // appended to vanilla guid for uniqueness

        internal LengthDef(float lengthMeters, float priceMultiplier, string guidSuffix)
        {
            LengthMeters    = lengthMeters;
            PriceMultiplier = priceMultiplier;
            GuidSuffix      = guidSuffix;
        }
    }

    // -----------------------------------------------------------------------
    // Runtime registry entry — built in SetupRegistry from vanilla type info
    // and a LengthDef.  Stores everything BuildSpinnerPrefab needs.
    // -----------------------------------------------------------------------
    internal class SpinnerEntry
    {
        internal readonly float LengthMeters;
        internal readonly int   BasePrefabID;  // vanilla prefabID to clone from
        internal readonly int   CableType;     // original CableSpinner.cableType to preserve

        internal SpinnerEntry(float lengthMeters, int basePrefabID, int cableType)
        {
            LengthMeters = lengthMeters;
            BasePrefabID = basePrefabID;
            CableType    = cableType;
        }
    }

    // -----------------------------------------------------------------------
    // Length definitions — can be different per vanilla cable type.
    //
    // ID layout (order and MaxPerType must NEVER change after release):
    //   MOD_ID_BASE + (typeIndex * LengthList.MaxPerType) + lengthIndex
    //
    // MaxPerType is a hard ceiling — add at most MaxPerType entries per type.
    //
    // Vanilla already ships: 100m, 200m, 500m.
    // -----------------------------------------------------------------------
    internal static class LengthList
    {
        // ID-layout constant — NEVER change after first release.
        internal const int MaxPerType = 16;

        // Per-cableType lengths (key = CableSpinner.cableType).
        // Types not listed here get no custom lengths.
        // Example:
        //   { 2, new[] { new LengthDef(2000f, 5.0f, "2000m"),
        //                new LengthDef(5000f, 8.0f, "5000m") } },
        internal static readonly Dictionary<int, LengthDef[]> ByType =
            new Dictionary<int, LengthDef[]>
            {
                { 0, new[] { new LengthDef(500f, 2f, "500m") } },
            };

        // Returns the length list for the given cableType, or empty if not defined.
        internal static LengthDef[] ForType(int cableType)
            => ByType.TryGetValue(cableType, out var defs) ? defs : System.Array.Empty<LengthDef>();
    }
}
