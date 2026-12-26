using Incision.Enemies.Components;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal sealed class SupportBehavior : EnemyBehavior
    {
        internal override EnemySupport Support { get; }

        internal SupportBehavior(EnemyBrain brain, Enemy enemy, IEventBus eventBus) : base(brain, enemy)
        {
            if (enemy.TryGetComponent(out EnemySupport support))
            {
                Support = support;
                support.Initialize(enemy);
            }
            else eventBus.Publish(new Log(brain.LOG_TAG, $"{enemy.name} requires EnemySupport."));
        }

        internal override void Chase(Transform target)
        {
            if (Brain.DecisionDue()) Support?.Tick(target);
        }

        internal override void Interrupt()
        {
            Support?.CancelCast();
            if (Enemy.Stats.CurrentHealth <= 0f) Support?.ReleaseBarriers();
        }

        internal override void Deactivate() => Support?.ReleaseBarriers();
    }
}
