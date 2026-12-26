using Incision.Enemies.Components;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal sealed class MobileBehavior : MeleeBehavior
    {
        private readonly EnemyEvasion _evasion = new();
        private readonly MobileEnemyAITemplate _profile;

        internal MobileBehavior(EnemyBrain brain, Enemy enemy, MobileEnemyAITemplate profile)
            : base(brain, enemy) => _profile = profile;

        internal override void Chase(Transform target)
        {
            if (!_evasion.Tick(Enemy, _profile, target.position, Brain.Visible))
            {
                base.Chase(target);
                return;
            }
            Enemy.Motor.FaceTarget(target.position);
            Brain.ReleaseRequest();
        }

        internal override void Interrupt() => _evasion.Stop();
    }
}
