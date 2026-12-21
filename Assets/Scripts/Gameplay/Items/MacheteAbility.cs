using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MacheteAbility : ItemAbility
{
    [Header("Slashing & Layers")]
    [SerializeField] private Animator animator;
    [SerializeField] private PolygonCollider2D slashingArea;
    [SerializeField] private LayerMask kelpLayer;
    [SerializeField] private LayerMask obstructionLayer;
    [SerializeField] private LayerMask fishLayer;

    private static readonly int SlashHash = Animator.StringToHash("Slash");

    private readonly List<Collider2D> hitResults = new List<Collider2D>();

    private readonly HashSet<FishAi> hitFish = new HashSet<FishAi>();

    public override void Use()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (slashingArea == null || !slashingArea.enabled)
            return;

        PlaySlashRpc();

        Physics2D.SyncTransforms();

        ContactFilter2D filter = new ContactFilter2D();

        filter.SetLayerMask(kelpLayer | obstructionLayer | fishLayer);

        filter.useTriggers = true;

        hitResults.Clear();
        hitFish.Clear();

        slashingArea.Overlap(filter, hitResults);

        foreach (Collider2D hit in hitResults)
        {
            int hitLayer = hit.gameObject.layer;

            if (IsInLayerMask(hitLayer, kelpLayer))
            {
                CutKelp(hit);
            }

            if (IsInLayerMask(hitLayer, obstructionLayer))
            {
                ClearObject(hit);
            }

            if (IsInLayerMask(hitLayer, fishLayer))
            {
                ScareFish(hit);
            }
        }
    }

    private bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

    private void CutKelp(Collider2D hit)
    {
        Kelp kelp = hit.GetComponentInParent<Kelp>();

        if (kelp == null || !kelp.IsSpawned || kelp.IsCut)
            return;

        kelp.Cut();
    }

    private void ClearObject(Collider2D hit)
    {
        DestructibleObject des =
            hit.GetComponentInParent<DestructibleObject>();

        if (des == null || !des.IsSpawned || des.IsCleared)
            return;

        des.Clear();
    }

    private void ScareFish(Collider2D hit)
    {
        FishAi fish = hit.GetComponentInParent<FishAi>();

        if (fish == null || !fish.IsSpawned)
            return;

        if (!hitFish.Add(fish))
            return;

        fish.Scare(transform.position);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlaySlashRpc()
    {
        if (animator == null)
            return;

        animator.SetTrigger(SlashHash);
    }
}