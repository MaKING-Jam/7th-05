using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("References")]
    [SerializeField] private Transform palmPoint;
    [SerializeField] private Animator animator;
    public Animator Animator => animator;
    public bool IsMovementLocked { get; private set; }
    public Vector2 PalmPointPosition => palmPoint.position;
    private PlayerInput input;

    private void Awake()
    {
        input = GetComponent<PlayerInput>();
    }

    private void Update()
    {
        if (!IsMovementLocked) Move();
    }

    public void SetMovementLocked(bool locked) => IsMovementLocked = locked;

    private void Move()
    {
        Vector2 move = input.MoveInput * moveSpeed * Time.deltaTime;
        transform.Translate(move.x, move.y, 0);
    }
}
