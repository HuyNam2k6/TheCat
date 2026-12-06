using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace He.Core.SaveLoad
{
    /// <summary>
    /// Contract for game systems or entities that participate in modular slot-based saving.
    /// </summary>
    public interface ISaveable
    {
        string SaveKey { get; }
        string CaptureStateJson();
        void RestoreStateJson(string stateJson);
    }

    [Serializable]
    public struct SaveEntry
    {
        public string key;
        public string payloadJson;
    }

    [Serializable]
    public sealed class SaveEnvelope
    {
        public int formatVersion = 1;
        public string savedAtUtc;
        public List<SaveEntry> entries = new();
    }

    /// <summary>
    /// Coordinates registered <see cref="ISaveable"/> systems and persists them into a versioned <see cref="SaveEnvelope"/>.
    /// Plain C# class so it can be registered into <c>ServiceLocator.Global</c> or tested cleanly outside scenes.
    /// </summary>
    public sealed class SaveLoadManager
    {
        private readonly IDataService m_DataService;
        private readonly Dictionary<string, ISaveable> m_Saveables = new(16);

        public IDataService DataService => m_DataService;
        public int RegisteredCount => m_Saveables.Count;

        public SaveLoadManager(IDataService dataService = null)
        {
            m_DataService = dataService ?? new FileDataService();
        }

        public void Register(ISaveable saveable)
        {
            if (saveable == null)
            {
                throw new ArgumentNullException(nameof(saveable));
            }

            if (string.IsNullOrWhiteSpace(saveable.SaveKey))
            {
                throw new ArgumentException("[SaveLoadManager] ISaveable.SaveKey cannot be null or empty.", nameof(saveable));
            }

            m_Saveables[saveable.SaveKey] = saveable;
        }

        public bool Unregister(ISaveable saveable)
        {
            return saveable != null && !string.IsNullOrEmpty(saveable.SaveKey) && m_Saveables.Remove(saveable.SaveKey);
        }

        public void SaveSlot(string slotName, bool overwrite = true)
        {
            SaveEnvelope envelope = BuildEnvelope();
            m_DataService.Save(slotName, envelope, overwrite);
        }

        public Awaitable SaveSlotAsync(string slotName, bool overwrite = true, CancellationToken cancellationToken = default)
        {
            SaveEnvelope envelope = BuildEnvelope();
            return m_DataService.SaveAsync(slotName, envelope, overwrite, cancellationToken);
        }

        public bool LoadSlot(string slotName)
        {
            if (!m_DataService.Exists(slotName))
            {
                return false;
            }

            SaveEnvelope envelope = m_DataService.Load<SaveEnvelope>(slotName);
            ApplyEnvelope(envelope);
            return true;
        }

        public async Awaitable<bool> LoadSlotAsync(string slotName, CancellationToken cancellationToken = default)
        {
            if (!m_DataService.Exists(slotName))
            {
                return false;
            }

            SaveEnvelope envelope = await m_DataService.LoadAsync<SaveEnvelope>(slotName, cancellationToken);
            ApplyEnvelope(envelope);
            return true;
        }

        public bool SlotExists(string slotName) => m_DataService.Exists(slotName);
        public void DeleteSlot(string slotName) => m_DataService.Delete(slotName);
        public IReadOnlyList<string> ListSlots() => m_DataService.ListSaves();

        private SaveEnvelope BuildEnvelope()
        {
            var envelope = new SaveEnvelope
            {
                formatVersion = 1,
                savedAtUtc = DateTime.UtcNow.ToString("O"),
                entries = new List<SaveEntry>(m_Saveables.Count)
            };

            foreach (KeyValuePair<string, ISaveable> kvp in m_Saveables)
            {
                envelope.entries.Add(new SaveEntry
                {
                    key = kvp.Key,
                    payloadJson = kvp.Value.CaptureStateJson() ?? string.Empty
                });
            }

            return envelope;
        }

        private void ApplyEnvelope(SaveEnvelope envelope)
        {
            if (envelope?.entries == null)
            {
                return;
            }

            for (int i = 0; i < envelope.entries.Count; i++)
            {
                SaveEntry entry = envelope.entries[i];
                if (m_Saveables.TryGetValue(entry.key, out ISaveable saveable))
                {
                    saveable.RestoreStateJson(entry.payloadJson);
                }
            }
        }
    }
}
