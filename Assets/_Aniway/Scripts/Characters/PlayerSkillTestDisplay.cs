using UnityEngine;

namespace AniWay
{
    // 정식 UI 전의 개인 시험 표시입니다. 입력과 상태는 바꾸지 않습니다.
    [RequireComponent(typeof(PlayerSkillController))]
    public sealed class PlayerSkillTestDisplay : MonoBehaviour
    {
        private PlayerSkillController _skills;
        private void Awake() => _skills = GetComponent<PlayerSkillController>();
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _skills.SelectedSkill == null) return;
            var skill = _skills.SelectedSkill;
            string name = skill is WindGatherSkill ? "돌풍 모으기" : skill is CobraShotSkill ? "독니 사격" :
                skill is TurtleShieldSkill ? "자기보호" : skill is RhinoChargeSkill ? "대지 돌진" :
                skill is PlatypusPulseSkill ? "감지 파동" : skill.SkillId;
            string busy = skill is RhinoChargeSkill charge && charge.IsCharging ? "돌진 중" : "준비 중";
            string state = _skills.IsBusy ? busy : _skills.CooldownRemaining > 0f ? $"대기 {_skills.CooldownRemaining:0.0}초" : "준비";
            string text = DebugGui.English ? $"Skill {skill.SkillId}: {_skills.CooldownRemaining:0.0}s (RMB)" : $"스킬 {name}: {state} (우클릭)";
            float s = DebugGui.Scale;
            DebugGui.Text(new Rect(20f * s, 270f * s, 1100f * s, 30f * s), text, Color.white, 18, TextAnchor.UpperLeft);
        }
    }
}
