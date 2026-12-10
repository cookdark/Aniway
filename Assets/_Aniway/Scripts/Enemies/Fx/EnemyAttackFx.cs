using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>잡몹 공격에 플레이어 동물 이펙트를 재사용하고, 전용 재질로 오염 색만 바꾼다.</summary>
    internal static class EnemyAttackFx
    {
        static AnimalFxData _fx;
        static Material _material;

        internal static Material CorruptionMaterial => _material != null
            ? _material : _material = Resources.Load<Material>("EnemyAttackFx");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _fx = null; _material = null; }

        internal static bool CanShow(EnemyBrain owner) =>
            owner != null && owner.Data != null && !owner.Data.IsBoss;

        static bool Ready()
        {
            if (_fx == null) _fx = AnimalFxData.Load();
            return _fx != null && CorruptionMaterial != null;
        }

        internal static FxSlot PreviewSlot(EnemyData enemy, EnemyAttackData attack)
        {
            if (attack == null || !Ready()) return null;
            return attack switch
            {
                MeleeArcAttackData => MeleeSlot(enemy.Element),
                ChargeAttackData => ChargeSlot(enemy.Element),
                LineAttackData => LineSlot,
                ProjectileAttackData projectile => projectile.FlightArt?.Prefab != null
                    ? projectile.FlightArt : FlightSlot(projectile.Element),
                LobAttackData => FlightSlot(enemy.Element),
                LeapAttackData or ShellAttackData or BurstAttackData => AreaSlot(enemy.Element),
                _ => null,
            };
        }

        static FrameFx Spawn(FxSlot slot, Vector2 at, Vector2 direction, Transform follow = null,
            float scale = 1f, bool hold = false, float duration = 0f)
        {
            return FrameFx.Spawn(slot, at, MathUtil.AngleOf(direction), follow,
                scaleMultiplier: scale, holdLastFrame: hold, duration: duration, materialOverride: _material);
        }

        internal static void Melee(EnemyBrain owner, Vector2 direction, float range)
        {
            if (!CanShow(owner) || !Ready()) return;
            FxSlot slot = MeleeSlot(owner.Data.Element);
            Vector2 at = owner.Position + direction * (range * _fx.SlashReach);
            Spawn(slot, at, direction, scale: owner.Data.Element == Element.Wind ? range : 1f);
        }

        internal static void Line(EnemyBrain owner, Vector2 direction, float length)
        {
            if (!CanShow(owner) || !Ready()) return;
            FxSlot slot = LineSlot;
            if (slot.Prefab == null) return;
            Spawn(slot, owner.Position + direction * (length * 0.5f), direction,
                scale: length / Mathf.Max(0.1f, slot.Scale * slot.Prefab.Width));
        }

        internal static void Area(EnemyBrain owner, Vector2 at, float radius)
        {
            if (!CanShow(owner) || !Ready()) return;
            Area(owner.Data.Element, at, radius);
        }

        static void Area(Element element, Vector2 at, float radius)
        {
            FxSlot slot = AreaSlot(element);
            if (slot.Prefab == null) return;
            Spawn(slot, at, Vector2.right,
                scale: radius * 2f / Mathf.Max(0.1f, slot.Scale * slot.Prefab.Width));
        }

        internal static void Charge(EnemyBrain owner, Vector2 direction, float duration)
        {
            if (!CanShow(owner) || !Ready()) return;
            Melee(owner, direction, owner.Data.BodyRadius * 2f);
            owner.StartCoroutine(ChargeTrail(owner, direction, duration));
        }

        static IEnumerator ChargeTrail(EnemyBrain owner, Vector2 direction, float duration)
        {
            FxSlot slot = ChargeSlot(owner.Data.Element);
            float until = Time.time + duration;
            Vector2 last = owner.Position;
            Spawn(slot, last, direction);
            while (owner != null && owner.isActiveAndEnabled && owner.Current == EnemyBrain.State.Attack && Time.time < until)
            {
                Vector2 here = owner.Position;
                if ((here - last).sqrMagnitude >= _fx.TrailSpacing * _fx.TrailSpacing)
                {
                    Spawn(slot, here, direction);
                    last = here;
                }
                yield return null;
            }
        }

        internal static FrameFx Projectile(EnemyProjectile projectile, GameObject source, Element element, Vector2 direction)
        {
            var owner = source != null ? source.GetComponent<EnemyBrain>() : null;
            if (!CanShow(owner) || !Ready()) return null;
            FxSlot slot = FlightSlot(element);
            return Spawn(slot, projectile.transform.position, direction, projectile.transform, hold: true);
        }

        static FxSlot MeleeSlot(Element element) => element switch
        {
            Element.Fire => _fx.FoxSlash,
            Element.Earth => _fx.RhinoSlash,
            _ => _fx.WindThrust,
        };

        static FxSlot LineSlot => _fx.WindThrust;

        static FxSlot ChargeSlot(Element element) => element == Element.Wind ? _fx.WindTrail : _fx.RhinoChargeTrail;

        static FxSlot AreaSlot(Element element) => element switch
        {
            Element.Fire => _fx.FoxLanding,
            Element.Earth => _fx.RhinoSlam,
            Element.Water => _fx.TurtleEnemyHit,
            Element.Electric => _fx.PlatypusImpact,
            Element.Poison => _fx.CobraFangImpact,
            _ => _fx.WindImpact,
        };

        static FxSlot FlightSlot(Element element) => element switch
        {
            Element.Water => _fx.TurtleBasicAttack,
            Element.Electric => _fx.PlatypusFlight,
            Element.Poison => _fx.CobraBasicFlight,
            Element.Fire => _fx.FoxFireFlight,
            _ => _fx.CobraFangFlight,
        };

        internal static void ProjectileEnded(FrameFx flight, Transform projectile, Element element, Vector2 at)
        {
            if (flight == null || !flight.IsFollowing(projectile)) return;
            flight.Stop();
            if (Ready()) Area(element, at, 0.4f);
        }

        internal static void Lob(LobProjectile lob, EnemyBrain owner, float radius)
        {
            if (!CanShow(owner) || !Ready() || lob.Drop == null) return;
            Element element = owner.Data.Element;
            FrameFx flight = Spawn(FlightSlot(element), lob.Drop.position, Vector2.right, lob.Drop, hold: true);
            if (flight == null) return;
            var placeholder = lob.Drop.GetComponent<SpriteRenderer>();
            if (placeholder != null) placeholder.enabled = false;
            lob.Landed += at =>
            {
                if (flight != null && flight.IsFollowing(lob.Drop)) flight.Stop();
                if (Ready()) Area(element, at, radius);
            };
        }
    }
}
