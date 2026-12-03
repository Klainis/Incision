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

        public EnemyStunState(EnemyBrain brain, Enemy enemy) : base(brain, enemy)
        { 
            _motor = enemy.Motor;
            _attacker = enemy.Attacker;
            _view = enemy.View;
        }

        public override void Start()
        {
            _attacker.CancelAttack();
            _motor.SetLocked(true);
            _view.ResetTriggers();
            _view.SetSwitch("IsStunned", true);
        }
        public override void Dispose()
        {
            _motor.SetLocked(false);
            _view.SetSwitch("IsStunned", false);
        }
    }
}
