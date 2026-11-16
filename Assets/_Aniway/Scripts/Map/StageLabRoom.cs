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

        public bool IsBossHandled { get; private set; }
        public bool IsBossPurified { get; private set; }

        public void LockDoors() => SetDoors(false);
        public void OpenDoors() => SetDoors(true);

        public void MarkBossHandled()
        {
            IsBossHandled = true;
            if (_entrance != null) _entrance.SetOpen(true);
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

        private void SetDoors(bool open)
        {
            if (_entrance != null) _entrance.SetOpen(open);
            if (_exit != null) _exit.SetOpen(open);
        }
    }
}
