using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    /// <summary>적의 HP. 플레이어 공격은 IDamageable로 이 컴포넌트를 때린다.
    /// 수치는 EnemyBrain이 가진 EnemyData에서 읽는다(한 곳에만 둔다).</summary>
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Tooltip("피해를 받을 때(HP 바·피격 연출 연결용)")]
        public UnityEvent OnDamaged;
        [Tooltip("HP가 0이 될 때(처치 → 음식 지급 연결용)")]
        public UnityEvent OnDied;

        EnemyBrain _brain;
        float _guardMultiplier = 1f;   // 막기(껍질) 중 직접 피해에 곱하는 값
        float _guardUntil;             // 막기가 끝나는 시각

        public int Hp { get; private set; }
        public int MaxHp => _brain.Data.MaxHp;
        public bool IsAlive => Hp > 0;
        /// <summary>약해짐: HP가 최대의 35%(데이터) 미만 → 정화할 수 있다.</summary>
        public bool IsWeakened => IsAlive && Hp < MaxHp * _brain.Data.WeakenRatio;
        public Vector2 Position => transform.position;
        /// <summary>껍질 같은 막기 중인가. 정한 시간이 지나면 저절로 풀린다(마비로 공격이 끊겨도 그 시간까지는 유지).</summary>
        public bool IsGuarding => Time.time < _guardUntil;

        void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            Hp = _brain.Data.MaxHp;
        }

        /// <summary>seconds 동안 직접 받는 피해(TakeDamage)에 multiplier를 곱한다. 0.2면 80% 감소(거북이 껍질).
        /// 중독처럼 받는 쪽이 HP에서 직접 빼는 피해는 TakeDamage를 거치지 않으므로 줄지 않는다(팀 기준 5.4).</summary>
        public void Guard(float multiplier, float seconds)
        {
            _guardMultiplier = multiplier;
            _guardUntil = Time.time + seconds;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return false;
            // 막기 중이면 피해를 줄인다(반올림). 예: 10 × 0.2 = 2
            int amount = IsGuarding ? Mathf.RoundToInt(info.Amount * _guardMultiplier) : info.Amount;
            Hp = Mathf.Max(0, Hp - amount);
            OnDamaged.Invoke();
            // 맞아도 하던 행동은 그대로다(밀리지도 끊기지도 않는다). HP가 0이면 두뇌를 멈춘다
            if (Hp == 0)
            {
                OnDied.Invoke();
                _brain.OnDied();
            }
            return true;
        }
    }
}
