using Incision;
using UnityEngine;
using VContainer;

public class PlayerEffector : MonoBehaviour
{
    [SerializeField] private ParticleSystem _speedLinesParticle;
    [SerializeField] private ParticleSystem _slamLinesParticle;
    [SerializeField] private GroundSlamShockwave _slamShockwave;
    [SerializeField] private CameraShake _cameraShake;

    [Inject] private EffectFactory _effectFactory;

    public void Initialize(Camera cameraMain)
    {
        _cameraShake.Initialize(cameraMain);
    }

    public void AttackShakeCamera()
    {
        _cameraShake.Shake();
    }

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
