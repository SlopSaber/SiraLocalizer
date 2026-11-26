#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Zenject;
#endif
using HarmonyLib;
using SiraLocalizer.UI;

namespace SiraLocalizer.HarmonyPatches
{
#if LEGATO_BEFORE_MULTIPLAYER
    internal sealed class LegacyMissTextScope(BeatmapObjectManager manager, DiContainer container) : IInitializable, IDisposable
    {
        internal static readonly ConditionalWeakTable<BeatmapObjectManager, DiContainer> kContainers = new();

        public void Initialize() => kContainers.Add(manager, container);
        public void Dispose() => kContainers.Remove(manager);
    }

    [HarmonyPatch(typeof(MissedNoteEffectSpawner), "HandleNoteWasMissed", typeof(INoteController))]
    internal static class MissedNoteEffectSpawner_HandleNoteWasMissed
    {
        [HarmonyPriority(Priority.Last)]
        public static bool Prefix(MissedNoteEffectSpawner __instance, INoteController noteController,
            MissedNoteEffectSpawner.InitData ____initData, BeatmapObjectManager ____beatmapObjectManager,
            FlyingSpriteSpawner ____missedNoteFlyingSpriteSpawner, float ____spawnPosZ)
        {
            if (!____initData.spawnMisses || noteController.noteData.noteType is not (NoteType.NoteA or NoteType.NoteB) ||
                ____missedNoteFlyingSpriteSpawner == null || !Localization.HasInstance ||
                !LegacyMissTextScope.kContainers.TryGetValue(____beatmapObjectManager, out var container))
                return true;

            string text = Localization.Get("FLYING_TEXT_MISS");
            if (string.IsNullOrWhiteSpace(text) || text == "[FLYING_TEXT_MISS]") return true;

            var spawner = __instance.GetComponent<ItalicizedFlyingTextSpawner>();
            if (spawner == null)
            {
                var sprite = ____missedNoteFlyingSpriteSpawner;
                spawner = __instance.gameObject.AddComponent<ItalicizedFlyingTextSpawner>();
                spawner._color = sprite._color;
                spawner._duration = sprite._duration;
                spawner._targetYPos = sprite._targetYPos;
                spawner._targetZPos = sprite._targetZPos;
                spawner._xSpread = sprite._xSpread;
                spawner._shake = sprite._shake;
                spawner._fontSize = 4.5f;
                container.Inject(spawner);
            }

            Quaternion rotation = noteController.worldRotation;
            Quaternion inverseRotation = noteController.inverseWorldRotation;
            Vector3 position = inverseRotation * noteController.noteTransform.position;
            position.x = Mathf.Sign(position.x);
            position.z = ____spawnPosZ;
            spawner.SpawnText(rotation * position, rotation, inverseRotation, text);
            return false;
        }
    }
#else
    [HarmonyPatch(typeof(MissedNoteEffectSpawner), nameof(MissedNoteEffectSpawner.HandleNoteWasMissed))]
    internal static class MissedNoteEffectSpawner_HandleNoteWasMissed
    {
        [HarmonyPriority(Priority.Last)]
        public static void Prefix(MissedNoteEffectSpawner __instance, NoteController noteController, ref bool __runOriginal)
        {
            if (!__runOriginal || __instance is not TextBasedMissedNoteEffectSpawner textBasedMissedNoteEffectSpawner)
            {
                return;
            }

            textBasedMissedNoteEffectSpawner.HandleNoteWasMissed(noteController);
            __runOriginal = false;
        }
    }
#endif
}
