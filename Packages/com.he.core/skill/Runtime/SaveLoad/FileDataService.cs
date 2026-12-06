using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace He.Core.SaveLoad
{
    /// <summary>
    /// File-system <see cref="IDataService"/> featuring atomic writes (temp file + replace) to prevent save corruption,
    /// strict slot-name sanitization against path traversal, optional XOR+Base64 obfuscation, and off-thread Unity 6 async I/O.
    /// </summary>
    public sealed class FileDataService : IDataService
    {
        private readonly ISerializer m_Serializer;
        private readonly string m_DataDirectory;
        private readonly string m_FileExtension;
        private readonly string m_ObfuscationKey;

        public string DataDirectory => m_DataDirectory;

        public FileDataService(
            ISerializer serializer = null,
            string baseDirectory = null,
            string subFolder = "Saves",
            string fileExtension = ".json",
            string obfuscationKey = null)
        {
            m_Serializer = serializer ?? new JsonUtilitySerializer(prettyPrint: string.IsNullOrEmpty(obfuscationKey));
            string root = string.IsNullOrWhiteSpace(baseDirectory) ? Application.persistentDataPath : baseDirectory;
            m_DataDirectory = string.IsNullOrWhiteSpace(subFolder) ? root : Path.Combine(root, subFolder);
            m_FileExtension = string.IsNullOrWhiteSpace(fileExtension)
                ? ".json"
                : (fileExtension.StartsWith(".") ? fileExtension : "." + fileExtension);
            m_ObfuscationKey = obfuscationKey;
        }

        public void Save<T>(string slotName, T data, bool overwrite = true)
        {
            string filePath = GetPathToFile(slotName);
            if (!overwrite && File.Exists(filePath))
            {
                throw new IOException($"[FileDataService] Save slot '{slotName}' already exists and overwrite is false.");
            }

            string serialized = m_Serializer.Serialize(data);
            string payload = EncodeIfNeeded(serialized);
            WriteAtomically(filePath, payload);
        }

        public async Awaitable SaveAsync<T>(string slotName, T data, bool overwrite = true, CancellationToken cancellationToken = default)
        {
            string filePath = GetPathToFile(slotName);
            string serialized = m_Serializer.Serialize(data);

            await Awaitable.BackgroundThreadAsync();
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!overwrite && File.Exists(filePath))
                {
                    throw new IOException($"[FileDataService] Save slot '{slotName}' already exists and overwrite is false.");
                }

                string payload = EncodeIfNeeded(serialized);
                WriteAtomically(filePath, payload);
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }
        }

        public T Load<T>(string slotName)
        {
            string filePath = GetPathToFile(slotName);
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"[FileDataService] No save file found for slot '{slotName}'.", filePath);
            }

            string raw = File.ReadAllText(filePath, Encoding.UTF8);
            string decoded = DecodeIfNeeded(raw);
            return m_Serializer.Deserialize<T>(decoded);
        }

        public async Awaitable<T> LoadAsync<T>(string slotName, CancellationToken cancellationToken = default)
        {
            string filePath = GetPathToFile(slotName);
            string decoded;

            await Awaitable.BackgroundThreadAsync();
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException($"[FileDataService] No save file found for slot '{slotName}'.", filePath);
                }

                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                decoded = DecodeIfNeeded(raw);
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }

            return m_Serializer.Deserialize<T>(decoded);
        }

        public bool Exists(string slotName)
        {
            string filePath = GetPathToFile(slotName);
            return File.Exists(filePath);
        }

        public void Delete(string slotName)
        {
            string filePath = GetPathToFile(slotName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        public void DeleteAll()
        {
            if (!Directory.Exists(m_DataDirectory))
            {
                return;
            }

            string[] files = Directory.GetFiles(m_DataDirectory, "*" + m_FileExtension);
            for (int i = 0; i < files.Length; i++)
            {
                File.Delete(files[i]);
            }
        }

        public IReadOnlyList<string> ListSaves()
        {
            var results = new List<string>();
            if (!Directory.Exists(m_DataDirectory))
            {
                return results;
            }

            string[] files = Directory.GetFiles(m_DataDirectory, "*" + m_FileExtension);
            for (int i = 0; i < files.Length; i++)
            {
                results.Add(Path.GetFileNameWithoutExtension(files[i]));
            }

            results.Sort(StringComparer.Ordinal);
            return results;
        }

        private string GetPathToFile(string slotName)
        {
            if (string.IsNullOrWhiteSpace(slotName))
            {
                throw new ArgumentException("[FileDataService] Save slot name cannot be null or empty.", nameof(slotName));
            }

            string sanitized = SanitizeSlotName(slotName);
            return Path.Combine(m_DataDirectory, sanitized + m_FileExtension);
        }

        private static string SanitizeSlotName(string slotName)
        {
            string trimmed = slotName.Trim();
            char[] invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(trimmed.Length);

            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                bool isDotDot = c == '.' &&
                                ((i + 1 < trimmed.Length && trimmed[i + 1] == '.') ||
                                 (i > 0 && trimmed[i - 1] == '.'));
                bool isInvalid = isDotDot;
                if (!isInvalid)
                {
                    for (int j = 0; j < invalidChars.Length; j++)
                    {
                        if (c == invalidChars[j])
                        {
                            isInvalid = true;
                            break;
                        }
                    }
                }

                if (!isInvalid && c != '/' && c != '\\')
                {
                    sb.Append(c);
                }
            }

            string result = sb.ToString().TrimStart('.');
            if (string.IsNullOrWhiteSpace(result))
            {
                throw new ArgumentException($"[FileDataService] Slot name '{slotName}' contains no valid filename characters.", nameof(slotName));
            }

            return result;
        }

        private void WriteAtomically(string targetPath, string content)
        {
            Directory.CreateDirectory(m_DataDirectory);
            string tempPath = targetPath + ".tmp";
            File.WriteAllText(tempPath, content, Encoding.UTF8);

            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            File.Move(tempPath, targetPath);
        }

        private string EncodeIfNeeded(string plainText)
        {
            if (string.IsNullOrEmpty(m_ObfuscationKey))
            {
                return plainText;
            }

            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] keyBytes = Encoding.UTF8.GetBytes(m_ObfuscationKey);
            for (int i = 0; i < plainBytes.Length; i++)
            {
                plainBytes[i] ^= keyBytes[i % keyBytes.Length];
            }

            return Convert.ToBase64String(plainBytes);
        }

        private string DecodeIfNeeded(string storedText)
        {
            if (string.IsNullOrEmpty(m_ObfuscationKey))
            {
                return storedText;
            }

            byte[] obfuscatedBytes = Convert.FromBase64String(storedText);
            byte[] keyBytes = Encoding.UTF8.GetBytes(m_ObfuscationKey);
            for (int i = 0; i < obfuscatedBytes.Length; i++)
            {
                obfuscatedBytes[i] ^= keyBytes[i % keyBytes.Length];
            }

            return Encoding.UTF8.GetString(obfuscatedBytes);
        }
    }
}
