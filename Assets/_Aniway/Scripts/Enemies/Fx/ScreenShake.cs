using UnityEngine;

namespace AniWay
{
    /// <summary>화면 흔들림. 실행 중에 지금 카메라(Camera.main)에 저절로 붙는다 → 씬과 카메라 코드는 고치지 않는다.
    /// 한 프레임의 순서: Update에서 지난 프레임의 흔들림을 걷어 내 '기억해 둔 제자리'로 되돌린다 →
    /// 카메라를 옮기는 코드(StageLabFlow·RoomCamera의 LateUpdate)가 이번 자리를 정한다 →
    /// 맨 마지막 LateUpdate(실행 순서 1000)에서 그 자리를 제자리로 기억하고 흔들림만큼 더해 화면에 그린다.
    /// 그래서 끝나면 정확히 제자리이고, 방이 바뀌어도 카메라 코드의 자리를 그대로 따른다. 시간이 멈추면(버프·작별 창) 그 프레임에 끝낸다.</summary>
    [DefaultExecutionOrder(1000)]
    public class ScreenShake : MonoBehaviour
    {
        float _duration;
        float _remaining;
        float _amplitude;
        Vector3 _rest;      // 흔들기 전 제자리(이번 프레임에 카메라 코드가 정한 자리)
        Vector3 _written;   // 흔들어서 써 둔 자리
        bool _applied;      // 지금 카메라에 흔들림이 더해져 있는지

        /// <summary>지금 카메라를 seconds 동안 amplitude(m)만큼 흔든다. 더 센 흔들림이 돌고 있으면 그대로 둔다.</summary>
        public static void Play(float seconds, float amplitude)
        {
            Camera cam = Camera.main;
            if (cam == null || seconds <= 0f || amplitude <= 0f) return;
            var shake = cam.GetComponent<ScreenShake>();
            if (shake == null) shake = cam.gameObject.AddComponent<ScreenShake>();
            shake.Begin(seconds, amplitude);
        }

        // 남은 시간만큼 약해진다(끝으로 갈수록 0에 가깝게)
        float Strength => _remaining > 0f ? _amplitude * (_remaining / _duration) : 0f;

        void Begin(float seconds, float amplitude)
        {
            if (enabled && Strength >= amplitude) return;
            _duration = seconds;
            _remaining = seconds;
            _amplitude = amplitude;
            enabled = true;
        }

        // 카메라 코드(LateUpdate)보다 먼저 지난 흔들림을 걷어 낸다
        void Update() => Restore();

        void LateUpdate()
        {
            Restore();
            if (Time.timeScale <= 0f) _remaining = 0f;
            else _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                enabled = false;   // 이미 제자리다
                return;
            }
            _rest = transform.position;
            transform.position = _rest + (Vector3)(Random.insideUnitCircle * Strength);
            _written = transform.position;
            _applied = true;
        }

        // 흔들어 둔 자리 그대로면 기억해 둔 제자리로 되돌린다. 그 사이에 다른 코드가 옮겼으면 그 자리를 그대로 둔다
        void Restore()
        {
            if (!_applied) return;
            _applied = false;
            if (transform.position == _written) transform.position = _rest;
        }

        // 중간에 꺼지면(씬 바뀜 등) 제자리로 돌려 둔다
        void OnDisable() => Restore();
    }
}
