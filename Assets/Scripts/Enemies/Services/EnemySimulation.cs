using System.Collections.Generic;
using Incision.Enemies.Components;
using UnityEngine;
using VContainer.Unity;

namespace Incision.Enemies.Services
{
    public sealed class EnemySimulation : ITickable, IFixedTickable
    {
        private readonly EnemyAttackTokens _tokens;
        private readonly List<EnemyBrain> _brains = new(256);
        private readonly List<EnemyBrain> _requests = new(256);
        private readonly List<EnemyMotor> _fliers = new(64);
        private int _nextId;

        public int NextId() => ++_nextId;

        public EnemySimulation(EnemyAttackTokens tokens) => _tokens = tokens;

        public void Register(EnemyBrain brain, EnemyMotor motor)
        {
            _brains.Add(brain);
            if (motor is FlyingEnemyMotor) _fliers.Add(motor);
        }

        public void Unregister(EnemyBrain brain, EnemyMotor motor)
        {
            _brains.Remove(brain);
            if (motor is FlyingEnemyMotor) _fliers.Remove(motor);
        }

        public void Request(EnemyBrain brain) => _requests.Add(brain);

        public void Tick()
        {
            if (Time.deltaTime <= 0f) return;
            for (int i = _brains.Count - 1; i >= 0; --i)
                _brains[i].Tick();

            _tokens.Resolve(Time.time);
            for (int i = 0; i < _requests.Count; ++i)
            {
                var brain = _requests[i];
                if (brain && brain.isActiveAndEnabled) brain.TryBeginAttack();
            }
            _requests.Clear();
        }

        public void FixedTick()
        {
            for (int i = _fliers.Count - 1; i >= 0; --i)
                _fliers[i].FixedTick();
        }
    }
}
