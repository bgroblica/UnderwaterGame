using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class PlayerStamina : NetworkBehaviour
{
    [Header("Stamina Settings")]
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [SerializeField, Min(0.1f)] private float sprintDrainRate = 20f;
    [SerializeField, Min(0.1f)] private float staminaRegenRate = 10f;

    [SerializeField, Range(0.01f, 1f)]
    private float exhaustionRecoveryThreshold = 1f;

    [Header("UI References")]
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image staminaBackground;

    [Header("UI Colors")]
    [SerializeField] private Color normalColor = new Color32(250, 204, 69, 255);

    [SerializeField] private Color exhaustedColor = new Color32(239, 68, 68, 255);

    [SerializeField] private Color backgroundColor = new Color32(25, 30, 35, 220);

    [SerializeField] private Color exhaustedBackgroundColor = new Color32(150, 35, 35, 220);

    [Header("Exhaustion Effect")]
    [SerializeField] private float pulseSpeed = 3f;

    private NetworkVariable<float> staminaNormalized = new NetworkVariable<float>(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private NetworkVariable<bool> isExhausted = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public float CurrentStamina => staminaNormalized.Value * maxStamina;

    public bool IsExhausted => isExhausted.Value;

    public bool CanSprint => IsSpawned && !isExhausted.Value && staminaNormalized.Value > 0f;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            staminaNormalized.Value = 1f;
            isExhausted.Value = false;
        }

        UpdateStaminaUI();
    }

    // STAMINA LOGIC /////////////////////////////

    public bool ProcessSprint(bool wantsToSprint, float deltaTime)
    {
        if (!IsSpawned || !IsOwner)
            return false;

        float stamina = staminaNormalized.Value * maxStamina;

        if (wantsToSprint && CanSprint)
        {
            stamina = Mathf.MoveTowards(stamina, 0f, sprintDrainRate * deltaTime);

            if (stamina <= 0f)
            {
                isExhausted.Value = true;
            }

            staminaNormalized.Value = stamina / maxStamina;

            return !isExhausted.Value;
        }

        stamina = Mathf.MoveTowards(stamina, maxStamina, staminaRegenRate * deltaTime);

        staminaNormalized.Value = stamina / maxStamina;

        if (isExhausted.Value && staminaNormalized.Value >= exhaustionRecoveryThreshold)
        {
            isExhausted.Value = false;
        }

        return false;
    }

    public void SetExhaustionRecoveryThreshold(float threshold)
    {
        if (!IsSpawned || !IsOwner)
            return;

        exhaustionRecoveryThreshold = Mathf.Clamp(threshold, 0.01f, 1f);
    }

    // UI ////////////////////////////////////////

    private void Update()
    {
        if (!IsSpawned)
            return;

        UpdateStaminaUI();
    }

    private void UpdateStaminaUI()
    {
        if (staminaFill != null)
        {
            staminaFill.fillAmount = staminaNormalized.Value;
        }

        if (isExhausted.Value)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;

            if (staminaFill != null)
            {
                staminaFill.color = Color.Lerp(exhaustedColor * 0.7f, exhaustedColor, pulse);
            }

            if (staminaBackground != null)
            {
                staminaBackground.color = Color.Lerp(backgroundColor, exhaustedBackgroundColor, 0.25f + pulse * 0.5f);
            }
        }
        else
        {
            if (staminaFill != null)
                staminaFill.color = normalColor;

            if (staminaBackground != null)
                staminaBackground.color = backgroundColor;
        }
    }
}