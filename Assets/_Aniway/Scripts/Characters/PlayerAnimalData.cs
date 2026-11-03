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
        public Color BodyColor = Color.white;
    }
}
