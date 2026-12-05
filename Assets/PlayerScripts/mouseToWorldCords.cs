using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class MouseToWorldPlane : MonoBehaviour
{
    public Vector3 cords;
    public Vector3 projectionCords;
    

    [Header("Raycast Settings")]
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float maxDistance = 1000f;

    [Header("Highlight Settings")]
    [SerializeField] private Color glowColor = Color.yellow;
    [SerializeField] private float glowIntensity = 2f;

    [Header("Selection")]
    public GameObject selected;
    public UnityEvent clearMouseSelection;
    private Vector3 selectedOriginCords;
   

    private Renderer currentRenderer;
    private Material currentMaterial;
    private Color originalEmission;

    void Start()
    {
        clearMouseSelection.AddListener(ClearSelection);
    }

    void Update()
    {
        if (Mouse.current == null || Camera.main == null)
            return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        Ray ray = Camera.main.ScreenPointToRay(mouseScreenPos);


    
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float planeDistance))
        {
            projectionCords = ray.GetPoint(planeDistance);
        }


        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitLayers))
        {
            cords = hit.point;

            Renderer hitRenderer = hit.collider.GetComponent<Renderer>();

            if (hitRenderer != currentRenderer)
            {
                ClearHighlight();

                if (hitRenderer != null && hit.collider.gameObject.tag != "nonPlayerHand")
                {
                    currentRenderer = hitRenderer;
                    currentMaterial = currentRenderer.material;

                    originalEmission =
                        currentMaterial.GetColor("_EmissionColor");

                    currentMaterial.EnableKeyword("_EMISSION");

                    currentMaterial.SetColor(
                        "_EmissionColor",
                        glowColor * glowIntensity
                    );
                }
            }


            if (Mouse.current.leftButton.wasPressedThisFrame && hit.collider.gameObject.tag != "nonPlayerHand")
            {
                if (selected != null)
                {
                    clearMouseSelection.Invoke();
                }
                else
                {
                    selected = hit.collider.gameObject;
                    selectedOriginCords = selected.transform.position;
                }
            }
        }
        else
        {
            ClearHighlight();
        }
        
        
        
    }
    void FixedUpdate(){
        if(selected != null){
            selected.GetComponent<Rigidbody>().MovePosition(projectionCords);
        }
    }

    void ClearSelection()
    {
        if (selected != null){
        selected.transform.position = selectedOriginCords;
        selected = null;}
    }


    void ClearHighlight()
    {
        if (currentMaterial != null)
        {
            currentMaterial.SetColor(
                "_EmissionColor",
                originalEmission
            );
        }

        currentRenderer = null;
        currentMaterial = null;
    }
}