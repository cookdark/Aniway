using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 방의 오염 기둥 묶음: 35%에 한꺼번에 만들고, 모두 끝나면 알린다.</summary>
    public class BossPillarSet
    {
        readonly List<BossPillar> _pillars = new List<BossPillar>();

        public int Count => _pillars.Count;
        public event Action AllDone;

        public float ProgressOf(int index) => _pillars[index].Progress;

        public void Spawn(BossPillar prefab, Vector2[] spots, BossData settings)
        {
            foreach (Vector2 spot in spots)
            {
                var pillar = UnityEngine.Object.Instantiate(prefab, spot, Quaternion.identity);
                pillar.Setup(settings);
                pillar.Completed += OnPillarCompleted;
                _pillars.Add(pillar);
                NavGrid.Find(spot)?.Rebuild();
            }
        }

        void OnPillarCompleted()
        {
            foreach (BossPillar pillar in _pillars)
                if (!pillar.IsDone) return;
            AllDone?.Invoke();
        }

        /// <summary>정화할 수 있는 기둥 중 가장 가까운 것. 거리는 발밑에서 기둥 가장자리까지.</summary>
        public BossPillar NearestOpen(Vector2 feet, float radius)
        {
            BossPillar nearest = null;
            float best = radius;
            foreach (BossPillar pillar in _pillars)
            {
                if (pillar.IsDone) continue;
                float distance = pillar.EdgeDistance(feet);
                if (distance > best) continue;
                best = distance;
                nearest = pillar;
            }
            return nearest;
        }

        /// <summary>끝나지 않은 첫 기둥을 바로 끝낸다(시험 키).</summary>
        public void CompleteNext()
        {
            foreach (BossPillar pillar in _pillars)
            {
                if (pillar.IsDone) continue;
                pillar.Complete();
                return;
            }
        }

        public void Clear()
        {
            foreach (BossPillar pillar in _pillars)
            {
                if (pillar == null) continue;
                Vector2 position = pillar.transform.position;
                // Destroy is deferred; disable the solid before rebuilding the grid.
                pillar.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(pillar.gameObject);
                NavGrid.Find(position)?.Rebuild();
            }
            _pillars.Clear();
        }
    }
}
