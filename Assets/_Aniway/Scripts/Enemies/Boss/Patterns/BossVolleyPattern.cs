using UnityEngine;

namespace AniWay
{
    /// <summary>주사기 투척: 부채꼴로 여러 발을 쏜다. 예고는 탄이 갈 방향의 선이다.
    /// 가운데 탄의 길이 막혀 있으면 고르지 않는다(잡몹 산탄과 같은 확인).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 부채꼴 투척", fileName = "Pattern_Syringe")]
    public class BossVolleyPattern : BossPatternData
    {
        [Header("탄")]
        public EnemyProjectile ShotPrefab;
        [Min(1)] public int Count = 3;
        [Tooltip("가운데에서 가장 바깥 탄까지의 각도(도)")]
        public float SideAngle = 18f;
        public float ShotSpeed = 11f;
        [Tooltip("탄이 날아가는 거리(m)")]
        public float ShotRange = 18f;
        public int Damage = 8;
        [Tooltip("탄이 나오는 자리 = 몸 가운데에서 이만큼(m) 앞")]
        public float MuzzleOffset = 0.6f;

        [Header("예고 선")]
        public float LineLength = 8f;
        public float LineWidth = 0.2f;

        public override bool CanUse(BossBrain boss)
        {
            if (ShotPrefab == null) return false;
            Vector2 muzzle = Vector2.MoveTowards(boss.Position, boss.TargetPosition, MuzzleOffset);
            return WallCheck.ReachesBody(muzzle, boss.TargetPosition, ShotPrefab.Radius, boss.Data.MoveRules.AttackPathMargin, boss.WallLayers, boss.TargetLayers);
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            cast.Dir = (cast.Aim - boss.Position).normalized;
            for (int i = 0; i < Count && i < boss.Telegraphs.Length; i++)
                boss.Telegraphs[i].ShowLine(boss.Position, MathUtil.Rotate(cast.Dir, AngleOf(i)),
                    LineLength, LineWidth, smoothFill: true);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            ProjectileShot shot = MakeShot(boss, Damage, ShotSpeed, ShotRange);
            for (int i = 0; i < Count; i++)
            {
                Vector2 dir = MathUtil.Rotate(cast.Dir, AngleOf(i));
                ProjectilePool.Get(ShotPrefab).Launch(shot, boss.Position + dir * MuzzleOffset, dir);
            }
        }

        // i번째 탄의 각도: −SideAngle … +SideAngle을 고르게 나눈다
        float AngleOf(int i) => Count <= 1 ? 0f : Mathf.Lerp(-SideAngle, SideAngle, i / (float)(Count - 1));
    }
}
