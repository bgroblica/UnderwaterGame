using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PolygonCollider2D))]
[RequireComponent(typeof(NetworkObject))]
public class Kelp : NetworkBehaviour
{
    [Header("Movement Modifier")]
    [SerializeField, Range(0.1f, 1f)]
    private float speedMultiplier = 0.7f;

    [Header("Visuals")]
    [SerializeField] private GameObject normalVisual;
    [SerializeField] private GameObject cutVisual;

    private PolygonCollider2D kelpCollider;

    private NetworkVariable<bool> isCut = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public float SpeedMultiplier => speedMultiplier;

    public bool IsCut => isCut.Value;

    private void Awake()
    {
        kelpCollider = GetComponent<PolygonCollider2D>();
    }

    public override void OnNetworkSpawn()
    {
        isCut.OnValueChanged += OnCutStateChanged;

        UpdateKelpState(isCut.Value);
    }

    public override void OnNetworkDespawn()
    {
        isCut.OnValueChanged -= OnCutStateChanged;
    }

    public void Cut()
    {
        if (!IsServer || !IsSpawned || IsCut)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        isCut.Value = true;
    }

    private void OnCutStateChanged(bool previous, bool current)
    {
        UpdateKelpState(current);
    }

    private void UpdateKelpState(bool cut)
    {
        kelpCollider.enabled = !cut;

        normalVisual.SetActive(!cut);
        cutVisual.SetActive(cut);
    }
}