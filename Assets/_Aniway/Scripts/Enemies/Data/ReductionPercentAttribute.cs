using UnityEngine;

namespace AniWay
{
    /// <summary>곱하는 값 칸(예: 0.3)에 붙이면, 인스펙터가 지금 값으로 '몇 % 감소'를 계산해 칸 이름과 설명에 보여 준다.
    /// 설명 글에 숫자를 적어 두면 값을 바꿀 때 글이 어긋나서, 글이 값을 따라가게 했다. 그리는 쪽은 ReductionPercentDrawer.</summary>
    public sealed class ReductionPercentAttribute : PropertyAttribute
    {
        public readonly string Target;   // 무엇에 곱하는 값인가(예: "걷는 속도")

        public ReductionPercentAttribute(string target) => Target = target;
    }
}
