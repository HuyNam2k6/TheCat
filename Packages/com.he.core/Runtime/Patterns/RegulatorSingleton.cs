using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Persistent Singleton using a "newest wins" policy.
    /// When a newer instance initializes, any older surviving instances of the same type are destroyed.
    /// Useful for scene-overridable managers or test rigs.
    /// </summary>
    public class RegulatorSingleton<T> : MonoBehaviour where T : Component
    {
        protected static T instance;
        private static bool s_SubscribedToReset;
        private static long s_InitSequence;

        public long InitializationOrder { get; private set; }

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

                        var go = new GameObject($"{typeof(T).Name} (Regulator Auto-Generated)");
                        go.hideFlags = HideFlags.HideAndDontSave;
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

            InitializationOrder = ++s_InitSequence;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);

            T[] existingInstances = FindObjectsByType<T>(FindObjectsSortMode.None);
            for (int i = 0; i < existingInstances.Length; i++)
            {
                if (existingInstances[i] is RegulatorSingleton<T> older &&
                    older != this &&
                    older.InitializationOrder < InitializationOrder)
                {
                    Destroy(older.gameObject);
                }
            }

            instance = this as T;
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
            s_InitSequence = 0;
        }
    }
}
