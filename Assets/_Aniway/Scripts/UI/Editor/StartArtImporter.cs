using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴·게임 안 창 그림 폴더의 가져오기 규칙(에디터 전용). Assets/_Aniway/UI/Sprites/Start(시작 화면)와 Game(버프 창 등) 아래 PNG를 가져올 때 저절로 적용된다.
    /// Sprite 한 장 · PPU 100(그림 1px = 1920×1080 화면의 1칸) · Bilinear(그려진 그림이라 부드럽게 줄인다) · 압축 없음 · 밉맵 끔 ·
    /// 사각형 메시(Full Rect — 9칸 자르기가 되게). 캐릭터 그림(Art/Characters, Point)과 다르다.
    /// 단, Portraits 폴더(카드용 동물 픽셀 그림)는 Point — 정수배로 키울 때 픽셀이 번지지 않게.
    /// 늘려 쓰는 그림은 9칸 자르기 경계를 넣는다(Borders) → 네 모서리 장식은 그대로 두고 변·가운데만 늘어난다.</summary>
    public class StartArtImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Aniway/UI/Sprites/Start/";
        public const string PortraitFolder = Folder + "Portraits/";
        public const string GameFolder = "Assets/_Aniway/UI/Sprites/Game/";

        // 9칸 자르기 경계(왼쪽, 아래, 오른쪽, 위 — 그림 px). 모서리 장식(카드 틀은 약 44×41)보다 조금 크게 잡는다
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "card_normal", new Vector4(46f, 44f, 46f, 44f) },   // '이번 판의 적' 판이 카드 틀을 늘려 쓴다
            { "farewell_slot_normal", new Vector4(34f, 46f, 34f, 42f) },   // 작별 창 툴팁이 칸 그림을 늘려 쓴다(투명 여백 + 모서리 장식 약 30px)
        };

        // 규칙을 바꾸면 이 숫자를 올린다 → 폴더의 그림을 Unity가 다시 가져온다
        public override uint GetVersion() => 5;

        void OnPreprocessTexture()
        {
            bool ours = assetPath.StartsWith(Folder) || assetPath.StartsWith(GameFolder);
            if (!ours || !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = assetPath.StartsWith(PortraitFolder) ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            if (Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out Vector4 border)) importer.spriteBorder = border;
        }
    }
}
