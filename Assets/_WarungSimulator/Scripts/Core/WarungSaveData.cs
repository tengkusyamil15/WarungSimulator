using System;
using System.Collections.Generic;
using UnityEngine;

public static class WarungSaveData
{
    private const string SaveKey = "WarungSave_v1";

    // Uang awal saat Buka Warung baru (ubah sesuai gamemu)
    public const int StartingMoney = 0;

    [Serializable]
    private class Data
    {
        public string warungName = "";
        public int money;
        public List<string> keys = new List<string>();
        public List<int> values = new List<int>();
    }

    private static Data cache;

    private static Data Load()
    {
        if (cache != null) return cache;

        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return null;

        try { cache = JsonUtility.FromJson<Data>(json); }
        catch (Exception) { cache = null; }

        return cache;
    }

    private static void Write(Data d)
    {
        cache = d;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(d));
        PlayerPrefs.Save();
    }

    public static bool HasSaveData()
    {
        Data d = Load();
        return d != null && !string.IsNullOrWhiteSpace(d.warungName);
    }

    // Game baru: otomatis menimpa save lama
    public static void StartNewGame(string warungName)
    {
        Data d = new Data
        {
            warungName = warungName.Trim(),
            money = StartingMoney
        };
        Write(d);
    }

    public static string GetWarungName()
    {
        Data d = Load();
        return d != null ? d.warungName : "";
    }

    public static int GetSavedMoney()
    {
        Data d = Load();
        return d != null ? d.money : StartingMoney;
    }

    public static void SaveMoney(int money)
    {
        Data d = Load();
        if (d == null) return;
        d.money = money;
        Write(d);
    }

    // Untuk progres lain (produk terbuka, hari ke-, dll)
    public static void SetInt(string key, int value)
    {
        Data d = Load();
        if (d == null) return;

        int i = d.keys.IndexOf(key);
        if (i >= 0) d.values[i] = value;
        else { d.keys.Add(key); d.values.Add(value); }
        Write(d);
    }

    public static int GetInt(string key, int defaultValue = 0)
    {
        Data d = Load();
        if (d == null) return defaultValue;

        int i = d.keys.IndexOf(key);
        return i >= 0 ? d.values[i] : defaultValue;
    }

    public static void DeleteSave()
    {
        cache = null;
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
}