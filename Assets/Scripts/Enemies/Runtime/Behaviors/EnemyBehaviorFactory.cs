using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Templates;
using Incision.Interfaces;

namespace Incision.Enemies.Runtime.Behaviors
{
    internal static class EnemyBehaviorFactory
    {
        internal static EnemyBehavior Create(EnemyBrain brain, Enemy enemy, EnemyHealth health, IEventBus eventBus)
        {
            if (brain.Profile is FlyingEnemyAITemplate flying)
                return flying.UseBossPhases
                    ? new BossBehavior(brain, enemy, flying, health, eventBus)
                    : new FlyingBehavior(brain, enemy, flying);

            return enemy.Template.Type switch
            {
                EnemyType.Support => new SupportBehavior(brain, enemy, eventBus),
                EnemyType.Tank => new TankBehavior(brain, enemy),
                EnemyType.Mobile when brain.Profile is MobileEnemyAITemplate mobile =>
                    new MobileBehavior(brain, enemy, mobile),
                EnemyType.Ranged => new RangedBehavior(brain, enemy),
                _ => new MeleeBehavior(brain, enemy)
            };
        }
    }
}
