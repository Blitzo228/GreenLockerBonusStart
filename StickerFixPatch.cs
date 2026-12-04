using System.Collections.Generic;
using HarmonyLib;

namespace GreenLockerBonusStart
{
    [HarmonyPatch(typeof(StickerManager), "GiveRandomBonusStickers")]
    public static class StickerBonusFixPatch
    {
        static bool Prefix(StickerManager __instance, WeightedSticker[] potentialStickers, int amount, bool openNow)
        {
            if (potentialStickers == null || potentialStickers.Length == 0) return false;

            var bonusStickers = AccessTools.Field(typeof(StickerManager), "bonusStickers").GetValue(__instance) as List<Sticker>;

            bool hasValid = false;
            if (bonusStickers != null)
            {
                foreach (var ws in potentialStickers)
                {
                    if (bonusStickers.Contains(ws.selection))
                    {
                        hasValid = true;
                        break;
                    }
                }
            }
            if (!hasValid)
            {
                var method = AccessTools.Method(typeof(StickerManager), "GiveNormalRandomStickers");
                if (method != null)
                {
                    method.Invoke(__instance, new object[] { potentialStickers, amount, openNow, false });
                }
                return false;
            }
            return true;
        }
    }
}