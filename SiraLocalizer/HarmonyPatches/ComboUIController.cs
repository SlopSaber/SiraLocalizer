using HarmonyLib;
using HMUI;
using TMPro;
using UnityEngine;

namespace SiraLocalizer.HarmonyPatches
{
    [HarmonyPatch(typeof(ComboUIController), nameof(ComboUIController.Start))]
    internal class ComboUIController_Start
    {
        public static void Postfix(ComboUIController __instance)
        {
#if LEGATO_BEFORE_MULTIPLAYER
            TextMeshProUGUI text = __instance._comboText;
#else
            TextMeshProUGUI text = __instance.transform.Find("ComboText")?.GetComponent<TextMeshProUGUI>();
#endif
            if (text == null) return;
            RectTransform textTransform = text.rectTransform;
            text.fontStyle |= FontStyles.UpperCase;
            text.alignment = TextAlignmentOptions.Baseline;

            var offset = new Vector2(0, 6);
            textTransform.offsetMin -= offset;
            textTransform.offsetMax -= offset;

            textTransform.sizeDelta = new Vector2(180, textTransform.sizeDelta.y);
        }
    }
}
