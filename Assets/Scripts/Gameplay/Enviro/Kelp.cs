using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PolygonCollider2D))]
[RequireComponent(typeof(NetworkObject))]
public class Kelp : NetworkBehaviour
{
    [Header("Movement Modifier")]
    [SerializeField, Range(0.1f, 1f)] private float speedMultiplier = 0.7f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool randomAnimationOffset = true;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool mirrorSprite = false;

    private NetworkVariable<bool> isCut = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private static readonly int IsCutHash = Animator.StringToHash("IsCut");

    public float SpeedMultiplier => IsCut ? 1f : speedMultiplier;

    public bool IsCut => isCut.Value;

    public override void OnNetworkSpawn()
    {
        isCut.OnValueChanged += OnCutChanged;

        animator.SetBool(IsCutHash, IsCut);

        if (randomAnimationOffset && !IsCut)
        {
            animator.Play("Kelp1_Idle", 0, Random.Range(0f, 1f));
        }

        ApplySpriteMirror();
    }

    public override void OnNetworkDespawn()
    {
        isCut.OnValueChanged -= OnCutChanged;
    }

    public void Cut()
    {
        if (!IsServer || !IsSpawned || IsCut)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        isCut.Value = true;
    }

    private void OnValidate()
    {
        ApplySpriteMirror();
    }

    private void ApplySpriteMirror()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = mirrorSprite;
    }

    private void OnCutChanged(bool previous, bool current)
    {
        animator.SetBool(IsCutHash, current);
    }
}