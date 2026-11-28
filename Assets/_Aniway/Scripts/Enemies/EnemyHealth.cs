using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    /// <summary>적의 HP. 플레이어 공격은 IDamageable로 이 컴포넌트를 때린다. 상태 효과 피해(화상·중독·넉백 벽 충돌)는 LoseHp로 직접 뺀다.
    /// 수치는 EnemyBrain이 가진 EnemyData에서 읽는다(한 곳에만 둔다). 최대 HP에는 난이도 HP 배율을 곱한다.
    /// 쓰러짐(HP 0)과 정화 완료는 같은 순서로 끝난다(D5): 몸 충돌을 바로 끄고 → 알림을 보내고 → 0.3초 흐려지며 사라진다.</summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        const float LeaveFadeSeconds = 0.3f;   // 쓰러짐·정화 뒤 흐려지며 사라지는 시간(D5 — 모든 적 공통)

        [Tooltip("피해를 받을 때(HP 바·피격 연출 연결용). 상태 효과 피해에도 불린다")]
        public UnityEvent OnDamaged;
        [Tooltip("HP가 0이 될 때(처치 → 음식 지급 연결용)")]
        public UnityEvent OnDied;
        [Tooltip("정화가 끝날 때(정화 담당이 Purify를 부른다 → 정화 보상 연결용)")]
        public UnityEvent OnPurified;

        /// <summary>HP가 줄 때마다 보내는 알림(얼마나·어떻게 깎였나, 깎인 뒤 HP). HP 바·피해 숫자 같은 표시는 이것만 듣는다(관찰자 패턴) —
        /// 이 컴포넌트는 누가 듣는지 모르므로, 표시를 진짜 UI로 바꿔도 적 코드는 그대로다.</summary>
        public event System.Action<EnemyDamageReport> DamageReported;
        internal static event System.Action<EnemyDamageReport> AnyDamageReported;
        // 처치·정화의 공통 종료 신호입니다. 음식은 이 신호를 듣고 별도로 떨어집니다.
        public static event System.Action<EnemyHealth, bool> Resolved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEvents()
        {
            Resolved = null;
            AnyResolved = null;
            AnyDamageReported = null;
        }

        internal static event System.Action<EnemyHealth, bool> AnyResolved;

        /// <summary>쓰러지지 않고 치워질 때(보스가 쓰러지며 부하를 한꺼번에 지울 때)의 알림. 연출만 듣는다 — 처치·음식 알림은 보내지 않는다.</summary>
        public event System.Action Removed;

        /// <summary>쓰러짐 처리 없이 지운다: 살아 있었으면 Removed만 알리고 바로 없앤다(OnDied·음식 없음).
        /// 이미 쓰러져 흐려지는 중이면 알리지 않는다(파괴 연출이 두 번 나오지 않게).</summary>
        public void RemoveQuietly()
        {
            if (IsAlive) Removed?.Invoke();
            Destroy(gameObject);
        }

        IEnemyBody _brain;
        MonoBehaviour _purificationOwner;
        float _purificationSpeed = 1f;
        Collider2D _body;
        float _guardMultiplier = 1f;   // 막기(껍질) 중 직접 피해에 곱하는 값
        float _guardUntil;             // 막기가 끝나는 시각
        bool _leaving;                 // 쓰러짐·정화로 사라지는 중
        bool _weakenedOnce;            // 약해지는 순간(D17)을 이미 지났나

        public int Hp { get; private set; }
        internal RoomWaves WaveRoom { get; set; }
        /// <summary>켜져 있으면 피해를 받지 않는다(보스의 등장·전환·영구 기절).</summary>
        public bool Invulnerable { get; set; }
        /// <summary>HP가 이 아래로는 내려가지 않는다. 보스가 35% 전환 지점에 쓰고, 평소에는 0이다.</summary>
        public int HpFloor { get; set; }
        /// <summary>최대 HP = 데이터 HP × 난이도 HP 배율(반올림, 1스테이지 1.0). 보스는 곱하지 않는다.</summary>
        public int MaxHp => Mathf.Max(1, Mathf.RoundToInt(_brain.Data.MaxHp * HpMultiplier));
        /// <summary>싸우는 중인가. 쓰러지거나 정화되기 시작하면 false — 더는 맞지도, 정화되지도 않는다.</summary>
        public bool IsAlive => Hp > 0 && !_leaving;
        /// <summary>현재 HP가 데이터의 약해짐 비율 미만인가. 잡몹 정화와 보스의 첫 전환에 쓴다.</summary>
        public bool IsWeakened => IsAlive && Hp < MaxHp * _brain.Data.WeakenRatio;
        public Vector2 Position => transform.position;
        public bool CanBePurified => isActiveAndEnabled && _brain.isActiveAndEnabled && !_brain.IsBoss &&
            _body != null && _body.enabled && IsWeakened;
        public float PurificationSpeed => _purificationOwner != null ? _purificationSpeed : 1f;

        public Vector2 ClosestBodyPoint(Vector2 point) => _body.ClosestPoint(point);

        public bool TryBeginPurification(MonoBehaviour owner, float speedMultiplier)
        {
            if (owner == null || _purificationOwner != null || !CanBePurified) return false;
            _purificationOwner = owner;
            _purificationSpeed = Mathf.Clamp01(speedMultiplier);
            return true;
        }

        public void EndPurification(MonoBehaviour owner)
        {
            if (_purificationOwner == owner) _purificationOwner = null;
        }
        internal bool CanGuard
        {
            get
            {
                if (!IsAlive) return false;
                float threshold = MaxHp * _brain.Data.WeakenRatio;
                // 소수점 오차 때문에 정확히 35%인 정수 HP에서 막기가 남지 않게 합니다.
                return Hp > threshold && !Mathf.Approximately(Hp, threshold);
            }
        }

        /// <summary>껍질 같은 막기 중인가. 지속시간이 끝나거나 HP가 약화 기준에 닿으면 풀린다.</summary>
        public bool IsGuarding => Time.time < _guardUntil;

        float HpMultiplier => (_brain is EnemyBrain enemy && !enemy.IsBoss && enemy.Difficulty != null
            ? enemy.Difficulty.HpMultiplier : 1f) * EliteEnemy.HpMultiplierOf(this);   // 엘리트면 스테이지 배율 × 엘리트 배율

        // 웨이브가 프리팹을 꺼낸 직후, 전투나 피해 알림 전에만 부릅니다.
        internal void RefreshSpawnHp() => Hp = MaxHp;

        void Awake()
        {
            _brain = GetComponent<IEnemyBody>();
            _body = GetComponent<Collider2D>();
            Hp = MaxHp;
        }

        /// <summary>seconds 동안 직접 받는 피해(TakeDamage)에 multiplier를 곱한다. 0.2면 80% 감소(거북이 껍질).
        /// 상태 효과 피해(화상·중독·넉백 벽 충돌)처럼 받는 쪽이 HP에서 직접 빼는 피해(LoseHp)는 줄지 않는다(팀 기준 5.4).</summary>
        internal bool TryGuard(float multiplier, float seconds)
        {
            if (!CanGuard) return false;
            _guardMultiplier = multiplier;
            _guardUntil = Time.time + seconds;
            return true;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive || Invulnerable) return false;
            // 막기 중이면 피해를 줄인다(반올림). 예: 10 × 0.2 = 2
            bool guarded = IsGuarding;
            float multiplier = PlayerSatiety.DamageMultiplierFrom(info.Source) * (guarded ? _guardMultiplier : 1f);
            int amount = multiplier == 1f ? info.Amount : Mathf.RoundToInt(info.Amount * multiplier);
            ApplyDirectDamage(ApplyBossDefense(amount), info.AttackName, guarded);
            if (info.IsBasicAttack && amount > 0 && IsAlive && _brain is BossBrain boss)
                boss.Status.ApplyBasicAttackStagger();
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ApplyDeveloperDamage(int amount)
        {
            if (IsAlive && !Invulnerable && amount > 0) ApplyDirectDamage(amount, "개발자 모드", false);
        }
#endif

        private void ApplyDirectDamage(int amount, string attackName, bool guarded)
        {
            int before = Hp;
            Hp = Mathf.Max(HpFloor, Hp - amount);
            // 맞기만 해서는 하던 행동이 그대로다(밀리지도 끊기지도 않는다). 끊는 것은 처음 약해지는 순간의 비틀거림뿐(AfterHpChange)
            AfterHpChange(new EnemyDamageReport
            {
                Amount = Mathf.Max(0, before - Hp),
                AttackName = attackName,
                Type = guarded ? EnemyDamageReport.Kind.Guarded : EnemyDamageReport.Kind.Direct,
            });
        }

        // 정수 HP에서는 감소한 피해를 올림해, 1 피해도 격앙 중에 들어갑니다.
        private int ApplyBossDefense(int amount)
        {
            if (amount <= 0 || _brain is not BossBrain boss) return amount;
            float reduction = boss.EnragedDamageReduction;
            return reduction > 0f ? Mathf.CeilToInt(amount * (1f - reduction)) : amount;
        }

        /// <summary>상태 효과 피해(EnemyStatus가 부른다 — 화상·중독·넉백 벽 충돌). 받는 쪽이 HP에서 직접 빼므로 껍질로 줄지 않는다(팀 기준 5.4).
        /// keepOne이면 HP를 1 아래로 내리지 않는다(중독 — 약해짐과 상관없이, SFR-008). cause는 알림에 실을 효과. 실제로 깎인 양을 돌려준다.</summary>
        public int LoseHp(int amount, bool keepOne, StatusEffect cause)
        {
            if (!IsAlive || Invulnerable || amount <= 0) return 0;
            int before = Hp;
            Hp = Mathf.Max(Mathf.Max(keepOne ? 1 : 0, HpFloor), Hp - ApplyBossDefense(amount));
            int lost = before - Hp;
            if (lost > 0) AfterHpChange(new EnemyDamageReport { Amount = lost, Type = EnemyDamageReport.Kind.Status, Cause = cause });
            return lost;
        }

        internal void Restore(int amount)
        {
            if (IsAlive && amount > 0)
                Hp += Mathf.Clamp(MaxHp - Hp, 0, amount);
        }

        /// <summary>HP를 최대의 비율로 맞춘다(개발자 모드·시험 키). 0이 되지는 않는다.</summary>
        public void SetHpRatio(float ratio)
        {
            if (!IsAlive) return;
            int before = Hp;
            Hp = Mathf.Clamp(Mathf.RoundToInt(MaxHp * ratio), 1, MaxHp);
            AfterHpChange(new EnemyDamageReport { Amount = Mathf.Max(0, before - Hp), Type = EnemyDamageReport.Kind.Direct });
        }

        /// <summary>정화 완료. 잡몹은 약해졌을 때, 보스는 기둥 정화로 영구 기절했을 때 사라지고 OnPurified를 보낸다.</summary>
        public bool Purify()
        {
            if (!IsAlive) return false;
            bool canFinish = _brain is BossBrain boss ? boss.IsPermanentlyStunned : IsWeakened;
            if (!canFinish) return false;
            Leave(OnPurified, true);
            return true;
        }

        // HP가 줄어든 뒤의 공통 처리: 알림(깎인 뒤 HP를 채워서) → 0이면 쓰러짐(D5) → 처음 약해지는 순간이면 비틀거림(D17, 잡몹만)
        void AfterHpChange(EnemyDamageReport report)
        {
            report.Enemy = this;
            report.Hp = Hp;
            report.MaxHp = MaxHp;
            report.Weakened = IsWeakened;
            if (_brain is EnemyBrain enemy && !CanGuard)
            {
                _guardUntil = 0f;
                enemy.CancelShellAttack();
            }
            DamageReported?.Invoke(report);
            AnyDamageReported?.Invoke(report);
            OnDamaged.Invoke();
            if (Hp == 0)
            {
                Leave(OnDied, false);
                return;
            }
            if (_weakenedOnce || !IsWeakened) return;
            _weakenedOnce = true;
            if (!_brain.Data.IsBoss) _brain.Stun(_brain.Data.WeakenStaggerSeconds, EnemyBrain.StunReason.WeakenStagger);   // 비틀거림 = 행동 정지(하던 공격 취소)
        }

        // 쓰러짐·정화의 공통 마무리(D5): 행동 정지 + 몸 충돌 끄기 → 알림 → 흐려지며 사라짐
        void Leave(UnityEvent notice, bool purified)
        {
            if (_leaving) return;
            _leaving = true;
            _purificationOwner = null;
            _brain.OnDied();
            AnyResolved?.Invoke(this, purified);
            if (_brain.Data.DropsFood) Resolved?.Invoke(this, purified);   // 음식은 이 신호 한 번에 1개 떨어진다
            notice.Invoke();
            StartCoroutine(FadeOut());
        }

        // 몸의 그림들을 LeaveFadeSeconds 동안 투명하게 만든 뒤 오브젝트를 지운다
        IEnumerator FadeOut()
        {
            var sprites = GetComponentsInChildren<SpriteRenderer>();
            float start = Time.time;
            while (Time.time < start + LeaveFadeSeconds)
            {
                float alpha = 1f - (Time.time - start) / LeaveFadeSeconds;
                for (int i = 0; i < sprites.Length; i++)
                {
                    var c = sprites[i].color;
                    c.a = alpha;
                    sprites[i].color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
