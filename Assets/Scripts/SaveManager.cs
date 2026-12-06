using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class SaveManager
{
    public static string directory = "/data/";
    public static string fileName = "data.sav";
    public static SaveData saveData;

    public static void Save() {
        string dir = Application.persistentDataPath + directory;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        string json = JsonUtility.ToJson(saveData);
        // Write to a temp file first, then swap it in, so the app being killed mid-write
        // can't leave a half-written (unreadable) save behind.
        string fullPath = dir + fileName;
        string tempPath = fullPath + ".tmp";
        File.WriteAllText(tempPath, json);
        if (File.Exists(fullPath)) File.Replace(tempPath, fullPath, null);
        else File.Move(tempPath, fullPath);
    }

    public static void Load() {

        string fullPath = Application.persistentDataPath + directory + fileName;
        SaveData save = null;
        if(File.Exists(fullPath)) {
            try {
                string json  = File.ReadAllText(fullPath);
                save = JsonUtility.FromJson<SaveData>(json);
            } catch (System.Exception e) {
                // A corrupt file used to throw here and stop the whole game from starting.
                // Keep a copy for recovery and start from a fresh save.
                Debug.LogError("Save file could not be read, starting a new one: " + e.Message);
                try { File.Copy(fullPath, fullPath + ".corrupt", true); } catch { }
            }
        }
        if (save == null) save = new SaveData();
        if (save.ownedItems == null) save.ownedItems = new SaveData().ownedItems;
        if (save.level < 1) save.level = 1;
        saveData = save;

    }

}

public class SaveData {
    public int deck;
    public int trucks;
    public int wheels;
    public int graphic;
    public List<int> ownedItems;
    
    public int coins;
    public int totalWealth;
    public int longestDistance;
    public int totalDistance;
    public int highScore;
    public int level;
    public int levelScore;
    public int totalScore;
    public int tricksDone;
    public bool newLevel;
    public double timePlayed; // seconds the sun has been moving (menu + game, not paused)

    public SaveData() {
        deck = 0;
        trucks = 1;
        wheels = 2;
        graphic = 3;
        ownedItems = new List<int>
        {
            0,
            1,
            2,
            3
        };

        coins = 0;
        totalWealth = 0;
        longestDistance = 0;
        totalDistance = 0;
        highScore = 0;
        level = 1;
        levelScore = 0;
        totalScore = 0;
        tricksDone = 0;
        newLevel = false;
  
    }

}
