using UnityEngine;

namespace AniWay
{
    /// <summary>찌그러뜨림: 그림을 잠깐 다른 비율로 바꿨다가(예: 가로 1.15배·세로 0.85배) 원래 크기로 부드럽게 돌아오게 한다.
    /// '원래 크기'는 찌그러뜨리기 시작할 때 기억해 두고, 끝나면 정확히 그 크기로 되돌린다.
    /// 다른 코드가 크기를 새로 정했으면(교대) Rebase로 원래 크기를 다시 잰다.
    /// 몸 그림(자식)에만 붙인다 — 루트를 찌그러뜨리면 충돌 크기까지 바뀐다.</summary>
    public sealed class SquashPunch : MonoBehaviour
    {
        Vector3 _base;
        Vector2 _peak;
        float _start;
        float _seconds;
        bool _running;

        /// <summary>대상에 찌그러뜨림 부품을 붙이고(처음 한 번만) 돌려준다.</summary>
        public static SquashPunch On(Transform target)
        {
            var punch = target.GetComponent<SquashPunch>();
            return punch != null ? punch : target.gameObject.AddComponent<SquashPunch>();
        }

        /// <summary>peak 비율(가로·세로)에서 시작해 seconds 동안 1배로 돌아온다. 이미 도는 중이면 원래 크기는 그대로 두고 처음부터 다시.</summary>
        public void Play(Vector2 peak, float seconds)
        {
            if (!_running) _base = transform.localScale;
            _peak = peak;
            _start = Time.time;
            _seconds = Mathf.Max(0.01f, seconds);
            _running = true;
        }

        /// <summary>다른 코드가 크기를 새로 정한 직후에 부른다(교대로 동물이 바뀌면 몸 크기를 새로 정한다): 지금 크기를 '원래 크기'로 다시 기억한다.
        /// 안 그러면 찌그러뜨리던 중에 교대했을 때, 끝나면서 앞 동물의 크기로 되돌려 버린다.</summary>
        public void Rebase() => _base = transform.localScale;

        void LateUpdate()
        {
            if (!_running) return;
            float t = (Time.time - _start) / _seconds;
            if (t >= 1f)
            {
                Stop();
                return;
            }
            float eased = 1f - (1f - t) * (1f - t);   // 처음엔 빨리, 끝에선 천천히 돌아온다
            Vector2 scale = Vector2.Lerp(_peak, Vector2.one, eased);
            transform.localScale = new Vector3(_base.x * scale.x, _base.y * scale.y, _base.z);
        }

        // 꺼지거나 끝나면 원래 크기로 정확히 되돌린다
        void OnDisable() => Stop();

        void Stop()
        {
            if (_running) transform.localScale = _base;
            _running = false;
        }
    }
}
