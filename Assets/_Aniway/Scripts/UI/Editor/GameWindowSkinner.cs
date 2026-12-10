using System.IO;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 게임 안 창 디자인 입히기'(에디터 전용). 그림이 온 만큼 입히고, 없는 것은 임시 상자로 둔다. 다시 눌러도 같은 결과다.
    /// ① MenuSkin의 빈 칸을 UI/Sprites/Game 폴더의 같은 이름 그림으로 채운다
    /// → ② 버프 데이터의 빈 칸(아이콘·분류·추천 동물)을 채운다(Inspector에서 넣은 값은 그대로)
    /// → ③ 버프 카드·창 프리팹을 지금 배치로 다시 만든다 → ④ PlayerBase의 버프 창 연결이 끊겼으면 다시 잇는다
    /// → ⑤ 일시정지 창 프리팹을 다시 만들고 PlayerBase에 PauseMenuHost를 붙여 잇는다(이미 이어져 있으면 그대로)
    /// → ⑥ 작별 창: 아이콘 바깥 여백을 잘라 같은 크기로 맞추고(파일을 고쳐 쓴다), 동물 카드 데이터의 빈 아이콘 칸을 채우고, 작별 창 프리팹을 다시 만든다.
    /// 씬은 고치지 않는다(작별 창을 씬에 놓는 것은 '작별 창 새 디자인으로 바꿔 끼우기' 메뉴).</summary>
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
                int trimmed = TrimIcons(MenuSkinLoader.FarewellFolder + "Icons");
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
                int icons = FarewellPanelBuilder.FillAnimalIcons(animals);
                AssetDatabase.SaveAssets();
                GameObject farewell = FarewellPanelBuilder.Rebuild(skin, animals);
                Debug.Log($"[{Title}] 작별 창: 아이콘 {trimmed}개 여백 자름, 동물 카드 {icons}개에 아이콘 채움, 프리팹을 다시 만듦(창 {Has(skin.FarewellFrame)})", farewell);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "입히지 못했습니다: " + e.Message, "확인");
            }
        }

        static string Has(Sprite sprite) => sprite != null ? sprite.name : "없음(상자)";

        // 아이콘 맞추기: 그림 둘레의 투명 여백을 잘라 내고, 그림 크기의 정사각형 가운데에 다시 놓는다(파일을 고쳐 쓴다).
        // 스킬 아이콘은 바깥 여백이 제각각이라(예: 331×330 중 그림 257×254) 같은 칸에 넣으면 크기가 달라 보인다. 이미 맞춘 것은 건너뛴다
        static int TrimIcons(string folder)
        {
            if (!Directory.Exists(folder)) return 0;
            int trimmed = 0;
            foreach (string path in Directory.GetFiles(folder, "*.png"))
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    texture.LoadImage(File.ReadAllBytes(path));
                    RectInt drawn = DrawnArea(texture);
                    int side = Mathf.Max(drawn.width, drawn.height);
                    if (drawn.width == 0 || (texture.width == side && texture.height == side)) continue;   // 이미 그림 크기의 정사각형
                    var square = new Texture2D(side, side, TextureFormat.RGBA32, false);
                    square.SetPixels32(new Color32[side * side]);   // 모두 투명
                    square.SetPixels((side - drawn.width) / 2, (side - drawn.height) / 2, drawn.width, drawn.height,
                        texture.GetPixels(drawn.x, drawn.y, drawn.width, drawn.height));
                    File.WriteAllBytes(path, square.EncodeToPNG());
                    Object.DestroyImmediate(square);
                    AssetDatabase.ImportAsset(path.Replace('\\', '/'));
                    Debug.Log($"[{Title}] {Path.GetFileName(path)}: {texture.width}×{texture.height} → 그림 {drawn.width}×{drawn.height}만 {side}×{side}에");
                    trimmed++;
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
            return trimmed;
        }

        // 불투명한(알파 8 넘는) 픽셀이 있는 가장 작은 사각형
        static RectInt DrawnArea(Texture2D texture)
        {
            Color32[] pixels = texture.GetPixels32();
            int w = texture.width, minX = w, minY = texture.height, maxX = -1, maxY = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a <= 8) continue;
                int x = i % w, y = i / w;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            return maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
