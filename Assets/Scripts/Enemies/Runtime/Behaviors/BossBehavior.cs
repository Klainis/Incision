using Incision.Enemies.Components;
using Incision.Enemies.Structs;
using Incision.Enemies.Structs.Events;
using Incision.Enemies.Templates;
using Incision.Interfaces;
using Incision.Structs.Events;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal sealed class BossBehavior : FlyingBehavior
    {
        private readonly EnemyHealth _health;
        private readonly IEventBus _eventBus;
        private int _phase;

        internal BossBehavior(EnemyBrain brain, Enemy enemy, FlyingEnemyAITemplate profile,
            EnemyHealth health, IEventBus eventBus) : base(brain, enemy, profile)
        {
            _health = health;
            _eventBus = eventBus;
        }

        internal override int BossPhase => _phase;
        internal override int ProjectileCount => 2 * _phase - 1;
        internal override float ProjectileSpacing => Profile.ProjectileSpacing;
        internal override bool ShouldStrafe => _phase == 3;

        internal override void Activate()
        {
            _health.OnDamaged += OnBossDamaged;
            _health.OnHealed += UpdateBossPhase;
            UpdateBossPhase(Enemy.Stats.CurrentHealth, Enemy.Stats.MaxHealth);
        }

        internal override void Deactivate()
        {
            _health.OnDamaged -= OnBossDamaged;
            _health.OnHealed -= UpdateBossPhase;
        }

        private void OnBossDamaged(DamageInfo hit, float health, float maximum)
            => UpdateBossPhase(health, maximum);

        private void UpdateBossPhase(float health, float maximum)
        {
            if (health <= 0f || maximum <= 0f) return;
            int phase = health * 10f < maximum * 3f ? 3 : health * 10f <= maximum * 6f ? 2 : 1;
            if (_phase == phase) return;
            _phase = phase;
            var evt = new OnBossPhaseChanged(Enemy, phase);
            _eventBus.Publish(evt);
            _eventBus.Publish(new Log(Brain.LOG_TAG, evt.Message));
        }
    }
}
