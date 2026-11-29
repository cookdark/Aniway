using UnityEngine;

namespace AniWay
{
    /// <summary>플레이어 쪽 소리: 기본 공격 6종 · 대시 · 교대 · 맞음 · 게임 오버 · 고유 스킬 · 보호막 · 취소(감지 파동)·봉쇄(속박) ·
    /// 작별(포식·귀향)·축복 · 정화(시작·똑딱·끊김) · 음식(줍기·먹기). 알림이 있는 것은 알림을 듣고, 알림이 없는 정화·음식은 매 프레임 상태를 본다.</summary>
    public sealed class PlayerSoundCues : SoundCuePart
    {
        static readonly string[] AnimalIds = { "Fox", "Rhino", "Cobra", "Turtle", "Roadrunner", "Platypus" };

        PlayerTraits _traits;
        PlayerShield _shield;
        TurtleShieldSkill _turtle;
        PlayerFoodPouch _pouch;
        int _food;
        PlayerPurification _purify;
        EnemyHealth _purifyTarget;
        bool _purifying;
        float _nextPulse;

        protected override void OnWatch(GameObject player)
        {
            if (player == null) return;
            HookAttacks(player);
            HookMoves(player);
            HookSkills(player);
            HookShield(player);
            HookFarewell(player);
            _pouch = player.GetComponent<PlayerFoodPouch>();
            _food = _pouch != null ? _pouch.Count : 0;
            _purify = player.GetComponent<PlayerPurification>();
            _purifying = false;
        }

        protected override void OnUnwatch()
        {
            _traits = null;
            _shield = null;
            _turtle = null;
            _pouch = null;
            _purify = null;
            _purifyTarget = null;
        }

        // 파티의 동물마다 그 동물의 기본 공격 부품에 그 동물의 소리를 건다(여우·코뿔소는 같은 근접 부품을 하나씩 따로 가진다)
        void HookAttacks(GameObject player)
        {
            foreach (string id in AnimalIds)
            {
                SoundSlot slot = AttackSlot(id);
                System.Action play = () => Play(slot);
                switch (AnimalFxPart.AttackOf(player, id))
                {
                    case PlayerMeleeAttack melee: melee.AttackPerformed += play; UndoLater(() => melee.AttackPerformed -= play); break;
                    case PlayerRangedAttack ranged: ranged.AttackPerformed += play; UndoLater(() => ranged.AttackPerformed -= play); break;
                    case CobraBasicAttack cobra: cobra.AttackPerformed += play; UndoLater(() => cobra.AttackPerformed -= play); break;
                    case RoadrunnerBasicAttack runner: runner.AttackPerformed += play; UndoLater(() => runner.AttackPerformed -= play); break;
                }
            }
        }

        SoundSlot AttackSlot(string id)
        {
            switch (id)
            {
                case "Fox": return Data.AttackFox;
                case "Rhino": return Data.AttackRhino;
                case "Cobra": return Data.AttackCobra;
                case "Turtle": return Data.AttackTurtle;
                case "Roadrunner": return Data.AttackRoadrunner;
                default: return Data.AttackPlatypus;
            }
        }

        void HookMoves(GameObject player)
        {
            _traits = player.GetComponent<PlayerTraits>();
            var dash = player.GetComponent<PlayerDash>();
            if (dash != null)
            {
                dash.DashStarted += OnDash;
                UndoLater(() => dash.DashStarted -= OnDash);
            }
            var party = player.GetComponent<PlayerPartyController>();
            if (party != null)
            {
                System.Action<int, int, bool> swapped = (from, to, automatic) => Play(Data.Swap);
                System.Action over = () => Play(Data.GameOver);
                party.Swapped += swapped;
                party.GameOver += over;
                UndoLater(() => { party.Swapped -= swapped; party.GameOver -= over; });
            }
            var health = player.GetComponent<PlayerHealth>();
            if (health != null)
            {
                System.Action hurt = () => Play(Data.PlayerHurt);
                health.HitAccepted += hurt;
                UndoLater(() => health.HitAccepted -= hurt);
            }
        }

        // 큰길달리기새 습성(대시 2연속·대시 피해)이 있으면 다른 대시 소리
        void OnDash()
        {
            bool windStep = _traits != null && _traits.HasTrait(PlayerTraitKind.WindStep);
            Play(windStep ? Data.WindStepDash : Data.Dash);
        }

        void HookSkills(GameObject player)
        {
            var leap = player.GetComponent<FoxLeapSkill>();
            if (leap != null)
            {
                System.Action up = () => Play(Data.FoxLeap), down = () => Play(Data.FoxLand);
                leap.LeapStarted += up;
                leap.Landed += down;
                UndoLater(() => { leap.LeapStarted -= up; leap.Landed -= down; });
            }
            var charge = player.GetComponent<RhinoChargeSkill>();
            var skills = player.GetComponent<PlayerSkillController>();
            if (charge != null && skills != null)
            {
                System.Action<PlayerSkillBehaviour> used = skill => { if (skill == charge) Play(Data.RhinoCharge); };
                System.Action slam = () => Play(Data.RhinoSlam);
                skills.SkillUsed += used;
                charge.Slammed += slam;
                UndoLater(() => { skills.SkillUsed -= used; charge.Slammed -= slam; });
            }
            var hits = player.GetComponent<RhinoChargeHits>();
            if (hits != null)
            {
                System.Action<Vector2> bind = at => Play(Data.Bind);
                hits.RootApplied += bind;
                UndoLater(() => hits.RootApplied -= bind);
            }
            var fang = player.GetComponent<CobraShotSkill>();
            if (fang != null)
            {
                System.Action fired = () => Play(Data.CobraFang);
                fang.Fired += fired;
                UndoLater(() => fang.Fired -= fired);
            }
            System.Action<CobraVenomProjectile, bool> venomEnded = (shot, collided) => { if (collided && shot.IsFangShot) Play(Data.CobraPop); };
            CobraVenomProjectile.Ended += venomEnded;
            UndoLater(() => CobraVenomProjectile.Ended -= venomEnded);
            var gather = player.GetComponent<WindGatherSkill>();
            if (gather != null)
            {
                System.Action wind = () => Play(Data.WindGather);
                gather.Performed += wind;
                UndoLater(() => gather.Performed -= wind);
            }
            var pulse = player.GetComponent<PlatypusPulseSkill>();
            if (pulse != null)
            {
                System.Action zap = () => Play(Data.PlatypusZap);
                System.Action<Vector2> cancel = at => Play(Data.Cancel);
                pulse.Performed += zap;
                pulse.AttackCancelled += cancel;
                UndoLater(() => { pulse.Performed -= zap; pulse.AttackCancelled -= cancel; });
            }
        }

        // 거북이 자기보호: 생김 / 맞아서 남음 / 맞아서 깨짐. 음식 넘침 보호막 같은 다른 보호막은 소리를 내지 않는다
        void HookShield(GameObject player)
        {
            _shield = player.GetComponent<PlayerShield>();
            _turtle = player.GetComponent<TurtleShieldSkill>();
            if (_shield == null || _turtle == null) return;
            System.Action<Object> granted = source => { if (source == _turtle) Play(Data.TurtleShield); };
            System.Action damaged = () => Play(_shield.HasShieldFrom(_turtle) ? Data.ShieldHit : Data.ShieldBreak);
            PlayerShield shield = _shield;
            shield.Granted += granted;
            shield.TurtleShieldDamaged += damaged;
            UndoLater(() => { shield.Granted -= granted; shield.TurtleShieldDamaged -= damaged; });
        }

        void HookFarewell(GameObject player)
        {
            var farewell = player.GetComponent<PlayerFarewellController>();
            if (farewell != null)
            {
                System.Action<PlayerFarewellRecord> done = record =>
                    Play(record.Method == PlayerAnimalStatus.Consumed ? Data.Devour : Data.Homecoming);
                farewell.Completed += done;
                UndoLater(() => farewell.Completed -= done);
            }
            var blessings = player.GetComponent<PlayerBlessings>();
            if (blessings != null)
            {
                System.Action triggered = () => Play(Data.Blessing);
                blessings.Triggered += triggered;
                UndoLater(() => blessings.Triggered -= triggered);
            }
        }

        // 알림이 없는 둘은 매 프레임 본다: 음식 수(늘면 줍기, 줄면 먹기)와 정화 중인지
        void LateUpdate()
        {
            if (!Watching) return;
            if (_pouch != null)
            {
                int now = _pouch.Count;
                if (now > _food) Play(Data.Pickup);
                else if (now < _food) Play(Data.Eat);
                _food = now;
            }
            if (_purify == null) return;
            bool on = _purify.IsChanneling;
            if (on) _purifyTarget = _purify.Target;
            bool stillThere = _purifyTarget != null && _purifyTarget.IsAlive;   // 정화가 끝난 적은 사라지므로 '끊김'이 아니다
            PurifySounds(on, ref _purifying, ref _nextPulse, stillThere);
        }
    }
}
