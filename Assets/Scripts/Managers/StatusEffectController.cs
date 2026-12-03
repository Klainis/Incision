using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using Incision.Enums;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using Incision;

public class StatusEffectController : MonoBehaviour, IStatusReceiver
{
    public string LOG_TAG { get; } = "[StatusEffectController]".AsTag(Color.white);

    private StatusFlags _immunities;

    private readonly List<StatusEffect> _effects = new();
    public StatusFlags Flags { get; private set; }
    public event Action<StatusFlags> FlagsChanged;

    [Inject] private IObjectResolver _resolver;
    [Inject] IEventBus _eventBus;
    [Inject] private EffectFactory _effectFactory;

    public void Initialize(StatusFlags immunities)
    {
        _immunities = immunities;
    }

    public bool Has(StatusFlags f) => (Flags & f) != 0;

    public bool TryApplyStatus(StatusEffectTemplate tpl, GameObject source, float? duration = null)
    {
        if (tpl == null)
        {
            _eventBus.Publish(
                new Log(
                    LOG_TAG,
                    $"{"Missing".AsTag(Color.red)} status template."
                    )
            );
            return false;
        }
        if (source == null)
        {
            _eventBus.Publish(
                new Log(
                    LOG_TAG,
                    $"{"Missing".AsTag(Color.red)} source for status."
                    )
            );
            return false;
        }

        var runtimeEffect = tpl.CreateRuntime(source);
        if ((runtimeEffect.Flags & _immunities) != 0)
        {
            _eventBus.Publish(
                new Log(
                    LOG_TAG,
                    $"Cannot apply status {tpl.Id.AsTag(Color.magenta)} from {source.name.AsTag(Color.cyan)} because enemy has {"immunity".AsTag(Color.red)}"
                    )
            );
            return false;
        }

        var existing = _effects.Find(e => e.Template == tpl);
        if (existing != null)
        {
            switch (tpl.StackMode)
            {
                case StackMode.Ignore: return false;
                case StackMode.Refresh: existing.Remaining = duration ?? tpl.Duration; break;
                case StackMode.Stack:
                    existing.Stacks = Mathf.Min(existing.Stacks + 1, tpl.MaxStacks);
                    existing.Remaining = duration ?? tpl.Duration; break;
            }

            _eventBus.Publish(
                new Log(
                    LOG_TAG,
                    $"Apply status {tpl.Id.AsTag(Color.magenta)} from {source.name.AsTag(Color.cyan)}. Duration: {tpl.Duration}"
                    )
            );
            return true;
        }

        if (duration.HasValue) runtimeEffect.Remaining = duration.Value;
        _effects.Add(runtimeEffect);
        runtimeEffect.OnApply(this);
        SpawnVfx(runtimeEffect);
        RecalculateFlags();

        _eventBus.Publish(
            new Log(
                LOG_TAG,
                $"Apply status {tpl.Id.AsTag(Color.magenta)} from {source.name.AsTag(Color.cyan)}. Duration: {tpl.Duration}"
                )
        );
        return true;
    }

    private void Update()
    {
        var dt = Time.deltaTime;
        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            var e = _effects[i];
            e.OnTick(this, dt);
            e.Remaining -= dt;
            if (e.Remaining <= 0f)
            {
                e.OnRemove(this);
                DespawnVfx(e);
                _effects.RemoveAt(i);
                RecalculateFlags();
            }
        }
    }

    public void ClearAll()
    {
        foreach (var e in _effects)
        {
            e.OnRemove(this);
            DespawnVfx(e);
        }
        _effects.Clear();
        RecalculateFlags();
    }

    private void RecalculateFlags()
    {
        var f = StatusFlags.None;
        foreach (var e in _effects) f |= e.Flags;
        if (f == Flags) return;
        Flags = f;
        FlagsChanged?.Invoke(Flags);
    }

    private void SpawnVfx(StatusEffect effect)
    {
        var prefab = effect.Template.Vfx;
        if (prefab == null) return;

        var effectObj = _effectFactory.CreateVfx(prefab, transform.localPosition + effect.Template.VfxOffset, Quaternion.identity, transform);
        effect.VfxInstance = effectObj;

        if (effectObj.TryGetComponent(out IStatusVfx vfx))
            vfx.Play(effect);
    }

    private void DespawnVfx(StatusEffect effect)
    {
        var go = effect.VfxInstance;
        if (go == null) return;
        effect.VfxInstance = null;

        if (go.TryGetComponent(out IStatusVfx vfx))
            vfx.Stop();
        else
            Destroy(go);
    }
}
