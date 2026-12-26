using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyIdleState : EnemyStateBase
    {
        private float _until;

        public EnemyIdleState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start()
        {
            Enemy.Motor.Stop();
            _until = Time.time + Brain.Profile.IdleTime;
        }

        public override void Tick()
        {
            if (Brain.Acquire()) Brain.ChangeState<EnemyAlertState>();
            else if (Time.time >= _until && Brain.Profile.PatrolRadius > 0f && Enemy.Motor is not StayEnemyMotor)
                Brain.ChangeState<EnemyPatrolState>();
        }
    }
}
