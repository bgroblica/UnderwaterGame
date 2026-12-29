using UnityEngine;

[CreateAssetMenu(fileName = "NewFlashlight", menuName = "Items/Flashlight Data")]
public class FlashlightData : ItemData
{
    [Header("Flashlight Stats")]
    [SerializeField, Min(0f)] private float radius = 6f;
    [SerializeField, Range(0f, 360f)] private float coneAngle = 45f;
    [SerializeField, Range(0f, 1f)] private float intensity = 0.6f;
    [SerializeField, Range(0f, 1f)] private float edgeSoftness = 0.6f;

    public float Radius => radius;
    public float ConeAngle => coneAngle;
    public float Intensity => intensity;
    public float EdgeSoftness => edgeSoftness;
}