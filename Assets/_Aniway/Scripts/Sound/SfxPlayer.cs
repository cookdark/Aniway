using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>효과음을 내는 곳: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad) 소리 목소리(AudioSource) 몇 개를 돌려 쓴다.
    /// 모든 목소리는 믹서의 효과음 그룹으로 나가서 설정 창의 효과음 음량을 따른다.
    /// 같은 칸은 MinGap(기본 0.03초) 안에 한 번만 낸다 → 산탄 3발·여러 적이 한 프레임에 맞아도 소리가 겹쳐 커지지 않는다.</summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        const string ObjectName = "SfxPlayer (효과음 · 자동 생성)";
        const int Voices = 8;   // 동시에 낼 수 있는 소리 수(시험값). 다 쓰면 가장 오래된 것을 끊고 낸다

        static SfxPlayer _instance;

        readonly Dictionary<SoundSlot, float> _lastPlayed = new Dictionary<SoundSlot, float>();
        AudioSource[] _voices;
        int _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            SoundData data = SoundData.Load();
            if (data == null)
            {
                Debug.LogWarning("SfxPlayer: Resources 폴더에 SoundData가 없어 효과음을 끈다. 메뉴 AniWay → 소리 데이터 만들기를 누른다");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SfxPlayer>();
            _instance._voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                AudioSource voice = go.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.outputAudioMixerGroup = data.SfxGroup;
                _instance._voices[i] = voice;
            }
        }

        /// <summary>칸 하나를 낸다. 파일이 비어 있으면 조용하다. 일시정지(시간 0) 중에도 난다(작별 창 등).</summary>
        public static void Play(SoundSlot slot)
        {
            if (_instance == null || slot == null || slot.Clip == null) return;
            _instance.PlayNow(slot);
        }

        void PlayNow(SoundSlot slot)
        {
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(slot, out float last) && now - last < slot.MinGap) return;
            _lastPlayed[slot] = now;
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.Stop();
            voice.clip = slot.Clip;
            voice.volume = slot.Volume;
            voice.pitch = 1f + Random.Range(-slot.PitchJitter, slot.PitchJitter);
            voice.Play();
        }
    }
}
