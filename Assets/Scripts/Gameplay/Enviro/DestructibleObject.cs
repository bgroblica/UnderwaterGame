using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PolygonCollider2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(NetworkObject))]
public class DestructibleObject : NetworkBehaviour
{

    [Header("Visuals")]
    [SerializeField] private GameObject normalVisual;
    [SerializeField] private GameObject clearedVisual;

    private PolygonCollider2D clearCollider;
    private BoxCollider2D obstructCollider;

    private NetworkVariable<bool> isCleared = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool IsCleared => isCleared.Value;

    private void Awake()
    {
        clearCollider = GetComponent<PolygonCollider2D>();

        obstructCollider = GetComponent<BoxCollider2D>();
    }

    public override void OnNetworkSpawn()
    {
        isCleared.OnValueChanged += OnClearStateChanged;

        UpdateObjectState(isCleared.Value);
    }

    public override void OnNetworkDespawn()
    {
        isCleared.OnValueChanged -= OnClearStateChanged;
    }

    public void Clear()
    {
        if (!IsServer || !IsSpawned || IsCleared)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        isCleared.Value = true;
    }

    private void OnClearStateChanged(bool previous, bool current)
    {
        UpdateObjectState(current);
    }

    private void UpdateObjectState(bool clear)
    {
        clearCollider.enabled = !clear;
        obstructCollider.enabled = !clear;

        if (normalVisual != null)
            normalVisual.SetActive(!clear);

        if (clearedVisual != null)
            clearedVisual.SetActive(clear);
    }
}