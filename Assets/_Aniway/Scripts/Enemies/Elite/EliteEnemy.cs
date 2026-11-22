using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>엘리트 잡몹 표시. 웨이브(또는 개발자 창)가 나온 적에 실행 중에 붙인다 — 프리팹·공격 데이터 에셋은 그대로다.
    /// 강화는 공격 데이터가 값을 읽을 때 '이 적이 엘리트면 이 값'으로 바꿔 준다(아래 읽기 도우미) → 같은 에셋을 쓰는 일반 적은 안 바뀐다.
    /// 적은 다시 쓰지 않고 매번 새로 만들어지므로, 엘리트 상태가 다음 적에 남지 않는다.</summary>
    [DisallowMultipleComponent]
    public sealed class EliteEnemy : MonoBehaviour
    {
        EliteRules _rules;

        public EliteRules Rules => _rules;

        /// <summary>나온 적을 엘리트로: 표시를 붙이고, HP를 엘리트 배율로 다시 채우고, 겉모습(EliteLook)을 바꾼다. 보스는 안 된다.</summary>
        public static EliteEnemy Make(EnemyBrain enemy)
        {
            if (enemy == null || enemy.IsBoss) return null;
            if (enemy.TryGetComponent(out EliteEnemy existing)) return existing;
            var elite = enemy.gameObject.AddComponent<EliteEnemy>();
            elite._rules = EliteRules.Load();
            if (enemy.TryGetComponent(out EnemyHealth health)) health.RefreshSpawnHp();   // HP 배율이 바뀌었으니 가득 다시 채운다
            enemy.gameObject.AddComponent<EliteLook>().Build(enemy, elite._rules);
            return elite;
        }

        static bool Is(Component enemy, out EliteEnemy elite)
        {
            elite = null;
            return enemy != null && enemy.TryGetComponent(out elite);
        }

        // ── 웨이브 ──

        /// <summary>이번 웨이브에서 엘리트가 될 자리 번호들. 시드 난수로 섞어서 앞에서 eliteCount개.
        /// 엘리트가 0마리면 난수를 쓰지 않는다 → 같은 시드의 1스테이지 구성은 예전과 똑같다.</summary>
        internal static List<int> PickSpots(int spotCount, int eliteCount, System.Random rng)
        {
            var spots = new List<int>();
            int count = Mathf.Min(spotCount, eliteCount);
            if (count <= 0) return spots;
            for (int i = 0; i < spotCount; i++) spots.Add(i);
            WaveComposer.Shuffle(spots, rng);
            spots.RemoveRange(count, spots.Count - count);
            return spots;
        }

        /// <summary>엘리트가 나올 자리의 고리를 자홍으로(고리 색만 — 프리팹은 그대로).</summary>
        internal static SpawnRing TintRing(SpawnRing ring)
        {
            if (ring != null && ring.TryGetComponent(out LineRenderer line))
                line.startColor = line.endColor = EliteRules.Load().MarkColor;
            return ring;
        }

        // ── HP·표시 ──

        internal static float HpMultiplierOf(Component enemy) => Is(enemy, out EliteEnemy e) ? e._rules.HpMultiplier : 1f;

        /// <summary>HP 바 크기 배율(엘리트는 그림만큼 크게). 1이면 일반 적.</summary>
        internal static float BarScaleOf(Component enemy) => Is(enemy, out EliteEnemy e) ? e._rules.ArtScale : 1f;

        internal static Color MarkColor => EliteRules.Load().MarkColor;

        // ── 강화: 공격 데이터가 읽을 때 ──

        /// <summary>산탄(2발 이상)의 발 수. 엘리트면 규칙의 발 수.</summary>
        internal static int ShotCount(EnemyBrain owner, ProjectileAttackData attack) =>
            attack.Count > 1 && Is(owner, out EliteEnemy e) ? e._rules.SpreadCount : attack.Count;

        /// <summary>산탄 전체 퍼짐 각도. 엘리트면 규칙의 각도 — 예고 부채꼴도 이 값을 쓴다.</summary>
        internal static float SpreadDegrees(EnemyBrain owner, ProjectileAttackData attack) =>
            attack.Count > 1 && Is(owner, out EliteEnemy e) ? e._rules.SpreadDegrees : attack.SpreadDegrees;

        /// <summary>껍질 끝 파동 반지름. 엘리트면 규칙의 반지름 — 예고 원도 이 값을 쓴다.</summary>
        internal static float ShellWaveRadius(EnemyBrain owner, float radius) =>
            Is(owner, out EliteEnemy e) ? e._rules.ShellWaveRadius : radius;

        /// <summary>엘리트 여우 착지: 착지 원(예고한 원과 같은 자리·크기)에 장판.</summary>
        internal static void LeaveZone(EnemyBrain owner, EnemyAttackData attack, Vector2 center, float radius)
        {
            if (Is(owner, out EliteEnemy e)) EliteGroundZone.Circle(owner, attack, e._rules, center, radius);
        }

        /// <summary>엘리트 코브라 독 뿜기: 때린 직사각형(예고한 직사각형과 같은 자리·크기)에 장판.</summary>
        internal static void LeaveZone(EnemyBrain owner, EnemyAttackData attack, Vector2 start, Vector2 dir, float length, float width)
        {
            if (Is(owner, out EliteEnemy e)) EliteGroundZone.Box(owner, attack, e._rules, start, dir, length, width);
        }

        /// <summary>돌진 2연속: 엘리트 돌진이 끝났을 때 한 번 더 할지. 두 번째 예고 시간을 돌려준다.
        /// 안 하는 때: 벽에 박힘(빈틈 그대로) · 속박됨 · 그 순간 사거리 밖이거나 길이 막힘. 마비는 원래 공격 전체를 끊는다.</summary>
        internal static bool ChargesAgain(EnemyBrain owner, EnemyAttackData attack, float since, out float telegraph)
        {
            telegraph = 0f;
            if (!(attack is ChargeAttackData) || !Is(owner, out EliteEnemy e) || owner.Target == null) return false;
            if (owner.WallHitTime >= since) return false;
            if (owner.TryGetComponent(out EnemyStatus status) && status.IsRooted) return false;
            Vector2 target = owner.Target.position;
            if (!attack.InRange(Vector2.Distance(owner.Position, target)) || !attack.CanReach(owner, target)) return false;
            telegraph = Mathf.Max(EnemyAttackData.MinTelegraph, e._rules.SecondChargeTelegraph);
            return true;
        }
    }
}
