using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    [Header("Shake Settings")]
    [SerializeField, Min(0f)]
    private float shakeDuration = 0.2f;

    [SerializeField, Min(0f)]
    private float shakeStrength = 0.12f;

    private Coroutine shakeCoroutine;
    private Vector3 originalPosition;

    public void Shake()
    {
        if (!isActiveAndEnabled)
            return;

        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            transform.localPosition = originalPosition;
        }

        originalPosition = transform.localPosition;

        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float strength = Mathf.Lerp(shakeStrength, 0f, elapsed / shakeDuration);

            Vector2 offset = Random.insideUnitCircle * strength;

            transform.localPosition = originalPosition + new Vector3(offset.x, offset.y, 0f);

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        transform.localPosition = originalPosition;

        shakeCoroutine = null;
    }

    private void OnDisable()
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);

            transform.localPosition = originalPosition;

            shakeCoroutine = null;
        }
    }
}