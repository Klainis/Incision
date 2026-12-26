using System;
using System.Collections.Generic;
using Incision.Interfaces;
using Incision.Extensions;
using Incision.Structs.Events;
using UnityEngine;

namespace Incision
{
    public class EventBus : IEventBus, ITaggable
    {
        public string LOG_TAG { get; } = "[Event Bus]".AsTag(Color.green).Bold();
        
        private readonly Dictionary<Type, Delegate> _handlers = new();

        public void Subscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            if (_handlers.TryGetValue(t, out var existing))
                _handlers[t] = Delegate.Combine(existing, handler);
            else
                _handlers[t] = handler;
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            if (_handlers.TryGetValue(t, out var existing))
                _handlers[t] = Delegate.Remove(existing, handler);
        }

        public void Publish<T>(T evt)
        {
            if (EventTraits<T>.Silent)
            {
                if (_handlers.TryGetValue(typeof(T), out var handler))
                    (handler as Action<T>)?.Invoke(evt);
                return;
            }

            switch (evt)
            {
                case ILogEvent levt:
                    Log(levt);
                    return;
                case IEvent eve:
                    Debug.Log($"{LOG_TAG}: {eve.Message}");
                    break;
                default:
                    Debug.LogWarning($"{LOG_TAG}: Event {typeof(T).Name.AsTag(Color.green)} invoked");
                    break;
            }

            if (_handlers.TryGetValue(typeof(T), out var d))
                (d as Action<T>)?.Invoke(evt);
        }

        private static class EventTraits<T>
        {
            public static bool Silent { get; } = typeof(ISilentEvent).IsAssignableFrom(typeof(T));
        }

        private void Log(ILogEvent levt)
        {
            var msg = $"{levt.Source}: {levt.Message}";
            switch (levt)
            {
                case LogError levtError:
                    Debug.LogError(msg);
                    break;
                case LogWarning levtWarning:
                    Debug.LogWarning(msg);
                    break;
                case Log levtLog:
                    Debug.Log(msg);
                    break;
            }
        }
    }
}
