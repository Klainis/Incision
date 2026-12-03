using System;
using Incision;
using Incision.Enums;
using UnityEngine;

public abstract class StatusEffectTemplate : ScriptableObject
{
    [SerializeField] private string _id;
    [SerializeField] private float _duration = 3f;
    [SerializeField] private StackMode _stackMode = StackMode.Refresh;
    [SerializeField] private int _maxStacks = 1;
    [SerializeField] private GameObject _vfx;
    [SerializeField] private Vector3 _vfxOffset;

    public string Id => _id;
    public float Duration => _duration;
    public StackMode StackMode => _stackMode;
    public int MaxStacks => _maxStacks;
    public GameObject Vfx => _vfx;
    public Vector3 VfxOffset => _vfxOffset;

    public abstract StatusEffect CreateRuntime(GameObject source);
}

public abstract class StatusEffect
{
    public StatusEffectTemplate Template { get; }
    public float Remaining { get; set; }
    public int Stacks { get; set; } = 1;
    public virtual StatusFlags Flags => StatusFlags.None;
    public GameObject VfxInstance { get; set; }
    protected GameObject Source { get; }

    protected StatusEffect(StatusEffectTemplate tpl, GameObject source)
    {
        Template = tpl; Source = source; Remaining = tpl.Duration;
        VfxInstance = tpl.Vfx;
    }

    public virtual void OnApply(StatusEffectController owner) { }
    public virtual void OnTick(StatusEffectController owner, float dt) { }
    public virtual void OnRemove(StatusEffectController owner) { }
}