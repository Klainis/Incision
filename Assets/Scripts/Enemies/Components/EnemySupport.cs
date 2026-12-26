using Incision.Enums;
using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    [DisallowMultipleComponent]
    public sealed class EnemySupport : MonoBehaviour, ITaggable
    {
        private const int Capacity = 3;
        private const int VisibilityBudget = 6;
        [SerializeField, Min(1f)] private float _searchRadius = 30f;
        [SerializeField, Min(1f)] private float _castRange = 12f;
        [SerializeField, Min(0f)] private float _followDistance = 4f;
        [SerializeField, Min(0.1f)] private float _cooldown = 4f;
        [SerializeField, Min(0.1f)] private float _castTimeout = 2f;
        [SerializeField, Min(0f)] private float _recovery = 0.5f;
        [SerializeField] private string _trigger = "CastBarrier";
        [SerializeField] private AudioSource _telegraphAudio;
        [SerializeField] private Transform _castPoint;
        [SerializeField] private LayerMask _allies = (1 << 7) | (1 << 11);

        private readonly Collider[] _nearby = new Collider[32];
        private readonly EnemyHealth[] _protected = new EnemyHealth[Capacity];
        private readonly EnemyHealth[] _pending = new EnemyHealth[Capacity];
        private Enemy _owner;
        private IEventBus _eventBus;
        private bool _casting;
        private bool _reportedFailure;
        private float _deadline;
        private float _recoverUntil;
        private float _readyAt;
        private int _scanOffset;

        public string LOG_TAG { get; } = "[Enemy Support]".AsTag(Color.cyan);
        public bool IsBusy => _casting || Time.time < _recoverUntil;

        [Inject]
        private void Construct(IEventBus eventBus) => _eventBus = eventBus;

        public void Initialize(Enemy owner)
        {
            CancelCast();
            ReleaseBarriers();
            _owner = owner;
            _readyAt = 0f;
            _reportedFailure = false;
        }

        public void Tick(Transform player)
        {
            if (!isActiveAndEnabled || !_owner || !player || _owner.Motor.IsMovementLocked) return;
            if (_casting && Time.time >= _deadline)
            {
                ReportFailure("Missing OnBarrierCast event.");
                CancelCast();
            }
            if (IsBusy) return;

            var origin = transform.position;
            int count = Physics.OverlapSphereNonAlloc(origin, _castRange,
                _nearby, _allies, QueryTriggerInteraction.Ignore);
            if (count <= 1 && _searchRadius > _castRange)
                count = Physics.OverlapSphereNonAlloc(origin, _searchRadius, _nearby,
                    _allies, QueryTriggerInteraction.Ignore);
            int free = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (_protected[i] && _protected[i].IsProtectedBy(this)) continue;
                _protected[i] = null;
                free++;
            }

            EnemyHealth anchor = null;
            EnemyHealth alternate = null;
            float nearest = float.PositiveInfinity;
            float second = float.PositiveInfinity;
            int selected = 0;
            int checks = 0;
            int nextOffset = 0;
            for (int i = 0; i < count; i++)
            {
                int index = (_scanOffset + i) % count;
                var hit = _nearby[index];
                var body = hit.attachedRigidbody;
                var root = body ? body.gameObject : hit.gameObject;
                if (root == gameObject || !root.TryGetComponent(out EnemyHealth ally) ||
                    !ally.isActiveAndEnabled || !ally.IsAlive) continue;

                float distance = (ally.transform.position - origin).sqrMagnitude;
                if (distance < nearest)
                {
                    second = nearest;
                    alternate = anchor;
                    nearest = distance;
                    anchor = ally;
                }
                else if (ally != anchor && distance < second)
                {
                    second = distance;
                    alternate = ally;
                }
                if (Time.time < _readyAt || selected >= free || checks >= VisibilityBudget ||
                    ally.HasBarrier || System.Array.IndexOf(_pending, ally, 0, selected) >= 0) continue;

                checks++;
                nextOffset = index + 1;
                if (CanReach(ally)) _pending[selected++] = ally;
            }
            _scanOffset = nextOffset;

            if (selected > 0)
            {
                BeginCast();
                return;
            }

            if (_owner.Motor is not GroundEnemyMotor ground) return;
            ground.RouteBlocked();
            if (!Follow(ground, anchor, player.position) && !Follow(ground, alternate, player.position))
                _owner.Motor.Stop();
            _owner.View.SetSwitch("IsRunning", ground.IsMoving);
        }

        private bool Follow(GroundEnemyMotor ground, EnemyHealth ally, Vector3 player)
        {
            if (!ally) return false;
            var profile = _owner.Template.AIProfile;
            var position = ally.transform.position;
            var away = Vector3.ProjectOnPlane(position - player, Vector3.up).normalized;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            var side = Vector3.Cross(Vector3.up, away);
            float distance = Mathf.Min(_followDistance, _castRange * 0.8f);
            var offset = _castPoint ? _castPoint.position - transform.position : Vector3.up * profile.EyeHeight;
            var center = new Vector3(position.x, transform.position.y, position.z);
            for (int i = 0; i < 4; i++)
            {
                var direction = i switch
                {
                    1 => (away + side).normalized,
                    2 => (away - side).normalized,
                    3 => away * 0.5f,
                    _ => away
                };
                if (!ground.TryPosition(center + direction * distance, offset, position + Vector3.up,
                        _castRange, profile.CoverMask, out var goal) || !ground.MoveTo(goal)) continue;
                ground.FaceTarget(position);
                return true;
            }
            return false;
        }

        private bool CanReach(EnemyHealth ally)
        {
            var profile = _owner.Template.AIProfile;
            var eye = transform.position + Vector3.up * profile.EyeHeight;
            var source = _castPoint ? _castPoint.position : eye;
            var target = ally.transform.position + Vector3.up;
            return (target - source).sqrMagnitude <= _castRange * _castRange &&
                (!_castPoint || !Physics.Linecast(eye, source, profile.CoverMask, QueryTriggerInteraction.Ignore)) &&
                !Physics.Linecast(source, target, profile.CoverMask, QueryTriggerInteraction.Ignore);
        }

        private void BeginCast()
        {
            _owner.Motor.Stop();
            _owner.Motor.FaceTarget(_pending[0].transform.position);
            if (!_owner.View || !_owner.View.TriggerAttack(_trigger))
            {
                ReportFailure("Missing barrier animation or trigger.");
                _readyAt = Time.time + _cooldown;
                System.Array.Clear(_pending, 0, Capacity);
                return;
            }
            _casting = true;
            _deadline = Time.time + _castTimeout;
            if (_telegraphAudio) _telegraphAudio.Play();
        }

        public void OnBarrierCast()
        {
            if (!_casting || !isActiveAndEnabled || !_owner || _owner.Motor.IsMovementLocked ||
                Time.time >= _deadline ||
                (_owner.StatusEffectController && _owner.StatusEffectController.Has(StatusFlags.Stunned))) return;

            int slot = 0;
            for (int i = 0; i < Capacity; i++)
            {
                var ally = _pending[i];
                if (!ally || !CanReach(ally)) continue;
                while (slot < Capacity && _protected[slot]) slot++;
                if (slot < Capacity && ally.TryGrantBarrier(this)) _protected[slot++] = ally;
            }
            System.Array.Clear(_pending, 0, Capacity);
            _owner.View.EndAttackAnimation();
            _casting = false;
            _recoverUntil = Time.time + _recovery;
            _readyAt = _recoverUntil + _cooldown;
        }

        public void CancelCast()
        {
            if (_owner && _owner.View) _owner.View.SetSwitch("IsRunning", false);
            if (_casting)
            {
                if (_owner && _owner.View) _owner.View.InterruptAttack(_trigger);
                if (_telegraphAudio) _telegraphAudio.Stop();
                _readyAt = Time.time + _cooldown;
            }
            _casting = false;
            _recoverUntil = 0f;
            System.Array.Clear(_pending, 0, Capacity);
        }

        public void ReleaseBarriers()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (_protected[i]) _protected[i].RemoveBarrier(this);
                _protected[i] = null;
            }
        }

        private void OnDisable()
        {
            CancelCast();
            ReleaseBarriers();
        }

        private void ReportFailure(string message)
        {
            if (_reportedFailure) return;
            _reportedFailure = true;
            _eventBus?.Publish(new Log(LOG_TAG, $"{name}: {message}"));
        }
    }
}
