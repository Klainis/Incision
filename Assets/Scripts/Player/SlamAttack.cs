using Incision.Enemies.Components;
using Incision.Interfaces;
using System.Collections.Generic;
using UnityEngine;

public class SlamAttack : MonoBehaviour
{
    [SerializeField] private Transform _slamOverlapPoint;

    private PlayerCharacter _playerCharacter;
    private PlayerStats _playerStatsData;
    private List<StatusEffectTemplate> _statusEffects;
    private readonly HashSet<GameObject> _slamTargets = new();
    private Collider[] _hits = new Collider[32];

    private PlayerEffector _effector;

    private float _slamDamage;

    private float _slamRadius;

    public void Initialize(PlayerCharacter character, PlayerStats stats, PlayerEffector effector)
    {
        _playerCharacter = character;
        _playerStatsData = stats;
        _statusEffects = stats?.SlamStatusEffects;
        _effector = effector;

        _slamDamage = _playerStatsData.SlamDamage;
        _slamRadius = _playerStatsData.SlamOverlapRadius;

        _playerCharacter.SlamLamded += DoSlamAttack;
    }

    private void OnDisable()
    {
        _playerCharacter.SlamLamded -= DoSlamAttack;
    }

    private void DoSlamAttack(float slamHeight)
    {
        _effector.InstantiateShockwave(_slamOverlapPoint.position);

        int count;
        while ((count = Physics.OverlapSphereNonAlloc(_slamOverlapPoint.position, _slamRadius, _hits)) == _hits.Length)
            _hits = new Collider[_hits.Length * 2];

        int playerLayer = LayerMask.NameToLayer("Player");
        for (int i = 0; i < count; i++)
        {
            var hit = _hits[i];
            _hits[i] = null;
            if (!hit) continue;
            var body = hit.attachedRigidbody;
            var target = body ? body.gameObject : hit.gameObject;
            if (target.layer == playerLayer || !_slamTargets.Add(target)) continue;
            if (target.TryGetComponent(out IDamageable damageable))
                damageable.TakeDamage(new(_slamDamage, gameObject, target, isSlam: true));
            if (damageable is Health { IsAlive: false }) continue;
            if (target && target.activeInHierarchy) ApplyStun(target);
        }
        _slamTargets.Clear();
    }

    private void ApplyStun(GameObject hit)
    {
        if (_statusEffects != null && hit.TryGetComponent(out IStatusReceiver statusReceiver))
        {
            foreach (StatusEffectTemplate statusTemplate in _statusEffects)
                statusReceiver.TryApplyStatus(statusTemplate, gameObject);
        }
    }
}
