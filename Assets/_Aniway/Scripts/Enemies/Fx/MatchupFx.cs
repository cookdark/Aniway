using UnityEngine;

namespace AniWay
{
    /// <summary>상성 순간을 글자 대신 그림으로: 예고 중인 잡몹의 공격이 마비로 끊기면 '공격 취소'(오리너구리 그림), 잡몹에 속박이 걸리면 '바위 속박'(코뿔소 그림).
    /// 대지 돌진이 속박을 걸지 못한 적에게도 같은 바위 적중 연출을 재생한다.</summary>
    public sealed class MatchupFx : AnimalFxPart
    {
        RhinoChargeHits _chargeHits;

        protected override void OnWatch(GameObject player)
        {
            EnemyStatus.AnyAttackCancelled += OnCancelled;
            EnemyStatus.AnyRooted += OnRooted;
            _chargeHits = player.GetComponent<RhinoChargeHits>();
            if (_chargeHits != null) _chargeHits.HitWithoutRoot += OnRooted;
        }

        protected override void OnUnwatch()
        {
            EnemyStatus.AnyAttackCancelled -= OnCancelled;
            EnemyStatus.AnyRooted -= OnRooted;
            if (_chargeHits != null) _chargeHits.HitWithoutRoot -= OnRooted;
        }

        void OnCancelled(Vector2 at) => FrameFx.Spawn(Fx.PlatypusAttackCancel, at);
        void OnRooted(Vector2 at) => FrameFx.Spawn(Fx.RhinoBindRocks, at, scaleMultiplier: 1.6f, speed: 0.7f);
    }
}
