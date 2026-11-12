using UnityEngine;

namespace AniWay
{
    /// <summary>전투 연출 값 한곳: 흰 실루엣 재질, 맞음·교대 때의 번쩍임 색·시간과 찌그러뜨림 비율·시간. 모두 시험값이다(명세서에 없다).
    /// 코드를 고치지 않고 Inspector에서 바꾼다. 메뉴 'AniWay → 전투 연출 입히기'가 만들고 PlayerBase와 보스 연출 데이터에 잇는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/전투 연출 데이터", fileName = "CombatFxData")]
    public class CombatFxData : ScriptableObject
    {
        [Header("그림")]
        [Tooltip("흰 실루엣 재질(SpriteFlash). 번쩍임이 안 보이면 SpriteFlash_Fallback으로 바꾼다. 비우면 번쩍임 없이 찌그러뜨림만 한다")]
        public Material FlashMaterial;

        [Header("맞음(플레이어·적 공통) — 직접 피해·껍질 피해에만, 상태 효과 피해에는 하지 않는다")]
        public Color HitFlashColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("번쩍임이 사라지는 시간(초)")]
        public float HitFlashSeconds = 0.08f;
        [Tooltip("맞은 순간의 크기 비율(가로, 세로). 1보다 크면 늘어나고 작으면 줄어든다")]
        public Vector2 HitSquash = new Vector2(1.15f, 0.85f);
        [Tooltip("원래 크기로 돌아오는 시간(초)")]
        public float HitSquashSeconds = 0.12f;

        [Header("교대 — 들어온 동물이 '펑' 하고 나타난다")]
        public Color SwapFlashColor = new Color(1f, 1f, 1f, 0.9f);
        public float SwapFlashSeconds = 0.1f;
        [Tooltip("교대 순간의 크기 배율(가로·세로 같이)")]
        public float SwapPopScale = 1.25f;
        public float SwapPopSeconds = 0.15f;

        [Header("교대 공격 — 터진 자리의 연기와 범위 고리")]
        [Tooltip("발밑 연기(메뉴가 만든 파티클 프리팹). 비우면 연기 없이")]
        public ParticleSystem SwapSmoke;
        [Tooltip("퍼지는 고리 그림(가운데가 빈 원)과 옅은 원 그림")]
        public Sprite RingSprite;
        public Sprite DiscSprite;
        [Tooltip("고리가 교대 공격 반지름까지 퍼지는 시간(초). 색은 들어온 동물의 속성 색")]
        public float SwapRingSeconds = 0.3f;
        [Tooltip("고리 안을 채우는 옅은 원의 진하기")]
        [Range(0f, 1f)] public float SwapDiscAlpha = 0.25f;

        [Header("스킬 시전 — 원래 속성 색 파티클 + 지금 동물 속성 색 고리")]
        [Tooltip("시전 파티클(메뉴가 만든 프리팹). 색은 쓸 때마다 스킬의 원래 속성 색으로 칠한다. 비우면 파티클 없이")]
        public ParticleSystem CastSparks;
        [Tooltip("지금 동물 속성 색 고리의 끝 반지름(m)과 퍼지는 시간(초)")]
        public float CastRingRadius = 1.2f;
        public float CastRingSeconds = 0.25f;

        [Header("자동 교대(쓰러져서 바뀜) — 아주 약한 화면 흔들림")]
        public float AutoSwapShakeSeconds = 0.15f;
        [Tooltip("흔들림 크기(m). 보스 약해짐은 0.25")]
        public float AutoSwapShakeAmplitude = 0.06f;
    }
}
