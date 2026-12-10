using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Animal Data")]
    public sealed class PlayerAnimalData : ScriptableObject
    {
        public string AnimalId;
        public string DisplayName;
        public string EnglishName;
        public Element Element;
        public PlayerTraitKind NativeTraits;
        public PlayerHealthData HealthData;
        public PlayerSatietyData SatietyData;
        [Min(0f), Tooltip("기본 이동 속도(초당 거리). 0이면 몸체의 기본값을 사용합니다.")]
        public float MoveSpeed;
        public Color BodyColor = Color.white;
        public RuntimeAnimatorController BodyAnimation;
        [Tooltip("발 기준의 몸체 충돌 영역. 크기가 0이면 프리팹의 기본 판정을 사용합니다.")]
        public Rect BodyCollision;
        [Min(0f), Tooltip("발 기준 체력바의 머리 높이입니다. 0이면 현재 몸 그림과 충돌 영역에서 높이를 구합니다.")]
        public float HealthBarHeadHeight;
        public Color BodyTint => BodyAnimation != null ? Color.white : BodyColor;
    }
}
