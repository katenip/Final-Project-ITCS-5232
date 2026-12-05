using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target Tracking")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Vector3 movementOffset = new Vector3(0, 5, -10);

    [Header("Behavior Toggle")]
    [SerializeField] private bool canMove = true;

    [Header("Horizontal Rotation Limits (Left / Right)")]
    [Range(-180f, 0f)] [SerializeField] private float minHorizontalAngle = -45f;
    [Range(0f, 180f)] [SerializeField] private float maxHorizontalAngle = 45f;

    [Header("Vertical Rotation Limits (Down / Up)")]
    [Range(-90f, 0f)] [SerializeField] private float minVerticalAngle = -20f;
    [Range(0f, 90f)] [SerializeField] private float maxVerticalAngle = 40f;

    private Quaternion initialRotation;

    void Start()
    {
        initialRotation = transform.rotation;
        
        if (playerTarget == null)
        {
            Debug.LogWarning("CameraFollow: Please assign a Player Target in the Inspector!");
        }
    }
    void OnEnable(){
        GameObject player = GameObject.FindGameObjectsWithTag("Player")[0];
        player.GetComponent<playerMovement>().updateMainCam();
    }

    void LateUpdate()
    {
        if (playerTarget == null) return;

        if (canMove)
        {
            transform.position = playerTarget.position + movementOffset;
        }

        Vector3 targetDirection = playerTarget.position - transform.position;
        
        if (targetDirection != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(targetDirection, Vector3.up);
            
            Quaternion relativeRotation = Quaternion.Inverse(initialRotation) * lookRotation;
            Vector3 eulerAngles = relativeRotation.eulerAngles;

            float angleX = NormalizeAngle(eulerAngles.x);
            float angleY = NormalizeAngle(eulerAngles.y);

            angleX = Mathf.Clamp(angleX, minVerticalAngle, maxVerticalAngle);
            angleY = Mathf.Clamp(angleY, minHorizontalAngle, maxHorizontalAngle);

            Quaternion clampedRelativeRotation = Quaternion.Euler(angleX, angleY, 0f);
            
            transform.rotation = initialRotation * clampedRelativeRotation;

            Vector3 safeEuler = transform.rotation.eulerAngles;
            transform.rotation = Quaternion.Euler(safeEuler.x, safeEuler.y, 0f);
        }
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}