using System.Collections.Generic;
using UnityEngine;

public class MacheteAbility : ItemAbility
{
    [Header("Cutting")]
    [SerializeField] private PolygonCollider2D cuttingArea;
    [SerializeField] private LayerMask kelpLayer;

    [Header("Scaring")]
    [SerializeField] private LayerMask fishLayer;

    private readonly List<Collider2D> hitResults =
        new List<Collider2D>();

    private readonly HashSet<FishAi> hitFish =
        new HashSet<FishAi>();

    public override void Use()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (cuttingArea == null || !cuttingArea.enabled)
            return;

        Physics2D.SyncTransforms();

        CutKelp();

        ScareFish();
    }

    private void CutKelp()
    {
        ContactFilter2D filter = new ContactFilter2D();

        filter.SetLayerMask(kelpLayer);
        filter.useTriggers = true;

        hitResults.Clear();

        cuttingArea.Overlap(filter, hitResults);

        foreach (Collider2D hit in hitResults)
        {
            Kelp kelp = hit.GetComponentInParent<Kelp>();

            if (kelp == null || !kelp.IsSpawned || kelp.IsCut)
                continue;

            kelp.Cut();
        }
    }

    private void ScareFish()
    {
        ContactFilter2D filter = new ContactFilter2D();

        filter.SetLayerMask(fishLayer);
        filter.useTriggers = true;

        hitResults.Clear();
        hitFish.Clear();

        cuttingArea.Overlap(filter, hitResults);

        foreach (Collider2D hit in hitResults)
        {
            FishAi fish = hit.GetComponentInParent<FishAi>();

            if (fish == null || !fish.IsSpawned)
                continue;

            if (!hitFish.Add(fish))
                continue;

            fish.Scare(transform.position);
        }
    }
}