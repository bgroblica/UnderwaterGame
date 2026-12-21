using UnityEngine;

public class FishAnimationEvents : MonoBehaviour
{
    [SerializeField] private FishAi fishAi;

    public void StartLunge()
    {
        if (fishAi != null)
            fishAi.StartLunge();
    }

    public void FinishAttack()
    {
        if (fishAi != null)
            fishAi.FinishAttack();
    }
}