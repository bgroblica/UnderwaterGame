using UnityEngine;
using Unity.Netcode;

public class Timer : NetworkBehaviour
{
    public static Timer Instance { get; private set; }

    [Header("Timer Settings")]
    [SerializeField] private float startingTime = 300f;

    [Header("UI")]
    [SerializeField] private RectTransform timerArrow;
    [SerializeField] private GameObject timerPanel;

    [SerializeField] private float startAngle = -70f;
    [SerializeField] private float endAngle = 70f;

    private NetworkVariable<float> remainingTime = new(300f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> timeStarted = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public float timer => remainingTime.Value;

    private void Awake()
    {
        timerPanel.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;

        if (IsServer)
        {
            remainingTime.Value = startingTime;
            timeStarted.Value = false;
        }

        timeStarted.OnValueChanged += OnTimerStarted;

        timerPanel.SetActive(timeStarted.Value);

        UpdateTimerUI();
    }

    public override void OnNetworkDespawn()
    {
        timeStarted.OnValueChanged -= OnTimerStarted;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void StartTimer()
    {
        if (!IsServer || !IsSpawned)
            return;

        timeStarted.Value = true;
    }

    public void StopTimer()
    {
        if (!IsServer || !IsSpawned)
            return;

        timeStarted.Value = false;
    }

    public void GetDamage(float damage)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (!timeStarted.Value || damage <= 0f)
            return;

        remainingTime.Value = Mathf.Max(0f, remainingTime.Value - damage);

        CheckOxygen();
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsServer && timeStarted.Value)
        {
            remainingTime.Value = Mathf.Max(
                0f,
                remainingTime.Value - Time.deltaTime
            );

            CheckOxygen();
        }

        UpdateTimerUI();
    }

    private void CheckOxygen()
    {
        if (remainingTime.Value <= 0f)
        {
            GameManager.Instance?.LoseMatch();
        }
    }

    private void OnTimerStarted(bool previousValue, bool newValue)
    {
        timerPanel.SetActive(newValue);
    }

    private void UpdateTimerUI()
    {
        float progress = Mathf.Clamp01(remainingTime.Value / Mathf.Max(startingTime, 0.01f));

        float angle = Mathf.Lerp(endAngle, startAngle, progress);

        timerArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}