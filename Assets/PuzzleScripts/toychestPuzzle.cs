using UnityEngine;

public class toychestPuzzle : MonoBehaviour, PuzzleController
{
    public bool puzzleActive = false;
    public bool puzzComplete = false;
    [SerializeField] private GameObject mainCam; 
    [SerializeField] private GameObject puzzleCam; 
    public GameObject player;
    [SerializeField] private GameObject door;
    [SerializeField] private GameObject[] blocks;
    public GameObject backButton;
    
    void Awake()
    {
        player = GameObject.FindGameObjectsWithTag("Player")[0];
        backButton.SetActive(false); // Replace the fixed world-space label with a screen button.
    }

    
   
    void UpdateCamera(){
        mainCam.SetActive(!puzzleActive);
        puzzleCam.SetActive(puzzleActive);
        if(puzzleActive){
            player.GetComponent<playerMovement>().canMove = false;
        }else{
            player.GetComponent<playerMovement>().canMove = true;
        }
    }
    public void puzzleDone(){
        door.GetComponent<door>().openDoor();
        puzzleActive = false;
        puzzComplete = true;
        UpdateCamera();
    }
    public void startPuzzle(){
        HouseAudio.Play(HouseAudio.Cue.Latch);
        puzzleActive = true;
        foreach (GameObject block in blocks)
        {
            block.SetActive(true);
            block.GetComponent<blockPosition>().puzzleController =this;
        }
        UpdateCamera();
        updatePuzz();
    }
    public void puzzleCancel(){
        puzzleActive = false;
        foreach (GameObject block in blocks)
        {
            block.SetActive(false);
        }
        UpdateCamera();
    }
    public void back(){
        puzzleCancel();
    }
    public void updatePuzz()
    {
        const string answer = "OPEN";
        if (!puzzleActive || puzzComplete || blocks.Length != answer.Length) return;
        for (int i = 0; i < blocks.Length; i++)
            if (blocks[i].GetComponent<blockPosition>().TopLetter() != answer[i].ToString())
                return;
        puzzleDone();
    }

    void OnGUI()
    {
        if (!puzzleActive || Time.timeScale == 0f) return;
        Rect safe = Screen.safeArea;
        float scale = Mathf.Clamp(Screen.height / 900f, .85f, 1.6f);
        Rect rect = new Rect(safe.xMin + 18 * scale,
            Screen.height - safe.yMin - 54 * scale, 92 * scale, 36 * scale);
        var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(17 * scale) };
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = new Color(.43f, .25f, .19f);
        bool clicked = GUI.Button(rect, "Back", style);
        GUI.backgroundColor = old;
        if (clicked)
        {
            HouseAudio.Play(HouseAudio.Cue.Click);
            back();
        }
    }
}
