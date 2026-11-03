using System;
using UnityEngine;

namespace AniWay
{
    // 번호키 슬롯은 고정합니다. 빈칸이 생겨도 다른 동물의 번호를 당기지 않습니다.
    [Serializable]
    public sealed class PlayerAnimalSlot
    {
        [SerializeField] private PlayerAnimalData _data;
        [SerializeField] private PlayerAttackBehaviour _attack;
        [SerializeField] private PlayerSkillBehaviour _skill;

        public PlayerAnimalData Data => _data;
        public PlayerAttackBehaviour Attack => _attack;
        public PlayerSkillBehaviour Skill => _skill;
    }
}
