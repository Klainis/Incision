using Incision.Enemies.Components;
using Incision.Enemies.Runtime.Behaviors;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyChaseState : EnemyStateBase
    {
        private readonly EnemyBehavior _behavior;

        internal EnemyChaseState(EnemyBrain brain, Enemy enemy, EnemyBehavior behavior)
            : base(brain, enemy) => _behavior = behavior;

        public override void Tick()
        {
            if (!Brain.HasTarget)
            {
                Brain.ChangeState<EnemyIdleState>();
                return;
            }

            _behavior.Chase(Brain.CurrentTarget);
        }

        public override void Dispose() => _behavior.Stop();
    }
}
