using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험 씬 표시: 동물 선택에서 넘어온 값(RunSetup)과, 지금 실제로 쓰는 파티·전투 방의 적을 나란히 보여 준다.
    /// 파티는 번호키 순서대로, 떠나거나 쓰러진 동물은 상태를 붙이고, 지금 조작 중인 번호를 같이 보인다. 선택 결과와 같은지도 적는다.</summary>
    public class RunSetupTestDisplay : MonoBehaviour
    {
        [Tooltip("글자 크기(1080p 기준 픽셀)")]
        [SerializeField] int _fontSize = 22;

        PlayerPartyController _party;
        RoomWaves _room;

        void Start()
        {
            _party = FindAnyObjectByType<PlayerPartyController>();
            _room = FindAnyObjectByType<RoomWaves>();
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = DebugGui.Scale;
            string[] lines =
            {
                RunSetup.HasSelection
                    ? $"선택 결과: {Numbered(RunSetup.Party)}  /  이번 판의 적: {Join(RunSetup.Foes)}"
                    : "선택 결과: 없음 (이 씬을 바로 플레이 — Inspector 값)",
                $"파티: {PartyNames()}",
                $"전투 방의 적: {FoeNames()}",
            };
            for (int i = 0; i < lines.Length; i++)
                DebugGui.Text(new Rect(20f * k, (60f + i * 34f) * k, 1600f * k, 32f * k), lines[i], Color.white, _fontSize, TextAnchor.UpperLeft);
        }

        string PartyNames()
        {
            if (_party == null) return "플레이어 없음";
            var names = new List<string>();
            bool sameAsRun = RunSetup.HasSelection;
            for (int i = 0; i < RunSetup.PartySize; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                names.Add(state != null ? $"{i + 1} {state.Data.DisplayName}{StatusText(state.Status)}" : $"{i + 1} 빈칸");
                if (sameAsRun && (state == null || state.Data != RunSetup.Party[i])) sameAsRun = false;
            }
            string current = _party.CurrentSlotIndex >= 0 ? $"  (지금 {_party.CurrentSlotIndex + 1}번)" : "";
            string source = !RunSetup.HasSelection ? "  — Inspector 3칸" : sameAsRun ? "  — 선택 결과대로" : "  — 선택 결과와 다름!";
            return string.Join(" · ", names) + current + source;
        }

        static string StatusText(PlayerAnimalStatus status)
        {
            switch (status)
            {
                case PlayerAnimalStatus.Defeated: return "(쓰러짐)";
                case PlayerAnimalStatus.Returned: return "(귀향)";
                case PlayerAnimalStatus.Consumed: return "(포식)";
                default: return "";
            }
        }

        string FoeNames()
        {
            if (_room == null) return "전투 방 없음";
            var names = new List<string>();
            foreach (EnemyBrain foe in _room.Foes) names.Add(foe != null ? foe.Data.DisplayName : "빈칸");
            return string.Join("·", names);
        }

        static string Numbered(IReadOnlyList<PlayerAnimalData> animals)
        {
            var parts = new List<string>();
            for (int i = 0; i < animals.Count; i++) parts.Add($"{i + 1} {animals[i].DisplayName}");
            return string.Join(" · ", parts);
        }

        static string Join(IReadOnlyList<PlayerAnimalData> animals)
        {
            var names = new List<string>();
            foreach (PlayerAnimalData animal in animals) names.Add(animal.DisplayName);
            return string.Join("·", names);
        }
    }
}
