using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>보스 연출 값 한곳: 몸 색, 35% 순간·격앙·기절·정화·처치 때의 색·시간·크기·글자. 모두 시험값이다(명세서에 없다).
    /// 코드를 고치지 않고 Inspector에서 바꾼다. 보스 데이터(BossData.Fx)가 이 에셋을 가리킨다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 연출 데이터", fileName = "BossFx_Researcher")]
    public class BossFxData : ScriptableObject
    {
        [Header("그림·글꼴·입력")]
        [Tooltip("퍼지는 고리 그림(가운데가 빈 원)")]
        public Sprite RingSprite;
        [Tooltip("꽉 찬 원 그림(오라·덮개·처치 번쩍임)")]
        public Sprite DiscSprite;
        [Tooltip("기절 별 그림(네모를 45° 돌려 마름모로 쓴다)")]
        public Sprite StarSprite;
        [Tooltip("흰 실루엣 재질을 읽어 올 전투 연출 데이터(재질은 한곳에만 둔다). 비어 있으면 몸 위 덮개를 예전처럼 둥근 원으로 그린다")]
        public CombatFxData CombatFx;
        public TMP_FontAsset Font;
        [Tooltip("정화 키 이름을 읽어 올 입력 설정(PlayerControls)")]
        public InputActionAsset Controls;
        public string PurifyAction = "Player/Purify";

        [Header("몸 색 — 오염 색(탁한 초록회색). 상태 효과 색은 이 위에 섞인다")]
        public Color BodyColor = new Color(0.47f, 0.55f, 0.42f);

        [Header("35% 순간(1초 무적 전환)")]
        [Tooltip("무적인 동안 흰 덮개가 이 간격(초)으로 켜졌다 꺼진다")]
        public float FlashBlinkSeconds = 0.08f;
        public Color FlashColor = new Color(1f, 1f, 1f, 0.85f);
        public float WeakenShakeSeconds = 0.35f;
        [Tooltip("흔들림 크기(m)")]
        public float WeakenShakeAmplitude = 0.25f;
        public Color WeakenColor = new Color(0.8f, 0.45f, 1f);
        [Tooltip("퍼지는 고리의 끝 반지름(m)")]
        public float WeakenRingRadius = 3f;
        public string WeakenText = "약해짐!";

        [Header("격앙 — 몸 뒤 오라")]
        public Color AuraColor = new Color(1f, 0.42f, 0.18f, 0.6f);
        [Tooltip("1초에 몇 번 맥박치는지")]
        public float AuraPulsePerSecond = 1f;
        [Tooltip("몸 크기에 곱하는 오라 크기(작을 때·클 때)")]
        public float AuraScaleMin = 1.15f;
        public float AuraScaleMax = 1.35f;
        [Tooltip("작아졌을 때의 진하기(커졌을 때를 1로 본 비율)")]
        [Range(0f, 1f)] public float AuraMinAlpha = 0.5f;

        [Header("기둥")]
        public Color PillarAppearColor = new Color(0.62f, 0.3f, 0.85f);
        public Color PillarDoneColor = new Color(0.6f, 0.9f, 1f);
        public float PillarRingRadius = 1.5f;
        [Tooltip("{0} 자리에 정화 키 이름이 들어간다")]
        public string PillarPrompt = "[{0}] 정화";
        [Tooltip("기둥 가운데에서 안내 글자까지의 높이(m)")]
        public float PillarPromptHeight = 0.9f;

        [Header("영구 기절")]
        [Tooltip("기절한 몸 위의 회색 덮개")]
        public Color StunTint = new Color(0.55f, 0.55f, 0.6f, 0.5f);
        public Color StarColor = new Color(1f, 0.88f, 0.3f);
        public int StarCount = 3;
        [Tooltip("별 한 변(m)")]
        public float StarSize = 0.22f;
        [Tooltip("별이 도는 원의 반지름(m)")]
        public float StarOrbitRadius = 0.55f;
        [Tooltip("1초에 몇 바퀴 도는지")]
        public float StarTurnsPerSecond = 0.7f;
        [Tooltip("도는 원의 세로를 이 비율로 눌러 위에서 비스듬히 본 모양으로")]
        [Range(0.1f, 1f)] public float StarOrbitFlatten = 0.35f;
        [Tooltip("몸 가장자리에서 별까지의 높이(m)")]
        public float StarHeight = 0.3f;
        public float StunShakeSeconds = 0.25f;
        public float StunShakeAmplitude = 0.15f;
        public float StunRingRadius = 2f;
        public string StunText = "기절";
        [Tooltip("{0} 자리에 정화 키 이름이 들어간다")]
        public string BodyPrompt = "[{0}] 길게 눌러 정화";

        [Header("정화 중·정화 완료")]
        [Tooltip("{0} 자리에 진행도(%)가 들어간다")]
        public string PurifyingText = "정화 중 {0}%";
        [Tooltip("정화가 끝나 갈수록 덮개가 이 색이 된다(기둥과 같은 하늘색)")]
        public Color CleanColor = new Color(0.6f, 0.9f, 1f, 0.85f);
        public string PurifiedText = "정화 완료";
        public float PurifiedShakeSeconds = 0.25f;
        public float PurifiedShakeAmplitude = 0.15f;

        [Header("처치")]
        public Color KilledColor = new Color(0.8f, 0.45f, 1f);
        public Color KilledFlashColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("처치 순간 흰 원의 크기(몸 반지름에 곱함)와 시간(초)")]
        public float KilledFlashScale = 1.6f;
        public float KilledFlashSeconds = 0.25f;
        public string KilledText = "처치";
        public float KilledShakeSeconds = 0.5f;
        public float KilledShakeAmplitude = 0.4f;

        [Header("마무리 공통")]
        public int FinishRingCount = 2;
        [Tooltip("고리끼리의 시작 간격(초)")]
        public float FinishRingGap = 0.15f;
        public float FinishRingRadius = 4f;
        [Tooltip("고리가 다 퍼지는 시간(초)")]
        public float RingSeconds = 0.6f;

        [Header("글자")]
        [Tooltip("글자 크기(TextMeshPro 크기 — 10이면 약 1m)")]
        public float TextSize = 4.5f;
        public Color TextColor = Color.white;
        [Tooltip("몸 가장자리에서 안내 글자까지의 높이(m)")]
        public float TextHeight = 1.1f;
        [Tooltip("몸 가장자리에서 잠깐 뜨는 글자까지의 높이(m)")]
        public float PopupHeight = 0.55f;
        [Tooltip("잠깐 뜨는 글자(약해짐!·처치·정화 완료)가 보이는 시간(초)과 떠오르는 높이(m)")]
        public float PopupSeconds = 1.5f;
        public float PopupRise = 0.6f;

        /// <summary>입력 설정에서 정화 키 이름을 읽는다(지금은 R). 키 바꾸기 기능이 생기면 PlayerInputReader에서 읽게 바꾼다.
        /// 바인딩 경로(&lt;Keyboard&gt;/space)를 장치 없이 사람이 읽는 글자로 바꾼다 → Input System에 정해 둔 키 이름(Space)이라 맥 입력기(한글이면 글자 키가 한글로 나옴)와 상관없다.
        /// GetBindingDisplayString은 지금 키보드 배열의 글자를 돌려주므로 쓰지 않는다.</summary>
        public string PurifyKeyName()
        {
            InputAction action = Controls != null ? Controls.FindAction(PurifyAction) : null;
            if (action == null) return "?";
            foreach (InputBinding binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite) continue;
                string key = InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                if (!string.IsNullOrEmpty(key)) return key;
            }
            return "?";
        }
    }
}
