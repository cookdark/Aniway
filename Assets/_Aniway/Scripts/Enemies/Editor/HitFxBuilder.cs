using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 맞음 연출 입히기'(에디터 전용). 다시 눌러도 같은 결과다(같은 경로에 두므로 .meta가 그대로).
    /// ① 흰 실루엣 재질 2개: SpriteFlash(우리 셰이더) · SpriteFlash_Fallback(Unity 기본 'GUI/Text Shader' — 우리 셰이더가 안 될 때 대신 쓴다)
    /// → ② 맞음 연출 데이터(HitFxData)를 Resources 폴더(ScriptableObjects/Enemies/Resources)에 만들고 재질을 잇는다(우리 셰이더에 오류가 있으면 대체 재질).
    /// 프리팹·씬은 고치지 않는다: HitFeedback은 플레이를 시작하면 스스로 생기고, HitFeedback과 보스 덮개(BossFeedback)가 이 데이터를 이름으로 읽는다.
    /// 이미 있는 에셋과 Inspector에서 바꾼 값은 그대로 두고, 빈 칸만 채운다.</summary>
    static class HitFxBuilder
    {
        const string Title = "맞음 연출 입히기";
        const string ArtFolder = "Assets/_Aniway/Art/Fx";
        const string ShaderPath = ArtFolder + "/SpriteFlash.shader";
        const string MaterialPath = ArtFolder + "/SpriteFlash.mat";
        const string FallbackPath = ArtFolder + "/SpriteFlash_Fallback.mat";
        const string DataParent = "Assets/_Aniway/ScriptableObjects/Enemies";
        const string DataFolder = DataParent + "/Resources";   // 이름이 Resources인 폴더 안 에셋은 코드가 이름으로 읽을 수 있다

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
                HitFxData data = LoadOrCreateData(ShaderWorks(main) ? main : fallback);
                Debug.Log($"[{Title}] 완료 — 재질 {data.FlashMaterial.name} · 데이터 {AssetDatabase.GetAssetPath(data)}", data);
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
            if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/_Aniway/Art", "Fx");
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

        // 데이터가 없으면 만들고, 있으면 빈 재질 칸만 채운다(Inspector에서 바꾼 값은 그대로)
        static HitFxData LoadOrCreateData(Material material)
        {
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder(DataParent, "Resources");
            var data = LoadOrCreate<HitFxData>(DataFolder, HitFxData.ResourceName, d => d.FlashMaterial = material);
            if (data.FlashMaterial == null) Fill(data, () => data.FlashMaterial = material);
            return data;
        }
    }
}
