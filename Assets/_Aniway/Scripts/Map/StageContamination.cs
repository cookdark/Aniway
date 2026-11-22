using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    // 방의 구역 배치와 플레이어에게 남는 오염 효과를 관리합니다.
    [DefaultExecutionOrder(-75)]
    internal sealed class StageContamination : MonoBehaviour
    {
        private const float SecondsPerZone = 60f;
        private const int ZonesRemovedPerPurification = 3;
        private const int InitialPenaltyPercent = 25;
        private const int MinimumPenaltyPercent = 15;
        private const int PenaltyRemovedPerKill = 5;
        private const float LingerSeconds = 1f;
        private const int ZoneSize = 2;

        private sealed class RoomZones
        {
            internal readonly List<Rect> Candidates = new();
            internal readonly List<ContaminationZone> Zones = new();
            internal float RetryAt;
        }

        private readonly Dictionary<StageLabRoom, RoomZones> _rooms = new();
        private readonly List<Collider2D> _overlaps = new();
        private Rigidbody2D _player;
        private PlayerStatCalculator _stats;
        private Tilemap _swampFloor;
        private RoomZones _current;
        private Sprite _sprite;
        private Texture2D _texture;
        private ContactFilter2D _playerFilter;
        private ContactFilter2D _terrainFilter;
        private bool _wasInside;
        private float _expires;

        internal int PenaltyPercent { get; private set; }
        internal int ZoneCount => _current?.Zones.Count ?? 0;
        internal bool IsAffected => _wasInside || Time.time < _expires;

        internal void Connect(Rigidbody2D player)
        {
            _player = player;
            _stats = player.GetComponent<PlayerStatCalculator>();
            _playerFilter.SetLayerMask(LayerMask.GetMask("Player"));
            _playerFilter.useTriggers = true;
            _terrainFilter.SetLayerMask(LayerMask.GetMask("Wall", "Water"));
        }

        internal void Refresh(StageLabRoom room, int stage, float seconds, int kills, int purifications, bool runEnded)
        {
            if (runEnded)
            {
                _current = null;
                ResetExposure();
                return;
            }

            if (stage < 2)
            {
                _current = null;
                PenaltyPercent = 0;
                ResetExposure();
                return;
            }

            PenaltyPercent = Mathf.Max(MinimumPenaltyPercent, InitialPenaltyPercent - kills * PenaltyRemovedPerKill);
            int target = Mathf.Max(0, Mathf.FloorToInt(seconds / SecondsPerZone) - purifications * ZonesRemovedPerPurification);
            if (!_rooms.TryGetValue(room, out _current))
            {
                // 목표가 0일 때는 지형을 읽을 필요가 없습니다.
                if (target == 0) return;
                _current = new RoomZones();
                _rooms.Add(room, _current);
                CollectCandidates(room, stage, _current.Candidates);
            }

            List<ContaminationZone> zones = _current.Zones;
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var zone = zones[i];
                bool excess = i >= target;
                bool blocked = !zone.IsActive && zone.WarningFinished && OverlapsPlayer(zone.Area);
                if (excess || blocked)
                {
                    zone.gameObject.SetActive(false);
                    Destroy(zone.gameObject);
                    zones.RemoveAt(i);
                    _current.RetryAt = 0f;
                }
                else if (!zone.IsActive && zone.WarningFinished) zone.Activate();
            }

            if (zones.Count >= target || Time.time < _current.RetryAt) return;
            foreach (Rect area in _current.Candidates)
            {
                if (OverlapsPlayer(area) || zones.Exists(zone => zone.Area.Overlaps(area))) continue;
                _sprite ??= ContaminationZone.CreateSprite(out _texture);
                zones.Add(ContaminationZone.Spawn(room.transform, area, _sprite));
                if (zones.Count >= target) return;
            }
            _current.RetryAt = Time.time + 0.25f;
        }

        private void CollectCandidates(StageLabRoom room, int stage, List<Rect> candidates)
        {
            Tilemap floor;
            if (stage == 2)
            {
                if (_swampFloor == null)
                    _swampFloor = FindFirstObjectByType<SwampAuthoredTilemap>()?.LandTiles;
                floor = _swampFloor;
            }
            else floor = room.GetComponentInChildren<DesertRoomTiles>()?.FloorTiles;
            if (floor == null) return;

            Vector2 roomMin = room.transform.position;
            Vector2 roomMax = room.Center * 2f - roomMin;
            // 방 내부의 연속된 네 타일만 사용합니다. 통로와 다른 방은 범위 밖입니다.
            Vector3Int start = floor.WorldToCell(roomMin + Vector2.one * 0.01f);
            Vector3Int end = floor.WorldToCell(roomMax - Vector2.one * 0.01f);
            for (int y = start.y; y + ZoneSize - 1 <= end.y; y++)
            for (int x = start.x; x + ZoneSize - 1 <= end.x; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!HasFullFloor(floor, cell)) continue;
                Vector2 a = floor.CellToWorld(cell);
                Vector2 b = floor.CellToWorld(cell + new Vector3Int(ZoneSize, ZoneSize, 0));
                if (a.x < roomMin.x - 0.001f || a.y < roomMin.y - 0.001f ||
                    b.x > roomMax.x + 0.001f || b.y > roomMax.y + 0.001f) continue;
                var area = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                if (Physics2D.OverlapBox(area.center, area.size - Vector2.one * 0.002f, 0f, _terrainFilter, _overlaps) > 0 ||
                    room.OverlapsDoor(area) || OverlapsPillar(room.Boss, area)) continue;
                candidates.Add(area);
            }

            // 배치만 섞고 기존 전투 랜덤 시드에는 관여하지 않습니다.
            var random = new System.Random(roomMin.GetHashCode() ^ System.Environment.TickCount);
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
        }

        private static bool HasFullFloor(Tilemap floor, Vector3Int cell)
        {
            for (int y = 0; y < ZoneSize; y++)
            for (int x = 0; x < ZoneSize; x++)
                if (!floor.HasTile(cell + new Vector3Int(x, y, 0))) return false;
            return true;
        }

        private static bool OverlapsPillar(BossRoom bossRoom, Rect area)
        {
            if (bossRoom == null) return false;
            float radius = bossRoom.PillarRadius;
            // 격앙 전이라도 기둥이 나올 위치는 비워 둡니다.
            foreach (Vector2 pillar in bossRoom.PillarSpots)
            {
                Vector2 nearest = new(Mathf.Clamp(pillar.x, area.xMin, area.xMax),
                    Mathf.Clamp(pillar.y, area.yMin, area.yMax));
                if ((pillar - nearest).sqrMagnitude <= radius * radius) return true;
            }
            return false;
        }

        private bool OverlapsPlayer(Rect area) => area.Contains(_player.position) ||
            Physics2D.OverlapBox(area.center, area.size, 0f, _playerFilter, _overlaps) > 0;

        private void Update()
        {
            if (_stats == null) return;
            bool inside = _current != null && _current.Zones.Exists(zone =>
                zone.IsActive && zone.Area.Contains(_player.position));
            if (!inside && _wasInside) _expires = Time.time + LingerSeconds;
            _wasInside = inside;
            _stats.SetContaminationPenalty(IsAffected ? PenaltyPercent / 100f : 0f);
        }

        private void ResetExposure()
        {
            _wasInside = false;
            _expires = 0f;
            if (_stats != null) _stats.SetContaminationPenalty(0f);
        }

        private void OnDisable() => ResetExposure();

        private void OnDestroy()
        {
            if (_sprite != null) Destroy(_sprite);
            if (_texture != null) Destroy(_texture);
        }
    }
}
