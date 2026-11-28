using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>ReductionPercent가 붙은 칸을 그린다. 칸 이름 뒤에 '(70% 감소)'를 붙이고,
    /// 마우스를 올리면 나오는 설명도 지금 값으로 쓴다. 0.3이면 1 − 0.3 = 0.7 → 70% 감소.</summary>
    [CustomPropertyDrawer(typeof(ReductionPercentAttribute))]
    public sealed class ReductionPercentDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var info = (ReductionPercentAttribute)attribute;
            float value = property.floatValue;
            int percent = Mathf.RoundToInt((1f - value) * 100f);
            string change = percent >= 0 ? $"{percent}% 감소" : $"{-percent}% 증가";
            var shown = new GUIContent($"{label.text} ({change})", $"{info.Target}에 곱하는 값. 지금 {value:0.##} = {change}");
            EditorGUI.PropertyField(position, property, shown);
        }
    }
}
