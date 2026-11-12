using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 전투 연출 입히기'(에디터 전용). 다시 눌러도 같은 결과다(같은 경로에 두므로 .meta가 그대로).
    /// ① 흰 실루엣 재질 2개: SpriteFlash(우리 셰이더) · SpriteFlash_Fallback(Unity 기본 'GUI/Text Shader' — 우리 셰이더가 안 될 때 대신 쓴다)
    /// → ② 파티클 프리팹 2개(Prefabs/Fx — 교대 연기 SwapSmoke · 스킬 시전 CastSparks, ParticleBurstBuilder)
    /// → ③ 전투 연출 데이터(CombatFxData)를 만들고 재질·파티클·고리 그림을 잇는다(우리 셰이더에 오류가 있으면 대체 재질을 잇는다)
    /// → ④ 보스 연출 데이터(BossFx_*)의 빈 '전투 연출 데이터' 칸을 채운다 → 보스 덮개가 둥근 원에서 몸 모양으로 바뀐다
    /// → ⑤ PlayerBase 프리팹에 맞음(HitFeedback)·교대(SwapFeedback)·스킬 시전(CastFeedback) 연출을 붙이고 데이터·속성 색 팔레트를 잇는다(씬은 고치지 않는다).
    /// 이미 있는 에셋과 Inspector에서 바꾼 값은 그대로 두고, 빈 칸만 채운다.</summary>
    static class CombatFxBuilder
    {
        const string Title = "전투 연출 입히기";
        const string ArtFolder = "Assets/_Aniway/Art/Fx";
        const string ShaderPath = ArtFolder + "/SpriteFlash.shader";
        const string MaterialPath = ArtFolder + "/SpriteFlash.mat";
        const string FallbackPath = ArtFolder + "/SpriteFlash_Fallback.mat";
        const string DataParent = "Assets/_Aniway/ScriptableObjects";
        const string DataFolder = DataParent + "/Fx";
        const string PrefabParent = "Assets/_Aniway/Prefabs";
        const string SmokePath = PrefabParent + "/Fx/SwapSmoke.prefab";
        const string SparksPath = PrefabParent + "/Fx/CastSparks.prefab";
        const string RingPath = "Assets/_Aniway/Art/Enemies/Ring.png";
        const string CirclePath = "Assets/_Aniway/Art/Enemies/Circle.png";
        const string PalettePath = DataParent + "/UI/ElementPalette.asset";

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
                Material main = LoadOrCreateMaterial(MaterialPath, AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath));
                Material fallback = LoadOrCreateMaterial(FallbackPath, Shader.Find("GUI/Text Shader"));
                if (!AssetDatabase.IsValidFolder(PrefabParent + "/Fx")) AssetDatabase.CreateFolder(PrefabParent, "Fx");
                ParticleSystem smoke = ParticleBurstBuilder.LoadOrCreate(SmokePath, SmokeSettings);
                ParticleSystem sparks = ParticleBurstBuilder.LoadOrCreate(SparksPath, SparkSettings);
                CombatFxData data = LoadOrCreateData(ShaderWorks(main) ? main : fallback, smoke, sparks);
                int bosses = LinkBossFx(data);
                bool player = ConnectPlayer(data, Require<ElementPalette>(PalettePath));
                Debug.Log($"[{Title}] 완료 — 재질 {data.FlashMaterial.name} · 보스 연출 데이터 {bosses}개 이음 · PlayerBase {(player ? "부품·칸 이음" : "이미 이어져 있음")}", data);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "입히지 못했습니다: " + e.Message, "확인");
            }
        }

        static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            if (shader == null) throw new System.InvalidOperationException("셰이더를 찾지 못했다: " + path);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // 셰이더 글에 오류가 있으면 Unity가 분홍색으로 그린다 → 그때는 대체 재질을 쓴다
        static bool ShaderWorks(Material material)
        {
            if (!ShaderUtil.ShaderHasError(material.shader)) return true;
            Debug.LogWarning($"[{Title}] 흰 실루엣 셰이더에 오류가 있어 대체 재질(GUI/Text Shader)을 잇는다: " + ShaderPath, material);
            return false;
        }

        static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new System.InvalidOperationException("찾지 못했다: " + path + " (보스·타이틀 메뉴를 먼저 누른다)");
            return asset;
        }

        // 데이터가 없으면 만들고, 있으면 빈 칸만 채운다(Inspector에서 바꾼 값은 그대로)
        static CombatFxData LoadOrCreateData(Material material, ParticleSystem smoke, ParticleSystem sparks)
        {
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder(DataParent, "Fx");
            var ring = Require<Sprite>(RingPath);
            var disc = Require<Sprite>(CirclePath);
            var data = LoadOrCreate<CombatFxData>(DataFolder, "CombatFxData", d => d.FlashMaterial = material);
            if (data.FlashMaterial == null || data.SwapSmoke == null || data.CastSparks == null || data.RingSprite == null || data.DiscSprite == null)
                Fill(data, () =>
                {
                    if (data.FlashMaterial == null) data.FlashMaterial = material;
                    if (data.SwapSmoke == null) data.SwapSmoke = smoke;
                    if (data.CastSparks == null) data.CastSparks = sparks;
                    if (data.RingSprite == null) data.RingSprite = ring;
                    if (data.DiscSprite == null) data.DiscSprite = disc;
                });
            return data;
        }

        // 처음 만들 때 넣는 파티클 값(모두 시험값). 프리팹이 있으면 그대로 두므로, 바꾸려면 프리팹 Inspector에서 바꾼다
        // 교대 연기: 회색 네모 8개가 발밑(몸 뒤)에서 퍼지며 살짝 떠오른다
        static readonly ParticleBurstBuilder.Settings SmokeSettings = new ParticleBurstBuilder.Settings
        {
            Count = 8, Lifetime = new Vector2(0.3f, 0.45f), Speed = new Vector2(1f, 2.2f), Size = new Vector2(0.1f, 0.2f),
            Color = new Color(0.82f, 0.82f, 0.8f, 0.9f), Gravity = -0.15f, Radius = 0.3f, Order = 9, PlayOnAwake = true,
        };

        // 스킬 시전: 작은 네모 14개가 몸 앞에서 빠르게 튄다. 색은 쓸 때마다 CastFeedback이 칠하고 시작한다
        static readonly ParticleBurstBuilder.Settings SparkSettings = new ParticleBurstBuilder.Settings
        {
            Count = 14, Lifetime = new Vector2(0.25f, 0.45f), Speed = new Vector2(2f, 4f), Size = new Vector2(0.08f, 0.14f),
            Color = Color.white, Gravity = 0f, Radius = 0.2f, Order = 12, PlayOnAwake = false,
        };

        static int LinkBossFx(CombatFxData data)
        {
            int linked = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BossFxData", new[] { "Assets/_Aniway" }))
            {
                var fx = AssetDatabase.LoadAssetAtPath<BossFxData>(AssetDatabase.GUIDToAssetPath(guid));
                if (fx == null || fx.CombatFx != null) continue;
                Fill(fx, () => fx.CombatFx = data);
                linked++;
            }
            return linked;
        }

        // 프리팹에 붙이므로 PlayerBase를 쓰는 모든 씬에 저절로 들어간다. 바뀐 것이 없으면 프리팹 파일을 다시 쓰지 않는다
        static bool ConnectPlayer(CombatFxData data, ElementPalette palette)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerBuffsConnector.PlayerPath);
            try
            {
                bool changed = Attach<HitFeedback>(root, "_fx", data);
                changed |= Attach<SwapFeedback>(root, "_fx", data);
                changed |= Attach<SwapFeedback>(root, "_palette", palette);
                changed |= Attach<CastFeedback>(root, "_fx", data);
                changed |= Attach<CastFeedback>(root, "_palette", palette);
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, PlayerBuffsConnector.PlayerPath);
                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 부품이 없으면 붙이고, field 칸이 비어 있으면 value를 잇는다. 무엇이든 바꿨으면 true
        static bool Attach<T>(GameObject root, string field, Object value) where T : Component
        {
            bool changed = false;
            var part = root.GetComponent<T>();
            if (part == null)
            {
                part = root.AddComponent<T>();
                changed = true;
            }
            var so = new SerializedObject(part);
            SerializedProperty slot = so.FindProperty(field);
            if (slot.objectReferenceValue == null)
            {
                slot.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }
    }
}
