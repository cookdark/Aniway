using UnityEngine;

namespace AniWay
{
    // 디자인 UI 전의 습성 확인용 글씨입니다.
    [RequireComponent(typeof(PlayerTraits), typeof(FoxFireTrait))]
    public sealed class PlayerTraitTestDisplay : MonoBehaviour
    {
        private PlayerTraits _traits;
        private FoxFireTrait _fox;
        private void Awake() { _traits = GetComponent<PlayerTraits>(); _fox = GetComponent<FoxFireTrait>(); }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            string text = "";
            if (_traits.HasTrait(PlayerTraitKind.FoxFire)) text += _fox.IsReady ? "여우불 준비 완료 1/1" : $"여우불 충전 {_fox.Remaining:0.0}초";
            if (_traits.HasTrait(PlayerTraitKind.WindStep)) text += "  칼바람 걸음: 일반 대시 +40%";
            if (_traits.HasTrait(PlayerTraitKind.PoisonFangs)) text += "  맹독 송곳니: 기본 공격 중독 +1";
            if (text.Length == 0) return;
            if (DebugGui.English) text = $"Traits: Fox={_traits.HasTrait(PlayerTraitKind.FoxFire)} ({_fox.Remaining:0.0}s), Wind={_traits.HasTrait(PlayerTraitKind.WindStep)}, Poison={_traits.HasTrait(PlayerTraitKind.PoisonFangs)}";
            float s = DebugGui.Scale;
            DebugGui.Text(new Rect(20f * s, 300f * s, 1200f * s, 30f * s), text, new Color(1f, 0.85f, 0.5f), 18, TextAnchor.UpperLeft);
        }
    }
}
