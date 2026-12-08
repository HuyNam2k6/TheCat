using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Meta
{
    public sealed class OttershiSaveController : MonoBehaviour
    {
        [SerializeField] private string m_SlotName = OttershiSaveData.DefaultSlotName;
        [SerializeField] private bool m_LoadOnAwake = true;

        private OttershiSaveData m_SaveData;
        private bool m_HasLoadedProfile;
        private bool m_SuppressCurrencySave;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;
        private EventBinding<CurrencyChangedEvent> m_CurrencyChangedBinding;
        private EventBinding<OttySkinChangedEvent> m_SkinChangedBinding;
        private EventBinding<BoosterActivatedEvent> m_BoosterActivatedBinding;

        public OttershiSaveData SaveData
        {
            get
            {
                EnsureInitialized();
                return m_SaveData;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (m_SaveData != null)
            {
                return;
            }

            m_SaveData = new OttershiSaveData();
            m_HasLoadedProfile = m_LoadOnAwake && m_SaveData.Load(m_SlotName);

            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(HandleLevelEnded);
            m_CurrencyChangedBinding = new EventBinding<CurrencyChangedEvent>(HandleCurrencyChanged);
            m_SkinChangedBinding = new EventBinding<OttySkinChangedEvent>(_ => SyncShopAndSave());
            m_BoosterActivatedBinding = new EventBinding<BoosterActivatedEvent>(_ => SyncShopAndSave());
        }

        private void Start()
        {
            if (m_HasLoadedProfile && ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out BoosterShopAndRuntime shop))
            {
                m_SaveData.ApplyToShop(shop.Model);
                EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent(shop.Gold, shop.CrabCoins));
                EventBus<OttySkinChangedEvent>.Raise(new OttySkinChangedEvent(shop.SelectedSkin));
            }
        }

        private void OnEnable()
        {
            EnsureInitialized();
            ServiceLocator.Global.Register(m_SaveData, overwrite: true);
            ServiceLocator.Global.Register(this, overwrite: true);

            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
            EventBus<CurrencyChangedEvent>.Register(m_CurrencyChangedBinding);
            EventBus<OttySkinChangedEvent>.Register(m_SkinChangedBinding);
            EventBus<BoosterActivatedEvent>.Register(m_BoosterActivatedBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);
            EventBus<CurrencyChangedEvent>.Deregister(m_CurrencyChangedBinding);
            EventBus<OttySkinChangedEvent>.Deregister(m_SkinChangedBinding);
            EventBus<BoosterActivatedEvent>.Deregister(m_BoosterActivatedBinding);

            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<OttershiSaveData>();
                ServiceLocator.Global.Unregister<OttershiSaveController>();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SyncShopAndSave();
            }
        }

        private void OnApplicationQuit()
        {
            SyncShopAndSave();
        }

        public void SaveProfile()
        {
            SyncShopAndSave();
        }

        private void HandleLevelEnded(LevelEndedEvent evt)
        {
            m_SuppressCurrencySave = true;
            try
            {
                if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out BoosterShopAndRuntime shop))
                {
                    shop.ApplyLevelRewardOnce(evt);
                }

                m_SaveData.RecordLevelResult(evt);
                SyncShopAndSave();
            }
            finally
            {
                m_SuppressCurrencySave = false;
            }
        }

        private void HandleCurrencyChanged(CurrencyChangedEvent evt)
        {
            if (m_SuppressCurrencySave)
            {
                return;
            }

            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out BoosterShopAndRuntime shop))
            {
                m_SaveData.SyncFromShop(shop.Model);
            }
            else
            {
                m_SaveData.TotalGold = evt.Gold;
                m_SaveData.TotalCrabCoins = evt.CrabCoins;
            }

            m_SaveData.Save(m_SlotName);
        }

        private void SyncShopAndSave()
        {
            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out BoosterShopAndRuntime shop))
            {
                m_SaveData.SyncFromShop(shop.Model);
            }

            m_SaveData.Save(m_SlotName);
        }
    }
}
