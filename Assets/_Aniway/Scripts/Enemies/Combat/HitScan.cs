using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>공격 범위 안의 대상을 찾는다. 모든 적 공격이 이 세 함수만 쓴다.
    /// 원리: Physics2D로 '원 안의 콜라이더'를 먼저 모으고, 부채꼴·직사각형은 그 뒤에 각도·상자 검사로 거른다.</summary>
    public static class HitScan
    {
        // 매번 배열을 새로 만들지 않으려고 재사용한다 (한 번에 32개까지)
        static readonly Collider2D[] _buffer = new Collider2D[32];

        /// <summary>원: center에서 radius 안.</summary>
        public static void Circle(Vector2 center, float radius, LayerMask layers, List<IDamageable> result)
        {
            result.Clear();
            int n = Physics2D.OverlapCircle(center, radius, Filter(layers), _buffer);
            for (int i = 0; i < n; i++) Add(_buffer[i], result);
        }

        /// <summary>부채꼴: 원 안이면서, dir 방향에서 ±halfAngle(도) 안.
        /// 각도 검사는 Vector2.Angle = 두 벡터 사이 각(내적으로 계산)이다.</summary>
        public static void Sector(Vector2 center, Vector2 dir, float radius, float halfAngle, LayerMask layers, List<IDamageable> result)
        {
            result.Clear();
            int n = Physics2D.OverlapCircle(center, radius, Filter(layers), _buffer);
            for (int i = 0; i < n; i++)
            {
                Vector2 to = (Vector2)_buffer[i].bounds.center - center;
                if (to.sqrMagnitude > 0.0001f && Vector2.Angle(dir, to) > halfAngle) continue; // 각도 밖
                Add(_buffer[i], result);
            }
        }

        /// <summary>직사각형: start에서 dir 방향으로 length만큼, 폭 width.</summary>
        public static void Box(Vector2 start, Vector2 dir, float length, float width, LayerMask layers, List<IDamageable> result)
        {
            result.Clear();
            Vector2 center = start + dir.normalized * (length * 0.5f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            int n = Physics2D.OverlapBox(center, new Vector2(length, width), angle, Filter(layers), _buffer);
            for (int i = 0; i < n; i++) Add(_buffer[i], result);
        }

        static ContactFilter2D Filter(LayerMask layers)
        {
            var f = new ContactFilter2D();
            f.SetLayerMask(layers);
            f.useTriggers = true; // 허트박스(피격 판정)는 트리거 콜라이더로 두는 것이 보통이라 포함한다
            return f;
        }

        // 콜라이더 → 그 몸의 IDamageable. 한 몸에 콜라이더가 여러 개여도 1번만 넣는다
        static void Add(Collider2D c, List<IDamageable> result)
        {
            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || result.Contains(target)) return;
            result.Add(target);
        }
    }
}
