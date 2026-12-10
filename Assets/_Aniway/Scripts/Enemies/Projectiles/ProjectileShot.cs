using UnityEngine;

namespace AniWay
{
    /// <summary>탄 한 발의 값 묶음. 쏘는 쪽(잡몹 공격·보스 패턴·탄막 장치)이 채워서 탄에 넘긴다.
    /// 탄은 쏠 때 값을 복사해 두므로, 쏜 쪽이 먼저 사라져도 끝까지 날아간다.</summary>
    public struct ProjectileShot
    {
        public float Speed;
        public float MaxDistance;
        public float HomingDegreesPerSecond;   // 0이면 직진
        public int Damage;                     // 쏠 때 계산한 피해(난이도 배율 포함)
        public Element Element;
        public string AttackName;
        public GameObject Source;              // 누가 쐈나(피해 정보에 넣는다)
        public LayerMask TargetLayers;
        public LayerMask WallLayers;
        public BossPlayerEffect BossEffect;
        public float BossEffectSeconds;
        public Transform Target;               // 유도할 대상. 직진이면 비어도 된다
        public FxSlot FlightArt;
        public FxSlot ImpactArt;
    }
}
