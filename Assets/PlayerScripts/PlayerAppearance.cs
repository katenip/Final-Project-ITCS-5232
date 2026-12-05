using UnityEngine;

public sealed class PlayerAppearance : MonoBehaviour
{
    [SerializeField] private Transform character;
    [SerializeField] private Transform torso;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;

    private playerMovement movement;
    private Vector3 torsoRest;
    private Vector3 leftFootRest;
    private Vector3 rightFootRest;
    private float stride;
    private float motion;
    private Rigidbody body;
    private Vector3 previousPosition;
    private const float StepLength = 1.05f;
    private float stepDistance;
    private bool footPlanted;
    private bool walkingLastFrame;
    private int plantedFoot;

    private void OnEnable()
    {
        movement = GetComponent<playerMovement>();
        body = GetComponent<Rigidbody>();
        previousPosition = body.position;
        torsoRest = torso.localPosition;
        leftFootRest = leftLeg.localPosition;
        rightFootRest = rightLeg.localPosition;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        Vector3 direction = movement.canMove ? movement.MoveIntent : Vector3.zero;
        bool walking = direction.sqrMagnitude > .01f;
        motion = Mathf.MoveTowards(motion, walking ? 1f : 0f, dt * (walking ? 11f : 6f));
        Vector3 position = body.position;
        Vector3 displacement = position - previousPosition;
        displacement.y = 0f;
        previousPosition = position;
        float distance = displacement.magnitude;
        bool moved = (walking || walkingLastFrame) && distance > .002f && distance < .84f;
        if (moved)
        {
            if (!footPlanted)
            {
                footPlanted = true;
                stepDistance = 0f;
                PlantFoot();
                motion = Mathf.Max(motion, .55f);
            }
            else
            {
                stepDistance += distance;
                if (stepDistance >= StepLength)
                {
                    stepDistance -= StepLength;
                    PlantFoot();
                }
            }

            stride = (plantedFoot + .5f + stepDistance / StepLength) * Mathf.PI;
        }
        if (!walking || distance >= .84f)
        {
            footPlanted = false;
            stepDistance = 0f;
        }
        walkingLastFrame = walking;

        if (walking)
        {
            var target = Quaternion.LookRotation(direction);
            character.rotation = Quaternion.RotateTowards(character.rotation, target, dt * 900f);
        }

        float swing = Mathf.Sin(stride) * motion;
        float lift = Mathf.Cos(stride) * motion;
        leftLeg.localPosition = leftFootRest + new Vector3(0, Mathf.Max(0, lift) * .07f, swing * .09f);
        rightLeg.localPosition = rightFootRest + new Vector3(0, Mathf.Max(0, -lift) * .07f, -swing * .09f);
        leftLeg.localRotation = Quaternion.Euler(-swing * 36f, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(swing * 36f, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(swing * 42f, 0f, 12f);
        rightArm.localRotation = Quaternion.Euler(-swing * 42f, 0f, -12f);
        float bob = (1f - Mathf.Cos(stride * 2f)) * .019f * motion
            + Mathf.Sin(Time.time * 2.5f) * .004f * (1f - motion);
        torso.localPosition = torsoRest + new Vector3(swing * .022f, bob, 0);
        torso.localRotation = Quaternion.Euler(4f * motion, swing * 8f, -swing * 7f);
    }

    private void PlantFoot()
    {
        plantedFoot = 1 - plantedFoot;
        HouseAudio.Step();
    }
}
