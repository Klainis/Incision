using System.Collections.Generic;
using System.Threading.Tasks;
using Incision.Enemies.Runtime;
using Incision.Enemies.Enums;
using Incision.Enemies.Structs.Events;
using Incision.Enemies.Templates;
using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    public class EnemySpawner : MonoBehaviour, ITaggable
    {
        public string LOG_TAG { get; } = "[Enemy Spawner]".AsTag(Color.magenta);

        [SerializeField] private WavePatternTemplate _waveTemplate;
        [SerializeField] private List<EnemySpawnpoint> _spawnPoints;
        [SerializeField] private Transform _arenaCenter;
        [SerializeField, Min(1)] private int _spawnBudgetPerFrame = 8;

        private readonly HashSet<Enemy> _enemies = new();
        private readonly List<EnemySpawnpoint> _allowed = new();
        private EnemyFactory _factory;
        private IEventBus _eventBus;
        private int _enemiesSpawned;
        private bool _finishedSpawning;
        private int _budgetFrame = -1;
        private int _spawnedThisFrame;

        public bool BossDefeated { get; private set; }

        [Inject]
        private void Construct(EnemyFactory factory, IEventBus eventBus)
        {
            _factory = factory;
            _eventBus = eventBus;
            _eventBus.Subscribe<OnCreatureDied>(OnCreatureDied);
        }

        private void OnDestroy() => _eventBus?.Unsubscribe<OnCreatureDied>(OnCreatureDied);

        public async Task StartSpawning()
        {
            var cancellation = destroyCancellationToken;
            try
            {
                foreach (var wave in _waveTemplate.Waves)
                {
                    if (wave.StartDelay > 0) await Awaitable.WaitForSecondsAsync(wave.StartDelay * 0.001f, cancellation);
                    _eventBus.Publish(new OnWaveStarted(wave));
                    foreach (var entry in wave.Entries)
                    {
                        if (!PreparePoints(entry.Enemy)) continue;
                        for (int i = 0; i < entry.Count; ++i)
                        {
                            while (Time.timeScale <= 0f || (_budgetFrame == Time.frameCount &&
                                   _spawnedThisFrame >= Mathf.Max(1, _spawnBudgetPerFrame)))
                                await Awaitable.NextFrameAsync(cancellation);
                            if (_budgetFrame != Time.frameCount)
                            {
                                _budgetFrame = Time.frameCount;
                                _spawnedThisFrame = 0;
                            }

                            var point = _allowed[i % _allowed.Count].transform;
                            var enemy = _factory.Create(entry.Enemy, point.position, point.rotation, transform);
                            if (entry.Enemy.Type == EnemyType.Tank) enemy.ArenaCenter = GetArenaCenter();
                            _enemies.Add(enemy);
                            _enemiesSpawned++;
                            _spawnedThisFrame++;
                            PublishEnemyCount();
                            if (entry.Interval > 0)
                                await Awaitable.WaitForSecondsAsync(entry.Interval * 0.001f, cancellation);
                        }
                    }
                    _eventBus.Publish(new OnWaveEnded(wave));
                }
                _finishedSpawning = true;
                PublishEnemyCount();
            }
            catch (System.OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        }

        private Vector3 GetArenaCenter()
        {
            if (_arenaCenter) return _arenaCenter.position;
            Vector3 center = Vector3.zero;
            foreach (var point in _allowed) center += point.transform.position;
            return center / _allowed.Count;
        }

        private bool PreparePoints(EnemyTemplate template)
        {
            if (!template || !template.Prefab || !template.Stats || !template.AIProfile)
            {
                _eventBus.Publish(new Log(LOG_TAG, $"Skipping incomplete enemy template: {template}."));
                return false;
            }

            _allowed.Clear();
            foreach (var point in _spawnPoints)
            {
                if (!point || !point.IsAllowed(template.Type)) continue;
                int index = Random.Range(0, _allowed.Count + 1);
                _allowed.Add(point);
                _allowed[_allowed.Count - 1] = _allowed[index];
                _allowed[index] = point;
            }
            if (_allowed.Count > 0) return true;
            _eventBus.Publish(new Log(LOG_TAG, $"No spawn points allow {template.Id}."));
            return false;
        }

        private void OnCreatureDied(OnCreatureDied evt)
        {
            if (!evt.Target || !evt.Target.TryGetComponent(out Enemy enemy) || !_enemies.Remove(enemy)) return;
            if (enemy.Template.AIProfile is FlyingEnemyAITemplate { UseBossPhases: true })
                BossDefeated = true;
            PublishEnemyCount();
        }

        private void PublishEnemyCount()
            => _eventBus.Publish(new OnEnemyCountChanged(this, _enemies.Count, _enemiesSpawned, _finishedSpawning));
    }
}
