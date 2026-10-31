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

        public int Hp { get; private set; }
        public int MaxHp => _brain.Data.MaxHp;
        public bool IsAlive => Hp > 0;
        /// <summary>약해짐: HP가 최대의 35%(데이터) 미만 → 정화할 수 있다.</summary>
        public bool IsWeakened => IsAlive && Hp < MaxHp * _brain.Data.WeakenRatio;
        public Vector2 Position => transform.position;

        void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            Hp = _brain.Data.MaxHp;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return false;
            Hp = Mathf.Max(0, Hp - info.Amount);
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
