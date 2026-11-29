using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AniWay
{
    public sealed class MotionEffectGallery : MonoBehaviour
    {
        [Serializable]
        private sealed class Actor
        {
            public string Id;
            public string DisplayName;
            public int Category;
            public Element Element;
            public AnimationClip[] Clips;
            public Sprite StandIn;
            public BossFxData BossFx;
        }

        [SerializeField] private Actor[] _actors;
        [SerializeField] private GameObject _playerPrefab;
        private static readonly string[] Categories = { "플레이어", "잡몹", "보스" };
        private static readonly string[] Groups = { "기본 모션", "공격 모션", "고유 스킬", "포식 스킬", "이펙트" };
        private static readonly Vector2 StageCenter = new Vector2(0.8f, 0f);
        private readonly List<FrameFx> _playingFx = new List<FrameFx>();
        private Actor _actor;
        private AnimationClip _idleClip;
        private Animator _animator;
        private SpriteRenderer _body;
        private Camera _camera;
        private PlayableGraph _graph;
        private Material _enemyTint;
        private Transform _effectAnchor;
        private AnimationClipPlayable _clipPlayable;
        private AnimationClip _currentClip;
        private float _clipStartedAt;
        private float _effectsEndAt;
        private GameObject _livePlayer;
        private Vector2? _skillTarget;
        private Vector2 _castExtent;
        private bool _sequenceOwnsLoop;
        private AnimalFxData _fx;
        private HitFxData _hitFx;
        private BossAttackFxData _researcher;
        private BossWildlifeFxData _wildlife;
        private Font _font;
        private Vector2 _scroll;
        private int _category, _group;
        private string _nowPlaying;

        private void Start()
        {
            _fx = AnimalFxData.Load();
            _hitFx = HitFxData.Load();
            _enemyTint = Resources.Load<Material>("EnemyAttackFx");
            _researcher = BossAttackFxData.Load();
            _wildlife = Resources.Load<BossWildlifeFxData>(BossWildlifeFxData.ResourceName);
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 18);

            _camera = new GameObject("Preview Camera").AddComponent<Camera>();
            _camera.tag = "MainCamera";
            _camera.transform.SetParent(transform);
            _camera.transform.position = new Vector3(StageCenter.x, StageCenter.y, -10f);
            _camera.orthographic = true;
            _camera.orthographicSize = 4.2f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(27, 31, 41, 255);

            var body = new GameObject("Preview Actor");
            body.transform.SetParent(transform);
            _body = body.AddComponent<SpriteRenderer>();
            _animator = body.AddComponent<Animator>();
            _animator.fireEvents = false;

            _effectAnchor = new GameObject("Effect Anchor").transform;
            _effectAnchor.SetParent(transform);
            Select(_actors[0]);
        }

        private static string NativeSkill(string id) => id switch
        {
            "Fox" => "FoxLeap",
            "Rhino" => "RhinoCharge",
            "Turtle" => "TurtleShield",
            "Platypus" => "PlatypusPulse",
            "Roadrunner" => "WindGather",
            "Cobra" => "CobraShot",
            _ => "",
        };

        private static string SkillLabel(string id) => id switch
        {
            "FoxLeap" => "여우 · 도약",
            "RhinoCharge" => "코뿔소 · 돌진",
            "TurtleShield" => "거북이 · 보호막",
            "PlatypusPulse" => "오리너구리 · 전기 펄스",
            "WindGather" => "큰길달리기새 · 바람 모으기",
            "CobraShot" => "코브라 · 독니 발사",
            _ => id,
        };

        private static string MotionName(AnimationClip clip) => clip.name.Substring(clip.name.LastIndexOf('_') + 1);
        private static bool IsSkill(string name) => name.StartsWith("Skill", StringComparison.Ordinal);
        private static bool IsAttack(string name) => name.Contains("Attack");
        private static string MotionLabel(string name) => name switch
        {
            "Idle" => "대기",
            "Walk" => "걷기",
            "Dash" => "대시",
            "Attack" => "기본 공격",
            "MoveAttack" => "이동 공격",
            "AttackFinisher" => "마무리 공격",
            "MoveFinisherAttack" => "이동 마무리 공격",
            _ => name.Replace("Idle", "대기 ").Replace("Walk", "걷기 ")
                .Replace("Front", "정면").Replace("Back", "후면").Replace("Left", "왼쪽").Replace("Right", "오른쪽"),
        };

        private void Select(Actor actor)
        {
            CancelPreview();
            _actor = actor;
            _group = 0;
            _scroll = Vector2.zero;
            _idleClip = Array.Find(actor.Clips, clip => clip != null &&
                (MotionName(clip) == "Idle" || MotionName(clip) == "IdleFront"));
            _body.sprite = actor.StandIn;
            _body.transform.localScale = ActorScale;
            _body.transform.position = Vector3.zero;
            _body.color = actor.BossFx != null ? actor.BossFx.BodyColor : Color.white;
            PlayClip(_idleClip);
            _nowPlaying = "대기";
        }

        private void PlayClip(AnimationClip clip)
        {
            if (_graph.IsValid()) _graph.Destroy();
            _currentClip = clip;
            _clipStartedAt = Time.time;
            if (clip == null) return;
            _graph = PlayableGraph.Create("Motion preview");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _clipPlayable = AnimationClipPlayable.Create(_graph, clip);
            _clipPlayable.SetApplyFootIK(false);
            var output = AnimationPlayableOutput.Create(_graph, "Sprite motion", _animator);
            output.SetSourcePlayable(_clipPlayable);
            _graph.Play();
            _graph.Evaluate(0f);
        }

        private void Update()
        {
            if (_currentClip == null || !_graph.IsValid()) return;
            float elapsed = Time.time - _clipStartedAt;
            float length = Mathf.Max(0.001f, _currentClip.length);
            _clipPlayable.SetTime(_sequenceOwnsLoop ? Mathf.Min(elapsed, length - 0.0001f) : Mathf.Repeat(elapsed, length));
            _graph.Evaluate(0f);
        }

        private void CancelPreview()
        {
            StopAllCoroutines();
            foreach (FrameFx effect in _playingFx)
                if (effect != null) effect.Stop();
            _playingFx.Clear();
            _effectsEndAt = 0f;
            _skillTarget = null;
            _castExtent = Vector2.zero;
            _sequenceOwnsLoop = false;
            if (_livePlayer != null)
            {
                _livePlayer.SetActive(false);
                AnimalFxFeedback.WatchGalleryPlayer(null);
                Destroy(_livePlayer);
                _livePlayer = null;
                _body.enabled = true;
            }
            if (_body != null) _body.transform.localScale = ActorScale;
        }

        private Vector3 ActorScale => Vector3.one * (_actor != null && _actor.Category == 2 ? 1.5f : 2f);

        private IEnumerator ShowHit()
        {
            SpriteFlash.On(_body, _hitFx.FlashMaterial)?.Flash(_hitFx.FlashColor, _hitFx.FlashSeconds);
            _body.transform.localScale = Vector3.Scale(ActorScale, _hitFx.Squash);
            yield return new WaitForSeconds(_hitFx.SquashSeconds);
            _body.transform.localScale = ActorScale;
        }

        private void Show(FxSlot slot, Vector2 at, float duration = 0.8f, Transform follow = null)
        {
            Material material = _actor.Category == 1 ? _enemyTint : null;
            FrameFx effect = FrameFx.Spawn(slot, at, follow: follow, duration: duration,
                materialOverride: material, holdLastFrame: follow != null);
            if (effect == null) return;
            _playingFx.Add(effect);
            _effectsEndAt = Mathf.Max(_effectsEndAt, Time.time + duration);
        }

        private void Begin(string label, AnimationClip clip, Func<IEnumerator> sequence)
        {
            CancelPreview();
            _body.transform.position = Vector3.zero;
            _nowPlaying = label;
            AnimationClip actualClip = clip ?? _idleClip;
            PlayClip(actualClip);
            if (sequence != null)
            {
                _sequenceOwnsLoop = true;
                StartCoroutine(RepeatSequence(actualClip, sequence));
            }
        }

        private IEnumerator RepeatSequence(AnimationClip clip, Func<IEnumerator> sequence)
        {
            while (true)
            {
                _playingFx.Clear();
                _body.transform.position = Vector3.zero;
                _clipStartedAt = Time.time;
                yield return sequence();
                float until = Mathf.Max(_clipStartedAt + (clip != null ? clip.length : 0.7f), _effectsEndAt);
                while (Time.time < until) yield return null;
                yield return new WaitForSeconds(0.15f);
            }
        }

        private void BeginLiveSkill(string skill)
        {
            CancelPreview();
            PlayClip(null);
            _nowPlaying = SkillLabel(skill);
            _livePlayer = Instantiate(_playerPrefab, Vector3.zero, Quaternion.identity);
            _livePlayer.GetComponent<PlayerInputReader>().GalleryControlled = true;
            _body.enabled = false;
            StartCoroutine(RepeatLiveSkill(skill));
        }

        private IEnumerator RepeatLiveSkill(string id)
        {
            // Let the prefab initialize its input, animator, and skill components first.
            yield return null;
            var party = _livePlayer.GetComponent<PlayerPartyController>();
            var donor = Array.Find(_actors, actor => actor.Category == 0 && NativeSkill(actor.Id) == id);
            if (donor == null || !party.ConfigureGalleryParty(_actor.Id, donor.Id, out var skill))
            {
                _nowPlaying += " · 플레이어 설정 실패";
                yield break;
            }

            var skills = _livePlayer.GetComponent<PlayerSkillController>();
            var aim = _livePlayer.GetComponent<PlayerAim>();
            var movement = _livePlayer.GetComponent<PlayerMovement>();
            var body = _livePlayer.GetComponent<Rigidbody2D>();
            var venom = _livePlayer.GetComponent<CobraProjectilePool>();
            var shieldBurst = _livePlayer.GetComponent<TurtleShieldBurst>();
            AnimalFxFeedback.WatchGalleryPlayer(party);
            if (!skills.SelectSkill(skill))
            {
                _nowPlaying += " · 스킬 선택 실패";
                yield break;
            }

            while (true)
            {
                while (!_skillTarget.HasValue) yield return null;
                body.position = Vector2.zero;
                body.transform.position = Vector3.zero;
                body.linearVelocity = Vector2.zero;
                aim.SetGalleryTarget(_skillTarget.Value);
                float range = skill switch
                {
                    CobraShotSkill cobra => cobra.Data.Range,
                    RhinoChargeSkill rhino => rhino.Data.Distance,
                    FoxLeapSkill fox => Mathf.Min(_skillTarget.Value.magnitude, fox.Data.MaxDistance),
                    WindGatherSkill wind => wind.Data.CenterDistance,
                    _ => 0f,
                };
                _castExtent = aim.AimDirection * range;
                skills.RearmGallerySkill();
                if (!skills.TryUseSelectedSkill())
                {
                    _skillTarget = null;
                    continue;
                }

                // Allow delayed casts, active movement, projectiles, and shield expiry to finish.
                yield return new WaitForSeconds(0.55f);
                while (skill.IsBusy || movement.IsPerformingAction ||
                       (venom != null && venom.ActiveCount != 0) ||
                       (shieldBurst != null && shieldBurst.PendingCount != 0))
                    yield return null;
                yield return new WaitForSeconds(0.35f);
            }
        }

        private IEnumerator Travel(FxSlot slot, Vector2 start, Vector2 end, float duration,
            bool moveBody = false)
        {
            Transform anchor = moveBody ? _body.transform : _effectAnchor;
            anchor.position = start;
            if (!moveBody) Show(slot, start, duration, anchor);
            int trail = -1;
            float from = Time.time;
            while (Time.time - from < duration)
            {
                float progress = (Time.time - from) / duration;
                anchor.position = Vector2.Lerp(start, end, progress);
                if (moveBody && Mathf.FloorToInt(progress * 4f) > trail)
                {
                    trail = Mathf.FloorToInt(progress * 4f);
                    Show(slot, anchor.position, 0.36f);
                }
                yield return null;
            }
            anchor.position = end;
        }

        private (FxSlot flight, FxSlot impact) BasicAttackSlots(string motion)
        {
            if (_fx == null) return (null, null);
            return _actor.Id switch
            {
                "Fox" => (null, _fx.FoxSlash),
                "Rhino" => (null, _fx.RhinoSlash),
                "Turtle" => (_fx.TurtleBasicAttack, _fx.TurtleEnemyHit),
                "Cobra" => (_fx.CobraBasicFlight, _actor.Category == 1 ? _fx.CobraFangImpact : null),
                "Platypus" => (_fx.PlatypusFlight, _fx.PlatypusImpact),
                "Roadrunner" => (null, motion.Contains("Finisher") ? _fx.WindFinisher : _fx.WindThrust),
                _ => (null, null),
            };
        }

        private IEnumerator BasicAttack(string motion)
        {
            yield return new WaitForSeconds(0.12f);
            var (flight, impact) = BasicAttackSlots(motion);
            Vector2 target = Vector2.right * (flight?.Prefab != null ? 2.6f : 0.95f);
            if (flight?.Prefab != null) yield return Travel(flight, Vector2.zero, target, 0.35f);
            Show(impact, target);
        }

        private void EffectButton(string label, FxSlot slot)
        {
            if (slot?.Prefab == null) return;
            if (GUILayout.Button(label, GUILayout.Height(27)))
                Begin(label, null, () => ShowEffects(slot));
        }

        private IEnumerator ShowEffects(params FxSlot[] slots)
        {
            foreach (FxSlot slot in slots)
            {
                if (slot?.Prefab == null) continue;
                float duration = Mathf.Max(0.72f, slot.Prefab.Duration);
                Show(slot, new Vector2(1.25f, 0f), duration);
                yield return new WaitForSeconds(duration);
            }
        }

        private void SequenceButton(string label, params FxSlot[] slots)
        {
            if (!Array.Exists(slots, slot => slot?.Prefab != null)) return;
            if (GUILayout.Button(label, GUILayout.Height(30)))
                Begin(label, _idleClip, () => ShowEffects(slots));
        }

        private void BossAttacks()
        {
            if (_actor.Id == "Researcher" && _researcher != null)
            {
                SequenceButton("주사기 투척", _researcher.SyringeFlight, _researcher.SyringeHit);
                SequenceButton("탄막 장치", _researcher.BarrageCore, _researcher.BarrageBullet);
                SequenceButton("가스 투척", _researcher.GasCanFlight, _researcher.GasCanBurst,
                    _researcher.GasAreaSpread, _researcher.GasAreaFade);
            }
            if (_wildlife == null) return;
            if (_actor.Id == "Crocodile")
            {
                SequenceButton("진흙 덩어리", _wildlife.MudFlight, _wildlife.MudPuddle, _wildlife.MudBurst);
                SequenceButton("매복", _wildlife.AmbushDive, _wildlife.AmbushTravel, _wildlife.AmbushEmerge);
                SequenceButton("물기", _wildlife.BiteHit);
                SequenceButton("데스롤", _wildlife.DeathRoll, _wildlife.Binding);
                SequenceButton("꼬리 휩쓸기", _wildlife.TailSwipe);
            }
            else if (_actor.Id == "Scorpion")
            {
                SequenceButton("독 웅덩이", _wildlife.PoisonPuddle);
                SequenceButton("모래 잠복 / 분출", _wildlife.SandBurst, _wildlife.SandSting);
                SequenceButton("침묵", _wildlife.SilenceFan, _wildlife.SilenceIcon);
                SequenceButton("독침", _wildlife.VenomCharge, _wildlife.HomingSting, _wildlife.ChargedSting, _wildlife.PoisonSplash);
            }
        }

        private void EnemyAttackButton(string label, FxSlot flight, FxSlot impact, bool charge = false)
        {
            if (!GUILayout.Button(label, GUILayout.Height(30))) return;
            AnimationClip attack = Array.Find(_actor.Clips, clip => MotionName(clip) ==
                (charge ? "MoveAttack" : "Attack"));
            Begin(label, attack, () => EnemyAttack(flight, impact, charge));
        }

        private IEnumerator EnemyAttack(FxSlot flight, FxSlot impact, bool charge)
        {
            yield return new WaitForSeconds(0.12f);
            Vector2 target = Vector2.right * 2.3f;
            if (flight != null) yield return Travel(flight, Vector2.zero, target, 0.4f, moveBody: charge);
            Show(impact, target);
        }

        private void EnemySpecials()
        {
            if (_fx == null) return;
            switch (_actor.Id)
            {
                case "Fox":
                    EnemyAttackButton("불꽃 도약", null, _fx.FoxLanding);
                    break;
                case "Rhino":
                    EnemyAttackButton("뿔 돌진", _fx.RhinoChargeTrail, _fx.RhinoSlash, true);
                    break;
                case "Turtle":
                    EnemyAttackButton("물방울 투척", _fx.TurtleBasicAttack, _fx.TurtleEnemyHit);
                    break;
                case "Roadrunner":
                    EnemyAttackButton("질풍 돌진", _fx.WindTrail, _fx.WindThrust, true);
                    break;
                case "Platypus":
                    EnemyAttackButton("방전", null, _fx.PlatypusImpact);
                    EnemyAttackButton("확산 사격", _fx.PlatypusFlight, _fx.PlatypusImpact);
                    break;
                case "Cobra":
                    EnemyAttackButton("독니 발사", _fx.CobraBasicFlight, _fx.CobraFangImpact);
                    break;
                case "Drone":
                    EnemyAttackButton("레이저", null, _fx.WindThrust);
                    break;
            }
        }

        private void Effects()
        {
            if (_hitFx != null && GUILayout.Button("피격", GUILayout.Height(27)))
                Begin("피격", null, ShowHit);
            if (_actor.Category == 2)
            {
                BossAttacks();
                BossFxData boss = _actor.BossFx;
                if (boss == null) return;
                BurstButton("약화", boss.RingSprite, boss.WeakenColor, boss.WeakenRingRadius);
                BurstButton("기절", boss.StarSprite, boss.StarColor, boss.StunRingRadius);
                BurstButton("정화 기둥", boss.RingSprite, boss.PillarAppearColor, boss.PillarRingRadius);
                BurstButton("정화 완료", boss.RingSprite, boss.CleanColor, boss.FinishRingRadius);
                BurstButton("처치", boss.DiscSprite, boss.KilledColor, boss.FinishRingRadius);
                return;
            }
            if (_fx == null) return;
            var (flight, impact) = BasicAttackSlots("Attack");
            EffectButton("기본 공격 · 발사", flight);
            EffectButton("기본 공격 · 타격", impact);
            if (_actor.Category == 0)
            {
                FxSlot swap = _actor.Id switch
                {
                    "Fox" => _fx.FoxLanding,
                    "Rhino" => _fx.RhinoSlam,
                    "Cobra" => _fx.CobraFangImpact,
                    "Turtle" => _fx.TurtlePassiveRipple,
                    "Roadrunner" => _fx.WindImpact,
                    "Platypus" => _fx.PlatypusDetectionWave,
                    _ => null,
                };
                EffectButton("교대 공격", swap);
            }
            if (_actor.Category == 0)
                foreach (var clip in _actor.Clips)
                {
                    string name = MotionName(clip);
                    if (!IsSkill(name)) continue;
                    string id = name.Substring(5);
                    if (GUILayout.Button(SkillLabel(id), GUILayout.Height(27)))
                        BeginLiveSkill(id);
                }

            switch (_actor.Id)
            {
                case "Fox":
                    EffectButton("여우불 · 준비", _fx.FoxFireReady);
                    EffectButton("여우불 · 발사", _fx.FoxFireFlight);
                    EffectButton("여우불 · 명중", _fx.FoxFireHit);
                    break;
                case "Rhino":
                    EffectButton("탄성", _fx.RhinoElastic);
                    EffectButton("속박", _fx.RhinoBindRocks);
                    break;
                case "Turtle":
                    EffectButton("보호막 피격", _fx.TurtleShieldHit);
                    EffectButton("물결", _fx.TurtlePassiveRipple);
                    break;
                case "Cobra":
                    EffectButton("독 중첩", _fx.CobraVenomStacks);
                    EffectButton("지속 독 피해", _fx.CobraPoisonDot);
                    break;
                case "Platypus":
                    EffectButton("공격 취소", _fx.PlatypusAttackCancel);
                    EffectButton("기절", _fx.PlatypusParalysis);
                    EffectButton("약점 감지", _fx.PlatypusWeaknessSense);
                    break;
                case "Roadrunner":
                    EffectButton("마무리", _fx.WindFinisher);
                    EffectButton("바람 잔상", _fx.WindTrail);
                    EffectButton("바람 타격", _fx.WindHit);
                    break;
                case "Drone":
                    EffectButton("드론 등장", _fx.DroneSpawn);
                    EffectButton("드론 이동", _fx.DroneMove);
                    EffectButton("드론 파괴", _fx.DroneDestroy);
                    break;
            }
        }

        private void BurstButton(string label, Sprite sprite, Color color, float radius)
        {
            if (sprite == null || !GUILayout.Button(label, GUILayout.Height(27))) return;
            Begin(label, null, () => Burst(sprite, color, radius));
        }

        private IEnumerator Burst(Sprite sprite, Color color, float radius)
        {
            FxBurst.Spawn(sprite, Vector2.zero, color, radius, 0.65f);
            yield return new WaitForSeconds(0.65f);
        }

        private void OnGUI()
        {
            if (_actor == null) return;
            Font originalFont = GUI.skin.font;
            if (_font != null) GUI.skin.font = _font;
            float sidebar = Mathf.Clamp(Screen.width * 0.32f, 290f, 420f);
            _camera.rect = new Rect(sidebar / Screen.width, 0f, 1f - sidebar / Screen.width, 1f);
            float previewAspect = Mathf.Max(0.2f, (Screen.width - sidebar) / Screen.height);
            Vector2 center = _castExtent == Vector2.zero ? StageCenter : _castExtent * 0.5f;
            _camera.transform.position = new Vector3(center.x, center.y, -10f);
            float halfWidth = Mathf.Max(6f, Mathf.Abs(_castExtent.x) * 0.5f + 3f);
            float halfHeight = Mathf.Max(5.3f, Mathf.Abs(_castExtent.y) * 0.5f + 3f);
            _camera.orthographicSize = Mathf.Max(halfHeight, halfWidth / previewAspect);
            GUILayout.BeginArea(new Rect(0f, 0f, sidebar, Screen.height), GUI.skin.box);
            GUILayout.Label("AniWay 모션 / 이펙트", new GUIStyle(GUI.skin.label) { fontSize = 21 });
            GUILayout.BeginHorizontal();
            for (int index = 0; index < Categories.Length; index++)
            {
                if (!GUILayout.Toggle(_category == index, Categories[index], GUI.skin.button, GUILayout.Height(32)) || _category == index)
                    continue;
                _category = index;
                Select(Array.Find(_actors, actor => actor.Category == index));
            }
            GUILayout.EndHorizontal();
            int column = 0;
            GUILayout.BeginHorizontal();
            foreach (Actor actor in _actors)
            {
                if (actor.Category != _category) continue;
                if (column == 2)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    column = 0;
                }
                if (GUILayout.Toggle(_actor == actor, actor.DisplayName, GUI.skin.button,
                    GUILayout.Width((sidebar - 20f) * 0.5f), GUILayout.Height(27)) && actor != _actor)
                    Select(actor);
                column++;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            for (int i = 0; i < Groups.Length; i++)
            {
                if (_category != 0 && (i == 2 || i == 3)) continue;
                if (GUILayout.Toggle(_group == i, Groups[i], GUI.skin.button, GUILayout.Height(25)) && _group != i)
                {
                    _group = i;
                    _scroll = Vector2.zero;
                }
            }

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_group == 4) Effects();
            else MotionButtons();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(sidebar + 16f, 14f, Mathf.Max(1f, Screen.width - sidebar - 30f), 67f));
            GUILayout.Label(_actor.DisplayName + "   /   " + _nowPlaying, new GUIStyle(GUI.skin.label) { fontSize = 20 });
            GUILayout.Label(_livePlayer == null
                ? "선택한 모션을 반복 재생합니다."
                : "프리뷰에서 클릭한 위치로 스킬을 반복 시전합니다.");
            GUILayout.EndArea();

            Event pointer = Event.current;
            if (_livePlayer != null && pointer.type == EventType.MouseDown &&
                (pointer.button == 0 || pointer.button == 1) && pointer.mousePosition.x >= sidebar)
            {
                Vector2 screen = new Vector2(pointer.mousePosition.x, Screen.height - pointer.mousePosition.y);
                _skillTarget = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
                pointer.Use();
            }
            GUI.skin.font = originalFont;
        }

        private void MotionButtons()
        {
            if (_group == 1 && _category == 2) BossAttacks();
            if (_group == 1 && _category == 1) EnemySpecials();
            if (_actor.Clips.Length == 0 && _group == 0) GUILayout.Label("연결된 모션 클립 없음 · 기본 스프라이트");
            foreach (AnimationClip clip in _actor.Clips)
            {
                if (clip == null) continue;
                string motion = MotionName(clip);
                string skill = IsSkill(motion) ? motion.Substring(5) : null;
                bool inherited = skill != null && skill != NativeSkill(_actor.Id);
                int group = skill != null ? (inherited ? 3 : 2) : (IsAttack(motion) ? 1 : 0);
                if (group != _group) continue;
                string label = skill != null ? SkillLabel(skill) : MotionLabel(motion);
                if (!GUILayout.Button(label, GUILayout.Height(30))) continue;
                if (skill != null) BeginLiveSkill(skill);
                else Begin(label, clip, IsAttack(motion) ? () => BasicAttack(motion) : null);
            }
        }

        private void OnDestroy()
        {
            CancelPreview();
            if (_graph.IsValid()) _graph.Destroy();
            if (_font != null) Destroy(_font);
        }
    }
}
