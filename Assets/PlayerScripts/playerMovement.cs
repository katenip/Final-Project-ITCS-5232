using UnityEngine;
using UnityEngine.InputSystem;

public class playerMovement : MonoBehaviour
{
    [SerializeField] private InputActionProperty moveAction;
    private Rigidbody rb;

    [SerializeField] private float speed = 5f;

    [Header("Camera Relative Movement")]
    [SerializeField] private bool useCameraDirection = true;

    [Tooltip("Adjust this if your camera direction feels rotated. Try 45 or -45.")]
    [SerializeField] private float angleOffset = 0f;

    public Camera mainCamera;
    public Camera previousCamera;

    public bool canMove = true;
    public Vector3 MoveIntent { get; private set; }

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (useCameraDirection)
        {
            mainCamera = Camera.main;
        }
    }

    public void updateMainCam()
    {
        Vector2 inputVector = moveAction.action.ReadValue<Vector2>();

        if (inputVector.sqrMagnitude > 0.01f)
        {
            previousCamera = mainCamera;
        }
        else
        {
            previousCamera = null;
        }

        mainCamera = Camera.main;
    }

    void OnEnable()
    {
        moveAction.action.Enable();
    }

    void OnDisable()
    {
        moveAction.action.Disable();
    }

    void FixedUpdate()
    {
        Vector2 inputVector = moveAction.action.ReadValue<Vector2>();

        if (inputVector.sqrMagnitude <= 0.01f)
        {
            previousCamera = null;
        }

        Camera cameraToUse = previousCamera != null
            ? previousCamera
            : mainCamera;

        Vector3 movement = Vector3.zero;

        if (useCameraDirection && cameraToUse != null)
        {
            Vector3 camForward = cameraToUse.transform.forward;
            Vector3 camRight = cameraToUse.transform.right;

            camForward.y = 0f;
            camRight.y = 0f;

            if (camForward.sqrMagnitude < 0.01f)
            {
                camForward = cameraToUse.transform.up;
                camForward.y = 0f;
            }

            camForward.Normalize();
            camRight.Normalize();

            movement =
                (camForward * inputVector.y) +
                (camRight * inputVector.x);

            if (angleOffset != 0f)
            {
                movement =
                    Quaternion.Euler(0f, angleOffset, 0f) * movement;
            }
        }
        else
        {
            movement = new Vector3(
                inputVector.x,
                0f,
                inputVector.y
            );
        }

        MoveIntent = canMove ? movement : Vector3.zero;
        if (canMove)
        {
            rb.MovePosition(
                rb.position +
                movement * speed * Time.fixedDeltaTime
            );
        }
    }
}
