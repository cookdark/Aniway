using System;
using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    static class BossWildlifeFxBuilder
    {
        const int Ground = -6, Strike = -2, Status = 16, Flight = 21;

        // 순서: 이펙트 칸, 프레임 수, 초당 프레임, 정렬, 반복 시작 프레임(-1은 1회).
        static readonly (string name, int frames, float fps, int order, int loopFrom)[] Crocodile =
        {
            ("MudFlight", 7, 12, Flight, 0), ("MudPuddle", 9, 12, Ground, 4), ("MudBurst", 7, 16, Strike, -1),
            ("AmbushDive", 5, 12, Strike, -1), ("AmbushTravel", 5, 12, Strike, 0), ("AmbushEmerge", 6, 16, Strike, -1),
            ("BiteHit", 16, 24, Strike, -1), ("DeathRoll", 16, 24, Strike, -1), ("TailSwipe", 16, 32, Strike, -1),
            ("Binding", 12, 12, Status, 8),
        };

        static readonly (string name, int frames, float fps, int order, int loopFrom)[] Scorpion =
        {
            ("PoisonPuddle", 8, 12, Ground, -1), ("SandBurst", 8, 16, Strike, -1), ("SilenceFan", 6, 16, Strike, -1),
            ("SilenceIcon", 1, 1, Status, 0), ("VenomCharge", 7, 12, Strike, -1),
            ("SandSting", 8, 13, Flight, 0), ("HomingSting", 8, 13, Flight, 0), ("ChargedSting", 8, 16, Strike, -1),
            ("PoisonSplash", 8, 14, Strike, -1),
        };

        [MenuItem("AniWay/악어·전갈 공격 이펙트 프리팹 만들기")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var data = LoadOrCreate<BossWildlifeFxData>(AnimalFxBuilder.DataFolder, BossWildlifeFxData.ResourceName, _ => { });
            var slots = new SerializedObject(data);
            BuildEffects(slots, "Crocodile", Crocodile);
            BuildEffects(null, "Scorpion", Scorpion); // 전갈 그림은 프리팹만 만들고 전투에 연결하지 않습니다.
            Link(slots, "Mud", "Crocodile_Mud");
            Link(slots, "Ambush", "Crocodile_Ambush");
            Link(slots, "Bite", "Crocodile_Bite");
            Link(slots, "Roll", "Crocodile_Roll");
            Link(slots, "Tail", "Crocodile_Tail");
            slots.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log("BOSS_WILDLIFE_FX_BUILD_OK");
        }

        static void BuildEffects(SerializedObject data, string animal,
            (string name, int frames, float fps, int order, int loopFrom)[] effects)
        {
            foreach (var effect in effects)
            {
                Sprite[] frames = AnimalFxBuilder.ImportStrip($"{AnimalFxBuilder.ArtRoot}/{animal}/{effect.name}.png", effect.frames);
                if (frames.Length != effect.frames) throw new InvalidOperationException($"{effect.name}: {frames.Length}/{effect.frames}");
                FrameFx prefab = AnimalFxBuilder.LoadOrCreatePrefab(
                    $"{AnimalFxBuilder.PrefabRoot}/{animal}/{effect.name}.prefab", frames, effect.fps, effect.loopFrom >= 0, effect.order);
                var settings = new SerializedObject(prefab);
                if (effect.loopFrom > 0)
                {
                    settings.FindProperty("_loopStartFrame").intValue = effect.loopFrom;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SavePrefabAsset(prefab.gameObject);
                }
                if (data != null)
                    data.FindProperty(effect.name + ".Prefab").objectReferenceValue = prefab;
            }
        }

        static void Link(SerializedObject data, string slot, string pattern)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BossPatternData>($"{Folder}/Boss/Pattern_{pattern}.asset");
            if (asset == null) throw new InvalidOperationException(pattern);
            data.FindProperty(slot).objectReferenceValue = asset;
        }
    }
}
