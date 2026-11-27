using HarmonyLib;
using TMPro;
using UnityEngine;

namespace SiraLocalizer.HarmonyPatches
{
    [HarmonyPatch(typeof(StandardLevelFailedController), nameof(StandardLevelFailedController.Start))]
    internal class StandardLevelFailedController_Start : LevelFailedController_Start
    {
        public static void Postfix(LevelFailedTextEffect ____levelFailedTextEffect)
        {
            FixLineSpacing(____levelFailedTextEffect);
        }
    }

#if !LEGATO_BEFORE_MULTIPLAYER
    [HarmonyPatch(typeof(MultiplayerLocalActiveLevelFailController), nameof(MultiplayerLocalActiveLevelFailController.Start))]
    internal class MultiplayerLocalActiveLevelFailController_Start : LevelFailedController_Start
    {
        public static void Postfix(LevelFailedTextEffect ____levelFailedTextEffect)
        {
            FixLineSpacing(____levelFailedTextEffect);
        }
    }
#endif

    internal class LevelFailedController_Start
    {
        protected static void FixLineSpacing(LevelFailedTextEffect levelFailedTextEffect)
        {
            if (levelFailedTextEffect == null)
                return;

            TMP_Text text = levelFailedTextEffect.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.lineSpacing = -40;
        }
    }
}
