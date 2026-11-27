using UnityEngine;

namespace AniWay
{
    /// <summary>웨이브 규칙의 수치. 모든 방이 에셋 하나를 같이 쓰고, 코드를 고치지 않고 인스펙터에서 바꾼다.
    /// 방마다 다른 값(마릿수·적 종류·생성 지점)은 RoomWaves에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/웨이브 규칙", fileName = "WaveRules")]
    public class WaveRules : ScriptableObject
    {
        [Header("시간(초)")]
        [Tooltip("방에 들어온 뒤 첫 웨이브의 적이 나오기까지. 고리 시간과 같으면 들어오자마자 고리가 뜬다")]
        public float FirstWaveDelay = 1f;
        [Tooltip("적이 나오기 이만큼 전부터 나올 자리에 고리를 띄운다. 웨이브는 고리를 띄울 때 시작한다")]
        public float WarnSeconds = 1f;
        [Tooltip("지금까지 나온 적을 모두 처리한 뒤 다음 웨이브의 고리를 띄우기까지")]
        public float NextWaveAfterHandled = 2f;
        [Tooltip("현재 웨이브의 고리를 띄운 뒤 다음 웨이브의 고리를 띄우기까지의 최대 시간. 위 조건과 먼저 오는 쪽을 따른다")]
        public float NextWaveTimeout = 30f;
        [Tooltip("마지막 웨이브까지 처리한 뒤 방 클리어까지 — 쓰러지는 모습을 보여 주려고")]
        public float ClearDelay = 0.5f;

        [Header("나올 자리(m)")]
        [Tooltip("플레이어에게서 이만큼 떨어진 자리만 고른다")]
        public float MinPlayerDistance = 4.5f;
        [Tooltip("같이 나오는 적과 이미 있는 적에게서 이만큼 떨어진 자리만 고른다")]
        public float MinSpacing = 2.2f;
    }
}
