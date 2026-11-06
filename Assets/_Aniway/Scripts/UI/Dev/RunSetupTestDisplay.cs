using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험 씬 표시: 동물 선택에서 넘어온 값(RunSetup)과, 지금 실제로 쓰는 파티·전투 방의 적을 나란히 보여 준다.
    /// 파티는 아직 선택 결과를 받지 않으므로(3단계: 파티 연결) '파티 연결 전'으로 Inspector의 3칸을 보여 준다.</summary>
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
                $"파티 연결 전: {PartyNames()}",
                $"전투 방의 적: {FoeNames()}",
            };
            for (int i = 0; i < lines.Length; i++)
                DebugGui.Text(new Rect(20f * k, (60f + i * 34f) * k, 1600f * k, 32f * k), lines[i], Color.white, _fontSize, TextAnchor.UpperLeft);
        }

        string PartyNames()
        {
            if (_party == null) return "플레이어 없음";
            var names = new List<string>();
            for (int i = 0; i < RunSetup.PartySize; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                names.Add(state != null ? state.Data.DisplayName : "빈칸");
            }
            return string.Join("·", names);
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
