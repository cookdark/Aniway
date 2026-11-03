using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class PlayerPartyDisplay : MonoBehaviour
    {
        private PlayerPartyController _party;
        private void Awake() => _party = GetComponent<PlayerPartyController>();

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !_party.IsReady) return;
            float scale = DebugGui.Scale;
            bool english = DebugGui.English;
            bool hasSwapTarget = false;
            for (int i = 0; i < 3; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                if (i != _party.CurrentSlotIndex && _party.IsPlayable(i)) hasSwapTarget = true;
                string text = SlotText(i, state, english);
                Color color = i == _party.CurrentSlotIndex ? Color.cyan : Color.white;
                DebugGui.Text(new Rect(20f * scale, (112f + i * 30f) * scale, 1000f * scale, 30f * scale),
                    text, color, 18, TextAnchor.UpperLeft);
            }
            string swap = _party.IsGameOver ? (english ? "Game over - restart Play Mode" : "전원 전투 불능 - Play를 다시 시작")
                : !hasSwapTarget ? (english ? "No other playable animal" : "교대 가능한 다른 동물 없음")
                : _party.ManualCooldownRemaining > 0f
                    ? (english ? $"Swap in {_party.ManualCooldownRemaining:0.0}s" : $"교대 {_party.ManualCooldownRemaining:0.0}초 뒤")
                    : (english ? "Swap ready (1/2/3)" : "교대 준비(1/2/3)");
            if (_party.IsSkillLocked)
                swap += english ? $" / Skill locked {_party.SkillLockRemaining:0.0}s" : $" / 스킬 제한 {_party.SkillLockRemaining:0.0}초";
            DebugGui.Text(new Rect(20f * scale, 210f * scale, 1100f * scale, 30f * scale),swap, Color.white,18,TextAnchor.UpperLeft);
            if (!_party.IsGameOver && _party.CurrentSlot != null &&
                (_party.CurrentSlot.Attack == null || _party.CurrentSlot.Skill == null))
                DebugGui.Text(new Rect(20f * scale, 240f * scale, 1100f * scale, 30f * scale),
                    MissingAbilitiesText(english),
                    Color.yellow,18,TextAnchor.UpperLeft);
        }

        private string MissingAbilitiesText(bool english)
        {
            bool missingAttack = _party.CurrentSlot.Attack == null;
            bool missingSkill = _party.CurrentSlot.Skill == null;
            if (missingAttack && missingSkill)
                return english ? "Prototype: basic attack / unique skill not connected" : "시험 동물: 기본 공격·고유 스킬 미연결";
            if (missingAttack)
                return english ? "Prototype: basic attack not connected" : "시험 동물: 기본 공격 미연결";
            return english ? "Prototype: unique skill not connected" : "시험 동물: 고유 스킬 미연결";
        }

        private string SlotText(int index, PlayerAnimalState state, bool english)
        {
            if (state == null) return $"[{index + 1}] " + (english ? "Empty" : "빈칸");
            string name = english ? state.Data.EnglishName : state.Data.DisplayName;
            string status = "";
            switch (state.Status)
            {
                case PlayerAnimalStatus.Defeated: status = english ? "Down" : "전투 불능"; break;
                case PlayerAnimalStatus.Consumed: status = english ? "Consumed" : "포식"; break;
                case PlayerAnimalStatus.Returned: status = english ? "Returned" : "귀향"; break;
                default: if (index == _party.CurrentSlotIndex) status = english ? "Active" : "현재"; break;
            }
            return $"[{index + 1}] {name}  HP {state.Hp}/{state.MaxHp}  " +
                (english ? $"Satiety {state.Satiety:0}" : $"포만감 {state.Satiety:0}") + $"  {status}";
        }
    }
}
