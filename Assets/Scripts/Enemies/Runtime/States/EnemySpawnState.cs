using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemySpawnState : EnemyStateBase
    {
        private float _elapsed;
        public EnemySpawnState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public override void Start()
        {
            _elapsed = 0f;
            Enemy.View.TriggerEvent("Spawn");
            if (Brain.Profile.SpawnDuration <= 0f) Finish();
            else Enemy.View.SetVisibility(0.01f);
        }

        public override void Tick()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Brain.Profile.SpawnDuration) Finish();
            else Enemy.View.SetVisibility(_elapsed / Brain.Profile.SpawnDuration);
        }

        public override void Dispose() => Enemy.View.SetVisibility(1f);

        private void Finish()
        {
            if (Brain.Acquire(true)) Brain.ChangeState<EnemyAlertState>();
            else Brain.ChangeState<EnemyIdleState>();
        }
    }
}
