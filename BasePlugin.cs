using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using MTM101BaldAPI.AssetTools;
using UnityEngine;

namespace GreenLockerBonusStart
{
    [BepInPlugin("blitzo.baldiplus.greenlockerbonusstart", "Green Locker Bonus Start", "1.0.0.0")]
    [BepInDependency("mtm101.rulerp.bbplus.baldidevapi", BepInDependency.DependencyFlags.HardDependency)]
    public class BasePlugin : BaseUnityPlugin
    {
        public static Dictionary<int, ItemObject[]> LockerLoot = new Dictionary<int, ItemObject[]>();
        public static int LockerIndex = 0;

        private void Awake()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Modded", "blitzo.baldiplus.greenlockerbonusstart", "Localization.json");
            if (File.Exists(path))
            {
                AssetLoader.LocalizationFromFile(path, Language.English);
            }

            Harmony harmony = new Harmony("blitzo.baldiplus.greenlockerbonusstart");
            harmony.PatchAll();
        }
    }
}