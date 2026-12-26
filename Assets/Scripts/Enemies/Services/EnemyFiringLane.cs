using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Services
{
    internal static class EnemyFiringLane
    {
        internal static bool ClearFrom(Enemy enemy, Vector3 position, Vector3 target)
        {
            var profile = enemy.Template.AIProfile;
            var eye = position + Vector3.up * profile.EyeHeight;
            var heading = Vector3.ProjectOnPlane(target - position, Vector3.up);
            var offset = enemy.Attacker.Origin - enemy.Transform.position;
            if (heading.sqrMagnitude > 0.0001f)
                offset = Quaternion.LookRotation(heading) * (Quaternion.Inverse(enemy.Transform.rotation) * offset);
            var muzzle = position + offset;
            return !Physics.Linecast(eye, muzzle, profile.CoverMask, QueryTriggerInteraction.Ignore) &&
                !Physics.Linecast(muzzle, target, profile.CoverMask, QueryTriggerInteraction.Ignore);
        }
    }
}
