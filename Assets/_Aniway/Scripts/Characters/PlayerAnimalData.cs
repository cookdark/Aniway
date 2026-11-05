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
    }
}
