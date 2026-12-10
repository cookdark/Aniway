using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 공격 그림: 주사기·탄막 장치·탄·가스통·가스 장판에 받은 이펙트 그림을 붙인다(관찰자 — 패턴 코드와 판정은 그대로).
    /// 탄·포물선 탄·장치·장판의 공용 알림만 듣고, 그림을 붙인 것의 자리 표시 원은 숨긴다. 가스 장판의 원만 흐리게 남겨 실제 범위를 보여 준다.
    /// 어느 공격의 것인지는 탄이 나온 프리팹(패턴의 ShotPrefab)과 던진 데이터(가스통 패턴의 Can)로 가린다. 값은 BossAttackFxData.</summary>
    public sealed class BossAttackFx : AnimalFxPart
    {
        BossAttackFxData _data;
        // 탄마다 붙인 그림. 탄은 풀에서 다시 쓰이므로, 다시 쏠 때 남은 그림을 먼저 끈다(한 탄에 그림이 두 개 붙지 않게)
        readonly Dictionary<EnemyProjectile, FrameFx> _shotArt = new Dictionary<EnemyProjectile, FrameFx>();

        protected override void OnWatch(GameObject player)
        {
            _data = BossAttackFxData.Load();
            if (_data == null) return;
            EnemyProjectile.AnyLaunched += OnShotLaunched;
            EnemyProjectile.AnyFinished += OnShotFinished;
            LobProjectile.AnyThrown += OnCanThrown;
            LobProjectile.AnyLanded += OnCanLanded;
            BarrageDevice.AnyStarted += OnDeviceStarted;
            GasZone.AnyStarted += OnZoneStarted;
            GasZone.AnyEnded += OnZoneEnded;
        }

        protected override void OnUnwatch()
        {
            EnemyProjectile.AnyLaunched -= OnShotLaunched;
            EnemyProjectile.AnyFinished -= OnShotFinished;
            LobProjectile.AnyThrown -= OnCanThrown;
            LobProjectile.AnyLanded -= OnCanLanded;
            BarrageDevice.AnyStarted -= OnDeviceStarted;
            GasZone.AnyStarted -= OnZoneStarted;
            GasZone.AnyEnded -= OnZoneEnded;
            _shotArt.Clear();
        }

        // 주사기 탄이면 주사기, 탄막 탄이면 도는 탄 그림을 탄에 붙여 따라가게 한다(탄이 풀로 돌아가 꺼지면 그림도 꺼진다)
        void OnShotLaunched(EnemyProjectile shot)
        {
            FxSlot art = IsShotOf(shot, Syringe) ? _data.SyringeFlight : IsShotOf(shot, Barrage) ? _data.BarrageBullet : null;
            if (art == null || art.Prefab == null) return;
            if (_shotArt.TryGetValue(shot, out FrameFx old)) StopIfFollowing(old, shot.transform);
            Hide(shot.GetComponent<SpriteRenderer>());
            _shotArt[shot] = FrameFx.Spawn(art, shot.transform.position, shot.transform.eulerAngles.z, shot.transform);
        }

        // 탄이 끝나면(맞음·벽·사거리) 그림을 바로 끄고, 주사기면 끝난 자리에 맞음 그림을 날아온 방향으로
        void OnShotFinished(EnemyProjectile shot, Vector2? at)
        {
            if (_shotArt.TryGetValue(shot, out FrameFx art))
            {
                StopIfFollowing(art, shot.transform);
                _shotArt.Remove(shot);
            }
            if (at.HasValue && IsShotOf(shot, Syringe)) FrameFx.Spawn(_data.SyringeHit, at.Value, shot.transform.eulerAngles.z);
        }

        // 가스통: 날아가는 그림을 떨어질 때까지 한 번 넘기고 마지막 장에 멈춘다. 그림은 오른쪽으로 날아가게 그려져 있어 왼쪽으로 던지면 뒤집는다
        void OnCanThrown(LobProjectile lob)
        {
            if (!IsGasCan(lob) || _data.GasCanFlight.Prefab == null) return;
            Hide(lob.Drop.GetComponent<SpriteRenderer>());
            bool left = lob.LandPoint.x < lob.Drop.position.x;
            FrameFx.Spawn(_data.GasCanFlight, lob.Drop.position, 0f, lob.Drop, left, holdLastFrame: true);
        }

        void OnCanLanded(LobProjectile lob)
        {
            if (IsGasCan(lob)) FrameFx.Spawn(_data.GasCanBurst, lob.LandPoint);
        }

        // 탄막 장치: 장치 몸 그림을 장치에 붙인다(장치가 사라지면 같이 꺼진다)
        void OnDeviceStarted(BarrageDevice device)
        {
            if (_data.BarrageCore.Prefab == null) return;
            Hide(device.GetComponent<SpriteRenderer>());
            FrameFx.Spawn(_data.BarrageCore, device.transform.position, 0f, device.transform);
        }

        // 가스 장판: 처음 퍼진 뒤 유지 프레임을 반복한다. 연기가 퍼지는 동안에도 흐린 원은 전체 범위를 표시한다.
        void OnZoneStarted(GasZone zone)
        {
            if (_data.GasAreaSpread.Prefab == null) return;
            Faint(zone.GetComponentInChildren<SpriteRenderer>(), _data.GasAreaSpread.Prefab.GetComponent<SpriteRenderer>());
            FrameFx.Spawn(_data.GasAreaSpread, zone.transform.position, 0f, zone.transform, scaleMultiplier: AreaScale(zone), holdLastFrame: true);
        }

        // 제시간에 끝나면 그 자리에 소멸 그림이 남고, 유지 그림은 장판과 함께 꺼진다.
        void OnZoneEnded(GasZone zone) => FrameFx.Spawn(_data.GasAreaFade, zone.transform.position, scaleMultiplier: AreaScale(zone));

        float AreaScale(GasZone zone) => zone.Radius / Mathf.Max(0.1f, _data.GasAreaArtRadius);

        EnemyProjectile Syringe => _data.Syringe != null ? _data.Syringe.ShotPrefab : null;
        EnemyProjectile Barrage => _data.Barrage != null ? _data.Barrage.ShotPrefab : null;

        static bool IsShotOf(EnemyProjectile shot, EnemyProjectile prefab)
        {
            EnemyProjectile from = ProjectilePool.PrefabOf(shot);
            return from != null && from == prefab;
        }

        bool IsGasCan(LobProjectile lob) => _data.GasCan != null && lob.Data != null && lob.Data == _data.GasCan.Can;

        static void Hide(SpriteRenderer placeholder)
        {
            if (placeholder != null) placeholder.enabled = false;
        }

        // 범위 원: 흐리게 하고 장판 그림 바로 아래 순서로(원 → 장판 그림 → 예고 → 몸)
        void Faint(SpriteRenderer circle, SpriteRenderer art)
        {
            if (circle == null) return;
            Color c = circle.color;
            c.a = _data.GasCircleAlpha;
            circle.color = c;
            circle.sortingLayerID = art.sortingLayerID;
            circle.sortingOrder = art.sortingOrder - 1;
        }
    }
}
