using Incision.Enemies.Interfaces;
using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using UnityEngine.AI;

namespace Incision.Enemies.Services
{
    public class NavMeshService : INavMeshService, ITaggable
    {
        public string LOG_TAG { get; } = "[NavMeshService]".AsTag(Color.red);
        private const float SampleDistance = 2f;
        private readonly IEventBus _eventBus;

        public NavMeshService(IEventBus eventBus)
        {
            _eventBus = eventBus;
        }

        public void Configure(NavMeshAgent agent, float speed, float acceleration, float angularSpeed, float stoppingDistance)
        {
            Configure(agent, speed, acceleration, angularSpeed, stoppingDistance,
                agent ? agent.areaMask : NavMesh.AllAreas, SampleDistance);
        }

        public void Configure(NavMeshAgent agent, float speed, float acceleration, float angularSpeed, float stoppingDistance, int areaMask = NavMesh.AllAreas, float sampleDistance = 2f)
        {
            if (!agent || !agent.isActiveAndEnabled)
            {
                _eventBus.Publish(new Log(LOG_TAG, "Ground enemy requires an active NavMeshAgent."));
                return;
            }

            agent.speed = speed;
            agent.acceleration = acceleration;
            agent.angularSpeed = angularSpeed;
            agent.stoppingDistance = stoppingDistance;
            agent.updateRotation = false;
            agent.updateUpAxis = true;     
            agent.autoBraking = true;
            agent.autoRepath = true;
            
            agent.areaMask = areaMask;
            if (agent.obstacleAvoidanceType == ObstacleAvoidanceType.NoObstacleAvoidance)
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            if (!agent.isOnNavMesh && !TryWarp(agent, agent.transform.position, sampleDistance * 2f))
                _eventBus.Publish(new Log(LOG_TAG, $"Cannot place {agent.name} on its NavMesh."));
        }

        public bool MoveTo(NavMeshAgent agent, Vector3 worldPosition)
        {
            if (!IsUsable(agent)) return false;

            if (!Project(agent, worldPosition, SampleDistance, out var projected))
            {
                worldPosition.y = agent.nextPosition.y;
                if (!Project(agent, worldPosition, SampleDistance, out projected)) return false;
            }

            if (!agent.SetDestination(projected)) return false;
            if (agent.isStopped) agent.isStopped = false;
            return true;
        }

        public void Stop(NavMeshAgent agent)
        {
            if (!IsUsable(agent) || (agent.isStopped && !agent.hasPath && !agent.pathPending)) return;

            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }

        public bool Warp(NavMeshAgent agent, Vector3 worldPosition)
        {
            return agent && agent.isActiveAndEnabled && TryWarp(agent, worldPosition, SampleDistance * 2f);
        }

        public bool ReachedDestination(NavMeshAgent agent)
        {
            if (!IsUsable(agent)) return true;
            if (agent.pathPending) return false;
            if (agent.remainingDistance > agent.stoppingDistance + 0.05f) return false;
            if (agent.hasPath && agent.velocity.sqrMagnitude > 0.01f) return false;
            return true;
        }

        public void FaceTarget(Transform self, Vector3 worldPosition, float turnSpeed)
        {
            if (self == null) return;

            Vector3 dir = worldPosition - self.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;

            Quaternion target = Quaternion.LookRotation(dir);
            self.rotation = Quaternion.Slerp(self.rotation, target, Time.deltaTime * turnSpeed);
        }

        public bool SamplePosition(Vector3 source, out Vector3 result, float maxDistance = 2f)
        {
            if (NavMesh.SamplePosition(source, out var hit, maxDistance, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }

            result = source;
            return false;
        }

        private static bool IsUsable(NavMeshAgent agent)
            => agent && agent.isActiveAndEnabled && agent.isOnNavMesh;

        private static bool TryWarp(NavMeshAgent agent, Vector3 position, float distance)
            => Project(agent, position, distance, out var projected) && agent.Warp(projected);

        internal static bool Project(NavMeshAgent agent, Vector3 position, float distance, out Vector3 projected)
        {
            var filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };
            bool found = NavMesh.SamplePosition(position, out var hit, distance, filter);
            projected = hit.position;
            return found;
        }
    }
}
