using System;
using System.Globalization;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance { get; private set; }

    [Header("Uang")]
    [SerializeField, Min(0)] private int startingMoney = 0;

    [Header("UI (opsional)")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private string format = "Rp {0}";
    [Tooltip("Angka naik/turun bertahap di UI, bukan langsung loncat.")]
    [SerializeField] private bool animateCounter = true;
    [SerializeField, Min(1f)] private float counterSpeed = 4f;

    [Header("Simpan Data")]
    [SerializeField] private bool saveProgress = false;
    [SerializeField] private string saveKey = "WarungSimulator_Money";

    private static readonly CultureInfo Indo = new CultureInfo("id-ID");

    private float displayedMoney;

    public int Money { get; private set; }

    // Dipanggil setiap uang berubah: (uang sekarang, perubahan).
    public event Action<int, int> OnMoneyChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[MONEY] MoneyManager ganda.", this);
            enabled = false;
            return;
        }
        Instance = this;

        Money = saveProgress ? PlayerPrefs.GetInt(saveKey, startingMoney) : startingMoney;
        displayedMoney = Money;
        RefreshText(Money);
    }

    private void Update()
    {
        if (!animateCounter || moneyText == null) return;
        if (Mathf.Approximately(displayedMoney, Money)) return;

        displayedMoney = Mathf.Lerp(displayedMoney, Money, Time.unscaledDeltaTime * counterSpeed);
        if (Mathf.Abs(displayedMoney - Money) < 1f) displayedMoney = Money;
        RefreshText(Mathf.RoundToInt(displayedMoney));
    }

    // Public void + 1 parameter int, jadi muncul di UnityEvent (Dynamic int).
    public void AddMoney(int amount)
    {
        if (amount <= 0) return;
        Money += amount;
        Changed(amount);
    }

    public bool CanAfford(int amount) => amount <= Money;

    // Untuk belanja stok / upgrade nanti. False jika uang tidak cukup.
    public bool TrySpend(int amount)
    {
        if (amount <= 0 || amount > Money) return false;
        Money -= amount;
        Changed(-amount);
        return true;
    }

    public void SetMoney(int amount)
    {
        amount = Mathf.Max(0, amount);
        int delta = amount - Money;
        Money = amount;
        Changed(delta);
    }

    [ContextMenu("Reset Uang")]
    public void ResetMoney()
    {
        SetMoney(startingMoney);
    }

    private void Changed(int delta)
    {
        if (saveProgress)
        {
            PlayerPrefs.SetInt(saveKey, Money);
            PlayerPrefs.Save();
        }
        if (!animateCounter) { displayedMoney = Money; RefreshText(Money); }
        Debug.Log("[MONEY] " + (delta >= 0 ? "+" : "") + delta + " => " + Money, this);
        OnMoneyChanged?.Invoke(Money, delta);
    }

    private void RefreshText(int value)
    {
        if (moneyText == null) return;
        moneyText.text = string.Format(format, value.ToString("N0", Indo));
    }

    private void OnValidate()
    {
        if (moneyText != null && !Application.isPlaying)
            moneyText.text = string.Format(format, startingMoney.ToString("N0", Indo));
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}