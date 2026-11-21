using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>가스 장판: 정한 시간 동안 남아서, 위에 있는 대상에게 중독을 건다. 중독을 못 받는 대상에게는 대체 피해를 준다.
    /// 받을 수 있는지는 IStatusReceiver가 있는지로 본다 → 플레이어가 중독을 받게 되면 코드를 안 고쳐도 중독이 걸린다.</summary>
    public class GasZone : MonoBehaviour
    {
        static readonly List<IDamageable> _hits = new List<IDamageable>();

        BossGasPattern _pattern;
        LayerMask _targetLayers;
        GameObject _source;
        float _until, _nextPoison, _nextFallback;
        bool _running;

        /// <summary>장판이 깔림 / 제 시간이 다 되어 끝남(보스가 치워서 지워질 때는 알리지 않는다). 연출만 듣는다(장판 그림).</summary>
        internal static event System.Action<GasZone> AnyStarted, AnyEnded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AnyStarted = null; AnyEnded = null; }

        internal float Radius => _pattern != null ? _pattern.ZoneRadius : 0f;

        public void Play(BossGasPattern pattern, LayerMask targetLayers, GameObject source)
        {
            _pattern = pattern;
            _targetLayers = targetLayers;
            _source = source;
            _until = Time.time + pattern.ZoneSeconds;
            _running = true;
            transform.localScale = Vector3.one * (pattern.ZoneRadius * 2f);   // 그림은 지름 1m 기준
            GroundHazards.Add(transform, pattern.ZoneRadius);                 // 끼임 구조가 적을 이 위로 옮기지 않게
            AnyStarted?.Invoke(this);
        }

        void OnDestroy() => GroundHazards.Remove(transform);

        void Update()
        {
            if (!_running) return;
            if (Time.time >= _until)
            {
                AnyEnded?.Invoke(this);
                Destroy(gameObject);
                return;
            }
            HitScan.Circle(transform.position, _pattern.ZoneRadius, _targetLayers, _hits);
            foreach (IDamageable target in _hits) Touch(target);
        }

        void Touch(IDamageable target)
        {
            var receiver = target is Component component ? component.GetComponentInParent<IStatusReceiver>() : null;
            if (receiver != null)
            {
                if (Time.time < _nextPoison) return;
                _nextPoison = Time.time + _pattern.PoisonInterval;
                receiver.ApplyStatus(new StatusRequest { Effect = StatusEffect.Poison, PoisonStacks = _pattern.PoisonStacks, Source = _source });
                return;
            }
            if (Time.time < _nextFallback) return;
            _nextFallback = Time.time + _pattern.FallbackInterval;
            var damage = new DamageInfo { Amount = _pattern.FallbackDamage, Element = Element.Poison, AttackName = _pattern.PatternName, Source = _source };
            // 가스 안에서 시간마다 받는 피해는 틱이다 → 플레이어의 정화를 끊지 않는다
            if (target is PlayerHealth player) player.TakeTickDamage(damage);
            else target.TakeDamage(damage);
        }
    }
}
