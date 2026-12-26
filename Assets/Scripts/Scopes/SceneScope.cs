using System;
using Incision.Arcana;
using Incision.Enemies.Components;
using Incision.Enemies.Runtime;
using Incision.Enemies.Services;
using Incision.Enemies.Templates;
using Incision.Extensions;
using Incision.Portal;
using Incision.Portal.Components;
using Incision.Room.Components;
using Incision.Room.Runtime;
using Incision.Room.Services;
using Incision.Room.Templates;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Incision.Scopes
{
    public class SceneScope : LifetimeScope
    {
        [Header("Test Room Template")]
        [SerializeField] private RoomTemplate _debugRoomTemplate;

        [Space(5)]
        [SerializeField] private Player _player;
        [SerializeField] private RoomView _view;
        [SerializeField] private UIEffectManager _uiEffectManager;
        [SerializeField] private EnemySpawner _enemySpawner;
        [SerializeField] private PortalSpawner _portalSpawner;
        [SerializeField] private TreasureSpawner _treasureSpawner;
        [SerializeField] private EnemyAttackPoolProfile _enemyAttackPools = new();
        
        protected override void Configure(IContainerBuilder builder)
        {
            Debug.Log("<color=white>[DI]</color> Scene scope configuration started");
            builder.RegisterInstance(ResolveRoomNode());
            
            builder.Register<NearestPlayerTargetProvider>(Lifetime.Singleton)
                .WithParameter(_player.transform)
                .AsImplementedInterfaces();
            builder.Register<NavMeshService>(Lifetime.Scoped).AsImplementedInterfaces();
            builder.Register<EnemyPerception>(Lifetime.Scoped);
            builder.Register<EnemyPositionSlots>(Lifetime.Scoped);
            builder.Register<EnemyAttackTokens>(Lifetime.Scoped)
                .WithParameter("closeLimit", _enemyAttackPools.CloseLimit)
                .WithParameter("rangedLimit", _enemyAttackPools.RangedLimit)
                .WithParameter("closeInterval", _enemyAttackPools.CloseInterval)
                .WithParameter("rangedInterval", _enemyAttackPools.RangedInterval);
            builder.RegisterEntryPoint<EnemySimulation>(Lifetime.Scoped).AsSelf();
            builder.Register<ArcanaCombatModifiers>(Lifetime.Scoped);
            builder.RegisterEntryPoint<ArcanaHudPresenter>(Lifetime.Scoped).WithParameter(_player);
            
            builder.Register<EnemyFactory>(Lifetime.Singleton); 
            builder.Register<ProjectileFactory>(Lifetime.Singleton);
            builder.Register<ObjectFactory>(Lifetime.Singleton);
            builder.Register<PortalFactory>(Lifetime.Singleton);
            builder.Register<EffectFactory>(Lifetime.Singleton);

            if (_view is not null)
                builder.RegisterComponent(_view);
            if (_uiEffectManager is not null)
                builder.RegisterComponent(_uiEffectManager);
            if (_enemySpawner is not null)
                builder.RegisterComponent(_enemySpawner);
            if (_portalSpawner is not null)
                builder.RegisterComponent(_portalSpawner);
            
            if (_treasureSpawner is not null)
                builder.RegisterComponent(_treasureSpawner);
            
            builder.RegisterEntryPoint<RoomController>();
        }

        private RoomNode ResolveRoomNode()
        {
            if (PendingRoomNode.TryConsume(out var node))
                return node;

#if UNITY_EDITOR
            if (_debugRoomTemplate != null)
            {
                Debug.LogWarning(
                    $"[SceneScope] PendingRoomNode is Empty, using debug node {_debugRoomTemplate.name}");
                return new RoomNode(_debugRoomTemplate, Vector2Int.zero);
            }
#endif

            throw new InvalidOperationException("Loaded room is not valid".AsTag(Color.red));
        }
    }
}
