
using System;
using System.Threading;
using System.Threading.Tasks;
using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Interfaces
{
    public interface IEnemyAttack
    {
        public float Damage { get; }
        public float HitRange { get; }
        public float OnHitRangeMultiplier { get; }
        public float Cooldown { get; }
        public bool CanAttack(Transform attackPoint, Transform target);
        public Task Execute(Enemy enemy, Transform attackPoint, Transform target, CancellationToken ct);
    }
}