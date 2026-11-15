using UnityEngine;

namespace AniWay
{
    /// <summary>교대 공격 이펙트: 교대할 때 들어온 동물의 퍼짐 이펙트를 교대 공격 자리에 한 번 보인다(범위 원은 소환 포털에 가려져 있어, 공격이 닿는 곳을 이 그림으로 보인다).
    /// 여우 착지 · 코뿔소 내려찍기 · 코브라 독 폭발 · 거북이 물결 · 큰길달리기새 돌풍 적중 · 오리너구리 감지 파동.
    /// 크기는 교대 공격 지름 × SwapFxFill(기본 0.8 → 3.2m), 빠르기는 SwapFxSpeed배(기본 0.9)라 들어오는 동물이 포털에서 올라오는 동안 이어진다.
    /// 그림 한 장의 가로(Width)로 나눠 배율을 정하므로, 이펙트 그림 크기가 달라도 같은 크기로 나온다.</summary>
    public sealed class SwapFx : AnimalFxPart
    {
        PlayerSwapAttack _swap;
        PlayerPartyController _party;

        protected override void OnWatch(GameObject player)
        {
            _swap = player.GetComponent<PlayerSwapAttack>();
            _party = player.GetComponent<PlayerPartyController>();
            if (_swap != null) _swap.AttackPerformed += OnSwapAttack;
        }

        protected override void OnUnwatch()
        {
            if (_swap != null) _swap.AttackPerformed -= OnSwapAttack;
        }

        // 교대 공격은 들어온 동물로 바꾼 뒤에 나간다 → 지금 칸의 동물이 들어온 동물이다
        // 판정과 같은 순간(0초)에 터진다 — 몸은 조금 뒤 포털에서 올라오므로, 들어오는 동물의 힘이 먼저 터지는 것으로 보인다
        void OnSwapAttack()
        {
            PlayerAnimalSlot slot = _party != null ? _party.CurrentSlot : null;
            FxSlot fx = slot != null && slot.Data != null ? SlotOf(slot.Data.AnimalId) : null;
            if (fx == null || fx.Prefab == null) return;
            float target = _swap.LastAttackRadius * 2f * Fx.SwapFxFill;   // 원하는 가로(m)
            float scale = target / Mathf.Max(0.01f, fx.Prefab.Width * fx.Scale);
            // 반복 그림(거북이 물결)도 한 바퀴만: 시간을 그림 한 바퀴 길이로 정한다
            FrameFx.Spawn(fx, _swap.LastAttackPosition, scaleMultiplier: scale, duration: fx.Prefab.Duration, speed: Fx.SwapFxSpeed);
        }

        FxSlot SlotOf(string animalId)
        {
            switch (animalId)
            {
                case "Fox": return Fx.FoxLanding;
                case "Rhino": return Fx.RhinoSlam;
                case "Cobra": return Fx.CobraFangImpact;
                case "Turtle": return Fx.TurtlePassiveRipple;
                case "Roadrunner": return Fx.WindImpact;
                case "Platypus": return Fx.PlatypusDetectionWave;
                default: return null;
            }
        }
    }
}
