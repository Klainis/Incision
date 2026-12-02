using Incision.Enemies.Components;
using Incision.Enemies.Runtime.States;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public class EnemyStunState : EnemyStateBase
    {
        private readonly EnemyMotor _motor;
        private readonly EnemyAttacker _attacker;
        private readonly EnemyView _view;

        public EnemyStunState(EnemyBrain b, Enemy e) : base(b, e)
        { _motor = e.Motor; _attacker = e.Attacker; _view = e.View; }

        public override void Start()
        {
            _attacker.CancelAttack();
            _motor.Stop();
            _view.SetSwitch("IsStunned", true);
        }
        public override void Dispose() => _view.SetSwitch("IsStunned", false);
    }
}
