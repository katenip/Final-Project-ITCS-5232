using UnityEngine;

public class blockPosition : MonoBehaviour
{
    public int position;
    public PuzzleController puzzleController;

    void OnEnable()
    {
        position = Random.Range(1, 7);
        rotateCube();
    }

    public string TopLetter()
    {
        // Each label sits just outside its cube face. Both E faces count.
        TMPro.TMP_Text top = null;
        foreach (var label in GetComponentsInChildren<TMPro.TMP_Text>())
            if (top == null || label.transform.position.y > top.transform.position.y)
                top = label;
        return top == null ? "" : top.text.Trim();
    }

    void rotateCube(){
        switch (position)
        {
            case 1:
            transform.rotation = Quaternion.Euler(0f, 0f, 0f); 
            break;
            case 2:
            transform.rotation = Quaternion.Euler(90f, -90f, 0f); 
            break;
            case 3:
            transform.rotation = Quaternion.Euler(180f, -180f, 0f); 
            break;
            case 4:
            transform.rotation = Quaternion.Euler(270f, -270f, 0f); 
            break;
            case 5:
            transform.rotation = Quaternion.Euler(0f, 0f, 90f); 
            break;
            case 6:
            transform.rotation = Quaternion.Euler(0f, 0f, 270f); 
            break;

            default:
            break;
        }
    }
    public void itteratePosition(int x){
        position = position + x;
        if(position > 6){
            position -= 6;
        }
        if(position < 1){
            position += 6;
        }
        rotateCube();
        HouseAudio.Play(HouseAudio.Cue.Block);
        puzzleController.updatePuzz();
    }
    public void leftClicked()
    {
        itteratePosition(1);
    }
    public void rightClicked()
    {
        itteratePosition(-1);
    }
}
