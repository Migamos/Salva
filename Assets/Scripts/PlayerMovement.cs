
using UnityEngine;
using System;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 3f;

    private Vector3 targetPosition;
    private Action onArrival;
    private bool isMoving;

    private void Start()
    {
        targetPosition = transform.position;
    }

    private void Update()
    {
        if (!isMoving)
            return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
        {
            transform.position = targetPosition;
            isMoving = false;

            Action callback = onArrival;
            onArrival = null;
            callback?.Invoke();
        }
    }

    public void MoveTo(Vector3 position, Action arrivalAction = null)
    {
        targetPosition = new Vector3(
            position.x,
            position.y,
            transform.position.z
        );

        onArrival = arrivalAction;
        isMoving = true;
    }
}
