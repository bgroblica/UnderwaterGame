using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class Interactor : NetworkBehaviour
{
    private InputAction interactInput;

    private IInteractable currentInteractable;
    private bool isHighlighted;

    private PlayerEquipment equipment;

    private bool HasValidInteractable()
    {
        return currentInteractable != null && currentInteractable is UnityEngine.Object obj && obj != null;
    }

    private void Start()
    {
        if (!IsOwner)
            return;

        interactInput = InputSystem.actions.FindAction("Interact");

        equipment = GetComponent<PlayerEquipment>();
    }

    private void Update()
    {
        if (!HasValidInteractable())
        {
            currentInteractable = null;
            isHighlighted = false;
        }

        if (!IsSpawned || !IsOwner)
            return;

        if (currentInteractable != null)
        {
            bool shouldHighlight = currentInteractable.CanHighlight;

            if (shouldHighlight != isHighlighted)
            {
                isHighlighted = shouldHighlight;

                if (isHighlighted)
                    currentInteractable.OnEnter();
                else
                    currentInteractable.OnExit();
            }
        }

        if (interactInput != null &&
            interactInput.WasPressedThisFrame())
        {
            TryInteract();
        }
    }

    public void TryInteract()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        if (HasValidInteractable() && currentInteractable.CanInteract)
        {
            currentInteractable.Interact();

            return;
        }

        if (equipment != null && equipment.HasItem && !equipment.IsDraggingHeavy)
        {
            equipment.DropItem();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsOwner)
            return;

        IInteractable interactable = collision.GetComponent<IInteractable>();

        if (interactable == null || HasValidInteractable())
            return;

        currentInteractable = interactable;

        if (currentInteractable.CanHighlight)
        {
            currentInteractable.OnEnter();
            isHighlighted = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsOwner)
            return;

        IInteractable interactable =
            collision.GetComponent<IInteractable>();

        if (interactable == null || interactable != currentInteractable)
            return;

        if (isHighlighted)
            currentInteractable.OnExit();

        currentInteractable = null;
        isHighlighted = false;
    }

    private void OnDisable()
    {
        if (isHighlighted && HasValidInteractable())
            currentInteractable.OnExit();

        currentInteractable = null;
        isHighlighted = false;
    }
}
