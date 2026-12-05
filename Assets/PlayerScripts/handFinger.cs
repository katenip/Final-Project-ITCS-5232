using UnityEngine;

public class handFinger : MonoBehaviour
{
    private GameObject f1;
    private GameObject f2;
    private GameObject f3;
    private GameObject f4;
    public int fingersActive = 1;
    private int previousFing = 0;
    void Start()
    {
        foreach (Transform fingers in transform)
        {
            GameObject finger = fingers.gameObject;
            switch (finger.name){
                case "f1": 
                f1 = finger;
                break;
                case "f2": 
                f2 = finger;
                break;
                case "f3": 
                f3 = finger;
                break;
                case "f4": 
                f4 = finger;
                break;
                default:
                Debug.Log("Unknown state while assigning fingers");
                break;


            }
        }
        f1.SetActive(false);
        f2.SetActive(false);
        f3.SetActive(false);
        f4.SetActive(false);
    }

    void Update()
    {
        if (previousFing != fingersActive){
            previousFing = fingersActive;
            updateFingers();
        }
    }
    void updateFingers(){
        while(fingersActive >= 5){
            fingersActive = fingersActive - 5;
        }
        switch (fingersActive){
            case 0:
            f1.SetActive(false);
            f2.SetActive(false);
            f3.SetActive(false);
            f4.SetActive(false);
            break;
            case 1:
            f1.SetActive(true);
            f2.SetActive(false);
            f3.SetActive(false);
            f4.SetActive(false);
            break;
            case 2:
            f1.SetActive(true);
            f2.SetActive(true);
            f3.SetActive(false);
            f4.SetActive(false);
            break;
            case 3:
            f1.SetActive(true);
            f2.SetActive(true);
            f3.SetActive(true);
            f4.SetActive(false);
            break;
            case 4:
            f1.SetActive(true);
            f2.SetActive(true);
            f3.SetActive(true);
            f4.SetActive(true);
            break;
            default: 
            Debug.Log("Unknown state while updating fingers");
            break;


        }
    }
}
