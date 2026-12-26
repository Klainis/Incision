using System.Collections.Generic;
using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Services
{
    public sealed class EnemyPositionSlots
    {
        private const float Diagonal = 0.70710678f;
        private static readonly Vector3[] Directions =
        {
            Vector3.forward, new(Diagonal, 0f, Diagonal),
            Vector3.right, new(Diagonal, 0f, -Diagonal),
            Vector3.back, new(-Diagonal, 0f, -Diagonal),
            Vector3.left, new(-Diagonal, 0f, Diagonal)
        };

        private readonly int[] _occupancy = new int[Directions.Length];
        private readonly Dictionary<int, Reservation> _slots = new(256);

        private readonly struct Reservation
        {
            internal int Index { get; }
            internal Vector3 Player { get; }
            internal Vector3 Goal { get; }
            internal float RefreshAt { get; }
            internal bool Repositioning { get; }

            internal Reservation(int index, Vector3 player, Vector3 goal, bool repositioning)
            {
                Index = index;
                Player = player;
                Goal = goal;
                Repositioning = repositioning;
                RefreshAt = Time.time + (index < 0 ? 0.25f : 0.65f);
            }
        }

        public Vector3 GetPosition(int id, Enemy enemy, Vector3 player, float radius, bool reposition = false)
        {
            if (enemy.Motor is not GroundEnemyMotor ground) return player;
            bool blocked = ground.RouteBlocked();
            int tried = 0;
            if (_slots.TryGetValue(id, out var previous))
            {
                blocked |= reposition && !previous.Repositioning;
                if (!blocked && reposition == previous.Repositioning && Time.time < previous.RefreshAt &&
                    (previous.Player - player).sqrMagnitude < 0.16f) return previous.Goal;
                if (blocked && previous.Index >= 0) tried |= 1 << previous.Index;
                Release(id);
            }

            var profile = enemy.Template.AIProfile;
            var offset = enemy.Transform.position - player;
            for (int i = 0; i < Directions.Length; i++)
            {
                int slot = SelectSlot(offset, tried);
                if (slot < 0) break;
                tried |= 1 << slot;
                var point = player + Directions[slot] * radius;
                if (!ground.TryPosition(point, Vector3.up * profile.EyeHeight, player,
                        enemy.Attacker.MaxRange, profile.CoverMask, out var goal)) continue;
                _slots[id] = new Reservation(slot, player, goal, reposition);
                _occupancy[slot]++;
                return goal;
            }

            // Pursue the last target position without reserving an unreachable combat slot.
            _slots[id] = new Reservation(-1, player, player, reposition);
            return player;
        }

        public void Release(int id)
        {
            if (_slots.Remove(id, out var slot) && slot.Index >= 0) _occupancy[slot.Index]--;
        }

        private int SelectSlot(Vector3 offset, int tried)
        {
            int best = -1;
            float alignment = float.NegativeInfinity;
            for (int i = 0; i < Directions.Length; i++)
            {
                if ((tried & (1 << i)) != 0 || (best >= 0 && _occupancy[i] > _occupancy[best])) continue;
                float dot = Vector3.Dot(offset, Directions[i]);
                if (best >= 0 && _occupancy[i] == _occupancy[best] && dot <= alignment) continue;
                best = i;
                alignment = dot;
            }
            return best;
        }
    }
}
