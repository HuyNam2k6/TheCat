using UnityEngine;

namespace He.Core.SaveLoad
{
    /// <summary>
    /// Fast, zero-dependency JSON serializer backed by <see cref="JsonUtility"/>.
    /// </summary>
    public sealed class JsonUtilitySerializer : ISerializer
    {
        private readonly bool m_PrettyPrint;

        public JsonUtilitySerializer(bool prettyPrint = true)
        {
            m_PrettyPrint = prettyPrint;
        }

        public string Serialize<T>(T obj)
        {
            return JsonUtility.ToJson(obj, m_PrettyPrint);
        }

        public T Deserialize<T>(string data)
        {
            return JsonUtility.FromJson<T>(data);
        }
    }
}
