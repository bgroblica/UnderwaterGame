using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ExtractionZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        CheckTreasure(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        CheckTreasure(collision);
    }

    private void CheckTreasure(Collider2D collision)
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || !manager.IsServer || !manager.IsPlaying)
            return;

        HeavyDragItem treasure = collision.GetComponentInParent<HeavyDragItem>();

        if (treasure == null || !treasure.IsSpawned)
            return;

        if (!treasure.IsObjectiveTreasure)
            return;

        Debug.Log("Objective treasure reached the surface!");

        manager.WinMatch();
    }
}