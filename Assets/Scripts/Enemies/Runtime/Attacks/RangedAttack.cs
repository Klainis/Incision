using System.Threading;
using System.Threading.Tasks;
using Incision.Enemies.Components;
using Incision.Enemies.Templates;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Runtime.Attacks
{
    public class RangedAttack : Attack
    {
        [Header("Force Settings")]
        [SerializeField] private ForceMode _forceMode = ForceMode.Impulse;

        private readonly float _speed;
        private readonly EnemyProjectile _projectilePrefab;
        private readonly string _animationTrigger;
        private readonly RangedAttackTemplate _rangedAttackTemplate;

        private Vector3 direction;
        private Vector3 origin;

        private Quaternion rotation;
        
        [Inject] private ProjectileFactory _projectileFactory;
        [Inject] private IObjectResolver _resolver;
        
        public RangedAttack(RangedAttackTemplate template) : base(template)
        {
            _speed = template.ProjectileSpeed;
            _projectilePrefab = template.ProjectilePrefab;
            _animationTrigger = template.AnimationTrigger;

            _rangedAttackTemplate = template;
        }

        public override bool CanAttack(Transform attackPoint, Transform target)
        {
            if (!_projectilePrefab) return false;
            return base.CanAttack(attackPoint, target);
        }

        protected override Task PrepareAttack(Enemy enemy, Transform attackPoint, Transform target, CancellationToken ct)
        {
            enemy.View?.TriggerAttack(_animationTrigger);
            
            origin = attackPoint.position + Vector3.up * 1.2f;
            direction = (target.position - origin).normalized;
            rotation = Quaternion.LookRotation(direction);
            return Task.CompletedTask;
        }

        protected override async Task ExecuteAttack(Enemy enemy, CancellationToken ct)
        {
            var projectile = _projectileFactory.CreateEnemyProjectile(_rangedAttackTemplate, Damage, origin, rotation, enemy.gameObject);

            projectile.Rigidbody.AddForce(direction * _speed, _forceMode);
            await Task.Yield();
        }
    }
}