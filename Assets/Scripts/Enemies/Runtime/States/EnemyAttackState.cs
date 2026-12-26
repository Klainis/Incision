using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyAttackState : EnemyStateBase
    {
        public EnemyAttackState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Tick()
        {
            Enemy.Attacker.Tick(Time.deltaTime);
            if (Brain.CurrentState == this && Enemy.Attacker.HasReleased && Enemy.Attacker.IsComplete)
                Brain.CompleteAttack();
        }
    }
}
