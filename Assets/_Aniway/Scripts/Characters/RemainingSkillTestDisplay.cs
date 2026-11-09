using UnityEngine;
namespace AniWay
{
    public sealed class RemainingSkillTestDisplay : MonoBehaviour
    {
        private PlayerShield _shield;
        private RhinoChargeSkill _rhino;
        private TurtleShieldBurst _burst;
        private PlayerInputReader _input;
        private void Awake() { _shield = GetComponent<PlayerShield>(); _rhino = GetComponent<RhinoChargeSkill>(); _burst = GetComponent<TurtleShieldBurst>(); _input = GetComponent<PlayerInputReader>(); }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            string state = _rhino.IsPreparing ? "대지 돌진 준비 중" : _rhino.IsCharging ? $"대지 돌진 중: 우클릭 내려찍기 / {_input.KeyName("Player/Dash")} 취소" : "";
            string text = $"보호막 {_shield.Total}  {state}";
            if (DebugGui.English) text = $"Shield {_shield.Total}  Charge: prepare={_rhino.IsPreparing}, moving={_rhino.IsCharging}";
            if (_burst != null && _burst.PendingCount > 0)
                text += DebugGui.English ? $"  Shield burst {_burst.Remaining:0.0}s" : $"  자기보호 폭발 {_burst.Remaining:0.0}초 뒤";
            float s = DebugGui.Scale;
            DebugGui.Text(new Rect(20f * s, 330f * s, 1200f * s, 30f * s), text, new Color(0.65f, 0.9f, 1f), 18, TextAnchor.UpperLeft);
        }
    }
}
