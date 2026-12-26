using Incision.Enemies.Components;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyStrafeState : EnemyStateBase
    {
        private readonly FlyingEnemyAITemplate _profile;
        private FlyingCombatPosition _flight;
        private float _until;

        public EnemyStrafeState(EnemyBrain brain, Enemy enemy, FlyingEnemyAITemplate profile) : base(brain, enemy)
        {
            _profile = profile;
            _flight = new FlyingCombatPosition(enemy, profile);
        }

        public override void Start()
        {
            if (!Brain.HasTarget) return;
            _until = Time.time + _profile.RepositionTime;
            Enemy.Motor.MoveTo(_flight.Select(Enemy, _profile, Brain.CurrentTarget.position, true, true));
        }

        public override void Dispose() => Enemy.Motor.Stop();

        public override void Tick()
        {
            if (!Brain.HasTarget || Time.time >= _until || Enemy.Motor.ReachedDestination)
                Brain.Resume();
            else Enemy.Motor.FaceTarget(Brain.CurrentTarget.position);
        }
    }
}
