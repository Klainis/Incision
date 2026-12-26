using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyTelegraphState : EnemyStateBase
    {
        public EnemyTelegraphState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Tick() => Enemy.Attacker.Tick(Time.deltaTime);
    }
}
