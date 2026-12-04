using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MTM101BaldAPI.Registers;
using UnityEngine;

namespace GreenLockerBonusStart
{
    public static class LockerHelper
    {
        public static bool SkipGeneration;
        private static CoreGameManager _lastManager = null!;
        private static EnvironmentController? _currentEc;
        private static bool _generated;
        private static readonly HashSet<EnvironmentController> _carryOverUsed = new HashSet<EnvironmentController>();
        private static readonly Dictionary<int, ItemObject[]> _customLockerItems = new Dictionary<int, ItemObject[]>();

        public static void EnsureRun(CoreGameManager manager)
        {
            if (_lastManager != manager)
            {
                _lastManager = manager;
                _generated = false;
                SkipGeneration = false;
                _currentEc = null;
                _carryOverUsed.Clear();
                _customLockerItems.Clear();
            }
        }

        public static void FillCurrent()
        {
            CoreGameManager cm = Singleton<CoreGameManager>.Instance;
            if (cm == null) return;
            EnsureRun(cm);
            if (_generated || SkipGeneration) return;

            ItemObject[] current = cm.currentLockerItems;
            if (current == null || current.Length < 3) return;

            ItemObject[] generated = GenerateItems();
            for (int i = 0; i < current.Length && i < generated.Length; i++)
            {
                current[i] = generated[i];
            }
            _generated = true;
        }

        public static void RespawnAll()
        {
            CoreGameManager cm = Singleton<CoreGameManager>.Instance;
            if (cm == null) return;
            EnsureRun(cm);
            SkipGeneration = false;
            _generated = false;
            FillCurrent();
            _customLockerItems.Clear();

            var lockers = Object.FindObjectsOfType<StorageLocker>();
            foreach (var locker in lockers)
            {
                LockerHelper.AssignToLocker(locker);
            }
        }

        public static ItemObject[]? GetItemsForLocker(StorageLocker locker)
        {
            CoreGameManager cm = Singleton<CoreGameManager>.Instance;
            if (cm == null) return null;
            EnvironmentController ec = locker.Ec;
            if (ec == null) return null;
            EnsureRun(cm);

            if (ec != _currentEc)
            {
                _currentEc = ec;
                _carryOverUsed.Clear();
                _customLockerItems.Clear();
            }

            int id = locker.GetInstanceID();
            if (_customLockerItems.TryGetValue(id, out ItemObject[]? set))
            {
                return set;
            }

            if (!_carryOverUsed.Contains(ec))
            {
                FillCurrent();
                _carryOverUsed.Add(ec);
                return cm.currentLockerItems;
            }

            set = GenerateItems();
            _customLockerItems[id] = set;
            return set;
        }

        public static void AssignToLocker(StorageLocker locker)
        {
            ItemObject[]? set = GetItemsForLocker(locker);
            if (set == null) return;

            var pickups = (Pickup[])AccessTools.Field(typeof(StorageLocker), "pickup").GetValue(locker);
            if (pickups == null) return;

            for (int i = 0; i < pickups.Length && i < set.Length; i++)
            {
                if (pickups[i] != null)
                {
                    pickups[i].AssignItem(set[i]);
                }
            }
        }

        public static void SyncFromLocker(StorageLocker locker)
        {
            CoreGameManager cm = Singleton<CoreGameManager>.Instance;
            if (cm == null || locker.Ec == null) return;

            var pickups = (Pickup[])AccessTools.Field(typeof(StorageLocker), "pickup").GetValue(locker);
            if (pickups == null) return;

            int id = locker.GetInstanceID();
            if (_customLockerItems.TryGetValue(id, out ItemObject[]? set))
            {
                for (int i = 0; i < pickups.Length && i < set.Length; i++)
                {
                    if (pickups[i] != null && pickups[i].item != null)
                    {
                        set[i] = pickups[i].item;
                    }
                }
                return;
            }

            if (!_carryOverUsed.Contains(locker.Ec)) return;
            ItemObject[] current = cm.currentLockerItems;
            if (current == null) return;

            for (int i = 0; i < pickups.Length && i < current.Length; i++)
            {
                if (pickups[i] != null && pickups[i].item != null)
                {
                    current[i] = pickups[i].item;
                }
            }
        }

        public static ItemObject[] GenerateItems()
        {
            var result = new ItemObject[3];
            if (ItemMetaStorage.Instance == null) return result;

            var pool = ItemMetaStorage.Instance.GetAllWithoutFlags(ItemFlags.Unobtainable)
                .Where(x => x.id != Items.None && x.id != Items.Map && x.id != Items.BusPass)
                .Where(x => x.tags == null || (!x.tags.Contains("lost_item") && !x.tags.Contains("shape_key") && !x.tags.Contains("GL_NotAllowed")))
                .SelectMany(x => x.itemObjects)
                .Where(x => x != null)
                .ToList();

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
        [HarmonyPostfix]
        public static void Postfix()
        {
            try
            {
                LockerHelper.FillCurrent();
                var lockers = Object.FindObjectsOfType<StorageLocker>();
                foreach (var locker in lockers)
                {
                    LockerHelper.AssignToLocker(locker);
                }
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CoreGameManager), "RestoreSavedLockerItems")]
    public static class RestoreLockerPatch
    {
        static void Postfix()
        {
            try
            {
                LockerHelper.SkipGeneration = true;
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(StorageLocker), "Start")]
    public static class StorageLockerStartPatch
    {
        static void Postfix(StorageLocker __instance)
        {
            try
            {
                LockerHelper.AssignToLocker(__instance);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(StorageLocker), "UpdateContents")]
    public static class StorageLockerUpdatePatch
    {
        static void Postfix(StorageLocker __instance)
        {
            try
            {
                LockerHelper.SyncFromLocker(__instance);
            }
            catch { }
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
            if (_timer > 0f) return;
            _timer = 120f;

            try
            {
                LockerHelper.RespawnAll();

                var lockers = Object.FindObjectsOfType<StorageLocker>();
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
            catch { }
        }
    }
}
