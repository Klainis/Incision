using Incision.Templates;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStatData", menuName = "Scriptable Objects/PlayerStatsData")]
public class PlayerStats : StatsTemplate
{
    [Header("Slam")]
    [SerializeField] private float _slamDamage = 1f;
    [SerializeField] private float _slamOverlapRadius = 1f;
    [SerializeField] private List<StatusEffectTemplate> _slamStatusEffects;

    public float SlamDamage => _slamDamage;
    public float SlamOverlapRadius => _slamOverlapRadius;
    public List<StatusEffectTemplate> SlamStatusEffects => _slamStatusEffects;
}
