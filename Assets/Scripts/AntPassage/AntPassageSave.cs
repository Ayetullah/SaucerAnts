using UnityEngine;

namespace SaucerAnts
{
    internal sealed class UnityAntPassageSave : IAntPassageSave
    {
        public string GetString(string key) => PlayerPrefs.GetString(key);
        public int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(key, fallback);
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }
}
