using System.Linq;
using HarmonyLib;
using MTM101BaldAPI.Registers;
using UnityEngine;

namespace GreenLockerBonusStart
{
    public class LockerID : MonoBehaviour
    {
        public int ID;
    }

    public static class LockerHelper
    {
        public static ItemObject[] GenerateItems()
        {
            var pool = ItemMetaStorage.Instance.GetAllWithoutFlags(ItemFlags.Unobtainable)
                .Where(x => x.id != Items.None && x.id != Items.Map && x.id != Items.BusPass)
                .Where(x => x.tags == null || (!x.tags.Contains("lost_item") && !x.tags.Contains("shape_key") && !x.tags.Contains("GL_NotAllowed")))
                .SelectMany(x => x.itemObjects)
                .Where(x => x != null)
                .ToList();

            var result = new ItemObject[3];
            if (pool.Count > 0)
            {
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = pool[Random.Range(0, pool.Count)];
                }
            }
            return result;
        }
    }

    [HarmonyPatch(typeof(CoreGameManager), "Start")]
    public static class CoreGameManagerPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            BasePlugin.LockerLoot.Clear();
        }
    }

    [HarmonyPatch(typeof(BaseGameManager), "Initialize")]
    public static class BaseGameManagerPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            BasePlugin.LockerIndex = 0;
        }
    }

    [HarmonyPatch(typeof(StorageLocker), "Start")]
    public static class StorageLockerStartPatch
    {
        static void Prefix(StorageLocker __instance)
        {
            var comp = __instance.GetComponent<LockerID>();
            if (comp == null)
            {
                comp = __instance.gameObject.AddComponent<LockerID>();
                comp.ID = BasePlugin.LockerIndex++;
            }

            if (!BasePlugin.LockerLoot.ContainsKey(comp.ID))
            {
                BasePlugin.LockerLoot[comp.ID] = LockerHelper.GenerateItems();
            }
        }

        static void Postfix(StorageLocker __instance)
        {
            var comp = __instance.GetComponent<LockerID>();
            if (comp == null) return;

            var pickups = (Pickup[])AccessTools.Field(typeof(StorageLocker), "pickup").GetValue(__instance);
            if (pickups != null && BasePlugin.LockerLoot.TryGetValue(comp.ID, out ItemObject[] items))
            {
                for (int i = 0; i < pickups.Length; i++)
                {
                    if (pickups[i] != null && i < items.Length)
                    {
                        pickups[i].AssignItem(items[i]);
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(StorageLocker), "UpdateContents")]
    public static class StorageLockerUpdatePatch
    {
        static void Postfix(StorageLocker __instance)
        {
            var comp = __instance.GetComponent<LockerID>();
            if (comp == null) return;

            var pickups = (Pickup[])AccessTools.Field(typeof(StorageLocker), "pickup").GetValue(__instance);
            if (pickups != null && BasePlugin.LockerLoot.TryGetValue(comp.ID, out ItemObject[] items))
            {
                for (int i = 0; i < pickups.Length; i++)
                {
                    if (i < items.Length)
                    {
                        items[i] = pickups[i].item;
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(EndlessGameManager), "VirtualUpdate")]
    public static class EndlessModeTimerPatch
    {
        private static float _timer = 120f;

        [HarmonyPatch(typeof(CoreGameManager), "Start")]
        [HarmonyPrefix]
        public static void ResetTimer()
        {
            _timer = 120f;
        }

        static void Postfix()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _timer = 120f;

                BasePlugin.LockerLoot.Clear();
                var lockers = Object.FindObjectsOfType<StorageLocker>();

                foreach (var locker in lockers)
                {
                    var comp = locker.GetComponent<LockerID>();
                    if (comp == null) continue;

                    BasePlugin.LockerLoot[comp.ID] = LockerHelper.GenerateItems();

                    var pickups = (Pickup[])AccessTools.Field(typeof(StorageLocker), "pickup").GetValue(locker);
                    if (pickups != null)
                    {
                        for (int i = 0; i < pickups.Length; i++)
                        {
                            if (pickups[i] != null && i < BasePlugin.LockerLoot[comp.ID].Length)
                            {
                                pickups[i].AssignItem(BasePlugin.LockerLoot[comp.ID][i]);
                            }
                        }
                    }
                }

                var player = Singleton<CoreGameManager>.Instance != null ? Singleton<CoreGameManager>.Instance.GetPlayer(0) : null;
                StorageLocker? closestLocker = null;
                float minDist = float.MaxValue;

                if (player != null)
                {
                    foreach (var locker in lockers)
                    {
                        float dist = Vector3.Distance(player.transform.position, locker.transform.position);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            closestLocker = locker;
                        }
                    }
                }
                else if (lockers.Length > 0)
                {
                    closestLocker = lockers[0];
                }

                if (closestLocker != null)
                {
                    var originalSound = Resources.FindObjectsOfTypeAll<SoundObject>().FirstOrDefault(x => x != null && x.name == "NoteRespawn");
                    if (originalSound != null)
                    {
                        var customSound = Object.Instantiate(originalSound);
                        customSound.name = "GL_LockerRespawn_Sound";
                        customSound.subtitle = true;
                        customSound.soundKey = "GL_Items_Respawned";
                        customSound.soundType = SoundType.Effect;

                        var audManField = AccessTools.Field(typeof(StorageLocker), "audMan");
                        if (audManField != null)
                        {
                            var lockerAudMan = audManField.GetValue(closestLocker) as AudioManager;
                            if (lockerAudMan != null)
                            {
                                lockerAudMan.PlaySingle(customSound);
                            }
                        }
                    }
                }
            }
        }
    }
}