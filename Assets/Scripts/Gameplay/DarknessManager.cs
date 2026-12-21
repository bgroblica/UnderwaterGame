using UnityEngine;

[ExecuteAlways]
public class DarknessManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer darknessRenderer;
    [SerializeField] private Transform darknessStart;
    [SerializeField] private Transform darknessEnd;

    [Header("Darkness Settings")]
    [SerializeField] private Color darknessColor = Color.black;
    [SerializeField, Range(0.1f, 4f)]
    private float darknessFalloff = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float maxDarkness = 1f;

    [Header("Gizmos")]
    [SerializeField] private float gizmoWidth = 100f;

    private MaterialPropertyBlock propertyBlock;

    private const int MaxLights = 16;

    private readonly Vector4[] lightPositions = new Vector4[MaxLights];

    private readonly Vector4[] lightDirections = new Vector4[MaxLights];

    private readonly Vector4[] lightSettings = new Vector4[MaxLights];

    private void OnEnable()
    {
        UpdateDarkness();
    }

    private void OnValidate()
    {
        UpdateDarkness();
    }

    private void LateUpdate()
    {
        UpdateDarkness();
    }

    public void UpdateDarkness()
    {
        if (darknessRenderer == null ||
            darknessStart == null ||
            darknessEnd == null)
            return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        darknessRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat("_DarknessStart", darknessStart.position.y);

        propertyBlock.SetFloat("_DarknessEnd", darknessEnd.position.y);

        propertyBlock.SetColor("_DarknessColor", darknessColor);

        propertyBlock.SetFloat("_MaxDarkness", maxDarkness);

        propertyBlock.SetFloat("_DarknessFalloff", darknessFalloff);

        UpdateLights();

        darknessRenderer.SetPropertyBlock(propertyBlock);
    }

    private void UpdateLights()
    {
        int lightCount = 0;

        foreach (VisibilitySource source in VisibilitySource.ActiveSources)
        {
            if (source == null || !source.isActiveAndEnabled)
                continue;

            if (!source.CanBeSeenLocally)
                continue;

            if (lightCount >= MaxLights)
                break;

            Vector3 position = source.transform.position;

            Vector2 direction = source.Direction.normalized;

            float coneCos = Mathf.Cos(source.ConeAngle * 0.5f * Mathf.Deg2Rad);

            lightPositions[lightCount] = new Vector4(position.x, position.y, source.Radius, source.Intensity);

            lightDirections[lightCount] = new Vector4(direction.x, direction.y, coneCos,(float)source.Shape);

            lightSettings[lightCount] = new Vector4(source.EdgeSoftness, 0f, 0f, 0f);

            lightCount++;
        }

        propertyBlock.SetInt("_LightCount", lightCount);

        propertyBlock.SetVectorArray("_LightPositions", lightPositions);

        propertyBlock.SetVectorArray("_LightDirections", lightDirections);

        propertyBlock.SetVectorArray("_LightSettings", lightSettings);
    }
    private void OnDrawGizmos()
    {
        DrawBoundary(darknessStart, Color.yellow);
        DrawBoundary(darknessEnd, Color.red);
    }

    private void DrawBoundary(Transform boundary, Color color)
    {
        if (boundary == null)
            return;

        Gizmos.color = color;

        Vector3 offset = Vector3.right * gizmoWidth / 2f;

        Gizmos.DrawLine( boundary.position - offset, boundary.position + offset);
    }
}