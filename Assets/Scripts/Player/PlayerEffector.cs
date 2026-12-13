using Incision;
using UnityEngine;
using VContainer;

public class PlayerEffector : MonoBehaviour
{
    [SerializeField] private ParticleSystem _speedLinesParticle;
    [SerializeField] private ParticleSystem _slamLinesParticle;
    [SerializeField] private GroundSlamShockwave _slamShockwave;

    [Inject] private EffectFactory _effectFactory;

    public void InstantiateShockwave(Vector3 pos)
    {
        var shockwave = _effectFactory.CreateVfx(
            _slamShockwave.gameObject,
            pos,
            Quaternion.identity
            );
    }

    public void PlaySpeedLines()
    {
        _speedLinesParticle.Play();
    }

    public void StopSpeedLines()
    {
        _speedLinesParticle.Stop();
    }

    public void PlaySlamLines()
    {
        _slamLinesParticle.Play();
    }

    public void StopSlamLines()
    {
        _slamLinesParticle.Stop();
    }
}
