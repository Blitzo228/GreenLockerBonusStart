using System;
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
        public static Dictionary<string, string> CustomLocalization = new Dictionary<string, string>();

        private void Awake()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Modded", "blitzo.baldiplus.greenlockerbonusstart", "Localization.json");
            if (File.Exists(path))
            {
                AssetLoader.LocalizationFromFile(path, Language.English);

                try
                {
                    string json = File.ReadAllText(path);
                    LocalizationData data = JsonUtility.FromJson<LocalizationData>(json);
                    if (data != null && data.items != null)
                    {
                        foreach (var item in data.items)
                        {
                            CustomLocalization[item.key] = item.value;
                        }
                    }
                }
                catch { }
            }

            Harmony harmony = new Harmony("blitzo.baldiplus.greenlockerbonusstart");
            harmony.PatchAll();
        }
    }

    [Serializable]
    public class LocalizationData
    {
        public LocalizationItem[] items;
    }

    [Serializable]
    public class LocalizationItem
    {
        public string key;
        public string value;
    }
}