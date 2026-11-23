using UnityEngine;

namespace AniWay
{
    /// <summary>동물 한 마리 이펙트 담당(FoxFx·RhinoFx·CobraFx …)의 공통 틀. AnimalFxFeedback이 씬마다 플레이어를 찾아 Watch로 넘긴다.
    /// 담당마다 그 동물의 알림(공격·스킬·습성)만 듣는다(관찰자 — 게임 규칙은 그대로). 플레이어가 없는 씬에서는 아무것도 듣지 않는다.</summary>
    public abstract class AnimalFxPart : MonoBehaviour
    {
        protected AnimalFxData Fx { get; private set; }
        protected Transform Player { get; private set; }
        bool _watching;
        Material _skillTintMaterial;

        internal void Watch(GameObject player, AnimalFxData fx)
        {
            Unwatch();
            Player = player.transform;
            Fx = fx;
            _skillTintMaterial = Resources.Load<Material>("InheritedSkillPalette");
            _watching = true;
            OnWatch(player);
        }

        internal void Unwatch()
        {
            if (!_watching) return;
            _watching = false;
            OnUnwatch();
            Player = null;
        }

        /// <summary>플레이어의 부품을 찾아 알림을 듣기 시작한다.</summary>
        protected abstract void OnWatch(GameObject player);
        /// <summary>듣기를 멈추고 켜 둔 반복 효과를 끈다(앞 씬의 부품은 이미 지워졌을 수 있다).</summary>
        protected abstract void OnUnwatch();

        // 파티에서 이 동물(AnimalId)의 기본 공격 부품. 여우·코뿔소는 같은 근접 공격 부품을 하나씩 따로 가져서 칸으로 구분한다(소리 연결도 쓴다)
        internal static PlayerAttackBehaviour AttackOf(GameObject player, string animalId)
        {
            var party = player.GetComponent<PlayerPartyController>();
            if (party == null) return null;
            for (int i = 0; i < 3; i++)
            {
                PlayerAnimalSlot slot = party.GetSlot(i);
                if (slot != null && slot.Data != null && slot.Data.AnimalId == animalId) return slot.Attack;
            }
            return null;
        }

        /// <summary>방향 → 이펙트를 돌릴 각도(도). 그림은 오른쪽(+X)을 보고 그려져 있다.</summary>
        protected static float AngleOf(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // 반복 효과를 끈다. 다시 쓰는 이펙트라, 그새 다른 곳에 쓰이지 않았을 때(아직 이 대상을 따라갈 때)만 끈다
        protected static void StopIfFollowing(FrameFx fx, Transform target)
        {
            if (fx != null && fx.IsFollowing(target)) fx.Stop();
        }

        protected FrameFx SpawnSkillFx(Element castElement, FxSlot slot, Vector2 position,
            float angle = 0f, Transform follow = null, bool flipX = false,
            float scaleMultiplier = 1f, float duration = 0f, Vector2 followOffset = default,
            bool holdLastFrame = false)
        {
            Material tint = castElement != Element.None ? _skillTintMaterial : null;
            FrameFx effect = FrameFx.Spawn(slot, position, angle, follow, flipX, scaleMultiplier,
                duration, followOffset, holdLastFrame, materialOverride: tint);
            if (effect != null && tint != null)
                effect.ApplySkillPalette(AnimalFxData.InheritedSkillPalette(castElement), Fx.InheritedSkillToneRange(slot));
            return effect;
        }
    }
}
