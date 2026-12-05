using UnityEngine;
using UnityEngine.Events;

public class handBehavior : MonoBehaviour
{
    private float cooldown = 0f;
    private float cooldownStart = .5f;
    public UnityEvent clearMouseSelection;

    private void OnTriggerEnter(Collider other)
    {
        
        if (cooldown <= 0f){
            var temp = GameObject.FindGameObjectsWithTag("MainCamera")[0].GetComponent<MouseToWorldPlane>();
            if(temp.selected == this.gameObject){
                cooldown = cooldownStart;  
                if (other.gameObject.layer == LayerMask.NameToLayer("hand"))
                {
                    
                    Debug.Log("Hand touched another hand");
                    var primary = temp.selected.GetComponent<handFinger>();
                    var secondary = other.GetComponent<handFinger>();
                    if(primary.fingersActive > 0 ){
                        if(secondary.tag == "playerHand"){
                            if(secondary.fingersActive != primary.fingersActive){
                                if(secondary.fingersActive + primary.fingersActive / 2f < 5f && primary.fingersActive > secondary.fingersActive){
                                    var tempNum = secondary.fingersActive + primary.fingersActive;
                                    secondary.fingersActive = Mathf.CeilToInt((tempNum) / 2f);
                                    primary.fingersActive = tempNum - secondary.fingersActive;
                                    
                                }else{
                                    if(secondary.fingersActive + 1 != 5){
                                        primary.fingersActive = primary.fingersActive - 1;
                                        secondary.fingersActive = secondary.fingersActive + 1;
                                    }
                                }
                                }else{
                                    if(secondary.fingersActive + 1 != 5){
                                        primary.fingersActive = primary.fingersActive - 1;
                                        secondary.fingersActive = secondary.fingersActive + 1;
                                }}
                        }else{
                            if(secondary.tag == "nonPlayerHand"){
                                Debug.Log("hi");
                                secondary.fingersActive = secondary.fingersActive + primary.fingersActive;
                            }
                        }
                    }
                    
                    temp.clearMouseSelection.Invoke();
                        
                }}
            }}
    
    void Update(){
        if (cooldown > 0f){
            cooldown = cooldown - Time.deltaTime;
        }
    }
}