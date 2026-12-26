using System;
using UnityEngine;

namespace Incision.Enemies.Templates
{
    [Serializable]
    public sealed class EnemyAttackPoolProfile
    {
        [SerializeField, Min(0)] private int _closeLimit = 3;
        [SerializeField, Min(0)] private int _rangedLimit = 2;
        [Tooltip("Minimum seconds between melee, dash or area telegraphs. Zero allows simultaneous starts.")]
        [SerializeField, Min(0f)] private float _closeInterval;
        [Tooltip("Minimum seconds between ranged telegraphs. Zero allows simultaneous starts.")]
        [SerializeField, Min(0f)] private float _rangedInterval;

        public int CloseLimit => _closeLimit;
        public int RangedLimit => _rangedLimit;
        public float CloseInterval => _closeInterval;
        public float RangedInterval => _rangedInterval;
    }
}
