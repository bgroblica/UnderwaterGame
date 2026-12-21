using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;

    private void LateUpdate()
    {
        if (player == null)
            return;

        transform.SetPositionAndRotation(player.position, Quaternion.identity);
    }
}