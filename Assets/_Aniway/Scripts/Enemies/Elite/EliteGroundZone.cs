using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>엘리트 장판(여우 착지 불·코브라 독 뿜기 독): 예고했던 범위와 같은 자리·크기에 ZoneSeconds 동안 남아, 위에 선 플레이어에게 피해만 준다.
    /// 피해는 틱 피해(TakeTickDamage) → 정화가 안 끊기고 맞은 횟수에 안 든다. 상태 효과는 걸지 않는다(잡몹 공격은 피해만).
    /// 장판 그림의 프레임을 직접 골라 재생한다. 불은 여우 착지 불꽃, 독은 코브라의 직선 장판을 쓴다.
    /// 끼임 구조가 적을 이 위로 옮기지 않게 GroundHazards에 넣는다(직사각형은 둘러싼 원으로).</summary>
    public sealed class EliteGroundZone : MonoBehaviour
    {
        const int Order = -6;   // 가스 장판과 같은 바닥 쪽: 예고(−1)·오라(−2)·몸(0) 아래
        const float CobraIntroFps = 16f;
        static readonly Vector2 CobraArtSize = new Vector2(6f, 1.2f);
        static readonly List<IDamageable> _hits = new List<IDamageable>();

        EliteRules _rules;
        DamageInfo _damage;
        LayerMask _targets;
        bool _box;
        Vector2 _dir;
        float _radius, _length, _width, _until, _nextTick;

        // 그림: 빌린 이펙트들과 원래 그리는 순서(풀에 돌려줄 때 되돌린다 — 같은 그림을 플레이어도 쓴다)
        readonly List<FrameFx> _arts = new List<FrameFx>();
        readonly List<int> _artOrders = new List<int>();
        Vector2Int _loop, _end;    // 오갈 장·끝 장(1부터 센 번호)
        float _fps, _introFps, _artFrom;
        System.Action _placeArt;   // _artFrom이 되면 그림을 깐다(불은 착지 터짐이 고리 장에 닿은 뒤)

        /// <summary>원 장판(여우 착지 원): 착지 불꽃 고리를 같은 자리·같은 크기로 이어서 태운다.</summary>
        public static void Circle(EnemyBrain owner, EnemyAttackData attack, EliteRules rules, Vector2 center, float radius)
        {
            EliteGroundZone zone = Create(owner, attack, rules, center);
            zone._radius = radius;
            GroundHazards.Add(zone.transform, radius);
            AnimalFxData fx = AnimalFxData.Load();
            FxSlot slot = fx != null ? fx.FoxLanding : null;
            if (slot == null || slot.Prefab == null) return;
            zone._loop = rules.FireLoopFrames;
            zone._end = rules.FireEndFrames;
            zone._fps = rules.FireArtFps;
            zone._artFrom = Time.time + rules.FireArtDelay;
            float scale = radius * 2f / Mathf.Max(0.1f, slot.Scale * slot.Prefab.Width);   // 적 착지 불꽃(EnemyAttackFx.Area)과 같은 크기
            var material = Resources.Load<Material>("EnemyAttackFx");                      // 적 이펙트 색 그대로
            zone._placeArt = () => zone.AddArt(slot, center, new Vector2(scale, scale * rules.FireArtStretchY), material);
        }

        /// <summary>직사각형 장판(코브라 독 뿜기): start에서 dir 쪽으로 length, 폭 width — 공격 판정(HitScan.Box)과 같은 상자.
        /// 코브라 그림을 조준 방향으로 돌린다. 전용 그림이 없는 규칙은 기존 웅덩이 배치를 사용한다.</summary>
        public static void Box(EnemyBrain owner, EnemyAttackData attack, EliteRules rules, Vector2 start, Vector2 dir, float length, float width)
        {
            dir = dir.normalized;
            Vector2 center = start + dir * (length * 0.5f);
            EliteGroundZone zone = Create(owner, attack, rules, center);
            zone._box = true;
            zone._dir = dir;
            zone._length = length;
            zone._width = width;
            GroundHazards.Add(zone.transform, Mathf.Sqrt(length * length + width * width) * 0.5f);
            zone._loop = rules.PoisonLoopFrames;
            zone._end = rules.PoisonEndFrames;
            zone._fps = rules.PoisonArtFps;
            zone._artFrom = Time.time;

            FxSlot strip = rules.CobraPoisonGround;
            if (strip?.Prefab != null)
            {
                zone._introFps = CobraIntroFps;
                var scale = new Vector2(length / CobraArtSize.x, width / CobraArtSize.y);
                float angle = MathUtil.AngleOf(dir);
                zone._placeArt = () => zone.AddArt(strip, center, scale, null, angle);
                return;
            }

            FxSlot puddle = rules.PoisonPuddle;
            if (puddle?.Prefab == null)
            {
                Debug.LogWarning("[엘리트] 독 장판 그림이 비어 있다(피해만 준다) — 메뉴 AniWay → 엘리트 규칙 만들기를 한 번 누른다");
                return;
            }
            zone._placeArt = () =>
            {
                foreach (Vector2 spot in PuddleSpots(start, dir, length, width, rules.PuddleSpacing))
                    zone.AddArt(puddle, spot + Vector2.down * rules.PuddleDrop, Vector2.one, null);
            };
        }

        static EliteGroundZone Create(EnemyBrain owner, EnemyAttackData attack, EliteRules rules, Vector2 center)
        {
            var zone = new GameObject("EliteZone").AddComponent<EliteGroundZone>();
            zone.transform.position = center;
            zone._rules = rules;
            zone._targets = owner.TargetLayers;
            zone._damage = new DamageInfo
            {
                Amount = Mathf.RoundToInt(rules.ZoneDamage * owner.DamageMultiplier),
                Element = attack.Element,
                AttackName = attack.AttackName,
                Source = owner.gameObject,
            };
            zone._until = Time.time + rules.ZoneSeconds;
            zone._nextTick = Time.time + rules.ZoneInterval;   // 공격 자체에 맞은 그 순간에 또 깎지 않게 한 간격 뒤부터
            return zone;
        }

        // 두 줄 엇갈림: 길이를 고르게 나눈 간격(약 spacing)으로 첫 줄은 칸 가운데마다, 둘째 줄은 칸 사이마다. 두 줄은 폭의 +1/4, −1/4
        static List<Vector2> PuddleSpots(Vector2 start, Vector2 dir, float length, float width, float spacing)
        {
            var spots = new List<Vector2>();
            int count = Mathf.Max(1, Mathf.RoundToInt(length / Mathf.Max(0.1f, spacing)));
            float step = length / count;
            Vector2 side = new Vector2(-dir.y, dir.x) * (width * 0.25f);
            for (int i = 0; i < count; i++) spots.Add(start + dir * ((i + 0.5f) * step) + side);
            for (int i = 1; i < count; i++) spots.Add(start + dir * (i * step) - side);
            return spots;
        }

        // 이펙트를 빌려 와 바닥 순서로 두고, 장은 이 장판이 고른다(SetFixedFrame — 혼자서는 넘기지도 끝나지도 않는다)
        void AddArt(FxSlot slot, Vector2 at, Vector2 scale, Material material, float angle = 0f)
        {
            FrameFx art = FrameFx.Spawn(slot, at, angle, materialOverride: material);
            if (art == null) return;
            art.transform.localScale = Vector3.Scale(art.transform.localScale, new Vector3(scale.x, scale.y, scale.x));
            var sprite = art.GetComponent<SpriteRenderer>();
            _artOrders.Add(sprite.sortingOrder);
            sprite.sortingOrder = Order;
            _arts.Add(art);
            art.SetFixedFrame(FrameNow(_arts.Count - 1));
        }

        // 오갈 장을 4→5→6→5→4…로 오가다가, 장판이 끝날 때 끝 장(7→8)을 다 넘기게 한다.
        // 처음으로 돌아가며 반복하면 계속 다시 터지는 것처럼 보여서 오간다. phase만큼 어긋나게(웅덩이끼리 안 맞춰 깜빡이게)
        int FrameNow(int phase)
        {
            float t = Time.time - _artFrom;
            float endAt = (_until - _artFrom) - (_end.y - _end.x + 1) / _fps;
            if (t >= endAt) return Mathf.Min(_end.x - 1 + Mathf.FloorToInt((t - endAt) * _fps), _end.y - 1);
            if (_introFps > 0f)
            {
                float introSeconds = (_loop.x - 1) / _introFps;
                if (t < introSeconds) return Mathf.FloorToInt(t * _introFps);
                t -= introSeconds;
            }
            int span = _loop.y - _loop.x;
            if (span <= 0) return _loop.x - 1;
            int step = (Mathf.FloorToInt(t * _fps) + phase) % (span * 2);   // 4~6이면 0 1 2 3 → 4 5 6 5
            return _loop.x - 1 + (step <= span ? step : span * 2 - step);
        }

        void Update()
        {
            if (Time.time >= _until)
            {
                Destroy(gameObject);
                return;
            }
            if (_placeArt != null && Time.time >= _artFrom)
            {
                _placeArt();
                _placeArt = null;
            }
            for (int i = 0; i < _arts.Count; i++)
                if (_arts[i] != null) _arts[i].SetFixedFrame(FrameNow(i));
            if (Time.time < _nextTick) return;
            _nextTick = Time.time + _rules.ZoneInterval;
            if (_box) HitScan.Box((Vector2)transform.position - _dir * (_length * 0.5f), _dir, _length, _width, _targets, _hits);
            else HitScan.Circle(transform.position, _radius, _targets, _hits);
            foreach (IDamageable target in _hits)
                if (target is PlayerHealth player) player.TakeTickDamage(_damage);   // 플레이어에게만, 틱 피해로
        }

        // 끝나거나 지워질 때: 빌린 그림의 순서를 되돌리고 풀에 돌려준다
        void OnDestroy()
        {
            GroundHazards.Remove(transform);
            for (int i = 0; i < _arts.Count; i++)
            {
                if (_arts[i] == null) continue;
                _arts[i].GetComponent<SpriteRenderer>().sortingOrder = _artOrders[i];
                _arts[i].Stop();
            }
        }
    }
}
