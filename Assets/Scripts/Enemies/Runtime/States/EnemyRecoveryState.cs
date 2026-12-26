using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyRecoveryState : EnemyStateBase
    {
        private float _until;

        public EnemyRecoveryState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start() => _until = Time.time + Enemy.Attacker.RecoveryDuration;

        public override void Tick()
        {
            if (Time.time < _until) return;
            if (Brain.HasTarget && Brain.ShouldStrafe) Brain.ChangeState<EnemyStrafeState>();
            else Brain.Resume();
        }
    }
}
