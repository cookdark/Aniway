using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class PlayerTraits : MonoBehaviour
    {
        [SerializeField] private PlayerTraitData _data;
        private PlayerPartyController _party;
        private FoxFireTrait _fox;
        private WindStepTrait _wind;
        private PoisonFangsTrait _poison;
        private PlayerTraitKind _inherited;
        public PlayerTraitData Data => _data;
        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _fox = GetComponent<FoxFireTrait>(); _wind = GetComponent<WindStepTrait>(); _poison = GetComponent<PoisonFangsTrait>();
        }
        public bool HasTrait(PlayerTraitKind trait)
        {
            if (!isActiveAndEnabled || _data == null || !_party.IsReady || _party.IsGameOver ||
                _party.CurrentState == null || !_party.CurrentState.IsPlayable) return false;
            if (((_party.CurrentState.Data.NativeTraits | _inherited) & trait) == 0) return false;
            if (trait == PlayerTraitKind.FoxFire) return _fox != null && _fox.isActiveAndEnabled;
            if (trait == PlayerTraitKind.WindStep) return _wind != null && _wind.isActiveAndEnabled;
            if (trait == PlayerTraitKind.PoisonFangs) return _poison != null && _poison.isActiveAndEnabled;
            return true;
        }
        // 이후 귀향 담당이 계승 결과를 전달할 연결점입니다. 작별 절차 자체는 구현하지 않습니다.
        public void SetInheritedTraits(PlayerTraitKind traits) => _inherited = traits;
        public PlayerBasicAttackContext BeginBasicAttack()
        {
            if (!isActiveAndEnabled || _data == null) return null;
            bool fox = HasTrait(PlayerTraitKind.FoxFire);
            int poison = HasTrait(PlayerTraitKind.PoisonFangs) ? _data.PoisonStacks : 0;
            return fox || poison > 0 ? new PlayerBasicAttackContext(this, fox, poison) : null;
        }
        internal void ApplyHit(bool first, bool foxEnabled, int poisonStacks, IDamageable target)
        {
            if (_poison != null && poisonStacks > 0) _poison.Apply(target, poisonStacks);
            if (first && foxEnabled && _fox != null) _fox.TryProc(target);
        }
    }
}
