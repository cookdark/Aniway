using System.Linq;
using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 보스 공격 이펙트 프리팹 만들기'(에디터 전용). 동물 이펙트 메뉴와 같은 방식이고, 다시 눌러도 같은 결과다(같은 경로라 .meta가 그대로).
    /// ① Art/Fx/Researcher/효과.png에서 프레임을 가져온다 → ② Prefabs/Fx/Researcher/효과.prefab을 만든다(있으면 프레임과 정렬만 새로 — 정렬은 아래 표가 정한다)
    /// → ③ Resources의 BossAttackFxData를 만들고 빈 칸에 프리팹과 연구원 패턴(주사기·탄막·가스통)을 잇는다.
    /// 가스 장판은 128px = 1m로 미리 분할한 시트를 사용한다. 나머지는 48px = 1m인 가로 한 줄 시트다(출처는 docs/REFERENCES.md).</summary>
    static class BossAttackFxBuilder
    {
        const string Title = "보스 공격 이펙트 프리팹 만들기";
        const string Boss = "Researcher";
        const string PatternFolder = Folder + "/Boss";
        const int BarrageFlightFrames = 30;   // 뒤의 8장은 소멸 연출이라 날아가는 탄에 반복하지 않습니다.
        // 정렬(모두 Default 레이어 안의 순서). 지금 씬: 바닥 -12 · 벽 -5 · 문 -4 · 엄폐물 -3 · 적 예고 -1 · 적·보스 몸 0 · 플레이어 몸 10
        // 바닥 그림(장판 -6 · 장치 구슬 -4 · 가스통 폭발 -2)은 바닥 위, 예고와 모든 몸 아래 / 날아가는 것·주사기 맞음(21 · 16)은 모든 몸 위
        // 가스통은 플레이어 쪽에 떨어지므로 폭발 연기는 장판·벽·엄폐물 위에 피어오르되 예고와 몸은 가리지 않는 -2(같은 수인 보스 오라는 몸 뒤 옅은 빛)
        const int GroundArea = -6, GroundDevice = -4, GroundBurst = -2, Above = 16, Flight = 21;

        // 효과(파일 이름 = 데이터 칸 이름), 프레임 수, 빠르기(fps), 반복, 정렬. 빠르기는 받은 묶음 미리보기의 장당 시간(70·60·110·120ms)이다
        static readonly (string effect, int frames, float fps, bool loop, int order)[] Effects =
        {
            ("SyringeFlight", 15, 14f, true, Flight),
            ("SyringeHit", 13, 14f, false, Above),
            ("BarrageCore", 16, 9f, true, GroundDevice),
            ("BarrageBullet", 38, 16.7f, true, Flight),
            ("GasCanFlight", 3, 4.3f, false, Flight),   // 3장을 비행 시간 0.7초에 걸쳐(3 ÷ 0.7)
            ("GasCanBurst", 14, 8.3f, false, GroundBurst),
            ("GasAreaSpread", 9, 8.3f, true, GroundArea),
            ("GasAreaFade", 7, 8.3f, false, GroundArea),
        };

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            try { Build(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        static void Build()
        {
            BossAttackFxData data = LoadOrCreate<BossAttackFxData>(AnimalFxBuilder.DataFolder, BossAttackFxData.ResourceName, d => { });
            var so = new SerializedObject(data);
            int linked = 0;
            foreach (var e in Effects)
            {
                string path = $"{AnimalFxBuilder.ArtRoot}/{Boss}/{e.effect}.png";
                Sprite[] frames = e.effect switch
                {
                    "GasAreaSpread" => LoadGasFrames(path, e.frames)
                        .Concat(LoadGasFrames($"{AnimalFxBuilder.ArtRoot}/{Boss}/GasAreaHold.png", 8)).ToArray(),
                    "GasAreaFade" => LoadGasFrames(path, e.frames),
                    "BarrageBullet" => AnimalFxBuilder.ImportStrip(path, e.frames).Take(BarrageFlightFrames).ToArray(),
                    _ => AnimalFxBuilder.ImportStrip(path, e.frames),
                };
                int loopStartFrame = e.effect == "GasAreaSpread" ? e.frames : 0;
                FrameFx prefab = AnimalFxBuilder.LoadOrCreatePrefab($"{AnimalFxBuilder.PrefabRoot}/{Boss}/{e.effect}.prefab",
                    frames, e.fps, e.loop, e.order, loopStartFrame);
                SetOrder(prefab, e.order);
                linked += Link(so.FindProperty(e.effect + ".Prefab"), prefab);
            }
            linked += Link(so.FindProperty("Syringe"), AssetDatabase.LoadAssetAtPath<BossVolleyPattern>($"{PatternFolder}/Pattern_Syringe.asset"));
            linked += Link(so.FindProperty("Barrage"), AssetDatabase.LoadAssetAtPath<BossDevicePattern>($"{PatternFolder}/Pattern_Barrage.asset"));
            linked += Link(so.FindProperty("GasCan"), AssetDatabase.LoadAssetAtPath<BossGasPattern>($"{PatternFolder}/Pattern_GasCan.asset"));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log($"[{Title}] 완료 — 효과 {Effects.Length}개 · 빈 칸 {linked}개 이음 · 데이터 {AssetDatabase.GetAssetPath(data)}", data);
        }

        static Sprite[] LoadGasFrames(string path, int count)
        {
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
            if (frames.Length != count)
                throw new System.InvalidOperationException($"{path}: 장판 프레임 {count}개가 필요하지만 {frames.Length}개를 읽었다");
            return frames;
        }

        // 정렬은 이 표대로: 이미 있는 프리팹도 다시 누르면 맞춘다(바닥 그림이 적·예고를 덮지 않게). 빠르기·반복은 Inspector 값 그대로
        static void SetOrder(FrameFx prefab, int order)
        {
            var renderer = prefab.GetComponent<SpriteRenderer>();
            if (renderer.sortingOrder == order) return;
            renderer.sortingOrder = order;
            PrefabUtility.SavePrefabAsset(prefab.gameObject);
        }

        // 빈 칸만 잇는다(Inspector에서 바꾼 연결은 그대로 둔다)
        static int Link(SerializedProperty slot, Object value)
        {
            if (slot.objectReferenceValue != null || value == null) return 0;
            slot.objectReferenceValue = value;
            return 1;
        }
    }
}
