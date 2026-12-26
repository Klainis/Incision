using Incision.Enemies.Components;
using Incision.Interfaces;

namespace Incision.Enemies.Structs.Events
{
    public readonly struct OnBossPhaseChanged : ISilentEvent
    {
        public Enemy Enemy { get; }
        public int Phase { get; }
        public string Message => $"{Enemy.name} entered boss phase {Phase}.";

        public OnBossPhaseChanged(Enemy enemy, int phase)
        {
            Enemy = enemy;
            Phase = phase;
        }
    }
}
