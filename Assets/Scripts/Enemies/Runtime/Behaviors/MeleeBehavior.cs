using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal class MeleeBehavior : EnemyBehavior
    {
        internal MeleeBehavior(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        protected override void Approach(Vector3 target)
        {
            if (!Move(Brain.SlotPosition())) Move(target);
        }
    }
}
