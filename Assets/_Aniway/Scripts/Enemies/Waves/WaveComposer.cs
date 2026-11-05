using System.Collections.Generic;

namespace AniWay
{
    /// <summary>웨이브 하나에 어떤 적이 몇 마리 나올지 정한다.
    /// 적 3종이 한 마리씩 먼저 들어가고(어느 종부터인지는 웨이브마다 돌린다), 나머지는 무작위로 채운 뒤 순서를 섞는다.</summary>
    public static class WaveComposer
    {
        /// <param name="firstFoe">몇 번째 종부터 넣나. 웨이브 번호를 넘기면 웨이브마다 첫 종이 바뀐다</param>
        public static List<EnemyBrain> Compose(EnemyBrain[] foes, int count, int firstFoe, System.Random rng)
        {
            var wave = new List<EnemyBrain>(count);
            for (int i = 0; i < foes.Length && wave.Count < count; i++)
                wave.Add(foes[(i + firstFoe) % foes.Length]);   // 나머지 연산: 끝을 넘으면 처음으로 돌아간다
            while (wave.Count < count) wave.Add(foes[rng.Next(foes.Length)]);
            Shuffle(wave, rng);
            return wave;
        }

        /// <summary>피셔-예이츠 섞기: 뒤에서부터 한 칸씩, 자기 앞쪽(자기 포함)의 무작위 칸과 맞바꾼다.
        /// 뽑는 횟수가 항상 '칸 수 − 1'이라, 같은 시드면 그 뒤의 난수도 어긋나지 않는다.</summary>
        public static void Shuffle<T>(IList<T> items, System.Random rng)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T swap = items[i];
                items[i] = items[j];
                items[j] = swap;
            }
        }
    }
}
