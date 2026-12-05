using UnityEngine;

public sealed partial class HallSearchPuzzles
{
    [SerializeField] private GameObject parlorDoor;
    [SerializeField] private GameObject closetDoor;
    [SerializeField] private GameObject closetLabel;
    [SerializeField] private Texture2D parlorArt;
    [SerializeField] private Texture2D crawlspaceArt;
    [SerializeField] private Texture2D outsideArt;

    private const string ClosetCode = "0419";
    private static readonly Rect Television = new Rect(.32f, .05f, .36f, .70f);
    private static readonly Rect FrontEntrance = new Rect(.33f, .12f, .34f, .82f);
    private static readonly string[] TapeLines =
    {
        "If you can hear me, it means the house has made room for someone else.",
        "It keeps us inside the frame. I only found the edge by turning everything off.",
        "The bedroom closet code is 0419.",
        "Check the bedroom. Don't trust the border."
    };
    private static readonly string[] ExitLines =
    {
        "I found the door too.",
        "The house put me where you put the things you carry.",
        "See the X? The house expects you to click it. Pull it off the window."
    };

    private bool parlorOpen;
    private bool tapeInserted;
    private bool tapeWatched;
    private bool tapeComplete;
    private bool closetOpen;
    private bool exitUnbarred;
    private bool draggingClose;
    private int tapeLine;
    private int exitLine;
    private float brightness = 1f;
    private Vector3 closetEntrance;
    private Material closetPassageMaterial;
    private float closetTransitionX;

    private void PrepareLaterActs()
    {
        closetEntrance = closetDoor.transform.position;
    }

    private void UnlockParlor()
    {
        parlorOpen = true;
        houseAudio?.MixRecord(false, true, true);
        HouseAudio.Play(HouseAudio.Cue.Latch);
        OpenPanel(parlorDoor);
        Say("The key turns. The parlor door swings open.");
    }

    private static void OpenPanel(GameObject panel)
    {
        foreach (var renderer in panel.GetComponentsInChildren<Renderer>())
            renderer.enabled = false;
        foreach (var collider in panel.GetComponentsInChildren<Collider>())
            collider.enabled = false;
    }

    private void CheckParlorEntry()
    {
        Vector3 offset = player.GetComponent<Rigidbody>().position - parlorDoor.transform.position;
        if (parlorOpen && Mathf.Abs(offset.x) < .64f && offset.z > .16f && offset.z < 1.3f)
        {
            LockMovement();
            SetView(View.Parlor);
            Say(tapeWatched ? "The CRT remembers where you left it." : "A CRT hums in the middle of the room.");
        }
    }

    private void LeaveParlor()
    {
        MovePlayerTo(parlorDoor.transform.position + new Vector3(0, -1f, -.85f));
        settings = false;
        ReturnToHouse();
    }

    private void InsertTape(Item item)
    {
        if (item != Item.VhsTape || !hasTape || tapeInserted)
        {
            Say("The TV has a slot for a VHS tape.");
            return;
        }

        HouseAudio.Play(HouseAudio.Cue.Tape);
        tapeInserted = true;
        tapeLine = 0;
        Say(brightness > 0 ? "The screen flickers: TOO BRIGHT." : "The screen flickers to life.");
    }

    private void SetBrightness(float next)
    {
        float previous = brightness;
        brightness = next <= .015f ? 0f : next;
        if (previous > 0f && brightness == 0f && tapeInserted && view == View.Parlor)
            Say("The room goes dark. The tape starts to play.");
    }

    private void AdvanceTape()
    {
        if (!tapeInserted || brightness > 0f || tapeComplete)
            return;

        if (tapeLine < TapeLines.Length - 1)
        {
            HouseAudio.Play(HouseAudio.Cue.Click);
            tapeLine++;
            return;
        }
        tapeWatched = true;
        tapeComplete = true;
    }

    private void SubmitCode()
    {
        if (digits.Length != 4)
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("It needs four digits.");
            return;
        }

        bool correct = digits == ClosetCode;
        digits = "";
        if (!correct)
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("The keypad blinks red. The closet stays shut.");
            return;
        }

        HouseAudio.Play(HouseAudio.Cue.Confirm);
        closetOpen = true;
        ShowClosetPassage();
        Vector3 hinge = closetDoor.transform.position + Vector3.back * .65f;
        closetDoor.transform.RotateAround(hinge, Vector3.up, -85f);
        foreach (var collider in closetDoor.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        closetLabel.SetActive(false);
        ReturnToHouse();
        Say("The closet swings open. There is a crawlspace behind it.");
    }

    private void ShowClosetPassage()
    {
        Transform bedroom = closetDoor.transform.parent;
        var wall = bedroom.Find("walls/wall2").GetComponent<MeshRenderer>();
        var hallFloor = hallCamera.transform.parent.Find("floor hall").GetComponent<MeshRenderer>();
        var hallWall = hallCamera.transform.parent.Find("walls hall/wall3").GetComponent<MeshRenderer>();
        Bounds wallBounds = wall.bounds;
        Bounds opening = closetDoor.GetComponent<MeshRenderer>().bounds;
        float nearX = wallBounds.min.x;
        float farX = wallBounds.max.x + 1.40f;
        var bedroomFloor = bedroom.Find("floor").GetComponent<MeshRenderer>();
        float floorY = bedroomFloor.bounds.max.y;
        float floorStartX = Mathf.Max(nearX, bedroomFloor.bounds.max.x);
        float floorDepth = farX - floorStartX;
        float ceilingY = opening.max.y;

        var passage = new GameObject("Recessed closet passage");
        passage.transform.SetParent(bedroom, false);

        CutDoorOpening(passage.transform, wall, opening, true);
        var trim = GameObject.Find("House trim and lighting")?.transform.Find("myroom wall2 skirting");
        if (trim)
            CutDoorOpening(passage.transform, trim.GetComponent<MeshRenderer>(), opening, false);

        float centerX = (nearX + farX) * .5f;
        float depth = farX - nearX;
        float width = opening.size.z;
        float height = ceilingY - floorY;
        float centerZ = opening.center.z;
        AddPassageBox(passage.transform, "Passage floor",
            new Vector3(floorStartX + floorDepth * .5f, floorY - .075f, centerZ), new Vector3(floorDepth, .15f, width),
            hallFloor.sharedMaterial, true);
        AddPassageBox(passage.transform, "Passage ceiling",
            new Vector3(centerX, ceilingY + .065f, centerZ), new Vector3(depth, .13f, width),
            hallWall.sharedMaterial, true);
        foreach (float side in new[] { -1f, 1f })
        {
            AddPassageBox(passage.transform, "Passage side wall",
                new Vector3(centerX, opening.center.y, centerZ + side * (width * .5f + .06f)),
                new Vector3(depth, height, .12f), hallWall.sharedMaterial, true);
        }

        closetPassageMaterial = new Material(closetDoor.GetComponent<MeshRenderer>().sharedMaterial);
        closetPassageMaterial.SetColor("_BaseColor", new Color(.85f, .31f, .26f));
        closetPassageMaterial.SetColor("_EmissionColor", new Color(.43f, .19f, .16f));
        closetPassageMaterial.EnableKeyword("_EMISSION");
        AddPassageBox(passage.transform, "Red front door at end of passage",
            new Vector3(farX, floorY + height * .5f, centerZ), new Vector3(.13f, height, width),
            closetPassageMaterial, true);

        var knob = kitchenDoor.transform.Find("knob");
        if (knob && knob.TryGetComponent<MeshRenderer>(out var knobRenderer))
            AddPassageBox(passage.transform, "Front door handle",
                new Vector3(farX - .092f, floorY + .94f, centerZ + width * .34f),
                new Vector3(.068f, .078f, .078f), knobRenderer.sharedMaterial, false);

        closetTransitionX = wallBounds.max.x + .65f;
    }

    private static void CutDoorOpening(Transform parent, MeshRenderer source, Bounds opening, bool solid)
    {
        Bounds wall = source.bounds;
        var material = source.sharedMaterial;
        bool spansX = wall.size.x > wall.size.z;
        float wallLeft = spansX ? wall.min.x : wall.min.z;
        float wallRight = spansX ? wall.max.x : wall.max.z;
        float left = Mathf.Clamp(spansX ? opening.min.x : opening.min.z, wallLeft, wallRight);
        float right = Mathf.Clamp(spansX ? opening.max.x : opening.max.z, wallLeft, wallRight);
        float bottom = Mathf.Clamp(opening.min.y, wall.min.y, wall.max.y);
        float top = Mathf.Clamp(opening.max.y, wall.min.y, wall.max.y);
        AddWallSection(parent, wall, spansX, "Wall beside doorway", wall.min.y, wall.max.y, wallLeft, left, material, solid);
        AddWallSection(parent, wall, spansX, "Wall beside doorway", wall.min.y, wall.max.y, right, wallRight, material, solid);
        AddWallSection(parent, wall, spansX, "Wall above doorway", top, wall.max.y, left, right, material, solid);
        if (solid && bottom - wall.min.y > .06f)
            AddWallSection(parent, wall, spansX, "Wall below doorway", wall.min.y, bottom, left, right, material, true);
        source.enabled = false;
        foreach (var collider in source.GetComponents<Collider>())
            collider.enabled = false;
    }

    private static void AddWallSection(Transform parent, Bounds wall, bool spansX, string name,
        float bottom, float top, float left, float right, Material material, bool solid)
    {
        if (top - bottom < .004f || right - left < .004f)
            return;

        float middle = (left + right) * .5f;
        float heightCenter = (bottom + top) * .5f;
        Vector3 position = spansX ? new Vector3(middle, heightCenter, wall.center.z) :
            new Vector3(wall.center.x, heightCenter, middle);
        Vector3 size = spansX ? new Vector3(right - left, top - bottom, wall.size.z) :
            new Vector3(wall.size.x, top - bottom, right - left);
        AddPassageBox(parent, name, position, size, material, solid);
    }

    private static void AddPassageBox(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool solid)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.layer = parent.gameObject.layer;
        part.transform.position = position;
        part.transform.localScale = size;
        part.transform.SetParent(parent, true);
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        part.GetComponent<BoxCollider>().enabled = solid;
    }

    private void CheckClosetEntry()
    {
        Vector3 position = player.GetComponent<Rigidbody>().position;
        if (bedroomCamera.isActiveAndEnabled && position.x > closetTransitionX &&
            Mathf.Abs(position.z - closetEntrance.z) < .56f)
        {
            LockMovement();
            SetView(View.Crawlspace);
            Say("The crawlspace ends at an ordinary front door.");
        }
    }

    private void LeaveCrawlspace()
    {
        MovePlayerTo(new Vector3(closetEntrance.x - .92f, .5f, closetEntrance.z));
        ReturnToHouse();
    }

    private void ApproachExit()
    {
        SetView(View.FrontDoor);
        Say(exitUnbarred ? "The front door opens now." : "Your own inventory bar is wedged across the doorframe.");
    }

    private void EscapeHouse()
    {
        if (!exitUnbarred)
            return;

        HouseAudio.Play(HouseAudio.Cue.Door);
        SetView(View.Outside);
        Say("The menu shuts behind you. Inside, someone asks who was in the house before them. It was you.");
        messageUntil = float.PositiveInfinity;
    }

    private void DrawLaterActs(Rect area, Rect room)
    {
        Texture2D art = view == View.Parlor ? parlorArt : crawlspaceArt;
        Fill(area, new Color(.07f, .05f, .07f));
        if (art)
        {
            if (view == View.FrontDoor)
                GUI.DrawTextureWithTexCoords(room, art, new Rect(.29f, .10f, .42f, .82f));
            else
                GUI.DrawTexture(room, art, ScaleMode.StretchToFill);
        }

        if (view != View.Parlor) DimWorld(room);

        switch (view)
        {
            case View.Parlor:
                DrawParlor(area, room);
                break;
            case View.Crawlspace:
                if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
                    LeaveCrawlspace();
                RoomTarget(InRoom(room, FrontEntrance), "Approach front door", ApproachExit);
                break;
            case View.FrontDoor:
                DrawFrontDoor(room);
                break;
        }
    }

    private void DrawParlor(Rect area, Rect room)
    {
        Fill(room, new Color(.025f, .009f, .031f, Mathf.Lerp(.86f, 0f, brightness)));
        var screen = InRoom(room, new Rect(.368f, .155f, .263f, .48f));
        if (tapeInserted)
        {
            Fill(screen, brightness > 0 ? new Color(.33f, .08f, .09f) : new Color(.18f, .29f, .24f));
            float scan = Mathf.Repeat(Time.unscaledTime * .49f, 1f);
            Fill(new Rect(screen.x, screen.y + scan * (screen.height - 3), screen.width, 3),
                new Color(.77f, .89f, .78f, .27f));
            GUI.Box(screen, brightness > 0 ? "TOO BRIGHT" : "▶  VHS", roomButton);
        }
        else if (!settings && dragged == Item.None)
            RoomTarget(InRoom(room, Television), "CRT · VHS slot", () => Say("An empty tape slot."));

        if (tapeInserted && brightness == 0f && !settings)
        {
            float width = Mathf.Min(600f, room.width - 24);
            var frame = new Rect((room.width - width) / 2, Mathf.Max(50, room.height - 120), width, 105);
            Fill(frame, new Color(.09f, .14f, .12f));
            GUI.Label(new Rect(frame.x + 10, frame.y + 5, frame.width - 20, 57),
                TapeLines[tapeLine], dialogueStyle);
            if (!tapeComplete)
            {
                string button = tapeLine == TapeLines.Length - 1 ? "End tape" : "Continue";
                if (GUI.Button(new Rect(frame.xMax - 112, frame.y + 67, 101, 28), button))
                    AdvanceTape();
            }
            else
            {
                GUI.Label(new Rect(frame.x + 10, frame.y + 67, 240, 27), "Closet code: " + ClosetCode);
                if (GUI.Button(new Rect(frame.xMax - 112, frame.y + 67, 101, 28), "Replay"))
                {
                    tapeComplete = false;
                    tapeLine = 0;
                }
            }
        }

        if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
            LeaveParlor();
        else
            DrawSettings(area, room);
    }

    private void DrawFrontDoor(Rect room)
    {
        if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
        {
            draggingClose = false;
            SetView(View.Crawlspace);
            return;
        }

        if (exitUnbarred)
        {
            RoomTarget(InRoom(room, FrontEntrance), "Open the front door", EscapeHouse);
            return;
        }

        float width = Mathf.Min(room.width * .75f, 570);
        var bar = new Rect((room.width - width) / 2f, room.height * .42f, width, 79);
        var close = new Rect(bar.xMax - 36, bar.y + 6, 28, 25);
        DrawPlate(bar);
        GUI.Label(new Rect(bar.x + 14, bar.y + 7, bar.width - 54, 25), "POCKET / INVENTORY", smallPrint);
        GUI.Box(new Rect(bar.x + 10, bar.y + 38, 106, 30), "Empty");
        GUI.Box(new Rect(bar.x + 121, bar.y + 38, Mathf.Max(40, bar.width - 133), 30), "…");
        if (!draggingClose)
            GUI.Box(close, "X");

        if (exitLine > 0)
        {
            var reply = new Rect(bar.x, bar.yMax + 9, bar.width, 70);
            Fill(reply, new Color(.15f, .10f, .15f));
            GUI.Label(new Rect(reply.x + 8, reply.y + 5, reply.width - 16, 43), ExitLines[exitLine - 1], dialogueStyle);
        }

        if (exitLine < ExitLines.Length &&
            GUI.Button(new Rect(bar.x, bar.yMax + (exitLine == 0 ? 9 : 83), 110, 26),
                exitLine == 0 ? "Listen" : "Continue"))
        {
            HouseAudio.Play(HouseAudio.Cue.Click);
            exitLine++;
        }

        var e = Event.current;
        if (exitLine == ExitLines.Length && e.type == EventType.MouseDown && e.button == 0 &&
            close.Contains(e.mousePosition))
        {
            draggingClose = true;
            e.Use();
        }
        else if (draggingClose && e.type == EventType.MouseUp && e.button == 0)
        {
            ReleaseCloseWidget(bar, room, e.mousePosition);
            e.Use();
        }

        if (draggingClose)
            GUI.Box(new Rect(e.mousePosition.x - 14, e.mousePosition.y - 12, 28, 25), "X");
    }

    private void ReleaseCloseWidget(Rect bar, Rect room, Vector2 releasePoint)
    {
        draggingClose = false;
        if (exitLine < ExitLines.Length || bar.Contains(releasePoint) || !room.Contains(releasePoint))
            return;

        HouseAudio.Play(HouseAudio.Cue.Tear);
        exitUnbarred = true;
        Say("The X tears free. The inventory bar drops out of the doorway.");
    }

    private static void Fill(Rect rect, Color color)
    {
        Color before = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = before;
    }
}
