using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public class EnemyDeadState : EnemyStateBase
    {
        private float _elapsed;

        public EnemyDeadState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start()
        {
            _elapsed = 0f;
            Enemy.Motor.SetLocked(true);
            if (Enemy.Agent) Enemy.Agent.enabled = false;
            Enemy.Rigidbody.detectCollisions = false;
            Enemy.View.TriggerDeath();
            if (Brain.Profile.DeathDuration <= 0f) Object.Destroy(Enemy.gameObject);
        }

        public override void Tick()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Brain.Profile.DeathDuration) Object.Destroy(Enemy.gameObject);
            else Enemy.View.SetVisibility(1f - _elapsed / Brain.Profile.DeathDuration);
        }
    }
}
