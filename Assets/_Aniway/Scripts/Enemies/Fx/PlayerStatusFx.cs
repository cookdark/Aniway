using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(225)]
    public sealed class PlayerStatusFx : AnimalFxPart
    {
        private PlayerFoodPouch _food;
        private PlayerPartyController _party;
        private PlayerHealth _health;
        private PlayerBlessings _blessings;
        private PlayerSatiety _satiety;
        private PlayerBossEffects _bossEffects;
        private PlayerStatCalculator _stats;
        private StatusFxLoop _mud, _corruption, _attackDown, _hunger;
        private FrameFx _healFx, _blessingFx;
        private BlessingScreenFx _blessingScreen;
        private bool _healPending;

        protected override void OnWatch(GameObject player)
        {
            _party = player.GetComponent<PlayerPartyController>();
            _food = player.GetComponent<PlayerFoodPouch>();
            _health = player.GetComponent<PlayerHealth>();
            _blessings = player.GetComponent<PlayerBlessings>();
            _satiety = player.GetComponent<PlayerSatiety>();
            _bossEffects = player.GetComponent<PlayerBossEffects>();
            _stats = player.GetComponent<PlayerStatCalculator>();
            if (_food != null) _food.PurifiedFoodCollected += OnPurifiedFoodCollected;
            if (_party != null) _party.HpRestored += OnHpRestored;
            if (_blessings != null) _blessings.Triggered += OnBlessingTriggered;
        }

        protected override void OnUnwatch()
        {
            if (_food != null) _food.PurifiedFoodCollected -= OnPurifiedFoodCollected;
            if (_party != null) _party.HpRestored -= OnHpRestored;
            if (_blessings != null) _blessings.Triggered -= OnBlessingTriggered;
            StopIfFollowing(_healFx, Player);
            StopBlessing();
            _healFx = null;
            _healPending = false;
            StopLoops();
        }

        private void OnPurifiedFoodCollected() => PlayHeal(1.12f, 0.72f, false);
        private void OnHpRestored(int slot, int previousHp) => _healPending = true;

        private void OnBlessingTriggered()
        {
            StopBlessing();
            SpriteRenderer body = _party != null ? _party.BodyRenderer : null;
            Vector2 foot = Player.position;
            float scale = 1f;
            if (body != null && body.sprite != null)
            {
                Bounds bounds = body.bounds;
                foot = new Vector2(bounds.center.x, bounds.min.y);
                scale = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.y) / 0.88f, 0.9f, 1.65f);
            }

            _blessingFx = StatusFx.Play(StatusFxKind.Blessing, foot, scale, follow: Player, unscaledTime: true);
            if (_blessingFx != null && body != null) _blessingFx.SortRelativeTo(body, 2);
            if (_blessingScreen == null) _blessingScreen = BlessingScreenFx.Create(transform);
            _blessingScreen.Play(_blessingFx != null ? _blessingFx.Duration : 0.75f);
        }

        private void StopBlessing()
        {
            StopIfFollowing(_blessingFx, Player);
            _blessingFx = null;
            if (_blessingScreen != null) _blessingScreen.Stop();
        }

        private void PlayHeal(float scale, float opacity, bool unscaledTime)
        {
            StopIfFollowing(_healFx, Player);
            _healFx = StatusFx.Play(StatusFxKind.Heal, (Vector2)Player.position + Vector2.up * 0.05f,
                scale, opacity, Player, unscaledTime);
            SpriteRenderer body = _party != null ? _party.BodyRenderer : null;
            if (_healFx != null && body != null) _healFx.SortRelativeTo(body, 1);
        }

        private void LateUpdate()
        {
            if (Player == null || !Player.gameObject.activeInHierarchy)
            {
                StopBlessing();
                return;
            }
            if (_health == null || !_health.IsAlive)
            {
                _healPending = false;
                StopBlessing();
                StopLoops();
                return;
            }
            // 한 번에 여러 동물이 회복돼도 몸체의 이펙트는 한 번만 재생합니다.
            if (_healPending)
            {
                _healPending = false;
                PlayHeal(1.28f, 0.92f, true);
            }
            bool mud = _bossEffects != null && _bossEffects.isActiveAndEnabled &&
                !_bossEffects.BlocksMovement && _bossEffects.MoveMultiplier < 1f;
            bool contamination = _stats != null && _stats.ContaminationMultiplier < 1f;
            SpriteRenderer body = _party != null ? _party.BodyRenderer : null;
            bool hungry = _party != null && _party.IsReady && _satiety != null && _satiety.isActiveAndEnabled
                && _satiety.Current <= 0f;
            if (!mud && !contamination && !hungry && !_mud.IsVisible && !_corruption.IsVisible &&
                !_attackDown.IsVisible && !_hunger.IsVisible) return;

            Vector2 foot = Player.position;
            Bounds bounds = body != null && body.sprite != null ? body.bounds :
                new Bounds(foot + Vector2.up * 0.35f, new Vector3(0.7f, 0.7f, 0f));
            foot.y = bounds.min.y;
            if (body != null && body.enabled && body.sprite != null)
            {
                Vector2 head = new Vector2(bounds.center.x, bounds.max.y - 0.12f);
                _hunger.Refresh(StatusFxKind.SatietyDepleted, hungry, Player, head, 1.2f, 1f,
                    sortRelativeTo: body, behind: true);
            }
            else _hunger.Stop(Player);

            // 장판 그림의 물결은 발에 걸치고, 튀는 입자는 얼굴 아래에 놓습니다.
            _mud.Refresh(StatusFxKind.SlowMud, mud, Player, foot, 1.28f, 0.91f, sortRelativeTo: body);
            _corruption.Refresh(StatusFxKind.SlowCorruption, contamination && !mud, Player, foot, 1.28f, 0.91f, sortRelativeTo: body);

            Vector2 icon = new Vector2(bounds.max.x + 0.29f, bounds.max.y + 0.13f);
            _attackDown.Refresh(StatusFxKind.AttackDown, contamination, Player, icon, 0.82f, 0.96f, sortRelativeTo: body);
        }

        private void StopLoops()
        {
            _mud.Stop(Player);
            _corruption.Stop(Player);
            _attackDown.Stop(Player);
            _hunger.Stop(Player);
        }
    }
}
