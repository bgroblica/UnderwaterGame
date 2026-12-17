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

        BigTreasure treasure = collision.GetComponentInParent<BigTreasure>();

        if (treasure == null || !treasure.IsSpawned)
            return;

        if (!treasure.IsObjectiveTreasure)
            return;

        if (!treasure.TryAwardDeliveryGold())
            return;

        Debug.Log("Objective treasure reached the surface!");

        manager.WinMatch();
    }
}