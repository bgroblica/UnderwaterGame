using UnityEngine;

public class FishAnimationEvents : MonoBehaviour
{
    [SerializeField] private FishAi fishAi;

    public void StartLunge()
    {
        fishAi.StartLunge();
    }

    public void ApplyBiteDamage()
    {
        fishAi.ApplyBiteDamage();
    }

    public void FinishAttack()
    {
        fishAi.FinishAttack();
    }
}