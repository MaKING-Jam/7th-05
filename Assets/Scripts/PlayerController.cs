using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("References")]
    [SerializeField] private Transform palmPoint;
    public Vector2 PalmPointPosition => palmPoint.position;
    private PlayerInput input;

    private void Awake()
    {
        input = GetComponent<PlayerInput>();
    }

    private void Update()
    {
        Move();
    }

    private void Move()
    {
        Vector2 move = input.MoveInput * moveSpeed * Time.deltaTime;
        transform.Translate(move.x, move.y, 0);
    }
}
