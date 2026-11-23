using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>보스 연출 준비: 고리 그림(Ring.png)과 연출 데이터(BossFx_Researcher)를 만들고, 보스 프리팹에 연출 부품
    /// (몸 뒤 오라·몸 위 덮개·머리 위 별·안내 글자·BossFeedback)을 붙인다. 에디터 전용.
    /// 그림과 데이터는 없을 때만 만든다(Inspector에서 바꾼 값 유지). 부품은 ResearcherBossBuilder가 보스 프리팹을 새로 만들 때 같이 붙는다.</summary>
    static class BossFxBuilder
    {
        const string RingPath = "Assets/_Aniway/Art/Enemies/Ring.png";
        const string FontPath = "Assets/_Aniway/UI/Fonts/UI_Main.asset";
        const string ControlsPath = "Assets/_Aniway/Scripts/Characters/Input/PlayerControls.inputactions";
        const int RingPixels = 128;          // 그림 한 장 = 1m
        const float RingThickness = 8f;      // 고리 두께(픽셀)

        public static void CheckRequirements()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) == null)
                throw new System.InvalidOperationException("글꼴이 없다: " + FontPath + " (AniWay → 타이틀 화면 만들기를 먼저 누른다)");
            if (AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath) == null)
                throw new System.InvalidOperationException("찾지 못했다: " + ControlsPath);
        }

        public static BossFxData LoadOrCreateData(string folder, Sprite circle, Sprite square)
        {
            Sprite ring = LoadOrCreateRing();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            var fx = LoadOrCreate<BossFxData>(folder, "BossFx_Researcher", f =>
            {
                ResetToDefaults(f);
                Link(f, ring, circle, square, font, controls);
            });
            if (fx.RingSprite == null || fx.DiscSprite == null || fx.StarSprite == null || fx.Font == null || fx.Controls == null)
                Fill(fx, () => Link(fx, ring, circle, square, font, controls));
            return fx;
        }

        // 빈 칸만 채운다(디자이너가 바꾼 그림은 그대로)
        static void Link(BossFxData fx, Sprite ring, Sprite circle, Sprite square, TMP_FontAsset font, InputActionAsset controls)
        {
            if (fx.RingSprite == null) fx.RingSprite = ring;
            if (fx.DiscSprite == null) fx.DiscSprite = circle;
            if (fx.StarSprite == null) fx.StarSprite = square;
            if (fx.Font == null) fx.Font = font;
            if (fx.Controls == null) fx.Controls = controls;
        }

        /// <summary>보스 프리팹 뼈대에 연출 부품을 붙인다. body는 몸 그림 오브젝트(지름에 맞춰 크기가 정해져 있다).</summary>
        public static void AddTo(GameObject root, GameObject body, SpriteRenderer bodySprite, float bodyRadius, BossFxData fx, int layer)
        {
            bodySprite.color = fx.BodyColor;   // 편집 화면에서도 오염 색으로 보이게(실행 중에는 BossFeedback이 데이터 색을 넣는다)

            // 몸의 자식이라 몸 크기를 따라간다: 오라는 몸 뒤(-2, 예고 그림보다도 뒤), 덮개는 몸 위(1)
            var aura = EnemyTestPrefabBuilder.AddSprite(EnemyTestPrefabBuilder.Child(body, "FxAura", layer), fx.DiscSprite, fx.AuraColor, -2);
            aura.gameObject.SetActive(false);
            var overlay = EnemyTestPrefabBuilder.AddSprite(EnemyTestPrefabBuilder.Child(body, "FxOverlay", layer), fx.DiscSprite, Color.clear, bodySprite.sortingOrder + 1);

            var stun = EnemyTestPrefabBuilder.Child(root, "FxStunMark", layer);
            stun.transform.localPosition = Vector3.up * (bodyRadius + fx.StarHeight);
            for (int i = 0; i < fx.StarCount; i++)
            {
                var star = EnemyTestPrefabBuilder.Child(stun, $"Star_{i + 1}", layer);
                EnemyTestPrefabBuilder.AddSprite(star, fx.StarSprite, fx.StarColor, bodySprite.sortingOrder + 6);
                EnemyTestPrefabBuilder.Scale(star, fx.StarSize, fx.StarSprite);
                star.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);   // 네모를 돌려 마름모로
            }
            stun.SetActive(false);

            var feedback = new SerializedObject(root.AddComponent<BossFeedback>());
            feedback.FindProperty("_aura").objectReferenceValue = aura;
            feedback.FindProperty("_overlay").objectReferenceValue = overlay;
            feedback.FindProperty("_stunMark").objectReferenceValue = stun.transform;
            feedback.FindProperty("_prompt").objectReferenceValue = Prompt(root, fx, layer);
            feedback.ApplyModifiedPropertiesWithoutUndo();
        }

        // 안내 글자: 세상 안에 떠 있는 TextMeshPro(화면 UI가 아니라 보스·기둥 위에 붙는다)
        static TextMeshPro Prompt(GameObject root, BossFxData fx, int layer)
        {
            var go = new GameObject("FxPrompt", typeof(RectTransform));
            go.layer = layer;
            go.transform.SetParent(root.transform, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = fx.Font;
            text.fontSize = fx.TextSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = fx.TextColor;
            text.sortingOrder = 50;
            text.text = "";
            go.SetActive(false);
            return text;
        }

        // 128px 정사각형에 흰 고리(두께 8px). 가장자리 1px은 반투명이라 계단이 덜 보인다
        static Sprite LoadOrCreateRing()
        {
            if (!File.Exists(RingPath))
            {
                var texture = new Texture2D(RingPixels, RingPixels, TextureFormat.RGBA32, false);
                float center = (RingPixels - 1) * 0.5f;
                float outer = RingPixels * 0.5f - 1f;
                for (int x = 0; x < RingPixels; x++)
                    for (int y = 0; y < RingPixels; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float alpha = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - (outer - RingThickness) + 0.5f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                File.WriteAllBytes(RingPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(RingPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(RingPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = RingPixels;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                Debug.Log("[보스 연출] 새 그림: " + RingPath);
            }
            return EnemyTestPrefabBuilder.LoadSprite(RingPath);
        }
    }
}
