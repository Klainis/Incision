using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyPatrolState : EnemyStateBase
    {
        private readonly Vector3 _home;
        private Vector3 _destination;
        private float _until;

        public EnemyPatrolState(EnemyBrain brain, Enemy enemy) : base(brain, enemy)
            => _home = enemy.Transform.position;

        public override void Start()
        {
            Vector2 point = Random.insideUnitCircle * Brain.Profile.PatrolRadius;
            _destination = _home + new Vector3(point.x, 0f, point.y);
            _until = Time.time + 4f;
            Enemy.Motor.MoveTo(_destination);
            Enemy.View.SetSwitch("IsRunning", true);
        }

        public override void Dispose() => Enemy.View.SetSwitch("IsRunning", false);

        public override void Tick()
        {
            if (Brain.Acquire()) Brain.ChangeState<EnemyAlertState>();
            else if (Enemy.Motor.ReachedDestination || Time.time >= _until) Brain.ChangeState<EnemyIdleState>();
            else Enemy.Motor.FaceTarget(_destination);
        }
    }
}
