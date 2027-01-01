using UnityEngine;

[CreateAssetMenu(fileName = "NewMachete", menuName = "Items/Machete Data")]
public class MacheteData : ItemData
{
    [Header("Machete Stats")]
    [SerializeField, Min(0.1f)] private float slashRangeMultiplier = 1f;
    [SerializeField] private bool canCutKelp = true;
    [SerializeField] private bool canClearObstructions = true;
    [SerializeField] private bool canScareFish = true;

    public float SlashRangeMultiplier => slashRangeMultiplier;
    public bool CanCutKelp => canCutKelp;
    public bool CanClearObstructions => canClearObstructions;
    public bool CanScareFish => canScareFish;
}