using System.IO;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>둥근 스킬 그림 맞추기(에디터 전용): 그림 둘레의 투명 여백을 잘라 내고, 그림 크기의 정사각형 가운데에 다시 놓는다(파일을 고쳐 쓴다).
    /// 그림마다 바깥 여백이 달라서(예: 327×327 중 그림 263×267) 같은 원 구멍에 넣으면 크기가 들쭉날쭉하다 → 잘라 두면 칸 크기 = 그림 크기.
    /// 작별 창 아이콘과 같은 방법이다(그쪽 코드는 '게임 안 창 디자인 입히기' 메뉴 안에 있어 따로 둔다). 이미 맞춘 파일은 건너뛴다.</summary>
    static class HudIconTrimmer
    {
        public static int TrimFolder(string folder)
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
                    Debug.Log($"[HUD 디자인 입히기] {Path.GetFileName(path)}: {texture.width}×{texture.height} → 그림 {drawn.width}×{drawn.height}만 {side}×{side}에");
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
