using UnityEngine;

[DefaultExecutionOrder(200)]
public class NametagFollow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Settings")]
    [SerializeField] private Vector3 offset = new Vector3(0f, -1.3f, -3f);

    private void LateUpdate()
    {
        if (player == null)
            return;

        transform.SetPositionAndRotation(player.position + offset, Quaternion.identity);
    }
}