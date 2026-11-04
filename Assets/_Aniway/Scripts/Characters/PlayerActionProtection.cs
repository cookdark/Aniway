using UnityEngine;

namespace AniWay
{
    // 한 몸체에서 진행 중인 이동 행동의 방어값입니다. 전체 버프 중첩 규칙은 정하지 않습니다.
    [DisallowMultipleComponent]
    public sealed class PlayerActionProtection : MonoBehaviour
    {
        private MonoBehaviour _owner;
        private float _multiplier = 1f;
        private bool _resistsStagger;
        public float DamageTakenMultiplier => isActiveAndEnabled && _owner != null && _owner.isActiveAndEnabled ? _multiplier : 1f;
        public bool ResistsStagger => isActiveAndEnabled && _owner != null && _owner.isActiveAndEnabled && _resistsStagger;
        public void Begin(MonoBehaviour owner, float multiplier, bool resistsStagger)
        {
            if (owner == null || (_owner != null && _owner != owner)) return;
            _owner = owner; _multiplier = Mathf.Clamp01(multiplier); _resistsStagger = resistsStagger;
        }
        public void End(MonoBehaviour owner)
        {
            if (_owner != owner) return;
            _owner = null; _multiplier = 1f; _resistsStagger = false;
        }
        private void OnDisable() { _owner = null; _multiplier = 1f; _resistsStagger = false; }
    }
}
