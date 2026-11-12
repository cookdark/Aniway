using UnityEngine;

namespace AniWay
{
    /// <summary>스킬 시전 연출: 스킬을 쓴 순간 몸에서 네모 픽셀이 퍼지고(스킬의 원래 속성 색), 고리가 퍼진다(지금 조작 중인 동물의 속성 색).
    /// 내 동물의 스킬이면 두 색이 같다. 포식으로 얻은 스킬이면 두 속성 색이 같이 보인다 — 스킬 그림은 원래 속성, 테두리는 지금 동물 속성인 HUD와 같은 약속.
    /// PlayerSkillController.SkillUsed만 듣는다(관찰자 — 스킬 코드는 그대로). 수치는 CombatFxData, 속성 색은 ElementPalette(HUD와 같은 색)에 있다.</summary>
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class CastFeedback : MonoBehaviour
    {
        [SerializeField] CombatFxData _fx;
        [SerializeField] ElementPalette _palette;

        PlayerPartyController _party;
        PlayerSkillController _skills;

        void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>();
        }

        void OnEnable()
        {
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        void OnDisable()
        {
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
        }

        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (_fx == null || _palette == null || _party.CurrentState == null) return;
            Vector2 at = transform.position;
            if (_fx.CastSparks != null)
            {
                ParticleSystem sparks = Instantiate(_fx.CastSparks, at, Quaternion.identity);
                ParticleSystem.MainModule main = sparks.main;
                main.startColor = _palette.ColorOf(OriginalElement(skill));
                sparks.Play();   // 프리팹은 저절로 시작하지 않는다 → 색을 칠한 뒤에 시작한다
            }
            Color ring = _palette.ColorOf(_party.CurrentState.Data.Element);
            FxBurst.Spawn(_fx.RingSprite, at, ring, _fx.CastRingRadius, _fx.CastRingSeconds);
        }

        // 스킬의 원래 주인: 파티 칸마다 동물과 그 동물의 스킬이 짝지어 있다(포식으로 떠난 동물의 칸도 남아 있다)
        Element OriginalElement(PlayerSkillBehaviour skill)
        {
            for (int i = 0; i < 3; i++)
            {
                PlayerAnimalSlot slot = _party.GetSlot(i);
                if (slot != null && slot.Skill == skill && slot.Data != null) return slot.Data.Element;
            }
            return _party.CurrentState.Data.Element;
        }
    }
}
