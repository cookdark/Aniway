using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerSwapAttack))]
    public sealed class PlayerSwapAttackPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;

        private const int CircleSegments = 48;
        private PlayerSwapAttack _attack;
        private float _hideTime;

        private void Awake()
        {
            _attack = GetComponent<PlayerSwapAttack>();
            if (_outline == null)
            {
                Debug.LogError("PlayerSwapAttackPreview: 교대 범위 LineRenderer를 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _outline.useWorldSpace = true;
        }

        private void OnEnable()
        {
            _attack.AttackPerformed += Show;
            _outline.enabled = false;
        }

        private void Show()
        {
            // The summoning portal replaces the prototype attack-range circle.
            if (TryGetComponent<PlayerSwapEffect>(out var effect) && effect.isActiveAndEnabled)
            {
                _outline.enabled = false;
                return;
            }
            Vector3 center = _attack.LastAttackPosition;
            _outline.positionCount = CircleSegments;
            _outline.loop = true;
            _outline.startColor = PlayerSwapEffect.RingColor;
            _outline.endColor = PlayerSwapEffect.RingColor;
            for (int i = 0; i < CircleSegments; i++)
            {
                float angle = 2f * Mathf.PI * i / CircleSegments;
                _outline.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _attack.LastAttackRadius);
            }
            // 공격은 이미 한 번 끝났습니다. 원이 보이는 동안 피해를 반복하지 않습니다.
            _outline.enabled = true;
            _hideTime = Time.time + Mathf.Max(0.01f, _attack.Data.AttackPreviewDuration);
        }

        private void Update()
        {
            if (_outline.enabled && Time.time >= _hideTime) _outline.enabled = false;
        }

        private void OnDisable()
        {
            if (_attack != null) _attack.AttackPerformed -= Show;
            if (_outline != null) _outline.enabled = false;
        }
    }
}
