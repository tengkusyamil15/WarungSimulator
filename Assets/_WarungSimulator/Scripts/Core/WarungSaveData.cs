using UnityEngine;

/// <summary>
/// Helper penyimpanan data dasar Warung Simulator berbasis PlayerPrefs.
/// Menyimpan nama warung dan memeriksa keberadaan data permainan tersimpan.
/// </summary>
public static class WarungSaveData
{
    public const string KeyHasSave = "WarungSimulator_HasSave";
    public const string KeyWarungName = "WarungSimulator_WarungName";
    public const string KeyMoney = "WarungSimulator_Money";

    public static bool HasSaveData()
    {
        return PlayerPrefs.GetInt(KeyHasSave, 0) == 1 || PlayerPrefs.HasKey(KeyMoney);
    }

    public static string GetWarungName(string defaultName = "Warung Saya")
    {
        string saved = PlayerPrefs.GetString(KeyWarungName, string.Empty);
        return string.IsNullOrWhiteSpace(saved) ? defaultName : saved;
    }

    public static int GetSavedMoney(int defaultMoney = 0)
    {
        return PlayerPrefs.GetInt(KeyMoney, defaultMoney);
    }

    public static void StartNewGame(string warungName)
    {
        if (string.IsNullOrWhiteSpace(warungName))
            return;

        PlayerPrefs.DeleteKey(KeyMoney);
        PlayerPrefs.SetInt(KeyHasSave, 0);
        PlayerPrefs.SetString(KeyWarungName, warungName.Trim());
        PlayerPrefs.Save();
    }
}
