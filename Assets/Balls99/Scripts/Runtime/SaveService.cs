using System;
using System.Collections.Generic;
using UnityEngine;

namespace Balls99.Runtime
{
    [Serializable]
    public sealed class SaveData
    {
        public int best;
        public int stars;
        public string selectedSkin = "white";
        public List<string> ownedSkins = new List<string> { "white" };
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
        public bool tiltedView;
        public string dailyKey = "";
        public int dailyBest;
        public int perfectsTotal;
        /// <summary>Audio sync calibration in milliseconds (+ = taps land late).</summary>
        public int audioOffsetMs;
        public bool tutorialDone;
    }

    /// <summary>PlayerPrefs-backed JSON save. Writes are explicit so gameplay never pays for them mid-turn.</summary>
    public sealed class SaveService
    {
        const string Key = "balls99_save_v1";

        public SaveData Data { get; private set; }

        public event Action Changed;

        public SaveService() => Load();

        public void Load()
        {
            string json = PlayerPrefs.GetString(Key, null);
            Data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public bool TrySpendStars(int amount)
        {
            if (Data.stars < amount)
            {
                return false;
            }

            Data.stars -= amount;
            Save();
            return true;
        }

        public bool Owns(string skin) => Data.ownedSkins.Contains(skin);

        public static void DeleteAll() => PlayerPrefs.DeleteKey(Key);
    }
}
