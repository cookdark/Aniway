using UnityEngine;

namespace AniWay
{
    // 기존 전갈 그림 전체를 기울여 어느 쪽 집게와 꼬리가 움직이는지 보여 줍니다.
    // 충돌체와 바닥 예고 오브젝트는 움직이지 않습니다.
    public sealed class ScorpionAttackPose : MonoBehaviour
    {
        SpriteRenderer _body;
        Quaternion _rest;
        float _from, _to, _started, _duration, _returnSeconds;
        FrameFx _effect;

        internal void Turn(SpriteRenderer body, float from, float to, float seconds, float returnSeconds = 0f)
        {
            if (body == null) return;
            if (_body == null)
            {
                _body = body;
                _rest = body.transform.localRotation;
            }
            _from = from;
            _to = to;
            _started = Time.time;
            _duration = Mathf.Max(0.01f, seconds);
            _returnSeconds = returnSeconds;
        }

        internal void Follow(FxSlot art, Transform owner, Vector2 at, Vector2 direction, float seconds,
            bool fitAnimation = false)
        {
            StopEffect();
            float animationSeconds = fitAnimation && art?.Prefab != null ? art.Prefab.Duration : seconds;
            _effect = FrameFx.Spawn(art, at, MathUtil.AngleOf(direction), owner,
                duration: animationSeconds, followOffset: at - (Vector2)owner.position,
                speed: fitAnimation ? animationSeconds / Mathf.Max(0.01f, seconds) : 1f);
        }

        internal void FitTravel(Vector2 start, Vector2 end, float width)
        {
            if (_effect == null || !_effect.IsFollowing(transform)) return;
            _effect.MoveFollowOffset((start + end) * 0.5f - (Vector2)transform.position);
            _effect.Fit(new Vector2(Vector2.Distance(start, end), width));
        }

        internal void StopEffect()
        {
            if (_effect != null && _effect.IsFollowing(transform)) _effect.Stop();
            _effect = null;
        }

        internal void Clear()
        {
            StopEffect();
            if (_body != null) _body.transform.localRotation = _rest;
            _body = null;
        }

        void LateUpdate()
        {
            if (_body == null) return;
            float elapsed = Time.time - _started;
            float angle = Mathf.SmoothStep(_from, _to, elapsed / _duration);
            if (_returnSeconds > 0f && elapsed >= _duration)
            {
                float back = (elapsed - _duration) / _returnSeconds;
                if (back >= 1f)
                {
                    _body.transform.localRotation = _rest;
                    _body = null;
                    return;
                }
                angle = Mathf.SmoothStep(_to, 0f, back);
            }
            _body.transform.localRotation = _rest * Quaternion.Euler(0f, 0f, angle);
        }

        void OnDisable() => Clear();
    }
}
