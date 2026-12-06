using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Base bootstrapper for configuring a <see cref="ServiceLocator"/> before other scripts execute.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ServiceLocator))]
    [DefaultExecutionOrder(-101)]
    public abstract class ServiceLocatorBootstrapper : MonoBehaviour
    {
        private ServiceLocator m_Container;
        private bool m_HasBeenBootstrapped;

        internal ServiceLocator Container => m_Container != null ? m_Container : (m_Container = GetComponent<ServiceLocator>());

        private void Awake()
        {
            BootstrapOnDemand();
        }

        public void BootstrapOnDemand()
        {
            if (m_HasBeenBootstrapped)
            {
                return;
            }

            m_HasBeenBootstrapped = true;
            Bootstrap();
        }

        protected abstract void Bootstrap();
    }
}
