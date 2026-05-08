using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EditorTabManager
{
    [Serializable]
    internal class TabEntry
    {
        public string typeName;
        public string title;
    }

    [Serializable]
    internal class TabManagerSettings
    {
        public List<TabEntry> tabOrder  = new List<TabEntry>();
        public int            columnCount = 1;

        private const string SavePath = "ProjectSettings/EditorTabManagerSettings.json";

        public static TabManagerSettings Load()
        {
            if (!File.Exists(SavePath))
                return new TabManagerSettings();
            try
            {
                string json = File.ReadAllText(SavePath);
                return JsonUtility.FromJson<TabManagerSettings>(json) ?? new TabManagerSettings();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EditorTabManager] Failed to load settings: {e.Message}");
                return new TabManagerSettings();
            }
        }

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(this, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EditorTabManager] Failed to save settings: {e.Message}");
            }
        }
    }
}
