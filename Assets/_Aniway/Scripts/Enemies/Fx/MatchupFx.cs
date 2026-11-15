using UnityEngine;

namespace AniWay
{
    /// <summary>상성 순간을 글자 대신 그림으로: 예고 중인 잡몹의 공격이 마비로 끊기면 '공격 취소'(오리너구리 그림), 잡몹에 속박이 걸리면 '바위 속박'(코뿔소 그림).
    /// 누가 걸었는지(감지 파동·교대 공격의 약한 마비·대지 돌진·물려받은 스킬)와 상관없이 EnemyStatus의 공용 알림만 듣는다.</summary>
    public sealed class MatchupFx : AnimalFxPart
    {
        protected override void OnWatch(GameObject player)
        {
            EnemyStatus.AnyAttackCancelled += OnCancelled;
            EnemyStatus.AnyRooted += OnRooted;
        }

        protected override void OnUnwatch()
        {
            EnemyStatus.AnyAttackCancelled -= OnCancelled;
            EnemyStatus.AnyRooted -= OnRooted;
        }

        void OnCancelled(Vector2 at) => FrameFx.Spawn(Fx.PlatypusAttackCancel, at);
        void OnRooted(Vector2 at) => FrameFx.Spawn(Fx.RhinoBindRocks, at);
    }
}
