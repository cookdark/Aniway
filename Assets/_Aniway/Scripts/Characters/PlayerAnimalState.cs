using System;
using UnityEngine;

namespace AniWay
{
    // 한 판의 현재 상태입니다. 데이터 에셋에는 HP·포만감의 현재값을 쓰지 않습니다.
    public sealed class PlayerAnimalState
    {
        public PlayerAnimalData Data { get; }
        public int Hp { get; private set; }
        public float Satiety { get; private set; }
        public PlayerAnimalStatus Status { get; private set; }
        private float _maxHpMultiplier = 1f;
        public int MaxHp => Mathf.Max(1, Mathf.RoundToInt(Data.HealthData.MaxHp * _maxHpMultiplier));
        public float MaximumSatiety => Mathf.Max(0f, Data.SatietyData.Maximum);
        public bool IsPlayable => Status == PlayerAnimalStatus.Available && Hp > 0;
        internal event Action<int> HpRestored;

        public PlayerAnimalState(PlayerAnimalData data)
        {
            Data = data;
            Hp = MaxHp;
            Satiety = Mathf.Clamp(data.SatietyData.InitialSatiety, 0f, MaximumSatiety);
        }

        public void LoseHp(int amount)
        {
            if (!IsPlayable || amount <= 0) return;
            Hp = Mathf.Max(0, Hp - amount);
            if (Hp == 0) Status = PlayerAnimalStatus.Defeated;
        }

        public void RestoreHp(int amount)
        {
            if (!IsPlayable || amount <= 0) return;
            SetRecoveredHp(Hp + Mathf.Min(amount, MaxHp - Hp));
        }

        public bool TrySpendSatiety(float amount)
        {
            if (!IsPlayable || Satiety <= 0f || amount < 0f || Satiety < amount) return false;
            Satiety -= amount;
            return true;
        }

        internal bool DrainSatiety(float amount)
        {
            if (!IsPlayable || Satiety <= 0f || amount <= 0f) return false;
            Satiety = Mathf.Max(0f, Satiety - amount);
            return true;
        }

        public void RestoreSatiety(float amount)
        {
            if (amount > 0f) Satiety = Mathf.Min(MaximumSatiety, Satiety + amount);
        }

        internal void RecoverAfterStage()
        {
            if (Status == PlayerAnimalStatus.Consumed || Status == PlayerAnimalStatus.Returned) return;
            Status = PlayerAnimalStatus.Available;
            SetRecoveredHp(MaxHp);
        }

        private void SetRecoveredHp(int hp)
        {
            int previous = Hp;
            Hp = hp;
            if (Hp > previous) HpRestored?.Invoke(previous);
        }

        // 최대 HP 버프입니다. 최대치가 늘면 늘어난 만큼 현재 HP도 더하고, 줄면 넘치는 만큼만 깎습니다.
        internal void SetMaxHpMultiplier(float multiplier)
        {
            int before = MaxHp;
            _maxHpMultiplier = Mathf.Max(0f, multiplier);
            if (IsPlayable) Hp = Mathf.Clamp(Hp + Mathf.Max(0, MaxHp - before), 1, MaxHp);
        }

        internal void SurviveWithHp(int hp)
        {
            if (IsPlayable) Hp = Mathf.Clamp(hp, 1, MaxHp);
        }

        public bool MarkRemoved(PlayerAnimalStatus status)
        {
            if (Status == PlayerAnimalStatus.Consumed || Status == PlayerAnimalStatus.Returned ||
                (status != PlayerAnimalStatus.Consumed && status != PlayerAnimalStatus.Returned)) return false;
            Status = status;
            return true;
        }
    }
}
