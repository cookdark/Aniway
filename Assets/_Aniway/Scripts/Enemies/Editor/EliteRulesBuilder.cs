using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 엘리트 규칙 만들기: Resources에 EliteRules 에셋을 만들고(이미 있으면 그것을 쓴다) 그림 재료와 적 표를 채운다.
    /// 다시 눌러도 같은 경로의 같은 에셋이라 GUID가 그대로이고, Inspector에서 바꾼 수치는 건드리지 않는다(비어 있는 연결만 채운다).</summary>
    public static class EliteRulesBuilder
    {
        const string AssetPath = "Assets/_Aniway/Scenes/ScriptableObjects/Enemies/Resources/EliteRules.asset";
        const string OutlineMaterialPath = "Assets/_Aniway/Art/Fx/SpriteFlash.mat";
        const string CobraPoisonGroundPath = "Assets/_Aniway/Prefabs/Fx/Cobra/ElitePoisonGround.prefab";
        const string PoisonPuddlePath = "Assets/_Aniway/Prefabs/Fx/Scorpion/PoisonPuddle.prefab";
        const string RosterPath = "Assets/_Aniway/Scenes/ScriptableObjects/Enemies/EnemyRoster.asset";

        [MenuItem("AniWay/엘리트 규칙 만들기")]
        static void Build()
        {
            var rules = AssetDatabase.LoadAssetAtPath<EliteRules>(AssetPath);
            if (rules == null)
            {
                rules = ScriptableObject.CreateInstance<EliteRules>();
                AssetDatabase.CreateAsset(rules, AssetPath);
            }
            if (rules.OutlineMaterial == null) rules.OutlineMaterial = Load<Material>(OutlineMaterialPath);
            if (rules.CobraPoisonGround.Prefab == null) rules.CobraPoisonGround.Prefab = Load<FrameFx>(CobraPoisonGroundPath);
            if (rules.PoisonPuddle.Prefab == null) rules.PoisonPuddle.Prefab = Load<FrameFx>(PoisonPuddlePath);
            if (rules.Roster == null) rules.Roster = Load<EnemyRoster>(RosterPath);
            EditorUtility.SetDirty(rules);
            AssetDatabase.SaveAssets();
            Selection.activeObject = rules;
            Debug.Log($"[엘리트] {AssetPath} — 엘리트 모션 {rules.Visuals.Length}종 · 코브라 독 장판 {Name(rules.CobraPoisonGround.Prefab)} · 적 표 {Name(rules.Roster)}");
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogWarning($"[엘리트] {path}을(를) 찾지 못했다");
            return asset;
        }

        static string Name(Object asset) => asset != null ? asset.name : "없음";
    }
}
