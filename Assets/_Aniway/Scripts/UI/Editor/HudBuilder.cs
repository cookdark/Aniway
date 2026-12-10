using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → HUD 디자인 입히기'(에디터 전용). 전투 HUD 프리팹(Prefabs/UI/StageHud)을 시안 배치·그림으로 같은 경로에 다시 만든다.
    /// ① 둥근 스킬 그림(Hud/Skills)의 투명 여백을 잘라 정사각형으로 맞추고, 동물 카드 데이터의 빈 '둥근 스킬 그림' 칸을 채운다
    /// → ② HudSkin의 빈 칸을 UI/Sprites/Game/Hud 폴더 그림으로 채운다 → ③ 캔버스 + HUD 부품 3개(StageHudParty·Progress·Combat)를 붙이고 위·가운데·아래 부품을 만들어 잇는다.
    /// 플레이어·방 흐름·보스 방·카메라 연결은 씬 안의 물건이라 프리팹에 넣을 수 없어 'HUD 새 디자인으로 바꿔 끼우기' 메뉴가 씬에 놓을 때 넣는다.
    /// PlayerBase·버프 창·일시정지 창은 건드리지 않는다('게임 안 창 디자인 입히기'와 따로인 이유).</summary>
    static class HudBuilder
    {
        const string Title = "HUD 디자인 입히기";
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        public const string HudPath = Folder + "/StageHud.prefab";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";   // 그림 없는 채우기 막대에 쓰는 흰 네모(예전 HUD와 같다)

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            try
            {
                int trimmed = HudIconTrimmer.TrimFolder(HudSkinLoader.Folder + "Skills");
                AnimalCardData[] cards = UiAssetBuilder.LoadOrCreateCards();
                int rounds = HudSkinLoader.FillSkillRounds(cards);
                AssetDatabase.SaveAssets();
                if (trimmed + rounds > 0) Debug.Log($"[{Title}] 둥근 스킬 그림 {trimmed}장을 맞추고, 카드 데이터 {rounds}개에 넣음");
                HudSkin skin = HudSkinLoader.LoadOrCreate();
                Rebuild(skin, cards);
                AssetDatabase.SaveAssets();
                Debug.Log($"[{Title}] {HudPath}를 다시 만듦(여정 판 {Has(skin.JourneyPanel)} · 보스 틀 {Has(skin.BossFrame)} · 띠 {Has(skin.Banner)}). " +
                          "씬에 넣으려면 AniWay → HUD 새 디자인으로 바꿔 끼우기 (Stage01_Lab)", skin);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        static string Has(Sprite sprite) => sprite != null ? sprite.name : "없음(상자)";

        public static GameObject Rebuild(HudSkin skin, AnimalCardData[] cards)
        {
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            var root = new GameObject("StageHud", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;   // 가장 아래 화면(작별 20·버프 500·일시정지 600이 위에 덮는다)
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 예전 HUD와 같다: 화면 비율이 달라도 모든 부품이 화면 안에

            var party = new SerializedObject(root.AddComponent<StageHudParty>());
            var progress = new SerializedObject(root.AddComponent<StageHudProgress>());
            var combat = new SerializedObject(root.AddComponent<StageHudCombat>());
            HudTopLayout.BuildProgress(root.transform, skin, font, progress);
            HudTopLayout.BuildCombat(root.transform, skin, font, square, combat);
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(HudPartyLayout.ControlsPath);
            HudPartyLayout.Build(root.transform, skin, font, square, cards, party);
            HudSkillLayout.Build(root.transform, skin, font, controls, UiAssetBuilder.LoadOrCreatePalette(), cards, party);
            UiPrefabBuilder.Set(progress, "_partyHud", party.targetObject);
            root.transform.Find("TabSummary").SetAsLastSibling();   // Tab 요약은 다른 HUD 부품 위에

            party.ApplyModifiedPropertiesWithoutUndo();
            progress.ApplyModifiedPropertiesWithoutUndo();
            combat.ApplyModifiedPropertiesWithoutUndo();
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            return EnemyTestPrefabBuilder.Save(root, HudPath);
        }
    }
}
