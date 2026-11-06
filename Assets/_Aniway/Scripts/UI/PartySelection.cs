using System.Collections.Generic;

namespace AniWay
{
    /// <summary>동물 고르기 규칙(Unity 없이 시험할 수 있게 화면과 나눴다). 동물은 0부터 매긴 번호로 다룬다.
    /// 고른 순서를 목록 하나에 담는다 → 목록의 자리 + 1이 번호키다. 빼면 뒤의 동물이 한 칸씩 당겨져 번호가 저절로 다시 매겨진다.</summary>
    public class PartySelection
    {
        readonly List<int> _picked = new List<int>();
        readonly int _animalCount;
        readonly int _partySize;
        readonly System.Random _rng;

        public PartySelection(int animalCount, int partySize, System.Random rng)
        {
            _animalCount = animalCount;
            _partySize = partySize;
            _rng = rng;
        }

        /// <summary>고른 순서. 0번이 번호키 1이다.</summary>
        public IReadOnlyList<int> Picked => _picked;
        public bool IsFull => _picked.Count == _partySize;

        /// <summary>번호키(1·2·3). 안 골랐으면 0.</summary>
        public int OrderOf(int animal) => _picked.IndexOf(animal) + 1;

        /// <summary>안 고른 동물이면 넣고, 고른 동물이면 뺀다. 다 찼으면 더 넣지 않는다. 바뀌었으면 true.</summary>
        public bool Toggle(int animal)
        {
            if (animal < 0 || animal >= _animalCount) return false;
            if (_picked.Remove(animal)) return true;
            if (IsFull) return false;
            _picked.Add(animal);
            return true;
        }

        public void Clear() => _picked.Clear();

        /// <summary>무작위로 다시 고른다: 번호를 섞어(피셔–예이츠) 앞에서부터 파티 수만큼. 순서도 무작위다.</summary>
        public void PickRandom()
        {
            var all = new List<int>();
            for (int i = 0; i < _animalCount; i++) all.Add(i);
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (all[i], all[j]) = (all[j], all[i]);
            }
            _picked.Clear();
            for (int i = 0; i < _partySize && i < all.Count; i++) _picked.Add(all[i]);
        }

        /// <summary>안 고른 동물(번호 순서). 이번 판의 적이 된다.</summary>
        public List<int> Unpicked()
        {
            var rest = new List<int>();
            for (int i = 0; i < _animalCount; i++)
                if (!_picked.Contains(i)) rest.Add(i);
            return rest;
        }
    }
}
