using Incision.Enemies.Components;
using Incision.Enemies.Runtime.States;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal sealed class TankBehavior : MeleeBehavior
    {
        private readonly EnemyTakeCenterState _takeCenter;

        internal TankBehavior(EnemyBrain brain, Enemy enemy) : base(brain, enemy)
        {
            _takeCenter = new EnemyTakeCenterState(brain, enemy);
            brain.Add(_takeCenter);
        }

        internal override void Activate() => _takeCenter.Reset();

        internal override void Resume()
        {
            if (_takeCenter.Completed) base.Resume();
            else Brain.ChangeState<EnemyTakeCenterState>();
        }
    }
}
