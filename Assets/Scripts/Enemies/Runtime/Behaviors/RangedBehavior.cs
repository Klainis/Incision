using Incision.Enemies.Components;
using Incision.Enemies.Services;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal sealed class RangedBehavior : EnemyBehavior
    {
        private readonly GroundEnemyMotor _ground;
        private Vector3 _firingPosition;
        private Vector3 _lastTarget;
        private float _refreshAt;
        private int _side = 1;

        internal RangedBehavior(EnemyBrain brain, Enemy enemy) : base(brain, enemy)
            => _ground = enemy.Motor as GroundEnemyMotor;

        protected override void Approach(Vector3 target)
        {
            // Stationary shooters still turn and request attacks, but never seek another position.
            if (!_ground) return;
            float range = Enemy.Attacker.MaxRange;
            var offset = Enemy.Transform.position - target;
            bool reposition = !Brain.Visible || Brain.NeedsReposition;
            if (!reposition && offset.sqrMagnitude <= range * range &&
                offset.sqrMagnitude >= range * range * 0.25f)
            {
                Stop();
                _refreshAt = 0f;
                return;
            }
            if (_ground.RouteBlocked())
            {
                _side = -_side;
                _refreshAt = 0f;
            }
            if (Time.time < _refreshAt && (target - _lastTarget).sqrMagnitude < 1f &&
                Move(_firingPosition)) return;

            _lastTarget = target;
            _refreshAt = Time.time + 0.4f;
            offset.y = 0f;
            var radial = offset.sqrMagnitude > 0.01f ? offset.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, radial) * _side;
            var profile = Brain.Profile;
            for (int i = reposition ? 1 : 0; i < 6; i++)
            {
                var direction = i switch
                {
                    1 => (radial + side).normalized,
                    2 => (radial - side).normalized,
                    3 => side,
                    4 => -side,
                    5 => radial * 0.5f,
                    _ => radial
                };
                var point = target + direction * (range * 0.75f);
                if (!_ground.TryPosition(point, Vector3.up * profile.EyeHeight, target,
                        range, profile.CoverMask, out _firingPosition)) continue;
                if (!EnemyFiringLane.ClearFrom(Enemy, _firingPosition, target)) continue;
                if (Move(_firingPosition)) return;
            }
            _side = -_side;
            _firingPosition = target;
            Move(target);
        }
    }
}
