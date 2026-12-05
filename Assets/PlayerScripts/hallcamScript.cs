using UnityEngine;

public class hallcamScript : MonoBehaviour
{
    public GameObject player;
    public float xMax = 4.8f;
    public float xMin = -0.7f;
    public float aXmax = 4.8f;
    public float aXmin = -0.7f;
    void OnEnable()
    {
        player = GameObject.FindGameObjectsWithTag("Player")[0];
        player.GetComponent<playerMovement>().updateMainCam();
        aXmax = this.transform.parent.position.x + xMax;
        aXmin = this.transform.parent.position.x + xMin;
    }

    
    void FixedUpdate()
    {
        if(player.transform.position.x <= aXmax && player.transform.position.x >= aXmin){
            this.transform.position = new Vector3(player.transform.position.x, this.transform.position.y, this.transform.position.z);
        }
    }
}
