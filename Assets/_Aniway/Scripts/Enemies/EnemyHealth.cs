using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    /// <summary>적의 HP. 플레이어 공격은 IDamageable로 이 컴포넌트를 때린다.
    /// 수치는 EnemyBrain이 가진 EnemyData에서 읽는다(한 곳에만 둔다).
    /// 쓰러짐(HP 0)과 정화 완료는 같은 순서로 끝난다(D5): 몸 충돌을 바로 끄고 → 알림을 보내고 → 0.3초 흐려지며 사라진다.</summary>
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        const float LeaveFadeSeconds = 0.3f;   // 쓰러짐·정화 뒤 흐려지며 사라지는 시간(D5 — 모든 적 공통)

        [Tooltip("피해를 받을 때(HP 바·피격 연출 연결용)")]
        public UnityEvent OnDamaged;
        [Tooltip("HP가 0이 될 때(처치 → 음식 지급 연결용)")]
        public UnityEvent OnDied;
        [Tooltip("정화가 끝날 때(정화 담당이 Purify를 부른다 → 정화 보상 연결용)")]
        public UnityEvent OnPurified;

        EnemyBrain _brain;
        float _guardMultiplier = 1f;   // 막기(껍질) 중 직접 피해에 곱하는 값
        float _guardUntil;             // 막기가 끝나는 시각
        bool _leaving;                 // 쓰러짐·정화로 사라지는 중

        public int Hp { get; private set; }
        public int MaxHp => _brain.Data.MaxHp;
        /// <summary>싸우는 중인가. 쓰러지거나 정화되기 시작하면 false — 더는 맞지도, 정화되지도 않는다.</summary>
        public bool IsAlive => Hp > 0 && !_leaving;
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
            // 맞아도 하던 행동은 그대로다(밀리지도 끊기지도 않는다). HP가 0이면 쓰러진다
            if (Hp == 0) Leave(OnDied);
            return true;
        }

        /// <summary>정화 완료(정화 담당이 부른다). 약해진 적만 된다. 쓰러짐과 같은 순서로 사라지고, 알림만 OnPurified다.</summary>
        public bool Purify()
        {
            if (!IsWeakened) return false;
            Leave(OnPurified);
            return true;
        }

        // 쓰러짐·정화의 공통 마무리(D5): 행동 정지 + 몸 충돌 끄기 → 알림 → 흐려지며 사라짐
        void Leave(UnityEvent notice)
        {
            _leaving = true;
            _brain.OnDied();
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
