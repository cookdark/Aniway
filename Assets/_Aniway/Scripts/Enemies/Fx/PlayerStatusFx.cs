using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(225)]
    public sealed class PlayerStatusFx : AnimalFxPart
    {
        private PlayerFoodPouch _food;
        private PlayerPartyController _party;
        private PlayerHealth _health;
        private PlayerBossEffects _bossEffects;
        private PlayerStatCalculator _stats;
        private StatusFxLoop _mud, _corruption, _attackDown;

        protected override void OnWatch(GameObject player)
        {
            _party = player.GetComponent<PlayerPartyController>();
            _food = player.GetComponent<PlayerFoodPouch>();
            _health = player.GetComponent<PlayerHealth>();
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
            Vector2 foot = Player.position;
            _mud.Refresh(StatusFxKind.SlowMud, mud, Player, foot, 1.05f, 0.82f);
            _corruption.Refresh(StatusFxKind.SlowCorruption, contamination && !mud, Player, foot, 1.05f, 0.82f);

            SpriteRenderer body = _party.BodyRenderer;
            Vector2 icon = body != null && body.sprite != null
                ? new Vector2(body.bounds.max.x + 0.16f, body.bounds.max.y + 0.12f)
                : foot + new Vector2(0.45f, 0.85f);
            _attackDown.Refresh(StatusFxKind.AttackDown, contamination, Player, icon, 0.61f, 0.95f);
        }

        private void StopLoops()
        {
            _mud.Stop(Player);
            _corruption.Stop(Player);
            _attackDown.Stop(Player);
        }
    }
}
