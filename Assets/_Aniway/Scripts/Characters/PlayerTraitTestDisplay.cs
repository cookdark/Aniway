using UnityEngine;

namespace AniWay
{
    // 디자인 UI 전의 습성 확인용 글씨입니다.
    [RequireComponent(typeof(PlayerTraits))]
    public sealed class PlayerTraitTestDisplay : MonoBehaviour
    {
        private PlayerTraits _traits;
        private RhinoImpactTrait _impact;

        private void Awake()
        {
            _traits = GetComponent<PlayerTraits>();
            _impact = GetComponent<RhinoImpactTrait>();
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            string text = "";
            if (_traits.HasTrait(PlayerTraitKind.FoxFire)) text += "여우불: 처치·정화 시 3발";
            if (_traits.HasTrait(PlayerTraitKind.WindStep)) text += "  대시 2연속: 3초 안에 한 번 더 · 거리 2/3배 · 대시 뒤 빨라짐";
            if (_traits.HasTrait(PlayerTraitKind.PoisonFangs)) text += "  맹독 송곳니: 기본 공격 중독 +1";
            if (DebugGui.English && text.Length > 0)
                text = $"Traits: Foxfire={_traits.HasTrait(PlayerTraitKind.FoxFire)}, Wind={_traits.HasTrait(PlayerTraitKind.WindStep)}, Poison={_traits.HasTrait(PlayerTraitKind.PoisonFangs)}";
            if (_traits.HasTrait(PlayerTraitKind.TurtlePurification))
                text += DebugGui.English ? $"  Purification +{_traits.PurificationSpeedMultiplier - 1f:0%}"
                    : $"  정화 효율 +{_traits.PurificationSpeedMultiplier - 1f:0%}";
            if (_traits.HasTrait(PlayerTraitKind.RhinoImpact))
                text += _impact.IsReady
                    ? (DebugGui.English ? "  Impact: ready" : "  탄력 공격: 준비 완료")
                    : (DebugGui.English ? $"  Impact: {_impact.ChargeRatio:0%}" : $"  탄력 공격: {_impact.ChargeRatio:0%}");
            if (_traits.HasTrait(PlayerTraitKind.PlatypusOpening))
                text += DebugGui.English ? "  Opening: bonus on telegraph" : "  빈틈 감지: 예고 중인 적에게 추가 피해";
            if (text.Length == 0) return;
            float s = DebugGui.Scale;
            DebugGui.Text(new Rect(20f * s, 300f * s, 1200f * s, 30f * s), text, new Color(1f, 0.85f, 0.5f), 18, TextAnchor.UpperLeft);
        }
    }
}
