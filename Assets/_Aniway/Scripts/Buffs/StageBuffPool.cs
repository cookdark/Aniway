using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>한 스테이지의 버프 후보군. 보스를 클리어하면 여기서 서로 다른 버프 OfferCount개를 무작위로 보여 준다.</summary>
    [CreateAssetMenu(menuName = "AniWay/Buffs/Stage Buff Pool", fileName = "BuffPool_Stage")]
    public class StageBuffPool : ScriptableObject
    {
        [Min(1)] public int Stage = 1;
        [Tooltip("한 번에 보여 줄 버프 수")]
        [Min(1)] public int OfferCount = 2;
        public BuffData[] Candidates = new BuffData[0];

        /// <summary>후보 중 지금 적용할 수 있는 것만 모아 섞고, 앞에서 OfferCount개만 남긴다(부분 피셔–예이츠 섞기).
        /// 같은 에셋은 한 번만 넣으므로 늘 서로 다른 버프가 나온다. 모든 후보가 뽑힐 확률은 같다.</summary>
        public void Draw(List<BuffData> result)
        {
            result.Clear();
            foreach (BuffData buff in Candidates)
                if (buff != null && PlayerBuffs.IsConnected(buff.Stat) && !result.Contains(buff)) result.Add(buff);

            int count = Mathf.Min(OfferCount, result.Count);
            for (int i = 0; i < count; i++)
            {
                // 아직 안 뽑힌 칸(i번부터 끝까지) 중 하나를 골라 i번 칸과 바꾼다
                int pick = Random.Range(i, result.Count);
                (result[i], result[pick]) = (result[pick], result[i]);
            }
            result.RemoveRange(count, result.Count - count);
        }
    }
}
