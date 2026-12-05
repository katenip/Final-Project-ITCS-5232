using UnityEngine;

public class door : MonoBehaviour
{
    public bool isOpen = false;
    [SerializeField] private GameObject camOne; 
    [SerializeField] private GameObject camTwo; 

    public void openDoor(){
        HouseAudio.Play(HouseAudio.Cue.Door);
        isOpen = true;
        this.GetComponent<BoxCollider>().isTrigger = true;
        this.GetComponent<MeshRenderer>().enabled = false;
        foreach (var notice in GetComponentsInChildren<Canvas>())
            notice.gameObject.SetActive(false);
    }
    private void OnTriggerExit(Collider other)
    {
        var body = other.attachedRigidbody;
        if (!isOpen || !body || !body.CompareTag("Player"))
            return;

        bool hallSide = transform.InverseTransformPoint(body.position).x > 0f;
        var next = hallSide ? camTwo : camOne;
        var previous = hallSide ? camOne : camTwo;
        if (next.activeSelf)
            return;

        previous.SetActive(false);
        next.SetActive(true);
    }
}
