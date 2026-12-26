using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using Incision.Treasures;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;
namespace Incision
{
    public class EffectFactory : ITaggable
    {
        public string LOG_TAG { get; } = "[Effect Factory]".AsTag(Color.magenta);

        [Inject] private IObjectResolver _resolver;
        [Inject] private IEventBus _eventBus;

        public GameObject CreateVfx(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            var stunStar = Create(
                prefab,
                "effect_stun_star",
                position, rotation,
                parent);

            //TODO: effect template
            //stunStar.Initialize();

            return stunStar;
        }

        private GameObject Create(GameObject prefab, string id, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            GameObject obj = _resolver.Instantiate(prefab, position, rotation, parent);
            //obj.name = $"{id}_{index}";

            _eventBus.Publish(
                new Log(
                    LOG_TAG,
                    $"Creating {obj.name.AsTag(Color.yellow)} at {position.ToString().AsTag(Color.yellow)}"
                )
            );

            return obj;
        }
    }
}
