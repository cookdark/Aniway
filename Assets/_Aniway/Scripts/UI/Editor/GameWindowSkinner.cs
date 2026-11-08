using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 게임 안 창 디자인 입히기'(에디터 전용). 그림이 온 만큼 입히고, 없는 것은 임시 상자로 둔다. 다시 눌러도 같은 결과다.
    /// ① MenuSkin의 빈 칸을 UI/Sprites/Game 폴더의 같은 이름 그림으로 채운다
    /// → ② 버프 데이터의 빈 칸(아이콘·분류·추천 동물)을 채운다(Inspector에서 넣은 값은 그대로)
    /// → ③ 버프 카드·창 프리팹을 지금 배치로 다시 만든다 → ④ PlayerBase의 버프 창 연결이 끊겼으면 다시 잇는다
    /// → ⑤ 일시정지 창 프리팹을 다시 만들고 PlayerBase에 PauseMenuHost를 붙여 잇는다(이미 이어져 있으면 그대로). 씬은 고치지 않는다.</summary>
    static class GameWindowSkinner
    {
        const string Title = "게임 안 창 디자인 입히기";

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
                MenuSkin skin = MenuSkinLoader.LoadOrCreate();
                AnimalCardData[] animals = UiAssetBuilder.LoadOrCreateCards();
                StageBuffPool pool = BuffAssetBuilder.LoadOrCreateStage1Pool();
                int filled = BuffAssetBuilder.FillCardDesign(animals);
                AssetDatabase.SaveAssets();
                GameObject panel = BuffPanelBuilder.Rebuild(skin, animals);
                PlayerBuffsConnector.Connect(panel, pool);
                Debug.Log($"[{Title}] 버프 창: 데이터 {filled}개의 빈 칸을 채움, 카드·창 프리팹을 다시 만듦" +
                    $"(제목판 {Has(skin.BuffTitle)}, 카드 {Has(skin.BuffCardNormal)}/{Has(skin.BuffCardSelected)}, 추천 액자 {Has(skin.RecommendFrame)})", panel);
                GameObject pause = PauseMenuBuilder.Rebuild(skin);
                PauseMenuBuilder.Connect(pause);
                Debug.Log($"[{Title}] 일시정지 창 프리팹을 다시 만듦(판 {Has(skin.PausePanel)})", pause);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "입히지 못했습니다: " + e.Message, "확인");
            }
        }

        static string Has(Sprite sprite) => sprite != null ? sprite.name : "없음(상자)";
    }
}
