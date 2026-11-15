using UnityEngine;

namespace AniWay
{
    /// <summary>소리 칸 하나: 어떤 파일을, 얼마나 크게, 높이를 얼마나 흔들어, 같은 소리를 몇 초 안에는 다시 내지 않을지.</summary>
    [System.Serializable]
    public class SoundSlot
    {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("높이(피치)를 1 ± 이 값 안에서 무작위로 — 같은 소리가 기계적으로 들리지 않게. 0이면 그대로")]
        [Range(0f, 0.3f)] public float PitchJitter;
        [Tooltip("이 시간(초) 안에 같은 칸이 또 불리면 한 번만 낸다(한 프레임에 몰릴 때)")]
        [Min(0f)] public float MinGap = 0.03f;
    }
}
