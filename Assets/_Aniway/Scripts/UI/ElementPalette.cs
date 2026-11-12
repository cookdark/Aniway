using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>화면에서 쓰는 속성 이름과 색(SFR-036), 오염된 모습의 색(SFR-040). 디자인이 정해지면 이 에셋만 바꾼다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Element Palette", fileName = "ElementPalette")]
    public class ElementPalette : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Element Element;
            public string DisplayName;
            public Color Color = Color.white;
            [Tooltip("속성 아이콘(UI/Sprites/Start/Icons/element_속성.png)")]
            public Sprite Icon;
        }

        public Entry[] Entries = new Entry[0];
        [Tooltip("적(오염된 동물)의 그림에 곱하는 색. 탁한 초록·보라·회색 계열")]
        public Color CorruptedTint = Color.gray;

        public Entry Find(Element element)
        {
            foreach (Entry entry in Entries)
                if (entry.Element == element) return entry;
            return null;
        }

        /// <summary>속성 색. 팔레트에 없는 속성(없음 등)이면 흰색.</summary>
        public Color ColorOf(Element element)
        {
            Entry entry = Find(element);
            return entry != null ? entry.Color : Color.white;
        }
    }
}
