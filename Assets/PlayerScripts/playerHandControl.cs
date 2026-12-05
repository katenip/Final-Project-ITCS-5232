using UnityEngine;

public class playerHandControl : MonoBehaviour
{
    private GameObject leftHand;
    private GameObject rightHand;
    public GameObject selected;
    public GameObject playerCam;
    void Start()
    {
        GameObject[] temp = GameObject.FindGameObjectsWithTag("playerHand");
        if (temp != null){
            foreach (GameObject hand in temp){
                switch (hand.name){
                    case "right":
                    rightHand = hand;
                    break;
                    case "left":
                    leftHand = hand;
                    break;
                    default:
                    Debug.Log("Unknown state while assigning hands");
                    break;
                }
                
        }
        playerCam = GameObject.Find("player");

    }}
    
   
  
}
    
