using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference clapAction;

    public Vector2 MoveInput => moveAction.action.ReadValue<Vector2>();
    public event System.Action OnClapPressed;

    private void OnEnable()
    {
        clapAction.action.performed += HandleClap;

        moveAction.action.Enable();
        clapAction.action.Enable();
    }

    private void OnDisable()
    {
        clapAction.action.performed -= HandleClap;

        moveAction.action.Disable();
        clapAction.action.Disable();
    }
    private void HandleClap(InputAction.CallbackContext context)
    {
        Debug.Log($"{gameObject.name}: Clap!");
        OnClapPressed?.Invoke();
    }
}
