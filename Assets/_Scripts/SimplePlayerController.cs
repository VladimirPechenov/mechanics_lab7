using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class SimplePlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float sprintMultiplier = 1.5f;
    public float mouseSensitivity = 0.12f;
    public Transform cameraPivot;

    private CharacterController controller;
    private float pitch;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraPivot == null && Camera.main != null)
        {
            cameraPivot = Camera.main.transform;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Look();
        Move();
    }

    private void Move()
    {
        Vector2 input = ReadMove();
        Vector3 direction = transform.right * input.x + transform.forward * input.y;
        float speed = IsSprinting() ? moveSpeed * sprintMultiplier : moveSpeed;

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -1f;
        }

        verticalVelocity += Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = direction.normalized * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    private void Look()
    {
        Vector2 look = ReadLook() * mouseSensitivity;
        transform.Rotate(Vector3.up, look.x);

        pitch = Mathf.Clamp(pitch - look.y, -75f, 75f);
        if (cameraPivot != null)
        {
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }
    }

    private Vector2 ReadMove()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            Vector2 move = Vector2.zero;
            move.x += keyboard.dKey.isPressed ? 1f : 0f;
            move.x -= keyboard.aKey.isPressed ? 1f : 0f;
            move.y += keyboard.wKey.isPressed ? 1f : 0f;
            move.y -= keyboard.sKey.isPressed ? 1f : 0f;
            return Vector2.ClampMagnitude(move, 1f);
        }
#endif
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    }

    private Vector2 ReadLook()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            return mouse.delta.ReadValue();
        }
#endif
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    }

    private bool IsSprinting()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            return keyboard.leftShiftKey.isPressed;
        }
#endif
        return Input.GetKey(KeyCode.LeftShift);
    }
}
