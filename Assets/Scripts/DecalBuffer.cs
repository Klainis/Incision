using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer;
using VContainer.Unity;

namespace Incision.Effects
{
    public class DecalBuffer
    {
        private readonly DecalProjector _decalProjector;
        private readonly int _maxDecals;
        private readonly float _vertOffset;

        private readonly IObjectResolver _resolver;

        private readonly Queue<DecalProjector> _decals = new Queue<DecalProjector>();

        public DecalBuffer(IObjectResolver resolver, DecalBufferTemplate decalTemplate)
        {
            _decalProjector = decalTemplate.Projector;
            _maxDecals = decalTemplate.MaxDecals;
            _resolver = resolver;
            _vertOffset = decalTemplate.VertOffset;
        }

        public void SpawnDecal(Vector3 position, Vector3 normal, float size)
        {
            Quaternion rotation = Quaternion.LookRotation(-normal);
            rotation *= Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.forward);

            //Vector3 spawnPosition = position + normal * _vertOffset;

            DecalProjector decal = SpawnDecalLocal(position, rotation, size);
            if (decal == null) return;


            _decals.Enqueue(decal);
        }

        private DecalProjector SpawnDecalLocal(Vector3 position, Quaternion rotation, float size)
        {
            DecalProjector decal = null;

            while (_decals.Count >= _maxDecals && decal == null)
                decal = _decals.Dequeue();

            if (decal == null)
            {
                if (_decalProjector == null) return null;
                decal = _resolver.Instantiate(_decalProjector, position, rotation);
            }
            else
            {
                decal.transform.SetPositionAndRotation(position, rotation);
            }

            decal.size = new Vector3(size, size, decal.size.z);
            return decal;
        }
    }
}