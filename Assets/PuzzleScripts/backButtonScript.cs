using UnityEngine;

public class backButtonScript : MonoBehaviour
{
    public PuzzleController owner;
    void leftClicked(){
        owner.back();
    }
    void rightClicked(){

    }
}
