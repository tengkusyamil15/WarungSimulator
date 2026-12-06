using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[Serializable] public class IntEvent : UnityEvent<int> { }

public class CustomerManager : MonoBehaviour
{
    public static CustomerManager Instance { get; private set; }

    [Header("Titik (bisa dipindah di Scene)")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform stopPoint;
    [SerializeField] private Transform exitPoint;

    [Header("NPC")]
    [SerializeField] private CustomerNPC[] customerPrefabs;

    [Header("Pesanan")]
    [SerializeField] private List<ItemData> productPool = new List<ItemData>();
    [SerializeField] private CustomerLevelConfig levelConfig;
    [SerializeField, Min(0)] private int startLevel = 0;
    [SerializeField] private bool autoStart = true;

    [Header("Uang")]
    [Tooltip("Hubungkan ke MoneyManager (method public void dengan 1 parameter int).")]
    [SerializeField] private IntEvent onMoneyEarned;

    [Header("Pesan")]
    [Tooltip("Opsional. Kosong = pesan ditampilkan lewat OnGUI.")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2f;
    [SerializeField] private string wrongOrderMessage = "Barang yang dipesan salah";
    [SerializeField] private string emptyInventoryMessage = "Kamu belum membawa barang pesanan";
    [SerializeField] private string timeoutMessage = "Pelanggan pergi karena kelamaan menunggu";

    private readonly List<ItemData> validPool = new List<ItemData>();
    private CustomerNPC current;
    private Coroutine spawnRoutine, messageRoutine;
    private int levelIndex, finishedInLevel, lastPrefabIndex = -1;
    private string overlayText;
    private float overlayUntil;

    public int LevelIndex => levelIndex;
    public CustomerNPC CurrentCustomer => current;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[CUSTOMER] CustomerManager ganda.", this);
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        levelIndex = startLevel;
        if (autoStart) StartSpawning();
    }

    public void StartSpawning()
    {
        PrepareCustomerTemplates();
        if (!Validate()) return;
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    // Scene lama menyimpan model pelanggan langsung di MainScene, bukan sebagai prefab.
    // Gunakan model itu sebagai template jika array Customer Prefabs belum terisi.
    private void PrepareCustomerTemplates()
    {
        bool hasAssignedTemplate = false;
        if (customerPrefabs != null)
            foreach (CustomerNPC template in customerPrefabs)
                if (template != null) hasAssignedTemplate = true;

        if (!hasAssignedTemplate)
        {
            CustomerNPC[] sceneCustomers = FindObjectsByType<CustomerNPC>(
                FindObjectsInactive.Include);
            var templates = new List<CustomerNPC>();
            foreach (CustomerNPC customer in sceneCustomers)
                if (customer != null && customer.gameObject.scene == gameObject.scene)
                    templates.Add(customer);

            templates.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            customerPrefabs = templates.ToArray();
            if (templates.Count > 0)
                Debug.Log("[CUSTOMER] Menggunakan " + templates.Count +
                    " NPC di scene sebagai template spawn.", this);
        }

        if (customerPrefabs == null) return;
        foreach (CustomerNPC template in customerPrefabs)
            if (template != null && template.gameObject.scene == gameObject.scene)
                template.gameObject.SetActive(false);
    }

    public void StopSpawning()
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = null;
    }

    public void SetLevel(int index)
    {
        levelIndex = Mathf.Max(0, index);
        finishedInLevel = 0;
    }

    private bool Validate()
    {
        validPool.Clear();
        foreach (ItemData item in productPool)
            if (item != null && item.unlockedByDefault) validPool.Add(item);

        bool prefabsOk = customerPrefabs != null && customerPrefabs.Length > 0;
        if (prefabsOk)
            foreach (CustomerNPC p in customerPrefabs) if (p == null) prefabsOk = false;

        if (spawnPoint == null || stopPoint == null || exitPoint == null)
        { Debug.LogError("[CUSTOMER] Spawn/Stop/Exit Point belum diisi.", this); return false; }
        if (!prefabsOk)
        { Debug.LogError("[CUSTOMER] Customer Prefabs kosong atau ada elemen kosong.", this); return false; }
        if (validPool.Count == 0)
        { Debug.LogError("[CUSTOMER] Product Pool kosong.", this); return false; }
        if (levelConfig == null || levelConfig.Count == 0)
        { Debug.LogError("[CUSTOMER] Level Config belum diisi.", this); return false; }
        return true;
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(levelConfig.Get(levelIndex).spawnDelay);
            if (!SpawnCustomer()) yield break;
            yield return new WaitUntil(() => current == null);
        }
    }

    private bool SpawnCustomer()
    {
        CustomerLevelConfig.Level level = levelConfig.Get(levelIndex);
        if (level == null) return false;

        int index = UnityEngine.Random.Range(0, customerPrefabs.Length);
        if (customerPrefabs.Length > 1 && index == lastPrefabIndex)
            index = (index + 1) % customerPrefabs.Length;
        lastPrefabIndex = index;

        CustomerNPC npc = Instantiate(customerPrefabs[index], spawnPoint.position, spawnPoint.rotation);
        npc.gameObject.SetActive(true);
        npc.Init(stopPoint, exitPoint, GenerateOrder(level), level.patienceSeconds);
        npc.Finished += OnCustomerFinished;
        current = npc;
        return true;
    }

    private List<ItemData> GenerateOrder(CustomerLevelConfig.Level level)
    {
        int cap = InventoryManager.Instance != null ? InventoryManager.Instance.Capacity : 5;
        int max = Mathf.Clamp(level.maxItems, 1, Mathf.Min(5, cap));
        int min = Mathf.Clamp(level.minItems, 1, max);
        int count = UnityEngine.Random.Range(min, max + 1);

        // Hanya produk yang sudah terbuka.
        var available = new List<ItemData>();
        ProductUnlockManager unlock = ProductUnlockManager.Instance;
        foreach (ItemData item in validPool)
            if (unlock == null || unlock.IsUnlocked(item)) available.Add(item);
        if (available.Count == 0) available = validPool;

        var order = new List<ItemData>(count);
        for (int i = 0; i < count; i++)
            order.Add(available[UnityEngine.Random.Range(0, available.Count)]);
        return order;
    }

    // Dipanggil saat player menekan F pada NPC.
    public bool TryServe(CustomerNPC npc)
    {
        if (npc == null || !npc.CanBeServed) return false;

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
        {
            Debug.LogError("[CUSTOMER] InventoryManager belum tersedia.", this);
            return false;
        }

        if (inventory.Count == 0)
        {
            ShowMessage(emptyInventoryMessage);
            return false;
        }

        // Isi inventory harus persis sama dengan pesanan.
        if (inventory.Count != npc.Order.Count || !inventory.TryConsumeOrder(npc.Order))
        {
            ShowMessage(wrongOrderMessage);
            return false;
        }

        int total = npc.TotalPrice;
        if (onMoneyEarned != null) onMoneyEarned.Invoke(total);
        ShowMessage(string.Format("Pesanan benar! +Rp {0:N0}", total));
        npc.CompleteOrder();
        return true;
    }

    private void OnCustomerFinished(bool served)
    {
        if (!served) ShowMessage(timeoutMessage);

        finishedInLevel++;
        CustomerLevelConfig.Level level = levelConfig.Get(levelIndex);
        if (level != null && finishedInLevel >= level.customersToComplete && levelIndex < levelConfig.Count - 1)
        {
            levelIndex++;
            finishedInLevel = 0;
            Debug.Log("[CUSTOMER] Naik ke " + levelConfig.Get(levelIndex).levelName, this);
        }
    }

    public void ShowMessage(string message)
    {
        Debug.Log("[CUSTOMER] " + message, this);
        if (messageText != null)
        {
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(message));
        }
        else
        {
            overlayText = message;
            overlayUntil = Time.unscaledTime + messageDuration;
        }
    }

    private IEnumerator MessageRoutine(string message)
    {
        messageText.gameObject.SetActive(true);
        messageText.text = message;
        yield return new WaitForSecondsRealtime(messageDuration);
        messageText.text = "";
    }

    private void OnGUI()
    {
        if (messageText != null || string.IsNullOrEmpty(overlayText) || Time.unscaledTime > overlayUntil) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0f, Screen.height * 0.15f, Screen.width, 60f), overlayText, style);
    }

    private void OnDrawGizmos()
    {
        DrawPoint(spawnPoint, Color.green);
        DrawPoint(stopPoint, Color.yellow);
        DrawPoint(exitPoint, Color.red);
        if (stopPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(stopPoint.position, stopPoint.forward * 0.8f);
        }
    }

    private static void DrawPoint(Transform t, Color c)
    {
        if (t == null) return;
        Gizmos.color = c;
        Gizmos.DrawWireSphere(t.position, 0.25f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
