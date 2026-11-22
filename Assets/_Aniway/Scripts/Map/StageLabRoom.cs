using UnityEngine;

namespace AniWay
{
    public sealed class StageLabRoom : MonoBehaviour
    {
        [SerializeField] private string _displayName;
        [SerializeField] private Vector2 _floorSize;
        [SerializeField] private Vector2 _wallPadding = Vector2.one;
        [SerializeField] private Transform _arrival;
        [SerializeField] private StageLabExit _exit;
        [SerializeField] private StageLabExit _entrance;
        [SerializeField] private RoomWaves _waves;
        [SerializeField] private BossRoom _boss;

        public string DisplayName => _displayName;
        public Vector2 Center => (Vector2)transform.position + _floorSize * 0.5f;
        public Vector2 SizeWithWalls => _floorSize + _wallPadding * 2f;
        public Vector2 Arrival => _arrival.position;
        public StageLabExit Exit => _exit;
        public RoomWaves Waves => _waves;
        public BossRoom Boss => _boss;

        internal bool OverlapsDoor(Rect area) => (_exit != null && _exit.Overlaps(area)) ||
            (_entrance != null && _entrance.Overlaps(area));

        public bool IsBossHandled { get; private set; }
        public bool IsBossPurified { get; private set; }

        public void LockDoors()
        {
            CloseEntrance();
            if (_exit != null) _exit.SetOpen(false);
        }

        public void MarkCombatCleared()
        {
            CloseEntrance();
            OpenExit();
        }

        public void MarkBossHandled()
        {
            IsBossHandled = true;
            CloseEntrance();
            // 오른쪽 문을 열어 보상 위치를 알리고, 통과는 작별 확정에서 허용합니다.
            if (_exit != null) _exit.ShowOpenMarker();
        }

        public void MarkBossPurified()
        {
            IsBossPurified = true;
            MarkBossHandled();
        }

        public void OpenExit()
        {
            if (_exit != null) _exit.SetOpen(true);
        }

        private void CloseEntrance()
        {
            if (_entrance != null) _entrance.SetOpen(false);
        }
    }
}
