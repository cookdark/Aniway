using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 연출. 보스의 알림과 상태를 '듣고 읽기만' 해서 도형·글자로 보여 준다(보스 행동은 바꾸지 않는다 — 관찰자).
    /// 35% 순간: 무적 1초 동안 흰 덮개 깜빡임·흔들림·보라 고리·'약해짐!' / 격앙: 몸 뒤 붉은 오라 맥박과 방패 / 기둥 가까이: '[정화 키] 정화' /
    /// 영구 기절: 회색 덮개·도는 별·'기절 [정화 키] 길게 눌러 정화' / 본체 정화 중: 덮개가 하늘색으로 / 정화 완료·처치: 고리·흔들림·글자.
    /// 몸 색 자체는 상태 효과 색(EnemyStatus)이 매 프레임 칠하므로 건드리지 않고, 몸 앞뒤에 따로 둔 그림만 바꾼다. 수치는 BossFxData에 있다.
    /// 덮개는 몸 모양 그대로의 실루엣(SpriteFlash, 재질은 HitFxData)이다. HitFxData가 없을 때만 예전처럼 둥근 원(_overlay)에 칠한다.
    /// 땅속에 숨은 동안(몸 그림이 꺼짐) 덮개도 숨는다 → 덮개만 허공에 보이지 않는다.</summary>
    [RequireComponent(typeof(BossBrain))]
    public class BossFeedback : MonoBehaviour
    {
        [Tooltip("몸 뒤 오라(격앙)")]
        [SerializeField] SpriteRenderer _aura;
        [Tooltip("몸 위 둥근 덮개(번쩍임·기절·정화 진행). 몸 모양 덮개를 쓸 수 없을 때만 쓴다")]
        [SerializeField] SpriteRenderer _overlay;
        [Tooltip("머리 위 별들의 부모(기절)")]
        [SerializeField] Transform _stunMark;
        [Tooltip("안내 글자(기절한 보스 위·가까운 기둥 위)")]
        [SerializeField] TextMeshPro _prompt;

        BossBrain _boss;
        BossPurifyChannel _channel;
        BossFxData _fx;
        SpriteRenderer _defenseBadge;
        SpriteFlash _flash;   // 몸 모양 덮개. 없으면 둥근 원 덮개에 칠한다
        string _key;
        string _stunLabel;
        float _flashUntil;
        bool _finished;

        void Awake()
        {
            _boss = GetComponent<BossBrain>();
            _channel = GetComponent<BossPurifyChannel>();
        }

        void Start()
        {
            _fx = _boss.Settings != null ? _boss.Settings.Fx : null;
            if (_fx == null || _aura == null || _overlay == null || _stunMark == null || _prompt == null)
            {
                Debug.LogWarning($"{name}: 보스 연출 데이터나 부품이 비어 있어 연출을 끈다. 메뉴 AniWay → 연구원 보스 시험 씬 만들기를 누른다", this);
                enabled = false;
                return;
            }
            GetComponent<EnemyStatus>().SetBaseColor(_fx.BodyColor);
            RefreshPurifyKey();
            PlayerKeyBindings.Changed += RefreshPurifyKey;
            _stunLabel = $"<color=#{ColorUtility.ToHtmlStringRGB(_fx.StarColor)}>{_fx.StunText}</color>\n";
            HitFxData hitFx = HitFxData.Load();
            _flash = hitFx != null ? SpriteFlash.On(_boss.BodySprite, hitFx.FlashMaterial) : null;
            if (_flash != null) _overlay.gameObject.SetActive(false);   // 몸 모양 덮개를 쓰면 둥근 원은 늘 꺼 둔다
            _boss.WeakenStarted += OnWeakenStarted;
            _boss.Staggered += OnStaggered;
            _boss.PermanentlyStunned += OnStunned;
            _boss.Killed += OnKilled;
            _boss.Purified += OnPurified;
            HideAll();
        }

        void RefreshPurifyKey() => _key = _fx.PurifyKeyName();

        void OnDestroy()
        {
            PlayerKeyBindings.Changed -= RefreshPurifyKey;
            if (_boss == null) return;
            _boss.WeakenStarted -= OnWeakenStarted;
            _boss.Staggered -= OnStaggered;
            _boss.PermanentlyStunned -= OnStunned;
            _boss.Killed -= OnKilled;
            _boss.Purified -= OnPurified;
        }

        void Update()
        {
            if (_finished) return;
            float now = Time.time;
            UpdateAura(now);
            UpdateOverlay(now);
            UpdateStunMark(now);
            UpdatePrompt();
        }

        void LateUpdate()
        {
            bool show = !_finished && _fx.DefenseBadge != null && _boss.EnragedDamageReduction > 0f
                && !_boss.IsBurrowed && BodyShown;
            if (!show)
            {
                HideDefenseBadge();
                return;
            }

            if (_defenseBadge == null)
            {
                _defenseBadge = new GameObject("BossDefenseBadge").AddComponent<SpriteRenderer>();
                _defenseBadge.transform.SetParent(transform, false);
                _defenseBadge.sprite = _fx.DefenseBadge;
                _defenseBadge.sharedMaterial = _aura.sharedMaterial;
                _defenseBadge.sortingLayerID = _aura.sortingLayerID;
                _defenseBadge.sortingOrder = 22;
                _defenseBadge.transform.localScale = Vector3.one * (0.55f / _fx.DefenseBadge.bounds.size.y);
            }

            // 중독 표시는 왼쪽 위에 오므로 방패는 몸의 오른쪽 위를 따라갑니다.
            SpriteRenderer body = _boss.BodySprite;
            Bounds bounds = body != null ? body.bounds
                : new Bounds(transform.position, Vector3.one * (_boss.Data.BodyRadius * 2f));
            _defenseBadge.transform.position = new Vector3(bounds.max.x + 0.24f, bounds.max.y + 0.12f, transform.position.z);
            _defenseBadge.enabled = true;
        }

        void OnDisable() => HideDefenseBadge();

        void HideDefenseBadge()
        {
            if (_defenseBadge != null) _defenseBadge.enabled = false;
        }

        // 격앙(기절 전)일 때만: 1초에 AuraPulsePerSecond번 커졌다 작아지고, 클 때 진해진다
        void UpdateAura(float now)
        {
            bool on = _boss.IsEnraged && !_boss.IsPermanentlyStunned && !_boss.IsBurrowed;
            _aura.gameObject.SetActive(on);
            if (!on) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2f * _fx.AuraPulsePerSecond);
            _aura.transform.localScale = Vector3.one * Mathf.Lerp(_fx.AuraScaleMin, _fx.AuraScaleMax, pulse);
            Color c = _fx.AuraColor;
            c.a *= Mathf.Lerp(_fx.AuraMinAlpha, 1f, pulse);
            _aura.color = c;
        }

        // 덮개의 우선순위: 35% 무적 깜빡임 → 기절(정화 중이면 하늘색으로) → 없음
        void UpdateOverlay(float now)
        {
            Color c = Color.clear;
            if (now < _flashUntil)
            {
                bool lit = Mathf.FloorToInt((_flashUntil - now) / Mathf.Max(0.01f, _fx.FlashBlinkSeconds)) % 2 == 0;
                if (lit) c = _fx.FlashColor;
            }
            else if (_boss.IsPermanentlyStunned)
            {
                float progress = IsPurifyingBody ? _channel.Progress : 0f;
                c = Color.Lerp(_fx.StunTint, _fx.CleanColor, progress);
            }
            Paint(c);
        }

        // 몸 모양 덮개가 있으면 그쪽에 '계속 칠하는 색'으로 준다 → 그동안은 맞음 번쩍임이 겹치지 않고, 몸 그림이 꺼지면 저절로 숨는다.
        // 둥근 원은 몸 그림과 따로라서, 몸 그림이 꺼졌으면(땅속에 숨음) 여기서 투명하게 한다
        void Paint(Color c)
        {
            if (_flash != null) _flash.SetTint(c);
            else _overlay.color = BodyShown ? c : Color.clear;
        }

        bool BodyShown => _boss.BodySprite == null || _boss.BodySprite.enabled;

        // 기절한 동안 별 StarCount개가 머리 위에서 납작한 원(위에서 비스듬히 본 모양)을 그리며 돈다
        void UpdateStunMark(float now)
        {
            bool on = _boss.IsPermanentlyStunned;
            _stunMark.gameObject.SetActive(on);
            if (!on) return;
            int count = _stunMark.childCount;
            float turn = now * _fx.StarTurnsPerSecond * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / count;
                _stunMark.GetChild(i).localPosition = new Vector3(Mathf.Cos(angle) * _fx.StarOrbitRadius, Mathf.Sin(angle) * _fx.StarOrbitRadius * _fx.StarOrbitFlatten, 0f);
            }
        }

        // 기절한 보스 위에는 늘, 기둥은 플레이어가 정화 거리 안에 왔을 때만 그 기둥 위에 안내를 띄운다
        void UpdatePrompt()
        {
            if (_boss.IsPermanentlyStunned)
            {
                string line = IsPurifyingBody ? Percent(_channel.Progress) : string.Format(_fx.BodyPrompt, _key);
                ShowPrompt(_boss.Position + Vector2.up * (_boss.Data.BodyRadius + _fx.TextHeight), _stunLabel + line);
                return;
            }
            BossPillar pillar = _channel != null ? _channel.PillarInReach : null;
            if (pillar != null)
            {
                string line = _channel.IsChanneling ? Percent(pillar.Progress) : string.Format(_fx.PillarPrompt, _key);
                ShowPrompt((Vector2)pillar.transform.position + Vector2.up * _fx.PillarPromptHeight, line);
                return;
            }
            _prompt.gameObject.SetActive(false);
        }

        bool IsPurifyingBody => _channel != null && _channel.IsChanneling && _boss.IsPermanentlyStunned;

        string Percent(float progress) => string.Format(_fx.PurifyingText, Mathf.FloorToInt(progress * 100f));

        void ShowPrompt(Vector2 at, string text)
        {
            _prompt.gameObject.SetActive(true);
            _prompt.transform.position = at;
            _prompt.text = text;
        }

        // 35% 아래로 내려간 순간(1초 무적 전환이 시작될 때)
        void OnWeakenStarted()
        {
            _flashUntil = Time.time + _boss.Settings.TransitionSeconds;
            ScreenShake.Play(_fx.WeakenShakeSeconds, _fx.WeakenShakeAmplitude);
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, _fx.WeakenColor, _fx.WeakenRingRadius, _fx.RingSeconds);
            FxText.Spawn(_fx, _fx.WeakenText, _boss.Position, _fx.WeakenColor, HeadHeight, transform);
        }

        void OnStaggered() =>
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, new Color(1f, 0.92f, 0.45f), _boss.Data.BodyRadius + 0.7f, 0.4f);

        void OnStunned()
        {
            ScreenShake.Play(_fx.StunShakeSeconds, _fx.StunShakeAmplitude);
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, _fx.StarColor, _fx.StunRingRadius, _fx.RingSeconds);
        }

        void OnPurified() => Finish(_fx.CleanColor, _fx.PurifiedText, _fx.PurifiedShakeSeconds, _fx.PurifiedShakeAmplitude);

        void OnKilled()
        {
            FxBurst.Spawn(_fx.DiscSprite, _boss.Position, _fx.KilledFlashColor, _boss.Data.BodyRadius * _fx.KilledFlashScale, _fx.KilledFlashSeconds);
            Finish(_fx.KilledColor, _fx.KilledText, _fx.KilledShakeSeconds, _fx.KilledShakeAmplitude);
        }

        // 몸은 EnemyHealth가 0.3초 동안 흐리게 지운다. 고리·글자는 따로 떨어진 오브젝트라 그 뒤에도 남는다
        void Finish(Color color, string text, float shakeSeconds, float shakeAmplitude)
        {
            _finished = true;
            Vector2 at = _boss.Position;
            Color solid = color;
            solid.a = 1f;
            for (int i = 0; i < _fx.FinishRingCount; i++)
                FxBurst.Spawn(_fx.RingSprite, at, solid, _fx.FinishRingRadius, _fx.RingSeconds, i * _fx.FinishRingGap);
            ScreenShake.Play(shakeSeconds, shakeAmplitude);
            FxText.Spawn(_fx, text, at, solid, HeadHeight);
            HideAll();
            // 몸이 흐려질 때(EnemyHealth) 켜져 있는 그림은 모두 투명도가 1부터 내려간다 → 투명한 덮개가 검게 보이지 않게 끈다
            _overlay.gameObject.SetActive(false);
        }

        float HeadHeight => _boss.Data.BodyRadius + _fx.PopupHeight;

        void HideAll()
        {
            HideDefenseBadge();
            _aura.gameObject.SetActive(false);
            Paint(Color.clear);
            _stunMark.gameObject.SetActive(false);
            _prompt.gameObject.SetActive(false);
        }
    }
}
