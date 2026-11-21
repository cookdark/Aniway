using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>세계 쪽 소리: 적 맞음·강타·막힘·벽 충돌·지속 피해·약해짐·처치·정화 완료 · 공격 예고 · 드론 소환·폭발 ·
    /// 보스(등장·문 잠김·약해짐·쓰러짐, 기둥 정화) · 보스 방 문 열림 · 스테이지 시작. 적의 공용 알림(EnemyHealth·AttackTelegraph)과
    /// 지금 방의 보스 방 알림을 듣고, 알림이 없는 것(드론 등장·문 열림·기둥·스테이지 번호)은 매 프레임 본다. 플레이어가 없는 씬에서도 적 소리는 난다.</summary>
    public sealed class WorldSoundCues : SoundCuePart
    {
        readonly HashSet<EnemyHealth> _weakened = new HashSet<EnemyHealth>();   // 약해짐 소리는 적마다 한 번
        readonly HashSet<EnemyBrain> _seen = new HashSet<EnemyBrain>();         // 이미 본 적(드론 등장 소리는 처음 볼 때 한 번)
        StageLabFlow _flow;
        int _stage;
        BossRoom _room;
        StageLabExit _exit;
        bool _exitOpen;
        int _pillarsDone;
        bool _bossPurifying;
        float _nextPulse;

        protected override void OnWatch(GameObject player)
        {
            EnemyHealth.AnyDamageReported += OnDamage;
            EnemyHealth.AnyResolved += OnResolved;
            AttackTelegraph.AnyShown += OnTelegraph;
            UndoLater(() =>
            {
                EnemyHealth.AnyDamageReported -= OnDamage;
                EnemyHealth.AnyResolved -= OnResolved;
                AttackTelegraph.AnyShown -= OnTelegraph;
            });
            _weakened.Clear();
            _seen.Clear();
            _flow = FindAnyObjectByType<StageLabFlow>();
            _stage = 0;
        }

        protected override void OnUnwatch()
        {
            WatchRoom(null);
            _flow = null;
            _exit = null;
        }

        void OnDamage(EnemyDamageReport report)
        {
            switch (report.Type)
            {
                case EnemyDamageReport.Kind.Guarded: Play(Data.Blocked); break;
                case EnemyDamageReport.Kind.Direct:
                    // 격앙 보스가 줄여 받으면 평소 타격음 대신 막힘 소리(작게·짧게 몰리면 한 번)
                    if (BossDefense.Reduced(report)) Play(Data.BossGuarded);
                    else if (report.Amount > 0) Play(report.Amount >= Data.HeavyHitDamage ? Data.HitHeavy : Data.Hit);
                    break;
                default: Play(report.Cause == StatusEffect.Knockback ? Data.WallHit : Data.DotTick); break;
            }
            // 처음 35% 아래로 내려간 순간(보스도 같은 소리). 보스는 1초 뒤 기둥이 생길 때 보스 방 알림이 boss_break를 따로 낸다
            if (report.Weakened && _weakened.Add(report.Enemy)) Play(Data.Weaken);
        }

        void OnResolved(EnemyHealth enemy, bool purified)
        {
            if (enemy == null || enemy.GetComponent<BossBrain>() != null) return;   // 보스는 보스 방 알림이 맡는다
            if (enemy.GetComponent<GuardDroneVisual>() != null) Play(Data.Explosion);
            else Play(purified ? Data.Purified : Data.EnemyDie);
        }

        void OnTelegraph(AttackTelegraph telegraph) => Play(Data.Telegraph);

        void LateUpdate()
        {
            if (!Watching) return;
            PollDrones();
            if (_flow == null) return;
            int stage = _flow.StageNumber;
            if (stage != _stage)
            {
                Play(Data.StageStart);   // 씬의 첫 프레임(1스테이지 시작)과 늪·사막으로 넘어갈 때
                _stage = stage;
            }
            StageLabRoom room = _flow.CurrentRoom;
            bool bossRoom = room != null && room.Boss != null;
            WatchRoom(bossRoom ? room.Boss : null);
            PollExit(bossRoom ? room.Exit : null);
            PollBoss();
        }

        // 새로 나타난 적 중 경비 드론이면 '소환' 소리, 그리고 보스가 한꺼번에 치울 때(Removed)의 '폭발'을 건다
        void PollDrones()
        {
            foreach (EnemyBrain brain in EnemyBrain.All)
            {
                if (!_seen.Add(brain) || brain.GetComponent<GuardDroneVisual>() == null) continue;
                Play(Data.DroneSpawn);
                brain.GetComponent<EnemyHealth>().Removed += () => Play(Data.Explosion);
            }
        }

        // 보스 방의 나가는 문: 닫힘 → 열림이 되면(작별 뒤) '문 열림'. 방이 바뀐 첫 프레임은 지금 상태만 기억한다
        void PollExit(StageLabExit exit)
        {
            if (exit != _exit)
            {
                _exit = exit;
                _exitOpen = exit != null && exit.IsOpen;
                return;
            }
            if (exit == null || exit.IsOpen == _exitOpen) return;
            _exitOpen = exit.IsOpen;
            if (_exitOpen) Play(Data.DoorOpen);
        }

        // 방이 바뀌면 그 방의 보스 알림을 듣는다: 시작(등장 + 문 잠김) · 약해짐 · 처치·정화
        void WatchRoom(BossRoom room)
        {
            if (room == _room) return;
            if (_room != null)
            {
                _room.OnBossStarted.RemoveListener(OnBossStarted);
                _room.OnBossWeakened.RemoveListener(OnBossWeakened);
                _room.OnBossKilled.RemoveListener(OnBossDown);
                _room.OnBossPurified.RemoveListener(OnBossDown);
            }
            _room = room;
            _pillarsDone = 0;
            _bossPurifying = false;
            if (room == null) return;
            room.OnBossStarted.AddListener(OnBossStarted);
            room.OnBossWeakened.AddListener(OnBossWeakened);
            room.OnBossKilled.AddListener(OnBossDown);
            room.OnBossPurified.AddListener(OnBossDown);
            if (room.Boss != null) OnBossStarted();   // 방에 들어온 그 프레임에 싸움이 먼저 시작됐으면 놓친 소리를 지금 낸다
        }

        void OnBossStarted()
        {
            Play(Data.BossIntro);
            Play(Data.DoorLock);   // 싸움이 시작되면 보스 방 문이 닫힌다(StageLabRoom.LockDoors)
        }

        void OnBossWeakened() => Play(Data.BossBreak);
        void OnBossDown() => Play(Data.BossDown);

        // 기둥 정화: 하나 끝날 때마다 '정화 완료', 기둥·본체를 정화하는 동안 시작·똑딱·끊김
        void PollBoss()
        {
            BossBrain boss = _room != null ? _room.Boss : null;
            if (boss == null) return;
            int done = 0;
            for (int i = 0; i < boss.PillarCount; i++)
                if (boss.Pillars.ProgressOf(i) >= 1f) done++;
            bool pillarJustDone = done > _pillarsDone;
            if (pillarJustDone) Play(Data.Purified);
            _pillarsDone = done;
            var channel = boss.GetComponent<BossPurifyChannel>();
            bool on = channel != null && channel.IsChanneling;
            PurifySounds(on, ref _bossPurifying, ref _nextPulse, !pillarJustDone && boss.Health.IsAlive);
        }
    }
}
