using UnityEngine;

namespace AniWay
{
    /// <summary>맞음 연출 값 한곳(적·플레이어 공통): 흰 실루엣 재질, 번쩍임 색·시간, 찌그러뜨림 비율·시간. 모두 시험값이다(명세서에 없다).
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 씬·프리팹에 연결하지 않아도 된다.
    /// 메뉴 'AniWay → 맞음 연출 입히기'가 만든다. 코드를 고치지 않고 Inspector에서 바꾼다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/맞음 연출 데이터", fileName = ResourceName)]
    public class HitFxData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "HitFxData";

        [Tooltip("흰 실루엣 재질(SpriteFlash). 번쩍임이 안 보이면 SpriteFlash_Fallback으로 바꾼다. 비우면 번쩍임 없이 찌그러뜨림만 하고, 보스 덮개는 예전 둥근 원으로 그린다")]
        public Material FlashMaterial;

        [Header("맞음 — 적은 직접 피해·껍질 피해에만(상태 효과 틱에는 하지 않는다), 플레이어는 맞았을 때(무적이면 안 맞음)")]
        public Color FlashColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("번쩍임이 사라지는 시간(초)")]
        public float FlashSeconds = 0.08f;
        [Tooltip("맞은 순간의 크기 비율(가로, 세로). 1보다 크면 늘어나고 작으면 줄어든다")]
        public Vector2 Squash = new Vector2(1.15f, 0.85f);
        [Tooltip("원래 크기로 돌아오는 시간(초)")]
        public float SquashSeconds = 0.12f;

        /// <summary>Resources 폴더에서 이름으로 읽는다. 없으면 null. Unity가 한 번 읽은 에셋은 기억해 두므로 여러 번 불러도 같은 것이 온다.</summary>
        public static HitFxData Load() => Resources.Load<HitFxData>(ResourceName);
    }
}
