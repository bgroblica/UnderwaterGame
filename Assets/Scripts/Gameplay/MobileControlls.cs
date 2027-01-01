using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class MobileControls : MonoBehaviour
{
    public static MobileControls Instance { get; private set; }

    [Header("References")]
    [SerializeField] private MobileJoystick joystick;
    [SerializeField] private GameObject controlsPanel;

    [Header("Equipment UI")]
    [SerializeField] private GameObject useItemButton;
    [SerializeField] private Image useItemIcon;
    [SerializeField] private Button useItemButtonComponent;

    [Header("Testing")]
    [SerializeField] private bool showInEditor = true;

    public bool IsSprinting { get; private set; }


    public Vector2 MoveDirection
    {
        get
        {
            if (joystick == null || !joystick.isActiveAndEnabled)
                return Vector2.zero;

            return joystick.Direction;
        }
    }

    private void Awake()
    {
        Instance = this;

        bool showControls = Application.isMobilePlatform || (Application.isEditor && showInEditor);

        controlsPanel.SetActive(showControls);

        HideUseItemButton();
    }

    public void UpdateUseItemButton()
    {
        PlayerEquipment equipment = GetLocalEquipment();

        bool showButton = equipment != null && equipment.CanUseItem;

        if (!showButton)
        {
            HideUseItemButton();
            return;
        }

        ItemData item = equipment.CurrentItem;

        Sprite normalSprite = item.UseButtonSprite;
        Sprite pressedSprite = item.UseButtonPressedSprite != null ? item.UseButtonPressedSprite : normalSprite;

        useItemIcon.sprite = normalSprite;
        useItemIcon.overrideSprite = null;
        useItemIcon.enabled = normalSprite != null;

        SpriteState spriteState = useItemButtonComponent.spriteState;

        spriteState.highlightedSprite = normalSprite;
        spriteState.pressedSprite = pressedSprite;
        spriteState.selectedSprite = normalSprite;
        spriteState.disabledSprite = normalSprite;

        useItemButtonComponent.spriteState = spriteState;

        useItemButton.SetActive(normalSprite != null);
    }

    public void HideUseItemButton()
    {
        useItemButton.SetActive(false);
    }

    public void Interact()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsConnectedClient)
            return;

        NetworkObject player = manager.LocalClient.PlayerObject;

        if (player == null)
            return;

        Interactor interactor = player.GetComponent<Interactor>();

        if (interactor != null)
            interactor.TryInteract();
    }

    private PlayerEquipment GetLocalEquipment()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsConnectedClient)
            return null;

        NetworkObject player = manager.LocalClient?.PlayerObject;

        if (player == null)
            return null;

        return player.GetComponent<PlayerEquipment>();
    }

    public void UseItem()
    {
        PlayerEquipment equipment = GetLocalEquipment();

        if (equipment == null)
            return;

        equipment.UseItem();
    }

    public void SprintStart()
    {
        IsSprinting = true;
    }

    public void SprintStop()
    {
        IsSprinting = false;
    }

    private void OnDisable()
    {
        IsSprinting = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}