using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>버프 시험 키(시험 씬 전용). 7 버프 창 열기(후보 2개) · 8 다음 후보 바로 얻기(⇧8 = 후보 전부) · 9 지금 수치를 Console에 · 0 모두 지우기 ·
    /// − 동물 하나 쓰러뜨리기: 지금 쓰지 않는 동물부터, 남은 게 지금 동물뿐이면 그 동물까지(추천 동물 거르기·게임 오버 창 시험).
    /// 화면 오른쪽 위에 얻은 버프와 지금 수치를 보여 준다(왼쪽 위는 플레이어 시험 표시 자리). F1~F10·Z/X/C/V/B·플레이어 키(1·2·3 등)와 겹치지 않는다.</summary>
    public class BuffTestKeys : MonoBehaviour
    {
        [Tooltip("시험할 스테이지(후보군의 Stage 번호)")]
        [SerializeField] int _stage = 1;
        [Tooltip("글자 크기(1080p 기준 픽셀)")]
        [SerializeField] int _fontSize = 20;

        PlayerBuffs _buffs;
        int _next;   // 8이 다음에 줄 후보 번호

        void Start() => _buffs = FindAnyObjectByType<PlayerBuffs>();

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || _buffs == null) return;
            if (kb.digit7Key.wasPressedThisFrame)
                _buffs.TryOpenSelection(_stage, () => Debug.Log("[버프 시험] 선택 끝 — 실제 스테이지에서는 여기서 작별 창이 열린다"));
            if (kb.digit8Key.wasPressedThisFrame)
            {
                if (kb.shiftKey.isPressed) GiveAll();
                else GiveNext();
            }
            if (kb.digit9Key.wasPressedThisFrame) Debug.Log("[버프 시험] 지금 수치\n" + StatLines());
            if (kb.minusKey.wasPressedThisFrame) KnockOutOne();
            if (kb.digit0Key.wasPressedThisFrame)
            {
                _buffs.Clear();
                _next = 0;
                Debug.Log("[버프 시험] 모두 지움\n" + StatLines());
            }
        }

        // 후보를 차례로 하나씩. 적용 코드가 없는 후보는 건너뛴다
        void GiveNext()
        {
            StageBuffPool pool = _buffs.FindPool(_stage);
            if (pool == null) return;
            BuffData[] all = pool.Candidates;
            for (int tries = 0; tries < all.Length; tries++)
            {
                BuffData buff = all[_next % all.Length];
                _next++;
                if (_buffs.Add(buff)) return;
            }
        }

        void GiveAll()
        {
            StageBuffPool pool = _buffs.FindPool(_stage);
            if (pool == null) return;
            foreach (BuffData buff in pool.Candidates) _buffs.Add(buff);
        }

        // 지금 쓰지 않는 살아 있는 동물 하나의 HP를 0으로(지금 동물은 마지막까지 둔다 → 자동 교대가 끼어들지 않게).
        // 지금 동물만 남았으면 그 동물도 0으로 하고 파티에 알린다(HandleDefeat — 맞아서 쓰러질 때와 같은 길) → 게임 오버
        void KnockOutOne()
        {
            var party = _buffs.GetComponent<PlayerPartyController>();
            if (party.IsGameOver) return;
            for (int slot = 2; slot >= 0; slot--)
            {
                PlayerAnimalState state = party.GetState(slot);
                if (slot == party.CurrentSlotIndex || state == null || !state.IsPlayable) continue;
                state.LoseHp(state.Hp);
                Debug.Log($"[버프 시험] {slot + 1}번 {state.Data.DisplayName}을(를) 쓰러뜨림 — 버프 창 추천에서 빠져야 한다");
                return;
            }
            PlayerAnimalState current = party.CurrentState;
            if (current == null || !current.IsPlayable) return;
            current.LoseHp(current.Hp);
            party.HandleDefeat();
            Debug.Log("[버프 시험] 마지막 동물까지 쓰러뜨림 — 잠깐 뒤 게임 오버 창이 떠야 한다");
        }

        string StatLines()
        {
            var text = new StringBuilder();
            foreach (BuffStat stat in System.Enum.GetValues(typeof(BuffStat)))
                text.Append(_buffs.Describe(stat)).Append('\n');   // Windows에서도 줄바꿈이 같게
            return text.ToString();
        }

        string OwnedNames()
        {
            if (_buffs.Owned.Count == 0) return "없음";
            var names = new StringBuilder();
            foreach (BuffData buff in _buffs.Owned)
                names.Append(names.Length > 0 ? ", " : "").Append(buff.DisplayName);
            return names.ToString();
        }

        // 버프 창이 열려 있을 때는 그리지 않는다(창이 가려지지 않게)
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _buffs == null || _buffs.IsChoosing) return;
            float k = DebugGui.Scale;
            string[] lines = (
                "7 버프 창 · 8 다음 버프(⇧8 전부) · 9 수치를 Console에 · 0 모두 지우기 · − 동물 하나 쓰러뜨리기(마지막엔 게임 오버)\n" +
                "fn+F1 적 만들기 · fn+F2 적 마비 · fn+F3 적 지우기\n" +
                $"얻은 버프 {_buffs.Owned.Count}개: {OwnedNames()}\n" + StatLines()).Split('\n');
            float width = 1000f * k;
            for (int i = 0; i < lines.Length; i++)
                DebugGui.Text(new Rect(Screen.width - width - 20f * k, (20f + i * 28f) * k, width, 26f * k), lines[i], Color.white, _fontSize, TextAnchor.UpperRight);
        }
    }
}
