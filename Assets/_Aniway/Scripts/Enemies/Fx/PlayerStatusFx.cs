using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(225)]
    public sealed class PlayerStatusFx : AnimalFxPart
    {
        private PlayerFoodPouch _food;
        private PlayerPartyController _party;
        private PlayerHealth _health;
        private PlayerSatiety _satiety;
        private PlayerBossEffects _bossEffects;
        private PlayerStatCalculator _stats;
        private StatusFxLoop _mud, _corruption, _attackDown, _hunger;

        protected override void OnWatch(GameObject player)
        {
            _party = player.GetComponent<PlayerPartyController>();
            _food = player.GetComponent<PlayerFoodPouch>();
            _health = player.GetComponent<PlayerHealth>();
            _satiety = player.GetComponent<PlayerSatiety>();
            _bossEffects = player.GetComponent<PlayerBossEffects>();
            _stats = player.GetComponent<PlayerStatCalculator>();
            if (_food != null) _food.PurifiedFoodCollected += OnPurifiedFoodCollected;
        }

        protected override void OnUnwatch()
        {
            if (_food != null) _food.PurifiedFoodCollected -= OnPurifiedFoodCollected;
            StopLoops();
        }

        private void OnPurifiedFoodCollected() =>
            StatusFx.Play(StatusFxKind.Heal, (Vector2)Player.position + Vector2.up * 0.05f, 1.12f, 0.72f, Player);

        private void LateUpdate()
        {
            if (Player == null) return;
            if (_health == null || !_health.IsAlive)
            {
                StopLoops();
                return;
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
