using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class blockPuzzleCamMouseScript : MonoBehaviour
{
    [Header("Raycast")]
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private LayerMask uiLayer;

    [Header("Highlight")]
    [SerializeField] private Color glowColor = Color.yellow;
    [SerializeField] private float glowIntensity = 0.5f;

    private Camera cam;

    private GameObject hoveredObject;

    private Renderer hoveredRenderer;
    private Material hoveredMaterial;
    private Color originalEmission;
    private bool usingEmission;

    private TMP_Text hoveredText;
    private Color originalTextColor;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        if (Mouse.current == null || Time.timeScale == 0f)
            return;

        CheckMouseHover();
        CheckMouseClick();
    }

    void CheckMouseHover()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Ray ray = cam.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, uiLayer))
        {
            GameObject newObject = hit.collider.gameObject;

            if (newObject != hoveredObject)
            {
                ClearHover();
                SetHover(newObject);
            }

            return;
        }

        ClearHover();
    }

    void SetHover(GameObject obj)
    {
        hoveredObject = obj;

        hoveredText = obj.GetComponent<TMP_Text>();

        if (hoveredText != null)
        {
            originalTextColor = hoveredText.color;
            hoveredText.color = glowColor;
            return;
        }

        hoveredRenderer = obj.GetComponent<Renderer>();

        if (hoveredRenderer == null)
            return;

        hoveredMaterial = hoveredRenderer.material;

        if (hoveredMaterial.HasProperty("_EmissionColor"))
        {
            usingEmission = true;

            originalEmission =
                hoveredMaterial.GetColor("_EmissionColor");

            hoveredMaterial.EnableKeyword("_EMISSION");

            hoveredMaterial.SetColor(
                "_EmissionColor",
                glowColor * glowIntensity
            );
        }
    }

    void ClearHover()
    {
        if (hoveredText != null)
        {
            hoveredText.color = originalTextColor;
        }

        if (usingEmission && hoveredMaterial != null)
        {
            hoveredMaterial.SetColor(
                "_EmissionColor",
                originalEmission
            );
        }

        hoveredObject = null;

        hoveredText = null;

        hoveredRenderer = null;
        hoveredMaterial = null;

        usingEmission = false;
    }

    void CheckMouseClick()
    {
        if (hoveredObject == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            hoveredObject.SendMessage(
                "leftClicked",
                SendMessageOptions.DontRequireReceiver
            );
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            hoveredObject.SendMessage(
                "rightClicked",
                SendMessageOptions.DontRequireReceiver
            );
        }
    }

    void OnDisable()
    {
        ClearHover();
    }
}
