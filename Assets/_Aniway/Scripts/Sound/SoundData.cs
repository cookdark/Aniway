using UnityEngine;
using UnityEngine.Audio;

namespace AniWay
{
    /// <summary>소리 데이터 한 곳: 순간(칸)마다 파일·음량·높이 흔들기, 배경 음악 6곡, 믹서 그룹. 모두 시험값이라 Inspector에서 바꾼다.
    /// Resources 폴더에 두어 이름으로 읽는다(SfxPlayer·MusicPlayer·SoundCues). 파일은 메뉴 AniWay → 소리 데이터 만들기가 이름으로 채운다.</summary>
    [CreateAssetMenu(menuName = "AniWay/소리 데이터", fileName = ResourceName)]
    public class SoundData : ScriptableObject
    {
        public const string ResourceName = "SoundData";

        public static SoundData Load() => Resources.Load<SoundData>(ResourceName);

        [Header("믹서 — 설정 창의 효과음·배경 음악 음량을 따른다")]
        public AudioMixerGroup SfxGroup;
        public AudioMixerGroup BgmGroup;

        [Header("배경 음악")]
        public AudioClip MusicTitle;
        public AudioClip MusicLab, MusicSwamp, MusicDesert, MusicBoss, MusicEnding;
        [Tooltip("배경 음악 기본 크기(효과음보다 작게)")]
        [Range(0f, 1f)] public float MusicVolume = 0.45f;
        [Tooltip("곡을 바꿀 때 엇갈려 바꾸는 시간(초)")]
        [Min(0f)] public float CrossfadeSeconds = 1f;
        [Tooltip("게임 오버 때 음악이 줄어들어 멈추는 시간(초)")]
        [Min(0f)] public float GameOverFadeSeconds = 1.5f;

        [Header("규칙")]
        [Tooltip("적에게 준 직접 피해가 이 값 이상이면 '강타' 소리")]
        [Min(1)] public int HeavyHitDamage = 20;
        [Tooltip("정화하는 동안 '똑딱' 소리 간격(초)")]
        [Min(0.05f)] public float PurifyPulseInterval = 0.25f;

        [Header("기본 공격")]
        public SoundSlot AttackFox = Jittered(), AttackRhino = Jittered(), AttackCobra = Jittered();
        public SoundSlot AttackTurtle = Jittered(), AttackRoadrunner = Jittered(), AttackPlatypus = Jittered();

        [Header("맞음·처치")]
        public SoundSlot Hit = Jittered();
        [Tooltip("직접 피해가 HeavyHitDamage 이상")]
        public SoundSlot HitHeavy = Jittered();
        public SoundSlot PlayerHurt = new SoundSlot();
        public SoundSlot EnemyDie = new SoundSlot();
        [Tooltip("잡몹이 처음 약해질 때(정화 가능)")]
        public SoundSlot Weaken = new SoundSlot();
        [Tooltip("화상·중독 지속 피해")]
        public SoundSlot DotTick = new SoundSlot { MinGap = 0.15f };

        [Header("이동·교대·예고")]
        public SoundSlot Dash = new SoundSlot();
        [Tooltip("큰길달리기새 습성(대시 2연속)이 있을 때의 대시")]
        public SoundSlot WindStepDash = new SoundSlot();
        public SoundSlot Swap = new SoundSlot();
        [Tooltip("적·보스가 공격 예고를 보이기 시작할 때")]
        public SoundSlot Telegraph = new SoundSlot { MinGap = 0.1f };

        [Header("상성 순간")]
        [Tooltip("껍질에 막힘")]
        public SoundSlot Blocked = new SoundSlot();
        [Tooltip("격앙으로 피해가 줄어든 보스를 직접 때림 — 평소 타격음 대신(껍질 막힘과 같은 소리, 조금 작게)")]
        public SoundSlot BossGuarded = new SoundSlot { Volume = 0.8f, PitchJitter = 0.06f, MinGap = 0.08f };
        [Tooltip("껍질을 뚫음 — 아직 표시가 없어 연결하지 않았다(칸만)")]
        public SoundSlot Pierce = new SoundSlot();
        [Tooltip("감지 파동 마비로 공격 예고가 끊김")]
        public SoundSlot Cancel = new SoundSlot();
        [Tooltip("대지 돌진 속박")]
        public SoundSlot Bind = new SoundSlot();
        [Tooltip("넉백으로 벽에 부딪힘")]
        public SoundSlot WallHit = new SoundSlot();

        [Header("고유 스킬·보호막")]
        public SoundSlot FoxLeap = new SoundSlot(), FoxLand = new SoundSlot();
        public SoundSlot RhinoCharge = new SoundSlot(), RhinoSlam = new SoundSlot();
        public SoundSlot WindGather = new SoundSlot(), PlatypusZap = new SoundSlot();
        public SoundSlot CobraFang = new SoundSlot();
        [Tooltip("독니가 부딪혀 터짐")]
        public SoundSlot CobraPop = new SoundSlot();
        public SoundSlot TurtleShield = new SoundSlot(), ShieldHit = new SoundSlot(), ShieldBreak = new SoundSlot();

        [Header("정화·음식")]
        public SoundSlot PurifyStart = new SoundSlot(), PurifyPulse = new SoundSlot(), PurifyCancel = new SoundSlot();
        [Tooltip("잡몹 정화 완료·기둥 하나 정화 완료")]
        public SoundSlot Purified = new SoundSlot();
        public SoundSlot Eat = new SoundSlot(), Pickup = new SoundSlot();

        [Header("방·보스·드론")]
        [Tooltip("보스 방 문이 닫힐 때·열릴 때")]
        public SoundSlot DoorLock = new SoundSlot(), DoorOpen = new SoundSlot();
        public SoundSlot StageStart = new SoundSlot();
        public SoundSlot BossIntro = new SoundSlot();
        [Tooltip("보스 약해짐(35%)")]
        public SoundSlot BossBreak = new SoundSlot();
        [Tooltip("보스 처치·정화")]
        public SoundSlot BossDown = new SoundSlot();
        public SoundSlot DroneSpawn = new SoundSlot();
        [Tooltip("드론 파괴(쓰러뜨림·보스가 치움)")]
        public SoundSlot Explosion = new SoundSlot();

        [Header("작별·게임 오버")]
        public SoundSlot Devour = new SoundSlot(), Homecoming = new SoundSlot(), Blessing = new SoundSlot();
        public SoundSlot GameOver = new SoundSlot();

        // 자주 나는 소리(기본 공격·맞음)는 높이를 조금씩 흔든다(0.92~1.08)
        static SoundSlot Jittered() => new SoundSlot { PitchJitter = 0.08f };
    }
}
