using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험 화면: 적 머리 위의 임시 HP 바와 떠오르는 피해 숫자. 진짜 UI는 디자인 담당이 만든다.
    /// 적 코드는 이 표시를 모른다. 이 표시가 EnemyHealth의 피해 알림(DamageReported)을 '듣기'만 한다(관찰자 패턴) →
    /// 진짜 HP 바로 바꿀 때 이 파일만 바꾸면 되고 적 코드는 그대로다.
    /// HP 바: 35% 자리에 흰 눈금, 그 밑으로 내려가면 '정화 가능' 색(명세서 SFR-032).
    /// 피해 숫자: 직접 피해 = 흰색 · 껍질로 줄어든 피해 = '2 (껍질)' · 상태 효과 피해 = 효과 이름 + 그 효과 색(화상·중독·벽 충돌).</summary>
    public class EnemyHpBars : MonoBehaviour
    {
        [Tooltip("화상·중독 숫자 색을 몸 색과 같게 쓰려고 상태 효과 규칙에서 읽는다")]
        [SerializeField] StatusRules _rules;
        [Header("HP 바 (초기값)")]
        [SerializeField] Texture2D _frame, _fill;
        [SerializeField] Vector2 _barSize = new Vector2(1.2f, 0.14f);          // m
        [SerializeField] float _barAboveHead = 0.25f;                            // 머리 꼭대기에서 바 가운데까지(m)
        [SerializeField] Color _barColor = new Color(0.9f, 0.3f, 0.3f);
        [SerializeField] Color _purifiableColor = new Color(0.4f, 0.95f, 1f);   // 35% 미만 = 정화 가능
        [Header("피해 숫자 (초기값)")]
        [SerializeField] int _fontSize = 26;                                     // 1080p 기준 픽셀
        [SerializeField] float _numberSeconds = 0.9f;                            // 보이는 시간
        [SerializeField] float _numberRise = 0.8f;                               // 그동안 떠오르는 높이(m)
        [SerializeField] float _numberSpread = 0.3f;                             // 겹치지 않게 좌우로 흩는 폭(m)
        [SerializeField] Color _guardedColor = new Color(0.6f, 0.8f, 1f);        // 껍질로 줄어든 직접 피해
        [SerializeField] Color _wallHitColor = new Color(1f, 0.45f, 0.45f);      // 넉백 벽 충돌

        // 지켜보는 적 하나: 피해 알림을 듣기 시작한 적과, 마지막 알림으로 정한 바의 길이·색
        class Watched
        {
            public EnemyBrain Brain;
            public EnemyHealth Health;
            public float Ratio = 1f;      // 남은 HP 비율(처음엔 가득)
            public bool Weakened;
        }

        // 떠오르는 피해 숫자 하나. 맞은 적이 먼저 사라져도 끝까지 보이게 적을 가리키지 않는다
        struct Popup
        {
            public Vector2 At;            // 생긴 자리(월드)
            public string Text;
            public Color Color;
            public float Born;
        }

        readonly List<Watched> _watched = new List<Watched>();
        readonly List<Popup> _popups = new List<Popup>();

        // 잡몹은 머리 위 HP 바를, 보스를 포함한 적은 공통 피해 숫자를 표시합니다.
        void OnEnable() => EnemyHealth.AnyDamageReported += OnDamageReported;

        // 싸움에서 빠진 적은 목록에서 빼고, 새로 나타난 잡몹의 HP 바를 추가합니다.
        void Update()
        {
            _watched.RemoveAll(w => w.Brain == null || !EnemyBrain.All.Contains(w.Brain));
            foreach (var brain in EnemyBrain.All)
            {
                if (brain == null || brain.gameObject.scene != gameObject.scene || Find(brain) != null) continue;
                var health = brain.GetComponent<EnemyHealth>();
                if (health == null || !health.IsAlive) continue;
                _watched.Add(new Watched { Brain = brain, Health = health,
                    Ratio = (float)health.Hp / health.MaxHp, Weakened = health.IsWeakened });
            }
            _popups.RemoveAll(p => Time.time - p.Born > _numberSeconds);
        }

        void OnDisable()
        {
            EnemyHealth.AnyDamageReported -= OnDamageReported;
            _watched.Clear();
            _popups.Clear();
        }

        // 피해 알림을 받으면: 바의 길이·색을 바꾸고, 머리 위에 숫자를 띄운다
        void OnDamageReported(EnemyDamageReport report)
        {
            if (report.Enemy.gameObject.scene != gameObject.scene) return;
            foreach (var w in _watched)
            {
                if (w.Health != report.Enemy) continue;
                w.Ratio = (float)report.Hp / report.MaxHp;
                w.Weakened = report.Weakened;
            }
            if (report.Amount <= 0) return;
            Vector2 at = report.Enemy.Position + new Vector2(Random.Range(-_numberSpread, _numberSpread), DebugGui.HeadHeight(report.Enemy));
            _popups.Add(new Popup { At = at, Text = NumberText(report), Color = NumberColor(report), Born = Time.time });
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || DebugGui.Hidden) return;
            var cam = Camera.main;
            if (cam == null) return;
            float ppm = DebugGui.PixelsPerMeter(cam);
            foreach (var w in _watched)
                if (w.Brain != null) DrawBar(cam, ppm, w);
            foreach (var p in _popups) DrawPopup(cam, p);
        }

        // 바탕(검정) → 남은 HP(빨강, 35% 미만이면 정화 가능 색) → 35% 눈금(흰 선) 순서로 겹쳐 그린다
        void DrawBar(Camera cam, float ppm, Watched w)
        {
            Vector2 center = DebugGui.ToGui(cam, w.Brain.Position + Vector2.up * (DebugGui.HeadHeight(w.Brain) + _barAboveHead));
            Vector2 size = _barSize * ppm;
            var full = new Rect(center - size * 0.5f, size);
            if (_frame != null && _fill != null)
            {
                float width = full.width / .825f;
                float height = width * _frame.height / _frame.width;
                GUI.DrawTexture(new Rect(full.x - width * .089f, center.y - height * .5f, width, height), _frame);
                full.height = height * .556f;
                full.y = center.y - full.height * .5f + height * .003f;
                float ratio = Mathf.Clamp01(w.Ratio);
                Rect fill = new Rect(full.x, full.y, full.width * ratio, full.height);
                if (ratio > 0f)
                {
                    Color previous = GUI.color;
                    GUI.color = w.Weakened ? _purifiableColor : _barColor;
                    GUI.DrawTextureWithTexCoords(fill, _fill, new Rect(0f, 0f, ratio, 1f), true);
                    GUI.color = previous;
                }
            }
            else
            {
                DebugGui.Box(full, new Color(0f, 0f, 0f, 0.65f));
                Rect fill = full;
                fill.width *= Mathf.Clamp01(w.Ratio);
                DebugGui.Box(fill, w.Weakened ? _purifiableColor : _barColor);
            }

            float k = DebugGui.Scale;
            float notchX = full.x + full.width * w.Brain.Data.WeakenRatio;
            DebugGui.Box(new Rect(notchX - 1.5f * k, full.y - 4f * k, 3f * k, full.height + 8f * k), Color.white);
            if (w.Weakened)
            {
                string tag = DebugGui.English ? "purifiable" : "정화 가능";
                DebugGui.Text(new Rect(full.xMax + 6f * k, full.y - 12f * k, 300f * k, full.height + 24f * k), tag, _purifiableColor, 16, TextAnchor.MiddleLeft);
            }
        }

        // 시간이 지날수록 위로 떠오르고(0 → _numberRise), 끝으로 갈수록 빨리 흐려진다(투명도 1 − t²)
        void DrawPopup(Camera cam, Popup p)
        {
            float t = Mathf.Clamp01((Time.time - p.Born) / _numberSeconds);
            Color c = p.Color;
            c.a = 1f - t * t;
            DebugGui.TextAt(DebugGui.ToGui(cam, p.At + Vector2.up * (_numberRise * t)), p.Text, c, _fontSize);
        }

        Watched Find(EnemyBrain brain)
        {
            foreach (var w in _watched)
                if (w.Brain == brain) return w;
            return null;
        }

        static string NumberText(EnemyDamageReport r)
        {
            switch (r.Type)
            {
                case EnemyDamageReport.Kind.Guarded: return DebugGui.English ? $"{r.Amount} (shell)" : $"{r.Amount} (껍질)";
                case EnemyDamageReport.Kind.Status: return $"{CauseName(r.Cause)} {r.Amount}";
                default: return r.Amount.ToString();
            }
        }

        static string CauseName(StatusEffect cause)
        {
            bool en = DebugGui.English;
            switch (cause)
            {
                case StatusEffect.Burn: return en ? "burn" : "화상";
                case StatusEffect.Poison: return en ? "poison" : "중독";
                case StatusEffect.Knockback: return en ? "wall hit" : "벽 충돌";
                default: return cause.ToString();
            }
        }

        Color NumberColor(EnemyDamageReport r)
        {
            if (r.Type == EnemyDamageReport.Kind.Direct) return Color.white;
            if (r.Type == EnemyDamageReport.Kind.Guarded) return _guardedColor;
            if (_rules != null && r.Cause == StatusEffect.Burn) return _rules.BurnColor;
            if (_rules != null && r.Cause == StatusEffect.Poison) return _rules.PoisonColor;
            return _wallHitColor;
        }
    }
}
