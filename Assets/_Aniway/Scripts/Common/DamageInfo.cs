using UnityEngine;

namespace AniWay
{
    /// <summary>피해 한 번의 정보. 때리는 쪽이 채워서 맞는 쪽(IDamageable)에 넘긴다.
    /// 숫자 하나가 아니라 묶음으로 넘기는 이유: 맞는 쪽이 속성 표시와 쓰러짐 원인 기록까지 처리해야 하기 때문.
    /// 상태 효과(넉백 포함)는 여기에 넣지 않는다. 넉백은 바람 속성의 상태 효과라서(SFR-008) 따로 요청한다.</summary>
    public struct DamageInfo
    {
        public int Amount;          // 피해량
        public Element Element;     // 속성 (상태 효과는 맞는 쪽이 정한다)
        public string AttackName;   // 어떤 공격이었나 (로그·쓰러짐 원인 기록용)
        public GameObject Source;   // 누가 때렸나
        internal bool IsBasicAttack; // 플레이어 기본 공격에서 나온 피해인가
    }
}
