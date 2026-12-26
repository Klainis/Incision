using System;
using System.Collections.Generic;
using Incision.Enemies.Enums;

namespace Incision.Enemies.Services
{
    public sealed class EnemyAttackTokens
    {
        private readonly Dictionary<int, Candidate> _waiting = new(256);
        private readonly Dictionary<int, (EnemyAttackKind Kind, bool Claimed)> _reserved = new();
        private readonly Candidate[] _close;
        private readonly Candidate[] _ranged;
        private readonly float _closeInterval;
        private readonly float _rangedInterval;
        private float _now;
        private float _nextClose;
        private float _nextRanged;
        private int _closeReserved;
        private int _rangedReserved;

        public EnemyAttackTokens(int closeLimit, int rangedLimit, float closeInterval, float rangedInterval)
        {
            _close = new Candidate[Math.Max(0, closeLimit)];
            _ranged = new Candidate[Math.Max(0, rangedLimit)];
            _closeInterval = Math.Max(0f, closeInterval);
            _rangedInterval = Math.Max(0f, rangedInterval);
        }

        public void Request(int id, EnemyAttackKind kind, float distanceSquared)
        {
            if (_reserved.TryGetValue(id, out var reservation))
            {
                if (reservation.Claimed || reservation.Kind == kind) return;
                Release(id);
            }

            if (!(distanceSquared >= 0f) || float.IsInfinity(distanceSquared))
            {
                _waiting.Remove(id);
                return;
            }

            _waiting[id] = new Candidate(id, kind, distanceSquared);
        }

        public void Resolve(float now)
        {
            _now = now;
            int closeFree = Available(_close.Length - _closeReserved, _nextClose, _closeInterval);
            int rangedFree = Available(_ranged.Length - _rangedReserved, _nextRanged, _rangedInterval);
            if (_waiting.Count == 0 || (closeFree == 0 && rangedFree == 0)) return;

            int closeCount = 0;
            int rangedCount = 0;
            foreach (var pair in _waiting)
            {
                var candidate = pair.Value;
                if (candidate.Kind == EnemyAttackKind.Ranged)
                    Consider(candidate, _ranged, rangedFree, ref rangedCount);
                else
                    Consider(candidate, _close, closeFree, ref closeCount);
            }

            Reserve(_close, closeCount);
            Reserve(_ranged, rangedCount);
            _closeReserved += closeCount;
            _rangedReserved += rangedCount;
        }

        private int Available(int free, float next, float interval)
        {
            if (_now < next) return 0;
            return interval > 0f ? Math.Min(free, 1) : free;
        }

        public bool TryClaim(int id, EnemyAttackKind kind)
        {
            if (!_reserved.TryGetValue(id, out var reservation) ||
                reservation.Claimed || reservation.Kind != kind) return false;

            _reserved[id] = (kind, true);
            return true;
        }

        // A claim can still fail the final visibility or animation checks.
        public void ConfirmStart(int id)
        {
            if (!_reserved.TryGetValue(id, out var reservation) || !reservation.Claimed) return;
            if (reservation.Kind == EnemyAttackKind.Ranged)
                _nextRanged = _now + _rangedInterval;
            else
                _nextClose = _now + _closeInterval;
        }

        public void Release(int id)
        {
            if (_waiting.Remove(id)) return;
            if (!_reserved.Remove(id, out var reservation)) return;
            if (reservation.Kind == EnemyAttackKind.Ranged)
                _rangedReserved--;
            else
                _closeReserved--;
        }

        // Keep only the nearest candidates for the available tokens in each pool.
        private static void Consider(Candidate candidate, Candidate[] best, int limit, ref int count)
        {
            if (limit == 0) return;
            int index = count;
            while (index > 0 && candidate.Precedes(best[index - 1]))
            {
                if (index < limit) best[index] = best[index - 1];
                index--;
            }

            if (index == limit) return;
            best[index] = candidate;
            if (count < limit) count++;
        }

        private void Reserve(Candidate[] best, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var candidate = best[i];
                _waiting.Remove(candidate.Id);
                _reserved.Add(candidate.Id, (candidate.Kind, false));
            }
        }

        private readonly struct Candidate
        {
            public int Id { get; }
            public EnemyAttackKind Kind { get; }
            private float DistanceSquared { get; }

            public Candidate(int id, EnemyAttackKind kind, float distanceSquared)
            {
                Id = id;
                Kind = kind;
                DistanceSquared = distanceSquared;
            }

            public bool Precedes(Candidate other) =>
                DistanceSquared < other.DistanceSquared ||
                (DistanceSquared == other.DistanceSquared && Id < other.Id);
        }
    }
}
