namespace AniWay
{
    // 한 판의 작별 이력입니다. 동물의 원래 번호는 바뀌지 않습니다.
    public sealed class PlayerFarewellRecord
    {
        public int Stage { get; }
        public int SlotIndex { get; }
        public string AnimalId { get; }
        public PlayerAnimalStatus Method { get; }

        public PlayerFarewellRecord(int stage, int slotIndex, string animalId, PlayerAnimalStatus method)
        {
            Stage = stage;
            SlotIndex = slotIndex;
            AnimalId = animalId;
            Method = method;
        }
    }
}
