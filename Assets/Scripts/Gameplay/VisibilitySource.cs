using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[ExecuteAlways]
public class VisibilitySource : MonoBehaviour
{
    public enum VisibilityShape
    {
        Circle,
        Cone
    }

    public static readonly List<VisibilitySource> ActiveSources = new List<VisibilitySource>();

    [Header("Shape")]
    [SerializeField] private VisibilityShape shape = VisibilityShape.Cone;

    [Header("Light Settings")]
    [SerializeField, Min(0.1f)]
    private float radius = 8f;

    [SerializeField, Range(1f, 179f)]
    private float coneAngle = 60f;

    [SerializeField, Range(0f, 1f)]
    private float intensity = 1f;

    [SerializeField, Range(0.01f, 1f)]
    private float edgeSoftness = 0.2f;

    [Header("Visibility Permissions")]
    [SerializeField] private bool ownerOnly = false;

    private NetworkObject networkObject;

    public VisibilityShape Shape => shape;
    public float Radius => radius;
    public float ConeAngle => coneAngle;
    public float Intensity => intensity;
    public float EdgeSoftness => edgeSoftness;

    public Vector2 Direction => transform.right;

    public bool CanBeSeenLocally
    {
        get
        {
            if (!ownerOnly)
                return true;

            if (!Application.isPlaying)
                return true;

            return networkObject != null && networkObject.IsSpawned && networkObject.IsOwner && NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient;
        }
    }
    private void Awake()
    {
        networkObject = GetComponentInParent<NetworkObject>();
    }
    private void OnEnable()
    {
        if (!ActiveSources.Contains(this))
            ActiveSources.Add(this);
    }

    private void OnDisable()
    {
        ActiveSources.Remove(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        if (shape == VisibilityShape.Circle)
        {
            Gizmos.DrawWireSphere(transform.position, radius);
            return;
        }

        Vector3 previousPoint = transform.position;

        for (int i = 0; i <= 30; i++)
        {
            float angle = Mathf.Lerp(-coneAngle / 2f, coneAngle / 2f, i / 30f);

            Vector3 direction = Quaternion.Euler(0f, 0f, angle) * transform.right;

            Vector3 point = transform.position + direction * radius;

            Gizmos.DrawLine(previousPoint, point);

            previousPoint = point;
        }

        Gizmos.DrawLine(previousPoint, transform.position);
    }
}