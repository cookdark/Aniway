using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 전투 연출 입히기'(에디터 전용). 다시 눌러도 같은 결과다(같은 경로에 두므로 .meta가 그대로).
    /// ① 흰 실루엣 재질 2개: SpriteFlash(우리 셰이더) · SpriteFlash_Fallback(Unity 기본 'GUI/Text Shader' — 우리 셰이더가 안 될 때 대신 쓴다)
    /// → ② 전투 연출 데이터(CombatFxData)를 만들고 재질을 잇는다(우리 셰이더에 오류가 있으면 대체 재질을 잇는다)
    /// → ③ 보스 연출 데이터(BossFx_*)의 빈 '전투 연출 데이터' 칸을 채운다 → 보스 덮개가 둥근 원에서 몸 모양으로 바뀐다
    /// → ④ PlayerBase 프리팹에 맞음 연출(HitFeedback)·교대 연출(SwapFeedback)을 붙이고 데이터를 잇는다(씬은 고치지 않는다).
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
                CombatFxData data = LoadOrCreateData(ShaderWorks(main) ? main : fallback);
                int bosses = LinkBossFx(data);
                bool player = ConnectPlayer(data);
                Debug.Log($"[{Title}] 완료 — 재질 {data.FlashMaterial.name} · 보스 연출 데이터 {bosses}개 이음 · PlayerBase {(player ? "부품 붙임" : "이미 붙어 있음")}", data);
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

        static CombatFxData LoadOrCreateData(Material material)
        {
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder(DataParent, "Fx");
            var data = LoadOrCreate<CombatFxData>(DataFolder, "CombatFxData", d => d.FlashMaterial = material);
            if (data.FlashMaterial == null) Fill(data, () => data.FlashMaterial = material);
            return data;
        }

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
        static bool ConnectPlayer(CombatFxData data)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerBuffsConnector.PlayerPath);
            try
            {
                bool changed = Attach<HitFeedback>(root, data);
                changed |= Attach<SwapFeedback>(root, data);
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, PlayerBuffsConnector.PlayerPath);
                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 부품이 없으면 붙이고, 데이터 칸이 비어 있으면 잇는다. 무엇이든 바꿨으면 true
        static bool Attach<T>(GameObject root, CombatFxData data) where T : Component
        {
            bool changed = false;
            var part = root.GetComponent<T>();
            if (part == null)
            {
                part = root.AddComponent<T>();
                changed = true;
            }
            var so = new SerializedObject(part);
            SerializedProperty fx = so.FindProperty("_fx");
            if (fx.objectReferenceValue == null)
            {
                fx.objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }
    }
}
