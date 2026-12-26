using Incision.Enemies.Structs;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    public class EnemyHealth : Health
    {
        [Header("Heal Orb")]
        [SerializeField] private HealOrbTemplate _healOrbData;
        [SerializeField] private HealOrb _healOrbPrefab;
        [SerializeField] private Vector3 _instantiateOffset = new Vector3(0, 1, 0);

        [Header("Barrier")]
        [SerializeField] private GameObject _barrierVisual;

        [Inject] ObjectFactory _objectFactory;
        private EnemySupport _barrierSource;
        private EnemyBrain _brain;

        public bool HasBarrier => _barrierSource && _barrierSource.isActiveAndEnabled;

        internal bool IsProtectedBy(EnemySupport source) => _barrierSource == source;

        internal bool TryGrantBarrier(EnemySupport source)
        {
            if (!IsAlive || !isActiveAndEnabled || HasBarrier || !source || !source.isActiveAndEnabled)
                return false;

            SetBarrier(source);
            return true;
        }

        private void SetBarrier(EnemySupport source)
        {
            _barrierSource = source;
            if (_barrierVisual && _barrierVisual != gameObject)
                _barrierVisual.SetActive(HasBarrier);
        }

        internal void RemoveBarrier(EnemySupport source)
        {
            if (_barrierSource == source) SetBarrier(null);
        }

        protected override bool TryAbsorbHit()
        {
            if (!HasBarrier) return false;
            SetBarrier(null);
            return true;
        }

        protected override void OnSurvivedHit(DamageInfo info, float damage)
        {
            if (!_brain || !_brain.isActiveAndEnabled || _brain.CurrentState == null ||
                (!info.IsSlam && damage <= _brain.Profile.StaggerThreshold)) return;

            var direction = info.Source ? transform.position - info.Source.transform.position : -transform.forward;
            _brain.ApplyImpact(direction);
        }

        private void OnEnable()
        {
            SetBarrier(null);
            _brain = GetComponent<EnemyBrain>();
            OnDied += CreateHealOrb;
        }

        private void OnDisable()
        {
            SetBarrier(null);
            OnDied -= CreateHealOrb;
        }

        public void CreateHealOrb(Health health)
        {
            if (!_healOrbData || !_healOrbPrefab) return;
            for (int count = 1; count <= _healOrbData.OrbAmount; count++)
            {
                _objectFactory.CreateHealOrb(_healOrbData, _healOrbPrefab, transform.position + _instantiateOffset, Quaternion.identity);
            }
        }
    }
}
