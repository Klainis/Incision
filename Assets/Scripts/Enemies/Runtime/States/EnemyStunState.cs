using Incision.Enemies.Components;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyStunState : EnemyStateBase
    {
        public EnemyStunState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start()
        {
            Enemy.Motor.SetLocked(true);
            Enemy.View.ResetTriggers();
            Enemy.View.SetSwitch("IsStunned", true);
        }

        public override void Dispose()
        {
            Enemy.Motor.SetLocked(false);
            Enemy.View.SetSwitch("IsStunned", false);
        }
    }
}
