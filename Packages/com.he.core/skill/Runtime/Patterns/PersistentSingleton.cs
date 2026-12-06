using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Cross-scene generic Singleton that survives scene loads via <see cref="Object.DontDestroyOnLoad"/>.
    /// First instance wins; subsequent duplicates are destroyed immediately.
    /// </summary>
    public class PersistentSingleton<T> : MonoBehaviour where T : Component
    {
        [Tooltip("Automatically detaches from parent Transform in Awake so DontDestroyOnLoad always succeeds.")]
        [SerializeField] private bool autoUnparentOnAwake = true;

        protected static T instance;
        private static bool s_SubscribedToReset;

        public static bool HasInstance => instance != null;

        public static T TryGetInstance() => HasInstance ? instance : null;

        public static T Instance
        {
            get
            {
                EnsureResetHook();

                if (instance == null)
                {
                    instance = FindFirstObjectByType<T>();
                    if (instance == null)
                    {
                        if (CoreLifecycle.IsQuitting)
                        {
                            return null;
                        }

                        var go = new GameObject($"{typeof(T).Name} (Persistent Auto-Generated)");
                        instance = go.AddComponent<T>();
                    }
                }

                return instance;
            }
        }

        protected virtual void Awake()
        {
            EnsureResetHook();
            InitializeSingleton();
        }

        protected virtual void InitializeSingleton()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (autoUnparentOnAwake && transform.parent != null)
            {
                transform.SetParent(null);
            }

            if (instance == null)
            {
                instance = this as T;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        protected virtual void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static void EnsureResetHook()
        {
            if (s_SubscribedToReset)
            {
                return;
            }

            CoreLifecycle.OnSubsystemReset += ResetStaticState;
            s_SubscribedToReset = true;
        }

        private static void ResetStaticState()
        {
            instance = null;
        }
    }
}
