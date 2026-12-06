<<<<<<< Updated upstream
using UnityEngine;

public class CustomerNPC : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
=======
using System;
using System.Collections.Generic;
using UnityEngine;

public enum CustomerState { Walking, Ordering, Leaving }

[RequireComponent(typeof(OrderBubbleUI))]
public class CustomerNPC : MonoBehaviour
{
    [Header("References (opsional, dicari otomatis)")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform bubbleAnchor;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 1.6f;
    [SerializeField, Min(30f)] private float turnSpeed = 360f;
    [SerializeField] private float headHeight = 1.9f;

    [Header("Ground (anti tenggelam)")]
    [Tooltip("Layer yang dianggap tanah. Collider trigger dan player diabaikan.")]
    [SerializeField] private LayerMask groundMask = ~0;
    [Tooltip("Tinggi titik awal raycast dari kaki NPC.")]
    [SerializeField, Min(0.2f)] private float groundCheckHeight = 1f;
    [Tooltip("Kaki masih tenggelam = naikkan. Kaki melayang = turunkan (boleh minus).")]
    [SerializeField] private float groundOffset = 0f;
    [Tooltip("Tambahan tinggi hanya saat NPC berhenti (Idle). Naikkan sampai kaki tidak tembus.")]
    [SerializeField] private float idleGroundOffset = 0f;
    [Tooltip("Hitung otomatis jarak kaki ke pivot dari bentuk model. Matikan kalau mau atur manual.")]
    [SerializeField] private bool autoFootCalibration = true;

    private Renderer[] bodyRenderers;
    [SerializeField, Min(1f)] private float groundSnapSpeed = 15f;

    [Header("Animator")]
    [SerializeField] private string walkingParameter = "IsWalking";

    private static readonly RaycastHit[] GroundHits = new RaycastHit[16];

    private readonly List<ItemData> order = new List<ItemData>();
    private OrderBubbleUI bubble;
    private Transform stopPoint, exitPoint;
    private float patience, remaining;
    private bool initialized, lastWalking, warnedNoGround;
    private int walkingHash;

    public CustomerState State { get; private set; } = CustomerState.Walking;
    public IReadOnlyList<ItemData> Order => order;
    public int TotalPrice { get; private set; }
    public bool CanBeServed => initialized && State == CustomerState.Ordering;

    // true = pesanan selesai, false = waktu habis. Dipanggil sekali saat NPC mulai pergi.
    public event Action<bool> Finished;

    private void Awake()
    {
        bubble = GetComponent<OrderBubbleUI>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        walkingHash = Animator.StringToHash(walkingParameter);

        if (bubbleAnchor == null)
        {
            var go = new GameObject("BubbleAnchor");
            bubbleAnchor = go.transform;
            bubbleAnchor.SetParent(transform, false);
            bubbleAnchor.localPosition = new Vector3(0f, headHeight, 0f);
        }

        // Collider trigger untuk deteksi tombol F (kalau belum ada).
        if (GetComponentInChildren<Collider>() == null)
        {
            var c = gameObject.AddComponent<CapsuleCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0f, 0.9f, 0f);
            c.height = 1.8f;
            c.radius = 0.35f;
        }
        if (animator == null)
            Debug.LogWarning("[CUSTOMER] " + name + ": tidak ada komponen Animator di model.", this);
        else if (animator.runtimeAnimatorController == null)
            Debug.LogWarning("[CUSTOMER] " + name + ": Animator belum diberi Controller.", this);
        else
        {
            bool found = false;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == walkingParameter && p.type == AnimatorControllerParameterType.Bool) found = true;
            if (!found)
                Debug.LogWarning("[CUSTOMER] " + name + ": parameter Bool '" + walkingParameter + "' tidak ada di Controller.", this);
        }

                var list = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer smr)
            {
                smr.updateWhenOffscreen = true; // supaya bounds akurat mengikuti pose animasi
                list.Add(r);
            }
            else if (r is MeshRenderer) list.Add(r);
        }
        bodyRenderers = list.ToArray();
    }

    public void Init(Transform stop, Transform exit, List<ItemData> items, float patienceSeconds)
    {
        stopPoint = stop;
        exitPoint = exit;
        patience = Mathf.Max(1f, patienceSeconds);
        remaining = patience;

        order.Clear();
        TotalPrice = 0;
        foreach (ItemData item in items)
        {
            if (item == null) continue;
            order.Add(item);
            TotalPrice += item.price;
        }

        if (stopPoint != null)
        {
            Vector3 dir = stopPoint.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        SnapToGround(true);

        State = CustomerState.Walking;
        SetWalking(true);
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;

        switch (State)
        {
            case CustomerState.Walking:
                if (stopPoint == null) { Destroy(gameObject); return; }
                if (WalkTo(stopPoint.position))
                {
                    State = CustomerState.Ordering;
                    SetWalking(false);
                    remaining = patience;
                    bubble.Show(bubbleAnchor, order);
                }
                break;

            case CustomerState.Ordering:
                transform.rotation = Quaternion.RotateTowards(transform.rotation, stopPoint.rotation, turnSpeed * Time.deltaTime);
                remaining -= Time.deltaTime;
                bubble.SetTimer(remaining / patience);
                if (remaining <= 0f) BeginLeaving(false);
                break;

            case CustomerState.Leaving:
                if (exitPoint == null || WalkTo(exitPoint.position)) Destroy(gameObject);
                break;
        }

        SnapToGround(false);
    }

    // Dipanggil CustomerManager setelah pesanan benar.
    public void CompleteOrder()
    {
        BeginLeaving(true);
    }

    private void BeginLeaving(bool served)
    {
        if (State == CustomerState.Leaving) return;
        State = CustomerState.Leaving;
        bubble.Hide();
        SetWalking(true);
        Finished?.Invoke(served);
    }

    // Jalan datar di bidang XZ. Tinggi diatur SnapToGround. True jika sudah sampai.
    private bool WalkTo(Vector3 target)
    {
        Vector3 pos = transform.position;
        target.y = pos.y;
        Vector3 to = target - pos;
        if (to.magnitude <= 0.02f) { transform.position = target; return true; }

        Quaternion look = Quaternion.LookRotation(to.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
        transform.position = Vector3.MoveTowards(pos, target, walkSpeed * Time.deltaTime);
        return false;
    }


    // Jarak dari pivot NPC ke titik terendah badan (kaki) pada pose saat ini.
    private float GetFootOffset()
    {
        if (bodyRenderers == null) return 0f;
        float min = float.MaxValue;
        foreach (Renderer r in bodyRenderers)
        {
            if (r == null || !r.enabled) continue;
            min = Mathf.Min(min, r.bounds.min.y);
        }
        return min == float.MaxValue ? 0f : transform.position.y - min;
    }
    // Tempelkan kaki NPC ke permukaan tanah di bawahnya.
    private void SnapToGround(bool instant)
    {
        Vector3 pos = transform.position;
        float up = instant ? groundCheckHeight + 2f : groundCheckHeight;
        int count = Physics.RaycastNonAlloc(pos + Vector3.up * up, Vector3.down, GroundHits,
            up + 4f, groundMask, QueryTriggerInteraction.Ignore);

        float best = float.MaxValue, groundY = 0f;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = GroundHits[i];
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
            if (hit.collider.GetComponentInParent<CustomerNPC>() != null) continue;
            if (hit.distance < best) { best = hit.distance; groundY = hit.point.y; found = true; }
        }

        if (!found)
        {
            if (!warnedNoGround)
            {
                warnedNoGround = true;
                Debug.LogWarning("[CUSTOMER] Tidak ada collider tanah di bawah " + name +
                    ". Pastikan jalan/trotoar punya Collider, atau cek Ground Mask.", this);
            }
            return;
        }

        float foot = autoFootCalibration ? GetFootOffset() : 0f;
        float target = groundY + foot + groundOffset + (State == CustomerState.Ordering ? idleGroundOffset : 0f);
        pos.y = instant ? target : Mathf.Lerp(pos.y, target, 1f - Mathf.Exp(-groundSnapSpeed * Time.deltaTime));
        transform.position = pos;
    }

    private void SetWalking(bool value)
    {
        if (animator == null || lastWalking == value) return;
        lastWalking = value;
        animator.SetBool(walkingHash, value);
    }
}
>>>>>>> Stashed changes
