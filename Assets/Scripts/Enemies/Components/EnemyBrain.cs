using System;
using System.Collections.Generic;
using Incision.Enemies.Enums;
using Incision.Enemies.Runtime;
using Incision.Enemies.Runtime.Behaviors;
using Incision.Enemies.Runtime.States;
using Incision.Enemies.Services;
using Incision.Enemies.Structs.Events;
using Incision.Enemies.Templates;
using Incision.Enums;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    public sealed class EnemyBrain : MonoBehaviour, ITaggable
    {
        private readonly Dictionary<Type, EnemyStateBase> _states = new(12);
        private Enemy _enemy;
        private EnemyHealth _health;
        private EnemySimulation _simulation;
        private EnemyPerception _perception;
        private EnemyAttackTokens _tokens;
        private EnemyPositionSlots _slots;
        private IEventBus _eventBus;
        private EnemyStateBase _current;
        private EnemyAttackKind _requested;
        private bool _waiting;
        private int _id;
        private float _nextDecision;
        private EnemyBehavior _behavior;
        private readonly EnemyImpact _impact = new();
        private float _repositionUntil;

        public string LOG_TAG => "[Enemy Brain]";
        public EnemyAITemplate Profile => _enemy.Template.AIProfile;
        public Transform CurrentTarget { get; private set; }
        public bool HasTarget => CurrentTarget && CurrentTarget.gameObject.activeInHierarchy;
        public bool Visible { get; private set; }
        public EnemyStateBase CurrentState => _current;
        public EnemySupport Support => _behavior?.Support;
        public float StaggerUntil { get; private set; }
        public bool NeedsReposition => Time.time < _repositionUntil;
        public int BossPhase => _behavior?.BossPhase ?? 0;
        public int ProjectileCount { get; private set; } = 1;
        public float ProjectileSpacing => _behavior?.ProjectileSpacing ?? 0f;
        public bool ShouldStrafe => _behavior?.ShouldStrafe ?? false;

        [Inject]
        private void Construct(EnemySimulation simulation, EnemyPerception perception, EnemyAttackTokens tokens,
            EnemyPositionSlots slots, IEventBus eventBus)
        {
            _simulation = simulation;
            _perception = perception;
            _tokens = tokens;
            _slots = slots;
            _eventBus = eventBus;
        }

        public void Initialize(Enemy enemy, EnemyHealth health)
        {
            _enemy = enemy;
            _health = health;
            _id = _simulation.NextId();
            _states.Clear();
            Add(new EnemySpawnState(this, enemy));
            Add(new EnemyIdleState(this, enemy));
            Add(new EnemyPatrolState(this, enemy));
            Add(new EnemyAlertState(this, enemy));
            _behavior = EnemyBehaviorFactory.Create(this, enemy, health, _eventBus);
            Add(new EnemyChaseState(this, enemy, _behavior));
            Add(new EnemyTelegraphState(this, enemy));
            Add(new EnemyAttackState(this, enemy));
            Add(new EnemyRecoveryState(this, enemy));
            Add(new EnemyStaggerState(this, enemy));
            Add(new EnemyStunState(this, enemy));
            Add(new EnemyDeadState(this, enemy));
            enemy.StatusEffectController.Initialize(enemy.Template.Immunities);
            Activate();
        }

        internal void Add(EnemyStateBase state) => _states.Add(state.GetType(), state);

        private void OnEnable()
        {
            if (_enemy && _current == null) Activate();
        }

        private void Activate()
        {
            _behavior.Activate();
            _health.OnDied += OnDeath;
            _enemy.StatusEffectController.FlagsChanged += OnFlagsChanged;
            _simulation.Register(this, _enemy.Motor);
            ChangeState<EnemySpawnState>();
            OnFlagsChanged(_enemy.StatusEffectController.Flags);
        }

        private void OnDisable()
        {
            if (!_enemy || _current == null) return;
            _health.OnDied -= OnDeath;
            _impact.Stop();
            StaggerUntil = _repositionUntil = 0f;
            _enemy.StatusEffectController.FlagsChanged -= OnFlagsChanged;
            _simulation.Unregister(this, _enemy.Motor);
            Interrupt();
            _current.Dispose();
            _current = null;
            CurrentTarget = null;
            Visible = false;
            _behavior.Deactivate();
        }

        private void OnDeath(Health health)
        {
            _impact.Stop();
            ChangeState<EnemyDeadState>();
        }

        private void OnFlagsChanged(StatusFlags flags)
        {
            if ((flags & StatusFlags.Stunned) != 0) ChangeState<EnemyStunState>();
            else if (_current is EnemyStunState)
            {
                if (Time.time < StaggerUntil) ChangeState<EnemyStaggerState>();
                else Resume();
            }
        }

        public void ApplyImpact(Vector3 direction)
        {
            if (!isActiveAndEnabled || _current == null || _current is EnemyDeadState ||
                Profile.ImpactResistance >= 1f) return;
            Stagger(Profile.StaggerDuration * (1f - Profile.ImpactResistance));
            if (_current != null && _current is not EnemyDeadState) _impact.Begin(_enemy, direction);
        }

        public void Stagger(float duration)
        {
            if (_current == null || _current is EnemyDeadState || duration <= 0f) return;
            StaggerUntil = Mathf.Max(StaggerUntil, Time.time + duration);
            if (_current is not EnemyStunState) ChangeState<EnemyStaggerState>();
        }

        public void Resume()
        {
            if (!HasTarget) ChangeState<EnemyIdleState>();
            else _behavior.Resume();
        }

        internal void Tick()
        {
            _impact.Tick(_enemy, Time.deltaTime);
            _current?.Tick();
        }

        public void ChangeState<T>() where T : EnemyStateBase
        {
            if (_current is EnemyDeadState || _current is T || !_states.TryGetValue(typeof(T), out var next))
                return;
            var previous = _current;
            previous?.Dispose();
            if (next is EnemyDeadState or EnemyStunState or EnemyStaggerState or EnemyIdleState)
                Interrupt();
            _current = next;
            var evt = new OnEnemyStateChanged(_enemy, previous, next);
            _eventBus.Publish(evt);
            if (Profile.LogTransitions) _eventBus.Publish(new Log(LOG_TAG, evt.Message));
            if (_current == next) next.Start();
        }

        private void Interrupt()
        {
            ReleaseRequest();
            _slots.Release(_id);
            _behavior.Interrupt();
            _enemy.Attacker.CancelAttack();
        }

        public bool HasState<T>() where T : EnemyStateBase => _states.ContainsKey(typeof(T));

        public bool DecisionDue()
        {
            if (Time.time < _nextDecision) return false;
            _nextDecision = Time.time + Profile.DecisionInterval;
            return true;
        }

        public bool Acquire(bool spawn = false)
        {
            if (!spawn && !DecisionDue()) return false;
            if (spawn) _nextDecision = Time.time + (_id % 17 + 1) * Profile.DecisionInterval / 18f;
            CurrentTarget = _perception.Detect(_enemy);
            Visible = HasTarget;
            return Visible;
        }

        public bool ClearShot(Vector3 origin, Vector3 aimPoint)
            => HasTarget && _perception.Visible(_enemy, CurrentTarget.position) &&
               _perception.CanRelease(_enemy, origin, aimPoint);

        public bool CanRelease(Vector3 origin, Vector3 aimPoint)
            => (_current is EnemyTelegraphState or EnemyAttackState) && ClearShot(origin, aimPoint);

        public Vector3 SlotPosition()
        {
            float stop = _enemy.Agent ? _enemy.Agent.stoppingDistance : 0f;
            float radius = Mathf.Min(Profile.SlotRadius, Mathf.Max(0f, _enemy.Attacker.MaxRange - stop - 0.2f));
            return _slots.GetPosition(_id, _enemy, CurrentTarget.position, radius, NeedsReposition);
        }

        public void EvaluateAttack()
        {
            bool selected = !NeedsReposition && _enemy.Attacker.TrySelect(CurrentTarget, out _requested);
            Visible = selected ? _enemy.Attacker.HasClearShot(CurrentTarget) :
                _perception.Visible(_enemy, CurrentTarget.position);
            if (!Visible || !selected)
            {
                ReleaseRequest();
                return;
            }
            _waiting = true;
        }

        public void RequestAttack()
        {
            if (!_waiting) return;
            _tokens.Request(_id, _requested, (CurrentTarget.position - _enemy.Transform.position).sqrMagnitude);
            _simulation.Request(this);
        }

        internal void TryBeginAttack()
        {
            if (!_waiting || _current is not EnemyChaseState || !_tokens.TryClaim(_id, _requested)) return;
            _waiting = false;
            if (!HasTarget || !_enemy.Attacker.TrySelect(CurrentTarget, out var kind) ||
                kind != _requested || !_enemy.Attacker.HasClearShot(CurrentTarget))
            {
                ReleaseRequest();
                return;
            }
            ProjectileCount = _behavior.ProjectileCount;
            ChangeState<EnemyTelegraphState>();
            if (_current is not EnemyTelegraphState) return;
            if (HasTarget && _enemy.Attacker.BeginTelegraph(CurrentTarget, CurrentTarget.position))
                _tokens.ConfirmStart(_id);
            else AbortBlockedAttack();
        }

        public bool TryEnterAttack()
        {
            if (_current is not EnemyTelegraphState) return false;
            ChangeState<EnemyAttackState>();
            return _current is EnemyAttackState;
        }

        public void AbortBlockedAttack()
        {
            if (_current is not (EnemyTelegraphState or EnemyAttackState)) return;
            _enemy.Attacker.CancelAttack();
            ReleaseRequest();
            _slots.Release(_id);
            _repositionUntil = Time.time + Profile.RepositionTime;
            _nextDecision = 0f;
            Resume();
        }

        internal void ReleaseRequest()
        {
            _waiting = false;
            _enemy.Attacker.ClearSelection();
            _tokens.Release(_id);
        }

        public void CompleteAttack()
        {
            _enemy.Attacker.FinishAttack();
            ReleaseRequest();
            ChangeState<EnemyRecoveryState>();
        }
    }
}
