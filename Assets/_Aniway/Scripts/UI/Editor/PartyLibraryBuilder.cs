using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 파티 칸 목록 채우기(모으기 다음에 한 번). 에디터 전용.
    /// PlayerBase의 PlayerPartyController에 동물 6마리의 칸(동물 데이터 + 이 몸의 공격 + 스킬)을 넣는다.
    /// 여우·큰길달리기새·코브라는 PlayerBase의 3칸에서, 거북이·코뿔소·오리너구리는 PlayerRemainingBasics_Test의 3칸에서 읽는다.
    /// 같은 종류가 둘인 공격(근접·원거리)은 연결된 데이터 에셋이 같은 것을 짝으로 찾는다.</summary>
    static class PartyLibraryBuilder
    {
        const string Title = "파티 칸 목록 채우기";
        // 명세서 SFR-001의 순서. 칸을 고르는 데는 순서가 상관없고 Inspector에서 보기 쉽게 맞춘다
        static readonly string[] Order = { "Fox", "Turtle", "Rhino", "Roadrunner", "Platypus", "Cobra" };

        [MenuItem("AniWay/파티 칸 목록 채우기")]
        static void Fill()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Dialog("플레이를 멈춘 뒤에 다시 눌러 주세요."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            GameObject source = PrefabUtility.LoadPrefabContents(PartyBodyBuilder.SourcePath);
            GameObject body = PrefabUtility.LoadPrefabContents(PartyBodyBuilder.BasePath);
            try
            {
                if (body.GetComponent<TurtleShieldSkill>() == null) throw new InvalidOperationException("먼저 AniWay → 6마리를 PlayerBase로 모으기를 누른다");
                var party = new SerializedObject(body.GetComponent<PlayerPartyController>());
                SerializedProperty library = party.FindProperty("_animalLibrary");
                if (library == null) throw new InvalidOperationException("PlayerPartyController에 칸 목록(_animalLibrary)이 없다. 코드가 최신인지 확인한다");

                var slots = new List<(PlayerAnimalData data, Object attack, Object skill)>();
                ReadSlots(body, body, false, slots);
                ReadSlots(source, body, true, slots);
                slots.Sort((a, b) => Array.IndexOf(Order, a.data.AnimalId).CompareTo(Array.IndexOf(Order, b.data.AnimalId)));
                Check(slots);

                library.arraySize = slots.Count;
                for (int i = 0; i < slots.Count; i++)
                {
                    SerializedProperty slot = library.GetArrayElementAtIndex(i);
                    slot.FindPropertyRelative("_data").objectReferenceValue = slots[i].data;
                    slot.FindPropertyRelative("_attack").objectReferenceValue = slots[i].attack;
                    slot.FindPropertyRelative("_skill").objectReferenceValue = slots[i].skill;
                }
                party.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(body, PartyBodyBuilder.BasePath);
                Debug.Log($"[{Title}] 완료 — {string.Join(" · ", slots.ConvertAll(s => s.data.DisplayName))}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Dialog("채우지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요. PlayerBase는 바뀌지 않았습니다.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(source);
                PrefabUtility.UnloadPrefabContents(body);
            }
        }

        // owner의 파티 3칸을 읽는다. 다른 몸(owner ≠ body)이면 공격·스킬을 body에서 짝을 찾아 바꾼다
        static void ReadSlots(GameObject owner, GameObject body, bool findTwin, List<(PlayerAnimalData, Object, Object)> slots)
        {
            var party = new SerializedObject(owner.GetComponent<PlayerPartyController>());
            SerializedProperty array = party.FindProperty("_slots");
            for (int i = 0; i < array.arraySize; i++)
            {
                SerializedProperty slot = array.GetArrayElementAtIndex(i);
                var data = slot.FindPropertyRelative("_data").objectReferenceValue as PlayerAnimalData;
                Object attack = slot.FindPropertyRelative("_attack").objectReferenceValue;
                Object skill = slot.FindPropertyRelative("_skill").objectReferenceValue;
                if (data == null) continue;
                slots.Add(findTwin ? (data, Twin(attack, body), Twin(skill, body)) : (data, attack, skill));
            }
        }

        // body에서 같은 종류이면서 연결된 데이터 에셋이 같은 컴포넌트
        static Object Twin(Object original, GameObject body)
        {
            if (!(original is Component component)) return null;
            Component[] candidates = body.GetComponents(component.GetType());
            if (candidates.Length == 1) return candidates[0];
            HashSet<Object> key = AssetLinks(component);
            foreach (Component candidate in candidates)
                if (AssetLinks(candidate).SetEquals(key)) return candidate;
            return null;
        }

        static HashSet<Object> AssetLinks(Component component)
        {
            var links = new HashSet<Object>();
            SerializedProperty property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script" &&
                    property.objectReferenceValue != null && EditorUtility.IsPersistent(property.objectReferenceValue))
                    links.Add(property.objectReferenceValue);
            return links;
        }

        static void Check(List<(PlayerAnimalData data, Object attack, Object skill)> slots)
        {
            var ids = new HashSet<string>();
            foreach (var slot in slots)
            {
                if (!ids.Add(slot.data.AnimalId)) throw new InvalidOperationException("같은 동물이 두 번 있다: " + slot.data.DisplayName);
                if (slot.attack == null || slot.skill == null) throw new InvalidOperationException(slot.data.DisplayName + "의 공격 또는 스킬을 PlayerBase에서 찾지 못했다");
            }
            if (slots.Count != Order.Length) throw new InvalidOperationException($"동물이 {Order.Length}마리가 아니다({slots.Count}마리)");
        }

        static void Dialog(string message) => EditorUtility.DisplayDialog(Title, message, "확인");
    }
}
