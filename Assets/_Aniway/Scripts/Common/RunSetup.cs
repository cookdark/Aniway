using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판의 선택 결과: 고른 동물 3마리(고른 순서 = 번호키 1·2·3)와 안 고른 3마리(이번 판의 적).
    /// 동물 선택 화면이 출발할 때 담고, 시작 방의 플레이어·적 코드가 읽는다. 씬이 바뀌어도 남는다(static).
    /// '다시 시작하기'를 위해 출발한 뒤에도 남겨 두고, 타이틀 화면에 들어오면 지운다.
    /// 비어 있으면(시작 씬을 바로 플레이) 받는 쪽은 Inspector 값을 그대로 쓴다.</summary>
    public static class RunSetup
    {
        /// <summary>한 판의 파티 수(SFR-001: 6종 중 서로 다른 3마리).</summary>
        public const int PartySize = 3;

        static PlayerAnimalData[] _party = new PlayerAnimalData[0];
        static PlayerAnimalData[] _foes = new PlayerAnimalData[0];

        /// <summary>고른 순서대로. 0번이 번호키 1이다.</summary>
        public static IReadOnlyList<PlayerAnimalData> Party => _party;
        /// <summary>안 고른 동물. 이 동물들의 적 버전이 이번 판에 나온다(SFR-019).</summary>
        public static IReadOnlyList<PlayerAnimalData> Foes => _foes;
        public static bool HasSelection => _party.Length == PartySize;

        // 플레이를 다시 시작할 때(도메인 다시 불러오기를 끈 경우 포함) 지난 판의 값이 남지 않게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();

        public static void Set(IList<PlayerAnimalData> party, IList<PlayerAnimalData> foes)
        {
            if (party == null || party.Count != PartySize || foes == null || foes.Count != PartySize)
            {
                Debug.LogError($"RunSetup: 파티와 적은 {PartySize}마리씩이어야 한다");
                return;
            }
            _party = new PlayerAnimalData[PartySize];
            _foes = new PlayerAnimalData[PartySize];
            party.CopyTo(_party, 0);
            foes.CopyTo(_foes, 0);
        }

        public static void Clear()
        {
            _party = new PlayerAnimalData[0];
            _foes = new PlayerAnimalData[0];
        }
    }
}
