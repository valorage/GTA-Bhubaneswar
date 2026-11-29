using System;
using System.IO;
using UnityEngine;

public class DemoSaveManager : MonoBehaviour
{
    [Serializable]
    private class SaveData
    {
        public Vector3 position;
        public bool missionComplete;
    }

    private string SavePath => Path.Combine(Application.persistentDataPath, "demo-save.json");

    private void Start()
    {
        Load();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    public void Save()
    {
        MissionManager mission = GetComponent<MissionManager>();
        SaveData data = new SaveData
        {
            position = transform.position,
            missionComplete = mission != null && mission.Complete
        };
        File.WriteAllText(SavePath, JsonUtility.ToJson(data));
    }

    public void Load()
    {
        if (!File.Exists(SavePath)) return;
        SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        transform.position = data.position;
    }
}

