using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(LargerCableSpinners.Core), "Larger Cable Spools", "1.0.0", "leoms1408")]
[assembly: MelonGame("Waseku", "Data Center")]

namespace LargerCableSpinners
{
    // Snapshot of a vanilla cable type captured during SetupRegistry.
    // Used in AddShopItems to find the right shop-item template and base price.
    internal class VanillaType
    {
        internal int    PrefabID;
        internal int    CableType;     // CableSpinner.cableType value (controls appearance)
        internal string DisplayName;   // filled in by AddShopItems from shopItemSO.itemName
        internal int    ShopPrice;     // filled in by AddShopItems
        internal Sprite ShopSprite;    // filled in by AddShopItems
    }

    public class Core : MelonMod
    {
        // Registry: custom prefabID (100+) → SpinnerEntry
        internal static readonly Dictionary<int, SpinnerEntry> Registry = new();

        // Vanilla cable types discovered in SetupRegistry, in the order they
        // appear in cableSpinnerPrefab.  Index used to compute custom prefabIDs.
        internal static readonly List<VanillaType> VanillaTypes = new();

        // Inactive holder so template GOs are never visible to the world tracker.
        internal static GameObject TemplateHolder { get; private set; }

        // MOD_ID_BASE + (typeIndex * LengthList.All.Length) + lengthIndex = prefabID
        internal const int MOD_ID_BASE = 100;

        public override void OnInitializeMelon()
        {
            HarmonyInstance.PatchAll();
            LoggerInstance.Msg("Larger Cable Spools v1.0.0 loaded!");
        }

        // -----------------------------------------------------------------------
        // Called from PatchMainGameManagerAwake (and as safety net from Start).
        //
        // Custom prefabID layout:
        //   MOD_ID_BASE + (typeIndex * LengthList.All.Length) + lengthIndex
        // -----------------------------------------------------------------------
        internal static void SetupRegistry(MainGameManager mgm)
        {
            Registry.Clear();
            VanillaTypes.Clear();

            var prefabs = mgm.cableSpinnerPrefab;
            if (prefabs == null || prefabs.Length == 0)
            {
                MelonLogger.Warning("[Larger Spools] cableSpinnerPrefab is empty — skipping setup.");
                return;
            }

            // --- Step 1: scan vanilla range, group by cableType, keep shortest per type ---
            // Indices >= MOD_ID_BASE belong to us (possibly from a prior run).
            int scanLimit = System.Math.Min(prefabs.Length, MOD_ID_BASE);
            MelonLogger.Msg($"[Larger Spools] Scanning vanilla range [0..{scanLimit - 1}] " +
                            $"(array length = {prefabs.Length}).");

            // key = cableType, value = (shortest length seen, prefabID of that entry)
            var bestPerType = new Dictionary<int, (float len, int prefabID)>();

            for (int i = 0; i < scanLimit; i++)
            {
                var go = prefabs[i];
                if (go == null) continue;

                var spinner = go.GetComponent<CableSpinner>();
                float len = spinner != null ? spinner.cableLenght : -1f;
                if (len <= 0f) continue;

                var usable   = go.GetComponent<UsableObject>();
                int pid      = usable  != null ? usable.prefabID   : i;
                int cableTyp = spinner != null ? spinner.cableType : 0;

                if (!bestPerType.TryGetValue(cableTyp, out var existing) || len < existing.len)
                    bestPerType[cableTyp] = (len, pid);
            }

            if (bestPerType.Count == 0)
            {
                MelonLogger.Error("[Larger Spools] No valid vanilla CableSpinner found.");
                return;
            }

            // --- Step 2: build VanillaTypes — one representative per cableType ---
            foreach (var kv in bestPerType.OrderBy(k => k.Key))
            {
                var (len, pid) = kv.Value;
                int cableTyp = kv.Key;
                MelonLogger.Msg($"[Larger Spools]   base type [{VanillaTypes.Count}]: " +
                                $"prefabID={pid}, cableType={cableTyp}, length={len}m");
                VanillaTypes.Add(new VanillaType { PrefabID = pid, CableType = cableTyp });
            }

            if (VanillaTypes.Count == 0)
            {
                MelonLogger.Error("[Larger Spools] No base vanilla types found.");
                return;
            }

            // --- Step 3: prepare the extended array ---
            // Recreate template holder (destroys old one from a prior run).
            if (TemplateHolder != null)
                Object.Destroy(TemplateHolder);
            TemplateHolder = new GameObject("LargerSpools_TemplateHolder");
            TemplateHolder.SetActive(false);
            Object.DontDestroyOnLoad(TemplateHolder);

            int totalCustom    = VanillaTypes.Count * LengthList.MaxPerType;
            int requiredLength = MOD_ID_BASE + totalCustom;

            // Reuse the existing array if it is already large enough (DontDestroyOnLoad
            // reuse path); otherwise allocate a fresh one.
            GameObject[] extended;
            if (prefabs.Length >= requiredLength)
            {
                extended = prefabs; // overwrite our own slots in place
            }
            else
            {
                extended = new GameObject[requiredLength];
                for (int i = 0; i < scanLimit; i++)
                    extended[i] = prefabs[i];
            }

            // --- Step 4: register and write custom templates ---
            for (int typeIdx = 0; typeIdx < VanillaTypes.Count; typeIdx++)
            {
                var vt     = VanillaTypes[typeIdx];
                var lengths = LengthList.ForType(vt.CableType);
                for (int lenIdx = 0; lenIdx < lengths.Length; lenIdx++)
                {
                    var ld    = lengths[lenIdx];
                    int id    = MOD_ID_BASE + typeIdx * LengthList.MaxPerType + lenIdx;
                    var entry = new SpinnerEntry(ld.LengthMeters, vt.PrefabID, vt.CableType);
                    Registry[id] = entry;

                    var template = BuildSpinnerPrefab(mgm, id, entry, TemplateHolder.transform);
                    if (template != null)
                        template.name = $"CableSpinner_template_{id}";
                    extended[id] = template;

                    MelonLogger.Msg($"[Larger Spools] Registered '{vt.DisplayName} – {ld.LengthMeters}m': " +
                                    $"prefabID={id}, basePrefabID={vt.PrefabID}");
                }
            }

            mgm.cableSpinnerPrefab = extended;
            MelonLogger.Msg($"[Larger Spools] Setup complete: {VanillaTypes.Count} types, " +
                            $"up to {LengthList.MaxPerType} lengths each → IDs {MOD_ID_BASE}–{requiredLength - 1}");
        }

        // -----------------------------------------------------------------------
        // Clones the vanilla prefab identified by entry.BasePrefabID, applies the
        // custom length and prefabID.  parent != null → stored under TemplateHolder
        // (invisible to world tracker); null → live delivery clone.
        // -----------------------------------------------------------------------
        internal static GameObject BuildSpinnerPrefab(MainGameManager mgm, int prefabID,
                                                      SpinnerEntry entry, Transform parent = null)
        {
            // Locate the correct vanilla prefab by prefabID.
            GameObject basePrefab = null;
            var arr = mgm.cableSpinnerPrefab;
            for (int i = 0; i < arr.Length; i++)
            {
                var go = arr[i];
                if (go == null) continue;
                var u = go.GetComponent<UsableObject>();
                if (u != null && u.prefabID == entry.BasePrefabID)
                {
                    basePrefab = go;
                    break;
                }
            }

            if (basePrefab == null)
            {
                MelonLogger.Error($"[Larger Spools] Base prefab (prefabID={entry.BasePrefabID}) not found.");
                return null;
            }

            var clone = parent != null
                ? Object.Instantiate(basePrefab, parent, false)
                : Object.Instantiate(basePrefab);
            clone.name = $"CableSpinner_custom_{prefabID}";

            var spinner = clone.GetComponent<CableSpinner>();
            if (spinner != null)
            {
                spinner.cableLenght      = entry.LengthMeters;
                spinner.cableLenghtInUse = 0f;
                spinner.cableType        = entry.CableType; // keep vanilla type for correct appearance
            }

            var usable = clone.GetComponent<UsableObject>();
            if (usable != null)
                usable.prefabID = prefabID;

            return clone;
        }

        // -----------------------------------------------------------------------
        // Scene load hook — injects shop buttons after every non-menu load.
        // -----------------------------------------------------------------------
        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (buildIndex != 0)
                MelonCoroutines.Start(AddShopItems());
        }

        // -----------------------------------------------------------------------
        // Waits for the shop to initialise, then injects buttons into "HL Mods".
        //
        // For each vanilla cable type × each custom length:
        //   (a) regular button  — default cable colour
        //   (b) RGB button      — vanilla hex colour picker (isCustomColor = true)
        // -----------------------------------------------------------------------
        private IEnumerator AddShopItems()
        {
            yield return new WaitForSeconds(1.5f);

            var mgm = MainGameManager.instance;
            if (mgm == null) { LoggerInstance.Warning("[Larger Spools] MGM null — shop skipped."); yield break; }

            var shop = mgm.computerShop;
            if (shop == null) { LoggerInstance.Warning("[Larger Spools] Shop null — skipped."); yield break; }

            // Collect all vanilla CableSpinner shop entries keyed by itemID (= prefabID).
            // These are used both as UI clone templates and as price/sprite sources.
            var vanillaShopItems = new Dictionary<int, ShopItem>();
            if (shop.shopItems != null)
            {
                foreach (var si in shop.shopItems)
                {
                    if (si == null || si.shopItemSO == null) continue;
                    if ((int)si.shopItemSO.itemType != 6) continue; // ObjectInHand.CableSpinner
                    vanillaShopItems[si.shopItemSO.itemID] = si;
                }
            }

            if (vanillaShopItems.Count == 0)
            {
                LoggerInstance.Warning("[Larger Spools] No vanilla CableSpinner shop items found — skipped.");
                yield break;
            }

            MelonLogger.Msg($"[Larger Spools] Found {vanillaShopItems.Count} vanilla CableSpinner shop item(s).");

            // Backfill name, price, and sprite from vanilla shop items.
            // shopItemSO.itemName is the canonical display name shown in the UI.
            foreach (var vt in VanillaTypes)
            {
                if (vanillaShopItems.TryGetValue(vt.PrefabID, out var si))
                {
                    vt.DisplayName = si.shopItemSO.itemName;
                    vt.ShopPrice   = si.shopItemSO.price;
                    vt.ShopSprite  = si.shopItemSO.sprite;
                    MelonLogger.Msg($"[Larger Spools]   type prefabID={vt.PrefabID} → '{vt.DisplayName}', price={vt.ShopPrice}");
                }
                else
                {
                    // No shop entry found — use a safe fallback so buttons still appear.
                    vt.DisplayName = $"Cable Spool (type {vt.CableType})";
                    MelonLogger.Warning($"[Larger Spools]   No shop item for prefabID={vt.PrefabID} — using fallback name.");
                }
            }

            // Pick any vanilla item as the UI template for cloning.
            ShopItem templateSource = null;
            foreach (var si in vanillaShopItems.Values) { templateSource = si; break; }

            var shopParent = shop.shopItemParent;
            if (shopParent == null) { LoggerInstance.Warning("[Larger Spools] shopItemParent null."); yield break; }

            var modsTransform = shopParent.transform.Find("HL Mods");
            if (modsTransform != null)
                shopParent = modsTransform.gameObject;
            else
                LoggerInstance.Warning("[Larger Spools] 'HL Mods' not found — falling back to shopItemParent.");

            float itemHeight = 0f;
            var sourceRt = templateSource.GetComponent<UnityEngine.RectTransform>();
            if (sourceRt != null)
                itemHeight = sourceRt.rect.height;

            int addedCount = 0;

            for (int typeIdx = 0; typeIdx < VanillaTypes.Count; typeIdx++)
            {
                var vt = VanillaTypes[typeIdx];

                // If we couldn't find a shop item for this type, fall back to
                // the template source price/sprite so we always add buttons.
                int    basePrice  = vt.ShopPrice  > 0 ? vt.ShopPrice  : templateSource.shopItemSO.price;
                Sprite baseSprite = vt.ShopSprite != null ? vt.ShopSprite : templateSource.shopItemSO.sprite;

                var lengths = LengthList.ForType(vt.CableType);
                for (int lenIdx = 0; lenIdx < lengths.Length; lenIdx++)
                {
                    var ld      = lengths[lenIdx];
                    int id      = MOD_ID_BASE + typeIdx * LengthList.MaxPerType + lenIdx;
                    if (!Registry.ContainsKey(id)) continue;

                    int price   = (int)(basePrice * ld.PriceMultiplier);
                    string label = $"{vt.DisplayName} – {ld.LengthMeters}m";
                    string guid  = $"larger_spools_t{typeIdx}_{ld.GuidSuffix}";

                    // (a) Regular
                    if (AddShopButton(templateSource, shopParent, id, baseSprite,
                                      label, price, 0, guid, false) != null)
                        addedCount++;

                    // (b) RGB
                    if (AddShopButton(templateSource, shopParent, id, baseSprite,
                                      label + " (RGB)", price,
                                      0, guid + "_rgb", true) != null)
                        addedCount++;
                }
            }

            var containerRt = shopParent.GetComponent<UnityEngine.RectTransform>();
            if (containerRt != null && itemHeight > 0f && addedCount > 0)
            {
                var sd = containerRt.sizeDelta;
                sd.y += itemHeight * addedCount;
                containerRt.sizeDelta = sd;
            }

            UnityEngine.Canvas.ForceUpdateCanvases();
            LoggerInstance.Msg($"[Larger Spools] Added {addedCount} shop button(s).");
        }

        // -----------------------------------------------------------------------
        // Clones sourceItem, applies the custom SO data, and adds it to parent.
        // Returns the new GameObject or null on failure.
        // -----------------------------------------------------------------------
        private static GameObject AddShopButton(ShopItem source, GameObject parent,
                                                int prefabID, Sprite sprite,
                                                string label, int price, int xpToUnlock,
                                                string guid, bool isCustomColor)
        {
            var newSO = ScriptableObject.CreateInstance<ShopItemSO>();
            newSO.itemName      = label;
            newSO.price         = price;
            newSO.xpToUnlock    = xpToUnlock;
            newSO.itemType      = source.shopItemSO.itemType; // ObjectInHand.CableSpinner
            newSO.itemID        = prefabID;
            newSO.eol           = source.shopItemSO.eol;
            newSO.sprite        = sprite;
            newSO.isCustomColor = isCustomColor;

            var cloned = Object.Instantiate(source.gameObject, parent.transform, false);
            cloned.name = "ShopItem_" + label.Replace(" ", "_")
                                             .Replace("(", "").Replace(")", "")
                                             .Replace("–", "-");
            cloned.transform.localPosition = Vector3.zero;
            cloned.transform.localScale    = Vector3.one;

            var shopItem = cloned.GetComponent<ShopItem>();
            if (shopItem == null)
            {
                MelonLogger.Error($"[Larger Spools] ShopItem component missing for '{label}'.");
                Object.Destroy(cloned);
                return null;
            }

            shopItem.shopItemSO = newSO;
            shopItem.guid       = guid;
            cloned.SetActive(true);

            MelonLogger.Msg($"[Larger Spools] Shop button: '{label}' " +
                            $"(id={prefabID}, price={price}, rgb={isCustomColor})");
            return cloned;
        }
    }
}
