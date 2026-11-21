using UnityEngine;

namespace AniWay
{
    /// <summary>벽을 다루는 수치. 모든 적이 에셋 하나를 같이 쓰고, 코드를 고치지 않고 인스펙터에서 바꾼다.
    /// 몸 크기(반지름)는 적마다 다르므로 EnemyData의 BodyRadius에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/이동 규칙", fileName = "EnemyMoveRules")]
    public class EnemyMoveRules : ScriptableObject
    {
        [Header("굵은 확인의 여유(m)")]
        [Tooltip("공격을 시작할 때 탄 반지름이나 몸 반지름에 더한다. 모서리를 스치는 공격을 막는다")]
        public float AttackPathMargin = 0.1f;
        [Tooltip("곧장 가기와 거리 지도에서 몸 반지름에 더한다")]
        public float BodyClearance = 0.05f;

        [Header("거리 지도의 몸 크기 등급")]
        [Tooltip("등급마다 들어가는 가장 큰 몸 반지름(m), 작은 것부터. 등급마다 거리 지도를 하나씩 쓴다")]
        public float[] SizeClassMaxRadius = { 0.45f, 1.45f };

        [Header("끼임 보험")]
        [Tooltip("벽에 닿은 채 이 시간(초) 동안 거의 못 움직이면 끼임으로 친다")]
        public float StuckSeconds = 0.5f;
        [Tooltip("그 시간 동안 이만큼(m)도 못 움직이면 '거의 못 움직임'이다")]
        public float StuckMinMove = 0.05f;
        [Tooltip("끼이면 이 시간(초) 동안 곧장 가기를 끄고 거리 지도만 따라간다")]
        public float FieldOnlySeconds = 1.5f;

        [Header("끼임 구조(잡몹만, 시험값)")]
        [Tooltip("갈 칸이 없거나 벽에 막힌 채 이 시간(초) 동안 거의 못 움직이면 가까운 빈칸으로 옮긴다. 0이면 끈다")]
        public float RescueSeconds = 1.5f;
        [Tooltip("이 거리(m)보다 멀리 움직이면 처음부터 다시 잰다")]
        public float RescueStillDistance = 0.3f;
        [Tooltip("옮길 칸을 찾는 범위(칸). 이 안에 없으면 옮기지 않고 Console에만 적는다")]
        [Min(1)] public int RescueSearchCells = 3;
        [Tooltip("플레이어에게서 이만큼(m)은 떨어진 칸으로만 옮긴다")]
        public float RescuePlayerGap = 1.5f;
        [Tooltip("옮긴 자리에 보일 등장 고리(Prefabs/Enemies/SpawnRing). 비우면 고리 없이 옮긴다")]
        public SpawnRing RescueRing;
        [Tooltip("등장 고리가 보이는 시간(초)")]
        public float RescueRingSeconds = 0.4f;

        [Header("몸 재질")]
        [Tooltip("마찰 0 재질. 벽에 닿아도 걸리지 않고 미끄러져 지나가게 한다")]
        public PhysicsMaterial2D BodyMaterial;

        /// <summary>이 몸이 들어가는 등급의 경계 반지름. 가장 큰 등급보다 크면 가장 큰 등급으로 친다.</summary>
        public float ClassRadiusOf(float bodyRadius)
        {
            foreach (float limit in SizeClassMaxRadius)
                if (bodyRadius <= limit) return limit;
            return SizeClassMaxRadius.Length > 0 ? SizeClassMaxRadius[SizeClassMaxRadius.Length - 1] : bodyRadius;
        }
    }
}
