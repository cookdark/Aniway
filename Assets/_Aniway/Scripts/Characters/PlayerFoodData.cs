using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Food Data")]
    public sealed class PlayerFoodData : ScriptableObject
    {
        [Min(1)] public int Capacity = 10;
        [Min(0.01f)] public float PickupRadius = 0.65f;
        [Min(0.01f)] public float MagnetRadius = 2f;
        [Min(0.01f)] public float MagnetSpeed = 8f;
        [Min(0f)] public float PickupDelay = 0.2f;
        [Min(0f)] public float TotalSatietyRecovery = 60f;
        public Color MeatColor = new Color(1f, 0.35f, 0.25f);
        public Color BerryColor = new Color(0.55f, 0.95f, 0.2f);
    }
}
