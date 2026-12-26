using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.Attacks
{
    public sealed class RangedAttack : Attack
    {
        private readonly RangedAttackTemplate _ranged;
        private Vector3 _displacement;

        public override EnemyAttackKind Kind => EnemyAttackKind.Ranged;

        public RangedAttack(RangedAttackTemplate template) : base(template) => _ranged = template;

        public override bool CanAttack(Vector3 origin, Transform target)
            => _ranged.ProjectilePrefab && base.CanAttack(origin, target);

        public override void Prepare(EnemyAttacker attacker, Vector3 aimPoint)
            => _displacement = aimPoint - attacker.Origin;

        public override bool CanRelease(EnemyAttacker attacker, Transform target)
            => target && _displacement.sqrMagnitude >= 0.001f &&
               attacker.CanHit(attacker.Origin + _displacement);

        public override void Release(EnemyAttacker attacker, Transform target)
        {
            int count = attacker.ProjectileCount;
            float spacing = attacker.ProjectileSpacing;
            var origin = attacker.Origin;
            for (int i = 0; i < count && attacker.HasReleased; i++)
            {
                int offset = (i + 1) / 2;
                float angle = (i % 2 == 0 ? offset : -offset) * spacing;
                var ray = Quaternion.AngleAxis(angle, Vector3.up) * _displacement;
                if (angle != 0f && !attacker.CanHit(origin + ray)) continue;
                var direction = ray.normalized;
                var projectile = attacker.Projectiles.CreateEnemyProjectile(_ranged, Template.Damage,
                    origin, Quaternion.LookRotation(direction), attacker.gameObject);
                projectile.Rigidbody.AddForce(direction * _ranged.ProjectileSpeed, ForceMode.Impulse);
            }
        }
    }
}
