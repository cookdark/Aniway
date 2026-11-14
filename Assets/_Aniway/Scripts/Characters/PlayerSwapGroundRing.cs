using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerSwapGroundRing : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private Material _material;
        private Sprite _portal;
        private SpriteRenderer _ring;
        private float _startedAt;

        private void Awake()
        {
            _portal = Resources.Load<Sprite>("SwapPortalReference");
            var effect = new GameObject("Swap Ground Ring");
            effect.transform.SetParent(transform, false);
            _ring = effect.AddComponent<SpriteRenderer>();
            if (_material != null) _ring.sharedMaterial = _material;
            _ring.enabled = false;
        }

        internal void Play(SpriteRenderer body)
        {
            if (!isActiveAndEnabled) return;
            if (_ring == null) Awake();
            if (_portal == null && (_frames == null || _frames.Length == 0)) return;
            _ring.sortingLayerID = body.sortingLayerID;
            _ring.sortingOrder = body.sortingOrder - 1;
            _ring.transform.position = new Vector3(body.transform.position.x,
                body.bounds.min.y + 1f / 48f, body.transform.position.z);
            _ring.sprite = _portal != null ? _portal : _frames[_frames.Length - 1];
            _startedAt = Time.time;
            Sample(0f);
        }

        private void LateUpdate()
        {
            if (_ring != null && _ring.enabled) Sample(Time.time - _startedAt);
        }

        internal void Sample(float elapsed)
        {
            if (_ring == null || _ring.sprite == null) return;
            if (elapsed >= PlayerSwapEffect.Duration) { Stop(); return; }
            float recall = Mathf.Clamp01(elapsed / PlayerSwapEffect.RecallDuration);
            float summon = Mathf.Clamp01((elapsed - PlayerSwapEffect.SummonStartsAt) /
                (PlayerSwapEffect.Duration - PlayerSwapEffect.SummonStartsAt));
            float size = Mathf.Lerp(0.45f, 1f, Mathf.Sin(recall * Mathf.PI * 0.5f)) *
                (1f - Mathf.Pow(summon, 1.8f));
            _ring.transform.localScale = Vector3.one * size;
            Color color = _portal != null ? Color.white : PlayerSwapEffect.RingColor;
            color.a = Mathf.Lerp(0.55f, 1f, recall) * (1f - summon * summon);
            _ring.color = color;
            _ring.enabled = true;
        }

        internal void Stop()
        {
            if (_ring != null) _ring.enabled = false;
        }

        private void OnDisable() => Stop();
    }
}
