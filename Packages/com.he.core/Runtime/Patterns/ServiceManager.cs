using System;
using System.Collections.Generic;
using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Pure C# type-indexed service container with zero-reflection lookups on the hot path.
    /// </summary>
    public sealed class ServiceManager
    {
        private readonly Dictionary<Type, object> m_Services = new(16);

        public IEnumerable<object> RegisteredServices => m_Services.Values;
        public int Count => m_Services.Count;

        public bool TryGet<T>(out T service) where T : class
        {
            if (m_Services.TryGetValue(typeof(T), out object obj) && obj is T typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public T Get<T>() where T : class
        {
            if (TryGet(out T service))
            {
                return service;
            }

            throw new InvalidOperationException($"[ServiceManager] Service of type {typeof(T).FullName} is not registered.");
        }

        public ServiceManager Register<T>(T service, bool overwrite = false) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Type type = typeof(T);
            if (!overwrite && m_Services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceManager] Service of type {type.Name} is already registered. Pass overwrite=true to replace it.");
                return this;
            }

            m_Services[type] = service;
            return this;
        }

        public ServiceManager Register(Type type, object service, bool overwrite = false)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            if (!type.IsInstanceOfType(service))
            {
                throw new ArgumentException($"[ServiceManager] Service instance of type {service.GetType().Name} does not implement {type.Name}.", nameof(service));
            }

            if (!overwrite && m_Services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceManager] Service of type {type.Name} is already registered. Pass overwrite=true to replace it.");
                return this;
            }

            m_Services[type] = service;
            return this;
        }

        public bool Unregister<T>() where T : class
        {
            return m_Services.Remove(typeof(T));
        }

        public bool Unregister(Type type)
        {
            return type != null && m_Services.Remove(type);
        }

        public bool Contains<T>() where T : class
        {
            return m_Services.ContainsKey(typeof(T));
        }

        public void Clear()
        {
            m_Services.Clear();
        }
    }
}
