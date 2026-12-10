using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>시험 화면: 적 머리 위에 상태 머신의 지금 상태를 글자로 보여 준다. F8 또는 개발자 창(F11)의 버튼으로 켜고 끈다(Play마다 꺼진 채 시작 — 영상·시연에 켜진 채 나가지 않게. Mac은 fn+F8).
    /// 예: 추격 → 예고 · 돌진 → 공격 · 돌진 → 멈춤(벽 박힘) → 추격. 적의 상태를 읽기만 하고 아무것도 바꾸지 않는다.</summary>
    public class EnemyStateLabels : MonoBehaviour
    {
        // EnemyBrain.State 순서(스폰·추격·예고·공격·회복·멈춤·쓰러짐)대로 글자와 색
        static readonly string[] Korean = { "스폰", "추격", "예고", "공격", "회복", "멈춤", "쓰러짐" };
        static readonly string[] English = { "Spawn", "Chase", "Telegraph", "Attack", "Recover", "Stunned", "Dead" };
        static readonly Color[] Colors =
        {
            new Color(0.75f, 0.75f, 0.75f),   // 스폰: 회색
            Color.white,                      // 추격
            new Color(1f, 0.9f, 0.3f),        // 예고: 노랑(조심)
            new Color(1f, 0.4f, 0.35f),       // 공격: 빨강
            new Color(0.5f, 0.9f, 1f),        // 회복: 하늘색(빈틈 — 때릴 때)
            new Color(1f, 0.6f, 0.2f),        // 멈춤: 주황
            new Color(0.75f, 0.75f, 0.75f),   // 쓰러짐
        };
        // EnemyBrain.StunReason 순서(마비·약해짐 비틀거림·보스 경직·벽 박힘)
        static readonly string[] ReasonKorean = { "마비", "비틀거림", "경직", "벽 박힘" };
        static readonly string[] ReasonEnglish = { "paralyzed", "staggered", "boss stagger", "hit wall" };

        [Tooltip("글자 크기(1080p 기준 픽셀)")]
        [SerializeField] int _fontSize = 20;
        [Tooltip("머리 꼭대기에서 글자까지(m). HP 바보다 위")]
        [SerializeField] float _aboveHead = 0.65f;

        /// <summary>머리 위 상태 글자를 보이나. 한 판 동안은 씬을 다시 불러도(다시 하기) 기억한다.</summary>
        public static bool Showing { get; set; }

        // 도메인 리로드를 끈 설정에서도 Play를 새로 시작하면 꺼짐으로
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShowing() => Showing = false;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f8Key.wasPressedThisFrame) Showing = !Showing;
        }

        void OnGUI()
        {
            if (!Showing || Event.current.type != EventType.Repaint) return;
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var brain in EnemyBrain.All)
            {
                Vector2 at = EnemyHpBars.BarAnchor(brain) + Vector2.up * (DebugGui.HeadHeight(brain) + _aboveHead);   // 그림과 같은 보간된 위치
                DebugGui.TextAt(DebugGui.ToGui(cam, at), Describe(brain), Colors[(int)brain.Current], _fontSize);
            }
        }

        // 상태 이름에 덧붙인다: 예고·공격이면 어떤 공격인지, 멈춤이면 왜 멈췄는지
        static string Describe(EnemyBrain brain)
        {
            int state = (int)brain.Current;
            bool stunned = brain.Current == EnemyBrain.State.Stunned;
            int reason = (int)brain.LastStunReason;
            if (DebugGui.English) return stunned ? $"{English[state]} ({ReasonEnglish[reason]})" : English[state];   // 공격 이름은 한글 데이터라 뺀다
            if (stunned) return $"{Korean[state]}({ReasonKorean[reason]})";
            bool attacking = brain.Current == EnemyBrain.State.Telegraph || brain.Current == EnemyBrain.State.Attack;
            return attacking ? $"{Korean[state]} · {brain.CurrentAttackName}" : Korean[state];
        }
    }
}
