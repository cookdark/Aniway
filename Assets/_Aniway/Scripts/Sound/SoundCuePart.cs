using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>소리 연결 담당(PlayerSoundCues·WorldSoundCues)의 공통 틀. SoundCues가 씬마다 Watch로 플레이어(없으면 null)를 넘긴다.
    /// 담당은 게임의 알림만 듣고 소리 칸을 낸다(관찰자 — 게임 규칙은 그대로). 알림에 걸 때 '뗄 방법'을 같이 적어 두면 Unwatch가 한꺼번에 뗀다.</summary>
    public abstract class SoundCuePart : MonoBehaviour
    {
        protected SoundData Data { get; private set; }

        readonly List<System.Action> _undo = new List<System.Action>();
        bool _watching;

        internal void Watch(GameObject player, SoundData data)
        {
            Unwatch();
            Data = data;
            _watching = true;
            OnWatch(player);
        }

        internal void Unwatch()
        {
            if (!_watching) return;
            _watching = false;
            foreach (System.Action undo in _undo) undo();
            _undo.Clear();
            OnUnwatch();
        }

        /// <summary>알림을 듣기 시작한다. player는 플레이어가 없는 씬(타이틀·적 시험 씬)이면 null.</summary>
        protected abstract void OnWatch(GameObject player);
        /// <summary>폴링(매 프레임 확인)에 쓰던 것을 비운다.</summary>
        protected abstract void OnUnwatch();

        protected bool Watching => _watching;

        /// <summary>알림에서 뗄 방법을 적어 둔다(예: () => dash.DashStarted -= OnDash).</summary>
        protected void UndoLater(System.Action undo) => _undo.Add(undo);

        protected static void Play(SoundSlot slot) => SfxPlayer.Play(slot);

        /// <summary>정화 소리: 시작 → 간격마다 '똑딱' → 끝났는데 대상이 남아 있으면 '끊김'(다 끝낸 정화는 '정화 완료'가 따로 난다).</summary>
        protected void PurifySounds(bool on, ref bool wasOn, ref float nextPulse, bool targetStillThere)
        {
            if (on && !wasOn)
            {
                Play(Data.PurifyStart);
                nextPulse = Time.time + Data.PurifyPulseInterval;
            }
            else if (on && Time.time >= nextPulse)
            {
                Play(Data.PurifyPulse);
                nextPulse += Data.PurifyPulseInterval;
            }
            else if (!on && wasOn && targetStillThere) Play(Data.PurifyCancel);
            wasOn = on;
        }
    }
}
