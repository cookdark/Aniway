using UnityEngine;
using UnityEngine.Audio;

namespace AniWay
{
    /// <summary>메뉴 화면의 시간·기본값을 한 곳에 둔다. 코드를 고치지 않고 Inspector에서 바꾼다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Menu Data", fileName = "MenuData")]
    public class MenuData : ScriptableObject
    {
        [Header("화면 전환")]
        [Tooltip("어두워지는 시간과 밝아지는 시간(초). 둘을 더한 시간 + 불러오기가 1초 안이어야 한다(PER-004)")]
        [Min(0.01f)] public float FadeSeconds = 0.25f;
        [Tooltip("동물 선택에서 출발하면 넘어갈 씬 이름. Build Settings에 들어 있어야 한다")]
        public string FirstScene = "Test_RunStart";
        [Tooltip("타이틀 씬 이름(일시정지의 '타이틀로'). Build Settings에 들어 있어야 한다")]
        public string TitleScene = "Title";
        [Tooltip("파티가 모두 쓰러진 뒤 게임 오버 창이 뜰 때까지(초, 게임 시간). 시험값")]
        [Min(0f)] public float GameOverDelay = 1f;

        [Header("화면 설정 (INR-002)")]
        [Tooltip("고를 수 있는 해상도. 모두 16:9")]
        public Vector2Int[] Resolutions = { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) };
        [Tooltip("처음 해상도 = Resolutions의 몇 번째 칸인가")]
        [Min(0)] public int DefaultResolution = 2;
        public bool DefaultFullscreen = true;

        [Header("소리")]
        [Tooltip("전체 → 효과음·배경음 그룹이 있는 믹서")]
        public AudioMixer Mixer;
        [Tooltip("믹서에서 공개한(Expose) 음량 칸 이름")]
        public string MasterParameter = "MasterVolume";
        public string SfxParameter = "SfxVolume";
        public string BgmParameter = "BgmVolume";
        [Tooltip("처음 음량(0~1)")]
        [Range(0f, 1f)] public float DefaultMaster = 0.8f;
        [Range(0f, 1f)] public float DefaultSfx = 0.8f;
        [Range(0f, 1f)] public float DefaultBgm = 0.8f;
        [Tooltip("설정 창 −/+ 한 번에 바뀌는 음량(0.1 = 10%, 시험값)")]
        [Range(0.01f, 0.5f)] public float VolumeStep = 0.1f;
        [Tooltip("버튼을 누를 때 나는 소리(SFR-039). 지금은 임시 클릭음")]
        public AudioClip ClickSound;
    }
}
