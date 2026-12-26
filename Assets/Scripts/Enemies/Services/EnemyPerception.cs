using Incision.Enemies.Components;
using Incision.Enemies.Interfaces;
using UnityEngine;

namespace Incision.Enemies.Services
{
    public sealed class EnemyPerception
    {
        private readonly ITargetProvider _players;
        private readonly int _playerMask = LayerMask.GetMask("Player");

        public EnemyPerception(ITargetProvider players) => _players = players;

        public Transform Detect(Enemy enemy)
        {
            var target = _players.GetTarget(enemy.Transform, enemy.Stats.DetectionRadius);
            if (!target || !target.gameObject.activeInHierarchy) return null;
            var origin = Eye(enemy);
            var ray = target.position - origin;
            if (ray.sqrMagnitude < 0.0001f) return target;
            int mask = enemy.Template.AIProfile.CoverMask | _playerMask;
            return Physics.Raycast(origin, ray, out var hit, ray.magnitude + 0.01f, mask,
                       QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(target)
                ? target : null;
        }

        public bool Visible(Enemy enemy, Vector3 target)
            => Clear(Eye(enemy), target, enemy.Template.AIProfile.CoverMask);

        public bool CanRelease(Enemy enemy, Vector3 origin, Vector3 aim)
        {
            var mask = enemy.Template.AIProfile.CoverMask;
            return Clear(Eye(enemy), origin, mask) && Clear(origin, aim, mask);
        }

        private static Vector3 Eye(Enemy enemy)
            => enemy.Transform.position + Vector3.up * enemy.Template.AIProfile.EyeHeight;

        private static bool Clear(Vector3 origin, Vector3 target, int mask)
            => !Physics.Linecast(origin, target, mask, QueryTriggerInteraction.Ignore);
    }
}
