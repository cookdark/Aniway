using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>보스 시험 키. 기존 F1~F10과 플레이어 키(WASD·E·F·1·2·3·Space)와 겹치지 않는 글자를 쓴다.
    /// Z 보스 소환 · X HP −10%(⇧X +10%) · C 다음 패턴 고정(누를 때마다 다음, 끝까지 가면 풀림) · V 기둥 하나 즉시 정화 · B 경직 게이지 채우기.</summary>
    public class BossTestKeys : MonoBehaviour
    {
        [SerializeField] BossRoom _room;

        int _forcedIndex = -1;   // −1이면 고정 안 함

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || _room == null) return;
            if (kb.zKey.wasPressedThisFrame) _room.StartFight();
            BossBrain boss = _room.Boss;
            if (boss == null) return;
            if (kb.xKey.wasPressedThisFrame) StepHp(boss, kb.shiftKey.isPressed ? 1 : -1);
            if (kb.cKey.wasPressedThisFrame) NextForced(boss);
            if (kb.vKey.wasPressedThisFrame) boss.Pillars.CompleteNext();
            if (kb.bKey.wasPressedThisFrame) boss.Status.ApplyPullStagger(boss.Status.GaugeNeed, gameObject);
        }

        // 10% 단위로 움직인다. 10% 아래로 가면 100%로 돌아온다
        static void StepHp(BossBrain boss, int direction)
        {
            int tenth = Mathf.RoundToInt(boss.Health.Hp * 10f / boss.Health.MaxHp) + direction;
            if (tenth < 1) tenth = 10;
            if (tenth > 10) tenth = 1;
            boss.Health.SetHpRatio(tenth / 10f);
        }

        void NextForced(BossBrain boss)
        {
            BossPatternData[] patterns = boss.Settings.Patterns;
            _forcedIndex++;
            if (_forcedIndex >= patterns.Length) _forcedIndex = -1;
            boss.Chooser.Forced = _forcedIndex >= 0 ? patterns[_forcedIndex] : null;
        }
    }
}
