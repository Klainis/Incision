using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyStaggerState : EnemyStateBase
    {
        public EnemyStaggerState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start() => Enemy.Motor.SetLocked(true);

        public override void Tick()
        {
            if (Time.time >= Brain.StaggerUntil) Brain.Resume();
        }

        public override void Dispose() => Enemy.Motor.SetLocked(false);
    }
}
