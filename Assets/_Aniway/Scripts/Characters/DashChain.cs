using UnityEngine;

namespace AniWay
{
    /// <summary>큰길달리기새 습성 '대시 2연속'의 연속 대시 계산(대시 충전과 따로 센다).
    /// 대시를 쓰면 창 시간(= 기본 재사용 대기 3초) 안에 한 번 더 쓸 수 있고, 마지막으로 쓴 뒤 '창 시간 × 연속으로 쓴 횟수'가 지나면 처음 상태로 돌아간다.
    /// 예: 1번 쓰고 3초 동안 안 쓰면 3초 뒤 다시 2번. 2번 연속 쓰면 두 번째부터 6초 뒤 다시 2번. 최대 횟수는 PlayerDash가 정한다(예비 대시 버프면 3번).</summary>
    internal sealed class DashChain
    {
        int _count;        // 이번 연속에서 쓴 횟수
        float _lastAt;     // 마지막으로 쓴 시각
        float _window;     // 다음 대시를 이어 쓸 수 있는 시간(초)
        float _resetAt;    // 처음 상태로 돌아가는 시각 = 마지막으로 쓴 시각 + 창 × 횟수

        /// <summary>아직 처음 상태로 안 돌아갔나(연속 중이거나 재사용 대기 중)</summary>
        internal bool InProgress => _count > 0 && Time.time < _resetAt;

        /// <summary>지금 쓸 수 있는 횟수. 처음 상태면 max, 창 안이면 남은 횟수, 창이 지났거나 다 썼으면 0</summary>
        internal int Available(int max)
        {
            if (!InProgress) return max;
            return _count < max && Time.time < _lastAt + _window ? max - _count : 0;
        }

        /// <summary>처음 상태로 돌아가기까지 남은 시간과 그 전체 시간(HUD 재사용 대기 바늘)</summary>
        internal float Remaining => InProgress ? _resetAt - Time.time : 0f;
        internal float Duration => _window * _count;

        internal void Use(float window)
        {
            if (!InProgress) _count = 0;
            _count++;
            _lastAt = Time.time;
            _window = window;
            _resetAt = _lastAt + window * _count;
        }

        internal void Reset() => _count = 0;
    }
}
