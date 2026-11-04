using UnityEngine;
namespace AniWay
{
    public sealed class RemainingSkillTestDisplay : MonoBehaviour
    {
        private PlayerShield _shield;
        private RhinoChargeSkill _rhino;
        private void Awake() { _shield = GetComponent<PlayerShield>(); _rhino = GetComponent<RhinoChargeSkill>(); }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            string state = _rhino.IsPreparing ? "대지 돌진 준비 중" : _rhino.IsCharging ? "대지 돌진 중: 우클릭 내려찍기 / Space 취소" : "";
            string text = $"보호막 {_shield.Total}  {state}";
            if (DebugGui.English) text = $"Shield {_shield.Total}  Charge: prepare={_rhino.IsPreparing}, moving={_rhino.IsCharging}";
            float s = DebugGui.Scale;
            DebugGui.Text(new Rect(20f * s, 330f * s, 1200f * s, 30f * s), text, new Color(0.65f, 0.9f, 1f), 18, TextAnchor.UpperLeft);
        }
    }
}
