using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace He.Core.Patterns
{
    /// <summary>
    /// Hierarchical Service Locator supporting Global, Scene, and GameObject scopes.
    /// Queries automatically cascade from GameObject -> Scene -> Global.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ServiceLocator : MonoBehaviour
    {
        private const string GlobalContainerName = "ServiceLocator [Global]";

        private static ServiceLocator s_Global;
        private static readonly Dictionary<Scene, ServiceLocator> s_SceneContainers = new(8);
        private static readonly List<GameObject> s_RootObjectsBuffer = new(64);
        private static bool s_Initialized;

        private readonly ServiceManager m_Services = new();
        private bool m_IsGlobal;
        private bool m_IsSceneContainer;

        public static bool HasGlobal => s_Global != null;

        public static ServiceLocator Global
        {
            get
            {
                EnsureLifecycleHooks();

                if (s_Global != null)
                {
                    return s_Global;
                }

                if (CoreLifecycle.IsQuitting)
                {
                    return null;
                }

                if (FindFirstObjectByType<ServiceLocatorGlobalBootstrapper>() is { } bootstrapper)
                {
                    bootstrapper.BootstrapOnDemand();
                    return s_Global;
                }

                var container = new GameObject(GlobalContainerName, typeof(ServiceLocator));
                container.AddComponent<ServiceLocatorGlobalBootstrapper>().BootstrapOnDemand();
                return s_Global;
            }
        }

        internal void ConfigureAsGlobal(bool dontDestroyOnLoad)
        {
            EnsureLifecycleHooks();

            if (s_Global == this)
            {
                return;
            }

            if (s_Global != null && s_Global != this)
            {
                Debug.LogWarning("[ServiceLocator] Duplicate Global ServiceLocator detected; destroying extra instance.", this);
                Destroy(gameObject);
                return;
            }

            s_Global = this;
            m_IsGlobal = true;
            if (dontDestroyOnLoad)
            {
                if (transform.parent != null)
                {
                    transform.SetParent(null);
                }

                DontDestroyOnLoad(gameObject);
            }
        }

        internal void ConfigureForScene()
        {
            EnsureLifecycleHooks();

            Scene scene = gameObject.scene;
            if (s_SceneContainers.TryGetValue(scene, out ServiceLocator existing) && existing != null && existing != this)
            {
                Debug.LogWarning($"[ServiceLocator] Scene '{scene.name}' already has a ServiceLocator.", this);
                return;
            }

            s_SceneContainers[scene] = this;
            m_IsSceneContainer = true;
        }

        /// <summary>
        /// Returns the closest <see cref="ServiceLocator"/> in the hierarchy of <paramref name="mb"/>,
        /// falling back to the Scene locator and then the Global locator.
        /// </summary>
        public static ServiceLocator For(MonoBehaviour mb)
        {
            EnsureLifecycleHooks();

            if (mb == null)
            {
                return Global;
            }

            ServiceLocator local = mb.GetComponentInParent<ServiceLocator>();
            return local != null ? local : ForSceneOf(mb);
        }

        /// <summary>
        /// Returns the Scene-scoped <see cref="ServiceLocator"/> for the scene containing <paramref name="mb"/>,
        /// falling back to <see cref="Global"/> if none exists in that scene.
        /// </summary>
        public static ServiceLocator ForSceneOf(MonoBehaviour mb)
        {
            EnsureLifecycleHooks();

            if (mb == null)
            {
                return Global;
            }

            Scene scene = mb.gameObject.scene;
            if (s_SceneContainers.TryGetValue(scene, out ServiceLocator container) && container != null)
            {
                return container;
            }

            if (scene.IsValid() && scene.isLoaded)
            {
                s_RootObjectsBuffer.Clear();
                scene.GetRootGameObjects(s_RootObjectsBuffer);
                for (int i = 0; i < s_RootObjectsBuffer.Count; i++)
                {
                    if (s_RootObjectsBuffer[i].TryGetComponent(out ServiceLocatorSceneBootstrapper bootstrapper))
                    {
                        bootstrapper.BootstrapOnDemand();
                        if (s_SceneContainers.TryGetValue(scene, out ServiceLocator bootstrapped) && bootstrapped != null)
                        {
                            return bootstrapped;
                        }
                    }
                }
            }

            return Global;
        }

        public ServiceLocator Register<T>(T service, bool overwrite = false) where T : class
        {
            m_Services.Register(service, overwrite);
            return this;
        }

        public ServiceLocator Register(Type type, object service, bool overwrite = false)
        {
            m_Services.Register(type, service, overwrite);
            return this;
        }

        public bool Unregister<T>() where T : class => m_Services.Unregister<T>();

        public bool TryGet<T>(out T service) where T : class
        {
            if (m_Services.TryGet(out service))
            {
                return true;
            }

            if (TryGetNextInHierarchy(out ServiceLocator parent))
            {
                return parent.TryGet(out service);
            }

            service = null;
            return false;
        }

        public ServiceLocator Get<T>(out T service) where T : class
        {
            if (TryGet(out service))
            {
                return this;
            }

            throw new InvalidOperationException($"[ServiceLocator] Service of type {typeof(T).FullName} could not be resolved from scope '{name}'.");
        }

        public T Get<T>() where T : class
        {
            Get(out T service);
            return service;
        }

        private bool TryGetNextInHierarchy(out ServiceLocator container)
        {
            if (m_IsGlobal || this == s_Global)
            {
                container = null;
                return false;
            }

            if (!m_IsSceneContainer && transform.parent != null)
            {
                ServiceLocator parentLocator = transform.parent.GetComponentInParent<ServiceLocator>();
                if (parentLocator != null)
                {
                    container = parentLocator;
                    return true;
                }
            }

            if (!m_IsSceneContainer && s_SceneContainers.TryGetValue(gameObject.scene, out ServiceLocator sceneLocator) &&
                sceneLocator != null && sceneLocator != this)
            {
                container = sceneLocator;
                return true;
            }

            if (s_Global != null && s_Global != this)
            {
                container = s_Global;
                return true;
            }

            container = null;
            return false;
        }

        private void OnDestroy()
        {
            if (this == s_Global)
            {
                s_Global = null;
            }
            else if (s_SceneContainers.TryGetValue(gameObject.scene, out ServiceLocator existing) && existing == this)
            {
                s_SceneContainers.Remove(gameObject.scene);
            }

            m_Services.Clear();
        }

        private static void EnsureLifecycleHooks()
        {
            if (s_Initialized)
            {
                return;
            }

            CoreLifecycle.OnSubsystemReset += ResetStaticState;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            s_Initialized = true;
        }

        private static void HandleSceneUnloaded(Scene scene)
        {
            s_SceneContainers.Remove(scene);
        }

        private static void ResetStaticState()
        {
            s_Global = null;
            s_SceneContainers.Clear();
            s_RootObjectsBuffer.Clear();
        }
    }
}
