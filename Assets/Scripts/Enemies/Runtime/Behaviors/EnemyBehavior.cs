using Incision.Enemies.Components;
using Incision.Enemies.Runtime.States;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal abstract class EnemyBehavior
    {
        protected readonly EnemyBrain Brain;
        protected readonly Enemy Enemy;
        private bool _moving;

        protected EnemyBehavior(EnemyBrain brain, Enemy enemy)
        {
            Brain = brain;
            Enemy = enemy;
        }

        internal virtual int BossPhase => 0;
        internal virtual int ProjectileCount => 1;
        internal virtual float ProjectileSpacing => 0f;
        internal virtual bool ShouldStrafe => false;
        internal virtual EnemySupport Support => null;

        internal virtual void Activate() { }
        internal virtual void Deactivate() { }
        internal virtual void Interrupt() { }
        internal virtual void Resume() => Brain.ChangeState<EnemyChaseState>();

        internal virtual void Chase(Transform target)
        {
            Enemy.Motor.FaceTarget(target.position);
            if (Brain.DecisionDue())
            {
                Brain.EvaluateAttack();
                Approach(target.position);
            }
            Brain.RequestAttack();
        }

        protected virtual void Approach(Vector3 target) { }

        protected bool Move(Vector3 goal)
        {
            if (!Enemy.Motor.MoveTo(goal)) return false;
            if (!_moving) Enemy.View.SetSwitch("IsRunning", true);
            _moving = true;
            return true;
        }

        internal void Stop()
        {
            if (!_moving) return;
            Enemy.Motor.Stop();
            Enemy.View.SetSwitch("IsRunning", false);
            _moving = false;
        }
    }
}
