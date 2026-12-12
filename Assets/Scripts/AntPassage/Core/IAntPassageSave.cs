namespace SaucerAnts
{
    internal interface IAntPassageSave
    {
        string GetString(string key);
        int GetInt(string key, int fallback = 0);
        bool HasKey(string key);
        void SetString(string key, string value);
        void SetInt(string key, int value);
        void DeleteKey(string key);
        void Save();
    }

}
