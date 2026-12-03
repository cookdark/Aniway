using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>시험 화면: 적 머리 위의 임시 HP 바와 떠오르는 피해 숫자. 진짜 UI는 디자인 담당이 만든다.
    /// 적 코드는 이 표시를 모른다. 이 표시가 EnemyHealth의 피해 알림(DamageReported)을 '듣기'만 한다(관찰자 패턴) →
    /// 진짜 HP 바로 바꿀 때 이 파일만 바꾸면 되고 적 코드는 그대로다.
    /// HP 바: 정화 가능한 적은 약해짐 지점에 흰 눈금을 표시하고, 그 아래에서 '정화 가능' 색으로 바뀐다(SFR-032).
    /// 피해 숫자: 직접 피해 = 흰색 · 껍질로 줄어든 피해 = 하늘색 숫자 + 그 아래 작은 '막힘'(0이 돼도) · 상태 효과 피해 = 효과 이름 + 그 효과 색(화상·중독·벽 충돌).
    /// 플레이어가 잃은 HP도 플레이어 머리 위에 빨간 숫자로 띄운다(PlayerHealth.HpDamaged·TickDamaged를 듣는다). 숫자는 생길 때 '톡' 튀고 포물선으로 떠오른다.</summary>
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
        [Header("플레이어")]
        [SerializeField, Range(.01f, 1f)] float _lowHpThreshold = .30f;
        [SerializeField] Color _playerBarColor = new Color(.37f, .92f, .40f);
        [SerializeField] Color _shieldBarColor = new Color(.88f, .94f, 1f);
        [SerializeField] Color _satietyBarColor = new Color(1f, .77f, .19f);
        [SerializeField] Color _rhinoChargeColor = new Color(1f, .48f, .18f);
        [Header("피해 숫자 (초기값)")]
        [SerializeField] int _fontSize = 26;                                     // 1080p 기준 픽셀
        [SerializeField] float _numberSeconds = 0.9f;                            // 보이는 시간
        [SerializeField] float _numberRise = 0.8f;                               // 그동안 떠오르는 높이(m)
        [SerializeField] float _numberSpread = 0.3f;                             // 겹치지 않게 좌우로 흩는 폭(m)
        [SerializeField] Color _guardedColor = new Color(0.6f, 0.8f, 1f);        // 껍질로 줄어든 직접 피해와 그 아래 '막힘'
        [SerializeField] Color _playerHitColor = new Color(1f, 0.35f, 0.3f);     // 플레이어가 잃은 HP
        [Tooltip("생긴 순간 글자 크기 배율 → PopSeconds 동안 1배로 줄어 '톡' 튄다")]
        [SerializeField] float _popScale = 1.5f;
        [SerializeField] float _popSeconds = 0.1f;
        [Tooltip("보이는 동안 옆으로 흘러가는 거리(m). 왼쪽·오른쪽은 숫자마다 무작위")]
        [SerializeField] float _numberDrift = 0.35f;
        [SerializeField] Color _wallHitColor = new Color(1f, 0.45f, 0.45f);      // 넉백 벽 충돌
        [SerializeField] Color _defendedColor = new Color(0.62f, 0.64f, 0.68f);  // 격앙 보스가 줄여 받은 직접 피해(회색)
        [SerializeField] float _defendedScale = 0.75f;                           // 그 숫자의 크기 배율(작게)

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
            public float Side;            // 옆으로 흘러가는 쪽: −1 왼쪽, +1 오른쪽
            public string Note;           // 숫자 아래 작은 글자('막힘'). 없으면 null
            public float Scale;           // 글자 크기 배율(보통 1)
        }

        readonly List<Watched> _watched = new List<Watched>();
        readonly List<Popup> _popups = new List<Popup>();
        // 동물마다 지금까지 본 몸 그림 꼭대기(그림 자체 좌표 — 찌그러짐 연출의 크기 변화는 안 들어감)
        readonly Dictionary<PlayerAnimalData, float> _artTops = new Dictionary<PlayerAnimalData, float>();

        /// <summary>플레이어 HP 바 틀과 위쪽 습성 게이지의 자리(IMGUI 좌표). 안 그렸으면 Rect.zero.
        /// 머리 위 안내 글자(데스롤 교대)가 이 위에 놓인다</summary>
        internal static Rect PlayerBarArea { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPlayerBarArea() => PlayerBarArea = Rect.zero;

        PlayerHealth _player;
        Collider2D _playerBody;
        PlayerShield _playerShield;
        PlayerPartyController _party;
        PlayerSatiety _satiety;
        PlayerTraits _traits;
        RhinoImpactTrait _rhinoImpact;
        Texture2D _warningEdge, _recoveryEdge;
        RawImage _recoveryWash;
        float _recoveryStarted = float.NegativeInfinity;

        // 잡몹은 머리 위 HP 바를, 보스를 포함한 적은 공통 피해 숫자를 표시합니다.
        void OnEnable()
        {
            EnemyHealth.AnyDamageReported += OnDamageReported;
            _player = FindAnyObjectByType<PlayerHealth>();   // 시험 씬에 따라 플레이어가 없을 수 있다(더미)
            if (_player == null) return;
            _playerBody = _player.GetComponent<Collider2D>();
            _playerShield = _player.GetComponent<PlayerShield>();
            _party = _player.GetComponent<PlayerPartyController>();
            _satiety = _player.GetComponent<PlayerSatiety>();
            _traits = _player.GetComponent<PlayerTraits>();
            _rhinoImpact = _player.GetComponent<RhinoImpactTrait>();
            _warningEdge = CreateWarningEdge();
            if (_party != null) _party.HpRestored += OnHpRestored;
            _player.HpDamaged += OnPlayerDamaged;
            _player.TickDamaged += OnPlayerDamaged;   // 틱(중독·가스·장판)도 같은 빨간 숫자로
        }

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
            UpdateRecoveryWash();
        }

        void OnDisable()
        {
            EnemyHealth.AnyDamageReported -= OnDamageReported;
            if (_player != null)
            {
                _player.HpDamaged -= OnPlayerDamaged;
                _player.TickDamaged -= OnPlayerDamaged;
            }
            if (_party != null) _party.HpRestored -= OnHpRestored;
            if (_warningEdge != null) Destroy(_warningEdge);
            if (_recoveryEdge != null) Destroy(_recoveryEdge);
            if (_recoveryWash != null) Destroy(_recoveryWash.transform.parent.gameObject);
            _recoveryEdge = null;
            _recoveryWash = null;
            _recoveryStarted = float.NegativeInfinity;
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
            // 껍질이 줄인 피해는 0이 돼도 띄운다(아래에 '막힘'). 그 밖의 0(개발자 모드에서 HP를 올림)은 띄우지 않는다
            bool guarded = report.Type == EnemyDamageReport.Kind.Guarded;
            if (report.Amount <= 0 && !guarded) return;
            string note = guarded ? (DebugGui.English ? "blocked" : "막힘") : null;
            bool defended = BossDefense.Reduced(report);   // 지속 피해 숫자는 원래 색 그대로
            AddPopup(report.Enemy.Position, DebugGui.HeadHeight(report.Enemy), NumberText(report),
                defended ? _defendedColor : NumberColor(report), note, defended ? _defendedScale : 1f);
        }

        // 플레이어 머리 = 몸 충돌 상자의 위끝(상자가 없으면 0.5m). 동물마다 상자 크기가 달라서 매번 잰다
        void OnPlayerDamaged(int lost)
        {
            Vector2 at = _player.transform.position;
            float head = _playerBody != null ? _playerBody.bounds.max.y - at.y : 0.5f;
            AddPopup(at, head, lost.ToString(), _playerHitColor);
        }

        // 겹치지 않게 좌우로 조금 흩어 놓고, 흘러갈 쪽을 무작위로 고른다
        void AddPopup(Vector2 position, float head, string text, Color color, string note = null, float scale = 1f)
        {
            Vector2 at = position + new Vector2(Random.Range(-_numberSpread, _numberSpread), head);
            _popups.Add(new Popup { At = at, Text = text, Color = color, Born = Time.time, Side = Random.value < 0.5f ? -1f : 1f, Note = note, Scale = scale });
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || DebugGui.Hidden) return;
            var cam = Camera.main;
            if (cam == null) return;
            DrawWarningEdge();
            float ppm = DebugGui.PixelsPerMeter(cam);
            PlayerBarArea = Rect.zero;
            if (_player != null && _player.IsAlive) DrawPlayerBar(cam, ppm);
            foreach (var w in _watched)
                if (w.Brain != null) DrawBar(cam, ppm, w);
            foreach (var p in _popups) DrawPopup(cam, p);
        }

        // 바탕(검정) → 남은 HP(빨강, 35% 미만이면 정화 가능 색) → 35% 눈금(흰 선) 순서로 겹쳐 그린다
        void DrawBar(Camera cam, float ppm, Watched w)
        {
            Vector2 center = DebugGui.ToGui(cam, BarAnchor(w.Brain) + Vector2.up * (DebugGui.HeadHeight(w.Brain) + _barAboveHead));
            float elite = EliteEnemy.BarScaleOf(w.Brain);
            if (!DrawBarFrame(center, _barSize * ppm * elite, out Rect full)) return;
            if (elite > 1f) DebugGui.TextAt(new Vector2(full.center.x, full.center.y - full.height - 9f * DebugGui.Scale), DebugGui.English ? "ELITE" : "엘리트", EliteEnemy.MarkColor, 13);
            DrawFill(full, 0f, w.Ratio, w.Weakened ? _purifiableColor : _barColor);

            float weakenRatio = w.Brain.Data.WeakenRatio;
            if (weakenRatio <= 0f) return;

            float k = DebugGui.Scale;
            float notchX = full.x + full.width * weakenRatio;
            DebugGui.Box(new Rect(notchX - 1.5f * k, full.y - 4f * k, 3f * k, full.height + 8f * k), Color.white);
            if (w.Weakened)
            {
                string tag = DebugGui.English ? "purifiable" : "정화 가능";
                DebugGui.Text(new Rect(full.xMax + 6f * k, full.y - 12f * k, 300f * k, full.height + 24f * k), tag, _purifiableColor, 16, TextAnchor.MiddleLeft);
            }
        }

        // 바 위치는 그리는 시점의 transform(그림·루트)으로만 잡는다. 몸은 보간(Interpolate)이라 그림·카메라는 보간된 transform을 따라가는데,
        // 콜라이더 bounds·Rigidbody2D.position 같은 물리 위치는 물리 한 걸음(초당 50번)씩 앞서 있어 섞으면 바가 흔들린다.
        Vector2 PlayerBarPosition()
        {
            Vector2 at = _player.transform.position;   // Rigidbody2D가 붙은 루트 — 보간된 위치
            PlayerAnimalData animal = _party != null ? _party.CurrentState?.Data : null;
            // 발에서 잰 높이를 쓰면 스프라이트 프레임의 여백과 자세에 체력바가 끌려가지 않습니다.
            if (animal != null && animal.HealthBarHeadHeight > 0f)
                return at + Vector2.up * (animal.HealthBarHeadHeight + _barAboveHead);

            SpriteRenderer bodyArt = _party != null ? _party.BodyRenderer : null;
            float top = bodyArt != null && bodyArt.sprite != null ? SteadyArtTop(animal, bodyArt) : at.y + .5f;
            return new Vector2(at.x, top + _barAboveHead);
        }

        // 적 바의 기준점: x는 루트, y는 몸 그림의 transform(둘 다 보간된 위치). HeadHeight가 그림 위치에서 잰 높이라 y를 그림에 맞춘다.
        // Brain.Position은 Rigidbody2D.position(물리 위치)이라 쓰지 않는다.
        internal static Vector2 BarAnchor(EnemyBrain brain)
        {
            SpriteRenderer art = brain.BodySprite;
            Vector2 root = brain.transform.position;
            return art != null ? new Vector2(root.x, art.transform.position.y) : root;
        }

        // 몸 그림 꼭대기(월드 y). 걷는 그림은 프레임마다 높이가 달라 그대로 쓰면 바가 떨린다
        // → 동물마다 지금까지 본 가장 높은 꼭대기를 기억해 두고 내려가지 않게 쓴다.
        float SteadyArtTop(PlayerAnimalData animal, SpriteRenderer art)
        {
            float local = art.sprite.bounds.max.y;
            if (animal != null)
            {
                if (_artTops.TryGetValue(animal, out float seen) && seen > local) local = seen;
                else _artTops[animal] = local;
            }
            return art.transform.TransformPoint(new Vector3(0f, local, 0f)).y;
        }

        void DrawPlayerBar(Camera cam, float ppm)
        {
            Vector2 center = DebugGui.ToGui(cam, PlayerBarPosition());
            Vector2 size = _barSize * ppm;
            if (!DrawBarFrame(center, size, out Rect full)) return;
            var bar = new Rect(center - size * .5f, size);
            bool hasFrameArt = _frame != null && _fill != null;
            Rect hpFrame = hasFrameArt ? FrameRect(bar, center.y) : bar;
            PlayerBarArea = hpFrame;

            int hp = _player.Hp, maxHp = _player.MaxHp;
            int shield = _playerShield != null ? _playerShield.Total : 0;
            // 보호막이 최대 HP를 넘어도 체력과 보호막을 한 줄에 함께 표시합니다.
            float capacity = Mathf.Max(maxHp, (float)hp + shield);
            DrawFill(full, 0f, hp / capacity, _playerBarColor);
            DrawFill(full, hp / capacity, shield / capacity, _shieldBarColor);

            float border = Mathf.Max(1f, DebugGui.Scale);
            float gap = 2f * border;
            float height = Mathf.Max(4f * border, size.y * .5f);
            if (_rhinoImpact != null && _traits != null && _traits.HasTrait(PlayerTraitKind.RhinoImpact))
            {
                bool ready = _rhinoImpact.IsReady;
                float charge = ready ? 1f : _rhinoImpact.Distance / _traits.Data.ImpactChargeDistance;
                Color color = ready ? Color.Lerp(_rhinoChargeColor, Color.white, .35f) : _rhinoChargeColor;
                var chargeTrack = new Rect(full.x, PlayerBarArea.yMin - gap - height, full.width, height);
                if (DrawPlayerGauge(chargeTrack, border, charge, color))
                {
                    // 데스롤 교대 안내는 충전 게이지까지 피해서 위에 표시합니다.
                    Rect area = PlayerBarArea;
                    area.yMin = chargeTrack.yMin;
                    PlayerBarArea = area;
                }
            }

            if (_satiety == null || !_satiety.isActiveAndEnabled) return;
            float maximumSatiety = _satiety.Maximum;
            if (maximumSatiety <= 0f) return;
            // 체력바 틀 그림의 아래 투명 여백만큼 겹치고, 두 막대의 채움 너비를 맞춥니다.
            float join = hasFrameArt ? hpFrame.height * .08f : 0f;
            float sideBorder = hasFrameArt ? border : 0f;
            var satietyTrack = new Rect(full.x - sideBorder, hpFrame.yMax - join, full.width + 2f * sideBorder, height + join);
            DrawPlayerGauge(satietyTrack, border, _satiety.Current / maximumSatiety, _satietyBarColor);
        }

        bool DrawPlayerGauge(Rect track, float border, float ratio, Color color)
        {
            if (DebugGui.InCoveredArea(track)) return false;
            DebugGui.Box(track, new Color(.095f, .065f, .04f, .93f));
            var fill = new Rect(track.x + border, track.y + border, track.width - 2f * border, track.height - 2f * border);
            DrawFill(fill, 0f, ratio, color);
            return true;
        }

        bool DrawBarFrame(Vector2 center, Vector2 size, out Rect full)
        {
            full = new Rect(center - size * .5f, size);
            bool art = _frame != null && _fill != null;
            Rect frame = art ? FrameRect(full, center.y) : full;
            if (DebugGui.InCoveredArea(frame)) return false;
            if (art)
            {
                GUI.DrawTexture(frame, _frame);
                full.height = frame.height * .556f;
                full.y = center.y - full.height * .5f + frame.height * .003f;
            }
            else DebugGui.Box(full, new Color(0f, 0f, 0f, .65f));
            return true;
        }

        void DrawFill(Rect full, float start, float amount, Color color)
        {
            start = Mathf.Clamp01(start);
            amount = Mathf.Clamp(amount, 0f, 1f - start);
            if (amount <= 0f) return;
            var rect = new Rect(full.x + full.width * start, full.y, full.width * amount, full.height);
            if (_frame == null || _fill == null)
            {
                DebugGui.Box(rect, color);
                return;
            }
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(rect, _fill, new Rect(start, 0f, amount, 1f), true);
            GUI.color = old;
        }

        static Texture2D CreateWarningEdge()
        {
            const int size = 64;
            var edge = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int nearest = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float alpha = Mathf.Clamp01(1f - nearest / 7f);
                edge.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
            edge.Apply(false, true);
            return edge;
        }

        void OnHpRestored(int slot, int previousHp)
        {
            _recoveryStarted = Time.unscaledTime;
            if (_recoveryWash != null) return;

            var overlay = new GameObject("HP Recovery Screen Wash", typeof(RectTransform), typeof(Canvas));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;   // 전투 화면 위, 파티 카드와 메뉴 아래에 그립니다.
            _recoveryEdge = CreateRecoveryEdge();
            _recoveryWash = new GameObject("Mint Glow", typeof(RectTransform)).AddComponent<RawImage>();
            RectTransform rect = _recoveryWash.rectTransform;
            rect.SetParent(overlay.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _recoveryWash.texture = _recoveryEdge;
            _recoveryWash.raycastTarget = false;
            _recoveryWash.enabled = false;
        }

        float RecoveryStrength()
        {
            float age = Time.unscaledTime - _recoveryStarted;
            return Mathf.Clamp01(age / .07f) * (1f - Mathf.SmoothStep(0f, 1f, (age - .07f) / .53f));
        }

        void UpdateRecoveryWash()
        {
            if (_recoveryWash == null) return;
            float heal = RecoveryStrength();
            _recoveryWash.enabled = heal > 0f && !DebugGui.Hidden && _player != null && _player.IsAlive;
            if (_recoveryWash.enabled) _recoveryWash.color = new Color(.46f, 1f, .81f, .43f * heal);
        }

        static Texture2D CreateRecoveryEdge()
        {
            const int size = 64;
            var edge = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                float height = y / (size - 1f);
                float bottom = 1f - Mathf.SmoothStep(0f, 1f, height / .20f);
                for (int x = 0; x < size; x++)
                {
                    float width = x / (size - 1f);
                    float distance = Mathf.Min(width, 1f - width);
                    float side = 1f - Mathf.SmoothStep(0f, 1f, distance / .115f);
                    float alpha = Mathf.Max(.78f * bottom, side * Mathf.Lerp(.45f, .07f, height));
                    edge.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            edge.Apply(false, true);
            return edge;
        }

        void DrawWarningEdge()
        {
            if (_warningEdge == null || _player == null || !_player.IsAlive) return;

            float hpRatio = (float)_player.Hp / _player.MaxHp;
            bool lowHp = _lowHpThreshold > 0f && hpRatio <= _lowHpThreshold;
            bool hungry = _satiety != null && _satiety.isActiveAndEnabled && _satiety.Current <= 0f;
            if (!lowHp && !hungry) return;

            float pulse = .5f + .5f * Mathf.Sin(Time.time * 4.2f);
            float alpha = lowHp ? Mathf.Lerp(.4f, .85f, 1f - hpRatio / _lowHpThreshold) : .30f + .30f * pulse;
            // 경고와 회복 색이 겹치면 경고를 잠시 줄여 회복을 알아보기 쉽게 합니다.
            alpha *= 1f - .75f * RecoveryStrength();
            Color old = GUI.color;
            Color hungerTint = new Color(.87f, .30f, .065f, alpha);
            Color lowHpTint = new Color(.78f, .015f, .035f, alpha);
            GUI.color = lowHp ? Color.Lerp(lowHpTint, hungerTint, hungry ? .35f * pulse : 0f) : hungerTint;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _warningEdge);
            GUI.color = old;
        }

        // 막대 틀 그림의 자리: 틀 안쪽 홈(막대)이 틀 너비의 82.5%이고 왼쪽에서 8.9% 들어가 있다
        Rect FrameRect(Rect bar, float centerY)
        {
            float width = bar.width / .825f;
            float height = width * _frame.height / _frame.width;
            return new Rect(bar.x - width * .089f, centerY - height * .5f, width, height);
        }

        // 톡: 생긴 뒤 _popSeconds 동안 _popScale배에서 1배로 줄어든다.
        // 포물선: 옆으로는 일정하게(_numberDrift × t), 위로는 처음 빠르고 끝에서 느리게(_numberRise × (1 − (1 − t)²)) → 길이 위로 볼록한 곡선이 된다.
        // 끝으로 갈수록 빨리 흐려진다(투명도 1 − t²)
        void DrawPopup(Camera cam, Popup p)
        {
            float age = Time.time - p.Born;
            float t = Mathf.Clamp01(age / _numberSeconds);
            float pop = Mathf.Lerp(_popScale, 1f, Mathf.Clamp01(age / Mathf.Max(0.01f, _popSeconds)));
            float rise = 1f - (1f - t) * (1f - t);
            Vector2 offset = new Vector2(p.Side * _numberDrift * t, _numberRise * rise);
            Color c = p.Color;
            c.a = 1f - t * t;
            Vector2 center = DebugGui.ToGui(cam, p.At + offset);
            int size = Mathf.RoundToInt(_fontSize * pop * p.Scale);
            DebugGui.TextAt(center, p.Text, c, size);
            // 작은 글자는 숫자 바로 아래(IMGUI는 아래로 갈수록 y가 크다), 숫자의 60% 크기
            if (p.Note != null) DebugGui.TextAt(center + Vector2.up * (size * 0.8f * DebugGui.Scale), p.Note, c, Mathf.RoundToInt(size * 0.6f));
        }

        Watched Find(EnemyBrain brain)
        {
            foreach (var w in _watched)
                if (w.Brain == brain) return w;
            return null;
        }

        // 숫자만 보인다: 껍질 피해는 색(하늘색)과 아래 '막힘'으로, 화상·중독은 효과 색으로 구분한다
        // (중독 글자를 붙이면 중독 배지의 중첩 수와 헷갈린다). 벽 충돌만 한 번 맞는 피해라 이름을 붙인다
        static string NumberText(EnemyDamageReport r)
        {
            bool wallHit = r.Type == EnemyDamageReport.Kind.Status && r.Cause == StatusEffect.Knockback;
            return wallHit ? $"{(DebugGui.English ? "wall hit" : "벽 충돌")} {r.Amount}" : r.Amount.ToString();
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
