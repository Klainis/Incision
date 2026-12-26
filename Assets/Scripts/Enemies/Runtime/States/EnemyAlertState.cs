using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyAlertState : EnemyStateBase
    {
        private float _until;

        public EnemyAlertState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start()
        {
            Enemy.Motor.Stop();
            _until = Time.time + Brain.Profile.AlertTime;
        }

        public override void Tick()
        {
            if (Brain.HasTarget) Enemy.Motor.FaceTarget(Brain.CurrentTarget.position);
            if (!Brain.HasTarget || Time.time >= _until) Brain.Resume();
        }
    }
}
