using UnityEngine;

public class chesthitbox : MonoBehaviour
{
    public GameObject top;
    void Start()
    {
        
    }

    private void OnTriggerEnter(Collider other){
        if(!this.transform.parent.gameObject.GetComponent<toychestPuzzle>().puzzComplete){
            top.SetActive(false);
            this.transform.parent.gameObject.GetComponent<toychestPuzzle>().startPuzzle();
        }
        

    }
    private void OnTriggerExit(Collider other){
        top.SetActive(true);
    }
}
