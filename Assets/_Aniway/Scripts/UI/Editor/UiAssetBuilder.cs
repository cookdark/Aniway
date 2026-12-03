using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TextCore.LowLevel;

namespace AniWay
{
    /// <summary>타이틀 화면의 데이터·글꼴·그림을 만든다. 에디터 전용. 이미 있으면 만들지 않고 그대로 쓴다(Inspector에서 바꾼 값 유지).
    /// 카드 글자는 명세서 SFR-006·007의 '한 줄 효과'와 SFR-019의 적 성향 그대로다.</summary>
    static class UiAssetBuilder
    {
        public const string MixerPath = "Assets/_Aniway/Audio/MainMixer.mixer";
        public const string FontFilePath = "Assets/_Aniway/UI/Fonts/Pretendard/Pretendard-Regular.otf";
        const string FontAssetPath = "Assets/_Aniway/UI/Fonts/UI_Main.asset";
        const string OutlineMaterialPath = "Assets/_Aniway/UI/Fonts/UI_Main Outline.mat";
        static readonly Color OutlineColor = new Color(0.12f, 0.08f, 0.05f);   // 어두운 갈색 외곽선
        const string FramePath = "Assets/_Aniway/UI/Sprites/UI_Frame.png";
        const string ClickPath = "Assets/_Aniway/Audio/Sfx/click.wav";
        const string DataFolder = "Assets/_Aniway/ScriptableObjects/UI";
        const string AnimalFolder = "Assets/_Aniway/ScriptableObjects/Player";
        const string RosterFolder = "Assets/_Aniway/ScriptableObjects/Enemies";

        // 명세서 SFR-001의 순서: 여우·거북이·코뿔소·큰길달리기새·오리너구리·코브라
        static readonly (string id, string skill, string skillLine, string trait, string traitLine, string enemyStyle)[] Cards =
        {
            ("Fox", "여우불 도약", "지정 위치로 도약해 착지 범위 피해와 화상", "여우불", "처치·정화 시 화상 여우불 3발, 같은 적 추가탄 피해 절반", "도약 기습"),
            ("Turtle", "자기보호", "2초 동안 감소하는 보호막, 종료 시 주변 적에게 젖음", "정화 효율", "잡몹·보스 본체·기둥 정화 속도 25% 증가", "버티며 중거리 포격"),
            ("Rhino", "대지 돌진", "적을 뚫고 돌진하며 속박, 멈추면 내려찍기", "탄력 공격", "이동으로 충전 후 기본 공격 적중 시 충격파", "근접 압박·돌진"),
            ("Roadrunner", "돌풍 모으기", "앞쪽 적을 한곳에 모으고 피해", "대시 2연속", "3초 안에 대시 한 번 더, 대시 뒤 빨라짐·지나간 적 피해", "질주 돌파(치고 빠지기)"),
            ("Platypus", "감지 파동", "주변 피해, 공격 예고 중인 잡몹은 공격 취소", "빈틈 감지", "공격 예고 중인 적을 치면 추가 전기 피해", "중거리 견제·근접 방전"),
            ("Cobra", "독니 사격", "멀리 날아가는 한 발, 맞은 적에게 큰 피해·중독", "맹독 송곳니", "기본 공격마다 중독을 쌓음", "제자리 저격"),
        };

        // 카드의 '기본공격' 줄: 명세서 SFR-045 표의 형태·특징을 짧게(같은 순서)
        static readonly (string id, string line)[] BasicAttacks =
        {
            ("Fox", "근접 부채꼴, 비교적 빠름"),
            ("Turtle", "중거리 물방울, 맞으면 작은 범위 피해"),
            ("Rhino", "넓은 근접 부채꼴, 느리지만 강함"),
            ("Roadrunner", "짧고 빠른 근접, 4번 맞히면 다음이 최종타"),
            ("Platypus", "산탄 3발, 가까울수록 많이 맞음"),
            ("Cobra", "원거리 단일 투사체"),
        };

        // 속성 색(SFR-036)은 시험값이다. 디자인이 정해지면 ElementPalette 에셋에서 바꾼다
        static readonly (Element element, string name, Color color)[] Elements =
        {
            (Element.Fire, "불", new Color(0.93f, 0.38f, 0.22f)),
            (Element.Water, "물", new Color(0.28f, 0.62f, 0.95f)),
            (Element.Earth, "땅", new Color(0.68f, 0.48f, 0.26f)),
            (Element.Wind, "바람", new Color(0.45f, 0.86f, 0.62f)),
            (Element.Electric, "전기", new Color(0.97f, 0.85f, 0.25f)),
            (Element.Poison, "독", new Color(0.66f, 0.38f, 0.86f)),
        };

        /// <summary>필요한 것을 먼저 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다.</summary>
        public static AudioMixerGroup CheckRequirements()
        {
            if (TMP_Settings.instance == null)
                throw new System.InvalidOperationException("TextMeshPro 기본 파일이 없다. Window → TextMeshPro → Import TMP Essential Resources를 먼저 누른다");
            if (AssetDatabase.LoadAssetAtPath<Font>(FontFilePath) == null) throw new System.InvalidOperationException("찾지 못했다: " + FontFilePath);
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath) == null) throw new System.InvalidOperationException("찾지 못했다: " + ClickPath);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) throw new System.InvalidOperationException("믹서가 없다: " + MixerPath + " (docs/ui/HOW_IT_WORKS.md의 순서로 만든다)");
            AudioMixerGroup sfx = FindGroup(mixer, "SFX");
            if (sfx == null || FindGroup(mixer, "BGM") == null) throw new System.InvalidOperationException("믹서에 SFX·BGM 그룹이 있어야 한다");
            foreach (var card in Cards)
            {
                if (LoadAnimal(card.id) == null) throw new System.InvalidOperationException($"찾지 못했다: {AnimalFolder}/Animal_{card.id}_Test.asset");
                EnemyTestPrefabBuilder.LoadEnemy("Enemy_" + card.id);   // 없으면 여기서 멈춘다
            }
            return sfx;
        }

        internal static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(name))
                if (group.name == name) return group;
            return null;
        }

        static PlayerAnimalData LoadAnimal(string id) => AssetDatabase.LoadAssetAtPath<PlayerAnimalData>($"{AnimalFolder}/Animal_{id}_Test.asset");

        /// <summary>화면 글자 전체가 쓰는 글꼴 에셋 하나. 동적 글꼴이라 쓰는 글자만 그때그때 그려 넣는다(한글을 미리 다 굽지 않는다).</summary>
        public static TMP_FontAsset LoadOrCreateFont()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (asset != null) return asset;
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath);
            asset = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = "UI_Main";
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            asset.atlasTextures[0].name = "UI_Main Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = "UI_Main Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            // 빌드할 때 에디터에서 그려 둔 글자를 비운다(Inspector의 Clear Dynamic Data On Build. 코드로는 직렬화 칸으로만 바꿀 수 있다)
            var so = new SerializedObject(asset);
            so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            SetDefaultFont(asset);
            Debug.Log("[타이틀 화면] 새 글꼴 에셋: " + FontAssetPath);
            return asset;
        }

        /// <summary>외곽선 글자 머티리얼(UI_Main의 프리셋). 글꼴 머티리얼을 그대로 복사해 외곽선만 켠다 → 글꼴을 바꾼 뒤 메뉴를 다시 누르면 새 글꼴로 맞춰진다.</summary>
        public static Material LoadOrCreateOutlineMaterial(TMP_FontAsset font)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            if (material == null)
            {
                material = new Material(font.material) { name = "UI_Main Outline" };
                AssetDatabase.CreateAsset(material, OutlineMaterialPath);
            }
            material.shader = font.material.shader;
            material.CopyPropertiesFromMaterial(font.material);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, OutlineColor);
            ShaderUtilities.UpdateShaderRatios(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 디자이너가 새로 만드는 글자도 이 글꼴로 시작하게 TMP 기본 글꼴로 정한다
        static void SetDefaultFont(TMP_FontAsset asset)
        {
            var settings = new SerializedObject(TMP_Settings.instance);
            SerializedProperty font = settings.FindProperty("m_defaultFontAsset");
            if (font == null) return;
            font.objectReferenceValue = asset;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>테두리 그림: 12px 정사각형의 가장자리 3px만 흰색. 9칸 자르기라 어떤 크기에도 테두리 굵기가 그대로다.</summary>
        public static Sprite LoadOrCreateFrame()
        {
            if (!File.Exists(FramePath))
            {
                EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(FramePath).Replace('\\', '/'));
                var texture = new Texture2D(12, 12, TextureFormat.RGBA32, false);
                for (int x = 0; x < 12; x++)
                    for (int y = 0; y < 12; y++)
                        texture.SetPixel(x, y, x < 3 || y < 3 || x > 8 || y > 8 ? Color.white : Color.clear);
                File.WriteAllBytes(FramePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(FramePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(FramePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteBorder = new Vector4(3, 3, 3, 3);
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
        }

        public static MenuData LoadOrCreateMenuData() => LoadOrCreate<MenuData>(DataFolder, "MenuData", d =>
        {
            d.Mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            d.ClickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath);
        });

        public static ElementPalette LoadOrCreatePalette() => LoadOrCreate<ElementPalette>(DataFolder, "ElementPalette", p =>
        {
            p.Entries = new ElementPalette.Entry[Elements.Length];
            for (int i = 0; i < Elements.Length; i++)
                p.Entries[i] = new ElementPalette.Entry { Element = Elements[i].element, DisplayName = Elements[i].name, Color = Elements[i].color };
            p.CorruptedTint = new Color(0.55f, 0.62f, 0.5f);   // 탁한 초록·회색(SFR-040)
        });

        public static AnimalCardData[] LoadOrCreateCards()
        {
            var cards = new AnimalCardData[Cards.Length];
            for (int i = 0; i < Cards.Length; i++)
            {
                var c = Cards[i];
                cards[i] = LoadOrCreate<AnimalCardData>(DataFolder + "/Cards", "Card_" + c.id, d =>
                {
                    d.Animal = LoadAnimal(c.id);
                    d.SkillName = c.skill;
                    d.SkillLine = c.skillLine;
                    d.TraitName = c.trait;
                    d.TraitLine = c.traitLine;
                    d.EnemyStyle = c.enemyStyle;
                    d.BasicAttackLine = BasicLine(c.id);
                });
            }
            return cards;
        }

        /// <summary>이미 있는 카드 데이터의 빈 '기본공격' 줄을 채운다(Inspector에서 쓴 글은 그대로). 바꾼 수를 돌려준다.</summary>
        public static int FillMissingBasicLines(AnimalCardData[] cards)
        {
            int filled = 0;
            for (int i = 0; i < cards.Length && i < Cards.Length; i++)
            {
                if (cards[i] == null || !string.IsNullOrEmpty(cards[i].BasicAttackLine)) continue;
                cards[i].BasicAttackLine = BasicLine(Cards[i].id);
                EditorUtility.SetDirty(cards[i]);
                filled++;
            }
            return filled;
        }

        static string BasicLine(string id)
        {
            foreach (var row in BasicAttacks)
                if (row.id == id) return row.line;
            return "";
        }

        /// <summary>동물 → 적 프리팹 표. 적 프리팹 이름은 Enemy_동물 id다.</summary>
        public static EnemyRoster LoadOrCreateRoster() => LoadOrCreate<EnemyRoster>(RosterFolder, "EnemyRoster", r =>
        {
            r.Entries = new EnemyRoster.Entry[Cards.Length];
            for (int i = 0; i < Cards.Length; i++)
                r.Entries[i] = new EnemyRoster.Entry { Animal = LoadAnimal(Cards[i].id), Enemy = EnemyTestPrefabBuilder.LoadEnemy("Enemy_" + Cards[i].id) };
        });

        static T LoadOrCreate<T>(string folder, string fileName, System.Action<T> setup) where T : ScriptableObject
        {
            string path = $"{folder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnemyTestPrefabBuilder.EnsureFolder(folder);
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("[타이틀 화면] 새 데이터: " + path);
            return asset;
        }
    }
}
