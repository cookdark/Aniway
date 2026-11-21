using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>패턴 한 번의 조준. 예고를 시작할 때 고정해서 공격까지 그대로 쓴다.
    /// 패턴 데이터(에셋)는 여러 번 공유되니 한 번의 값은 여기에 담는다.</summary>
    public class BossCast
    {
        internal Vector2 Origin;
        public Vector2 Aim;
        public Vector2 Dir;
        internal Vector2? StepDestination;
        public readonly List<Vector2> Spots = new List<Vector2>();
    }
}
