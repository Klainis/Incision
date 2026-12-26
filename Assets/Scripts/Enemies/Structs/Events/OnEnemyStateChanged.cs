using Incision.Enemies.Components;
using Incision.Enemies.Runtime.States;
using Incision.Interfaces;

namespace Incision.Enemies.Structs.Events
{
    public readonly struct OnEnemyStateChanged : ISilentEvent
    {
        public Enemy Enemy { get; }
        public EnemyStateBase PreviousState { get; }
        public EnemyStateBase CurrentState { get; }
        public string Message => $"{Enemy.name} entered {CurrentState.GetType().Name}.";

        public OnEnemyStateChanged(Enemy enemy, EnemyStateBase previousState, EnemyStateBase currentState)
        {
            Enemy = enemy;
            PreviousState = previousState;
            CurrentState = currentState;
        }
    }
}
