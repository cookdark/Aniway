using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 6마리를 PlayerBase로 모으기(한 번만 누른다). 에디터 전용.
    /// 거북이·코뿔소·오리너구리의 공격·스킬과 그 도우미·미리보기·시험 표시, 그리고 자식 오브젝트(미리보기 선)를
    /// PlayerRemainingBasics_Test에서 PlayerBase로 '복사'한다. 원래 프리팹은 바꾸지 않는다.
    /// 옮긴 공격·스킬은 꺼 둔다 → 지금 파티(여우·큰길달리기새·코브라)의 동작은 그대로다.
    /// 복사한 컴포넌트가 원래 몸의 무엇을 가리키고 있었는지 읽어서, 새 몸의 같은 것(같은 이름 자리·같은 종류)으로 바꿔 잇는다.</summary>
    static class PartyBodyBuilder
    {
        const string Title = "6마리를 PlayerBase로 모으기";
        public const string BasePath = "Assets/_Aniway/Prefabs/Player/PlayerBase.prefab";
        public const string SourcePath = "Assets/_Aniway/Prefabs/Player/PlayerRemainingBasics_Test.prefab";

        // 공격·스킬이 RequireComponent로 요구하므로 먼저 붙이는 도우미
        static readonly Type[] Helpers =
            { typeof(PlayerBasicProjectilePool), typeof(PlayerShield), typeof(TurtleShieldBurst), typeof(PlayerActionProtection), typeof(RhinoChargeHits) };
        // 공격·스킬을 GetComponent로 찾으므로 나중에 붙이는 미리보기·시험 표시
        static readonly Type[] Displays = { typeof(RemainingSkillPreview), typeof(RemainingSkillTestDisplay) };
        // 몸·계층을 가리키는 칸은 Unity가 관리하므로 건드리지 않는다
        static readonly HashSet<string> SkipFields = new HashSet<string>
            { "m_GameObject", "m_Script", "m_PrefabInstance", "m_PrefabAsset", "m_CorrespondingSourceObject" };

        [MenuItem("AniWay/6마리를 PlayerBase로 모으기")]
        static void Gather()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Dialog("플레이를 멈춘 뒤에 다시 눌러 주세요."); return; }
            if (Attribute.IsDefined(typeof(PlayerMeleeAttack), typeof(DisallowMultipleComponent)))
            {
                Dialog("PlayerMeleeAttack에 [DisallowMultipleComponent]가 있어 한 몸에 근접 공격(여우·코뿔소)을 둘 붙일 수 없습니다. 이 표시를 지운 뒤에 다시 눌러 주세요.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            GameObject source = PrefabUtility.LoadPrefabContents(SourcePath);
            GameObject body = PrefabUtility.LoadPrefabContents(BasePath);
            try
            {
                if (body.GetComponent<TurtleShieldSkill>() != null) { Dialog("이미 모았습니다. 아무것도 바꾸지 않았습니다."); return; }
                var pairs = new List<(Component from, Component to)>();
                var map = new Dictionary<Object, Object>();
                List<string> children = CopyChildren(source, body, map, pairs);
                List<Behaviour> abilities = AnimalAbilities(source);
                foreach (Type type in Helpers) Copy(source.GetComponent(type), body, map, pairs);
                foreach (Behaviour ability in abilities) Copy(ability, body, map, pairs);
                foreach (Type type in Displays) Copy(source.GetComponent(type), body, map, pairs);
                foreach (var pair in pairs) Relink(pair.from, pair.to, map, source, body);
                foreach (Behaviour ability in abilities) ((Behaviour)map[ability]).enabled = false;   // 옮긴 공격·스킬은 꺼 둔다

                PrefabUtility.SaveAsPrefabAsset(body, BasePath);
                Debug.Log($"[{Title}] 완료 — 공격·스킬 {abilities.Count}개와 도우미·표시를 복사하고 공격·스킬은 꺼 두었다. 자식: {string.Join(", ", children)}. " +
                          "다음은 AniWay → 파티 칸 목록 채우기");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Dialog("모으지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요. PlayerBase는 바뀌지 않았습니다.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(source);
                PrefabUtility.UnloadPrefabContents(body);
            }
        }

        // 원래 몸의 파티 3칸에 연결된 공격·스킬 = 거북이·코뿔소·오리너구리의 것
        static List<Behaviour> AnimalAbilities(GameObject source)
        {
            var abilities = new List<Behaviour>();
            var party = new SerializedObject(source.GetComponent<PlayerPartyController>());
            SerializedProperty slots = party.FindProperty("_slots");
            for (int i = 0; i < slots.arraySize; i++)
                foreach (string field in new[] { "_attack", "_skill" })
                    if (slots.GetArrayElementAtIndex(i).FindPropertyRelative(field).objectReferenceValue is Behaviour ability)
                        abilities.Add(ability);
            if (abilities.Count != 6) throw new InvalidOperationException($"원래 몸의 파티 칸에서 공격·스킬 6개를 찾지 못했다({abilities.Count}개)");
            return abilities;
        }

        // 새 몸에 같은 이름이 없는 자식만 통째로 복사한다(미리보기 선 등). 복사본 안의 서로 참조는 Unity가 복사본끼리로 잇는다
        static List<string> CopyChildren(GameObject source, GameObject body, Dictionary<Object, Object> map, List<(Component, Component)> pairs)
        {
            var names = new List<string>();
            foreach (Transform child in source.transform)
            {
                if (body.transform.Find(child.name) != null) continue;
                GameObject copy = Object.Instantiate(child.gameObject, body.transform);
                copy.name = child.name;
                MapTree(child, copy.transform, map, pairs);
                names.Add(child.name);
            }
            return names;
        }

        static void MapTree(Transform from, Transform to, Dictionary<Object, Object> map, List<(Component, Component)> pairs)
        {
            map[from.gameObject] = to.gameObject;
            Component[] a = from.GetComponents<Component>(), b = to.GetComponents<Component>();
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                map[a[i]] = b[i];
                if (!(a[i] is Transform)) pairs.Add((a[i], b[i]));
            }
            for (int i = 0; i < from.childCount; i++) MapTree(from.GetChild(i), to.GetChild(i), map, pairs);
        }

        // 한 몸에 하나만 붙는 종류는 이미 있으면(공격·스킬이 요구해 먼저 붙은 경우) 그것에 값을 넣는다
        static void Copy(Component from, GameObject body, Dictionary<Object, Object> map, List<(Component, Component)> pairs)
        {
            if (from == null) return;
            Type type = from.GetType();
            Component to = Attribute.IsDefined(type, typeof(DisallowMultipleComponent)) ? body.GetComponent(type) : null;
            if (to == null) to = body.AddComponent(type);
            if (to == null) throw new InvalidOperationException(type.Name + "을(를) PlayerBase에 붙이지 못했다");
            // Inspector의 Copy Component → Paste Component Values와 같다. 몸을 가리키는 연결은 Relink에서 다시 잇는다
            if (!UnityEditorInternal.ComponentUtility.CopyComponent(from) || !UnityEditorInternal.ComponentUtility.PasteComponentValues(to))
                throw new InvalidOperationException(type.Name + "의 값을 복사하지 못했다");
            map[from] = to;
            pairs.Add((from, to));
        }

        // 원래 컴포넌트가 가리키던 것을 읽어, 새 몸의 같은 것으로 바꿔 넣는다. 데이터 에셋처럼 몸 밖의 것은 그대로 둔다
        static void Relink(Component from, Component to, Dictionary<Object, Object> map, GameObject source, GameObject body)
        {
            var read = new SerializedObject(from);
            var write = new SerializedObject(to);
            SerializedProperty property = read.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || SkipFields.Contains(property.name)) continue;
                Object value = property.objectReferenceValue;
                if (value == null) continue;
                Object linked = map.TryGetValue(value, out Object copied) ? copied : InSource(value, source) ? Counterpart(value, source, body) : value;
                SerializedProperty target = write.FindProperty(property.propertyPath);
                if (target != null) target.objectReferenceValue = linked;
            }
            write.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool InSource(Object value, GameObject source)
        {
            GameObject owner = value is GameObject go ? go : value is Component c ? c.gameObject : null;
            return owner != null && owner.transform.root == source.transform;
        }

        // 같은 이름 자리의 같은 종류(같은 종류가 여럿이면 같은 순번)
        static Object Counterpart(Object value, GameObject source, GameObject body)
        {
            GameObject owner = value is GameObject go ? go : ((Component)value).gameObject;
            string path = PathOf(owner.transform, source.transform);
            Transform twin = path.Length == 0 ? body.transform : body.transform.Find(path);
            if (twin == null)
            {
                Debug.LogWarning($"[{Title}] 새 몸에 '{path}'가 없어 연결을 비웠다: {value.name}");
                return null;
            }
            if (value is GameObject) return twin.gameObject;
            Type type = value.GetType();
            int index = Array.IndexOf(owner.GetComponents(type), value);
            Component[] candidates = twin.GetComponents(type);
            return index >= 0 && index < candidates.Length ? candidates[index] : null;
        }

        static string PathOf(Transform t, Transform root) => t == root ? "" : t.parent == root ? t.name : PathOf(t.parent, root) + "/" + t.name;

        static void Dialog(string message) => EditorUtility.DisplayDialog(Title, message, "확인");
    }
}
