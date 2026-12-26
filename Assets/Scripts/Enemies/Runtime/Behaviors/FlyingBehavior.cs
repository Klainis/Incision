using Incision.Enemies.Components;
using Incision.Enemies.Runtime.States;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal class FlyingBehavior : EnemyBehavior
    {
        protected readonly FlyingEnemyAITemplate Profile;
        private FlyingCombatPosition _flight;

        internal FlyingBehavior(EnemyBrain brain, Enemy enemy, FlyingEnemyAITemplate profile)
            : base(brain, enemy)
        {
            Profile = profile;
            _flight = new FlyingCombatPosition(enemy, profile);
            if (profile.UseStrafe || profile.UseBossPhases)
                brain.Add(new EnemyStrafeState(brain, enemy, profile));
        }

        internal override bool ShouldStrafe => Profile.UseStrafe;

        protected override void Approach(Vector3 target)
            => Move(_flight.Select(Enemy, Profile, target, !Brain.Visible || Brain.NeedsReposition));
    }
}
