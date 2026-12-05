using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class HallSearchPuzzles : MonoBehaviour
{
    [SerializeField] private toychestPuzzle chest;
    [SerializeField] private playerMovement playerMovement;
    [SerializeField] private Transform player;
    [SerializeField] private Camera hallCamera;
    [SerializeField] private Camera bedroomCamera;
    [SerializeField] private Collider bedroomDoor;
    [SerializeField] private Collider keypad;
    [SerializeField] private Collider looseTile;
    [SerializeField] private Collider tinBox;
    [SerializeField] private Collider fusePanel;
    [SerializeField] private GameObject boxLid;
    [SerializeField] private GameObject fuseGlow;
    [SerializeField] private GameObject wallMessage;
    [SerializeField] private GameObject kitchenDoor;
    [SerializeField] private GameObject kitchenSign;
    [SerializeField] private Texture2D kitchenArt;
    [SerializeField] private Texture2D freezerArt;
    [SerializeField] private Texture2D emptyFreezerArt;
    [SerializeField] private Texture2D residentPhoto;

    private enum Item { None, BrassKey, RedFuse, ButterKnife, VhsTape, KeyPhoto, ParlorKey }
    private enum View { House, Keypad, Kitchen, Freezer, Bathroom, DoorExchange, Parlor, Crawlspace, FrontDoor, Outside }

    private const float Reach = 2.6f;
    private static readonly Rect Resident = new Rect(.19f, .65f, .16f, .25f);
    private static readonly Rect Fridge = new Rect(.68f, .17f, .15f, .69f);
    private static readonly Rect Ice = new Rect(.34f, .24f, .42f, .59f);

    private View view;
    private Item dragged;
    private bool keyExposed;
    private bool boxUnlocked;
    private bool knifeOffered;
    private bool iceBroken;
    private bool hasKey;
    private bool hasFuse;
    private bool hasKnife;
    private bool hasTape;
    private bool power;
    private bool sawHall;
    private bool sawKitchen;
    private bool settings;
    private HouseAudio houseAudio;
    private Collider bedroomLightSwitch;
    private Light bedroomLamp;
    private float previousMasterVolume;
    private Texture2D keypadWall;
    private Texture2D keypadFace;
    private static readonly Key[] KeypadDigits =
    {
        Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
        Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };
    private bool restoreMovement;
    private float settingsDrop;
    private float volume = .72f;
    private string digits = "";
    private string message = "";
    private float messageUntil;
    private AudioSource staticSource;
    private AudioClip staticClip;
    private GUIStyle dialogueStyle;
    private GUIStyle roomButton;
    private GUIStyle stickyStyle;

    private bool InHall => chest.puzzComplete && hallCamera.isActiveAndEnabled;
    private bool InKitchen => view == View.Kitchen || view == View.Freezer;

    private void Awake()
    {
        Tint(kitchenDoor, new Color32(36, 31, 38, 255));
        fuseGlow.SetActive(false);
        wallMessage.SetActive(false);
        kitchenSign.SetActive(false);
        staticSource = gameObject.AddComponent<AudioSource>();
        staticSource.playOnAwake = false;
        staticSource.loop = true;
        staticSource.spatialBlend = 0f;
        staticSource.volume = .32f;
        previousMasterVolume = AudioListener.volume;
        AudioListener.volume = volume;
        keypadWall = Resources.Load<Texture2D>("BeforeYou/Keypad Wall");
        keypadFace = Resources.Load<Texture2D>("BeforeYou/Keypad Face");
        PrepareLaterActs();
        PrepareBathroomQuest();
        houseAudio = new HouseAudio(gameObject, hallCamera, parlorDoor.transform.position + Vector3.up * 1.7f);
        houseAudio.MixRecord(false, false, false);
        var lightSwitch = closetDoor.transform.parent.Find("lightswitch");
        if (lightSwitch)
            bedroomLightSwitch = lightSwitch.GetComponent<Collider>();
        bedroomLamp = GameObject.Find("House trim and lighting/Bedroom amber")?.GetComponent<Light>();
        HoldGameplay();
    }

    private static void Tint(GameObject target, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        target.GetComponent<Renderer>().SetPropertyBlock(block);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (keyPhotoOpen)
                CloseKeyPhoto();
            else
                TogglePause();
        }

        if (menu != Menu.Playing || keyPhotoOpen)
            return;

        UpdateDoorExchange();

        if (view == View.Keypad && keyboard != null)
            ReadKeypad(keyboard);

        if (view == View.House && InHall)
        {
            if (!sawHall)
            {
                sawHall = true;
                Say("A floor tile just past the door sits higher than the others.");
            }

            Vector3 entry = player.GetComponent<Rigidbody>().position - kitchenDoor.transform.position;
            if (power && Mathf.Abs(entry.x) < .64f && entry.z > .16f && entry.z < 1.3f)
                EnterKitchen();
            else
                CheckParlorEntry();
        }
        else if (view == View.House && closetOpen)
            CheckClosetEntry();

        if (settings)
            settingsDrop = Mathf.MoveTowards(settingsDrop, 1f, Time.unscaledDeltaTime * 3f);
    }

    private bool Raycast(Vector2 guiPoint, out Collider target, out bool near)
    {
        target = null;
        near = false;
        Camera camera = InHall ? hallCamera : bedroomCamera;
        if (!camera.isActiveAndEnabled || chest.puzzleActive)
            return false;

        var screenPoint = new Vector2(guiPoint.x, Screen.height - guiPoint.y);
        var ray = camera.ScreenPointToRay(screenPoint);
        foreach (var hit in SortedHits(ray))
        {
            if (hit.collider.transform.IsChildOf(player))
                continue;

            target = hit.collider;
            Vector3 delta = target.bounds.center - player.position;
            near = delta.x * delta.x + delta.z * delta.z <= Reach * Reach;
            return true;
        }
        return false;
    }

    private static RaycastHit[] SortedHits(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        return hits;
    }

    private void Inspect(Collider target)
    {
        HouseAudio.Play(HouseAudio.Cue.Click);
        if (target == bedroomDoor && !chest.puzzComplete)
            Say("find a way to ‘open’ the door.");
        else if (target == bedroomLightSwitch && bedroomLamp)
        {
            HouseAudio.Play(HouseAudio.Cue.Switch);
            bedroomLamp.enabled = !bedroomLamp.enabled;
        }
        else if (target == keypad)
        {
            if (closetOpen)
            {
                Say("The closet is open. Step inside.");
                return;
            }
            LockMovement();
            digits = "";
            SetView(View.Keypad);
            Say(tapeWatched ? "Four rusted digits. The tape said 0419." :
                "Four rusted digits. I have no idea what the code is.");
        }
        else if (target == looseTile)
        {
            if (!keyExposed && !hasKey && !boxUnlocked)
            {
                keyExposed = true;
                HouseAudio.Play(HouseAudio.Cue.Latch);
                looseTile.transform.Rotate(0, 18, 0);
            }
            Say("The scrap reads: THE TIN BOX AT THE FAR END.");
        }
        else if (target == tinBox)
            Say(boxUnlocked ? "An arrow scratched inside points back toward the bedroom." :
                "A small brass lock. Drag the matching key here.");
        else if (target == fusePanel)
            Say(power ? "I WAS IN THE HOUSE BEFORE YOU." : "An empty socket. The other fuses are red.");
        else if (target.gameObject == kitchenDoor)
            Say(power ? "KITCHEN. The door gives when you push." : "Something black breaks up the wall here.");
        else if (target == bathroomDoor)
            EnterBathroom();
        else if (target == lockedFrontDoor)
            EnterLockedDoorView();
        else if (target.gameObject == parlorDoor)
            Say("The parlor is locked. Its keyhole is just beneath the latch.");
        else if (target.gameObject == closetDoor)
            Say("The closet is sealed. The keypad beside it controls the latch.");
    }

    private bool IsTarget(Collider target)
    {
        return InHall
            ? target == looseTile || target == tinBox || target == fusePanel ||
                target == bathroomDoor || target == lockedFrontDoor || target.gameObject == kitchenDoor || target.gameObject == parlorDoor
            : target == bedroomDoor || target == keypad || target == bedroomLightSwitch || target.gameObject == closetDoor;
    }

    private void DropInHouse(Item item, Vector2 point)
    {
        if (!Raycast(point, out var target, out bool near) || !IsTarget(target))
            return;
        if (!near)
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("Move closer to use that.");
            return;
        }

        if (item == Item.BrassKey && target == tinBox && hasKey)
        {
            hasKey = false;
            HouseAudio.Play(HouseAudio.Cue.Latch);
            boxUnlocked = true;
            boxLid.transform.localRotation = Quaternion.Euler(0, 0, 65);
            Say("A red fuse. An arrow scratched inside points back toward the bedroom.");
        }
        else if (item == Item.RedFuse && target == fusePanel && hasFuse)
        {
            hasFuse = false;
            HouseAudio.Play(HouseAudio.Cue.Switch);
            power = true;
            fuseGlow.SetActive(true);
            wallMessage.SetActive(true);
            OpenPanel(kitchenDoor);
            kitchenSign.SetActive(true);
            Say("I WAS IN THE HOUSE BEFORE YOU. A second light comes on over the kitchen doorway. Follow it.");
        }
        else if (item == Item.ParlorKey && target.gameObject == parlorDoor && hasParlorKey)
        {
            hasParlorKey = false;
            UnlockParlor();
        }
        else
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("That doesn't fit here.");
        }
    }

    private void LockMovement()
    {
        restoreMovement = playerMovement.canMove;
        playerMovement.canMove = false;
    }

    private void SetView(View next)
    {
        view = next;
        houseAudio?.MixRecord(next == View.Parlor, next == View.House, parlorOpen);
        messageUntil = 0f;
    }

    private void ReturnToHouse()
    {
        SetView(View.House);
        playerMovement.canMove = restoreMovement;
    }

    private void EnterKitchen()
    {
        HouseAudio.Play(HouseAudio.Cue.Door);
        sawKitchen = true;
        LockMovement();
        SetView(View.Kitchen);
        if (!staticClip)
        {
            var samples = new float[22050];
            var noise = new System.Random(419);
            for (int i = 0; i < samples.Length; i++)
            {
                float hiss = (float)(noise.NextDouble() * 2 - 1);
                samples[i] = hiss * .34f + Mathf.Sin(i * 2f * Mathf.PI * 110f / 22050f) * .20f;
            }
            staticClip = AudioClip.Create("Kitchen static", samples.Length, 1, 22050, false);
            staticClip.SetData(samples, 0);
            staticSource.clip = staticClip;
        }

        staticSource.Play();
        Say("The room buzzes. The sound seems to come from everywhere.");
    }

    private void LeaveKitchen()
    {
        staticSource.Stop();
        HouseAudio.Play(HouseAudio.Cue.Door);
        MovePlayerTo(kitchenDoor.transform.position + Vector3.back * .85f + Vector3.down);
        settings = false;
        ReturnToHouse();
    }

    private void MovePlayerTo(Vector3 position)
    {
        var body = player.GetComponent<Rigidbody>();
        body.position = position;
        player.position = position;
        body.linearVelocity = Vector3.zero;
        Physics.SyncTransforms();
    }

    private static bool PreviousRoomButton(Rect rect)
    {
        if (!GUI.Button(rect, "Previous Room"))
            return false;
        HouseAudio.Play(HouseAudio.Cue.Click);
        return true;
    }

    private void SetVolume(float value)
    {
        float next = value <= .015f ? 0f : value;
        if (next == volume)
            return;

        volume = next;
        AudioListener.volume = volume;
        if (InKitchen && volume == 0f)
            Say("The static cuts out.");
    }

    private void DropOnIce(Item item)
    {
        if (iceBroken)
            return;

        if (item != Item.ButterKnife || !hasKnife)
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("The ice needs something thin enough to chip it.");
            return;
        }

        HouseAudio.Play(HouseAudio.Cue.Ice);
        iceBroken = true;
        hasKnife = false;
        Say("The blade sticks in the ice as it splits. The tape is loose.");
    }

    private void OnDestroy()
    {
        houseAudio?.Dispose();
        if (staticClip) Destroy(staticClip);
        if (closetPassageMaterial) Destroy(closetPassageMaterial);
        if (staticSource) AudioListener.volume = previousMasterVolume;
        ReleaseGameplay();
        DisposeTheme();
    }

    private void Talk()
    {
        if (volume > 0f)
        {
            Say("PLATE: Th— per— befor— KSSSHHH. The static drowns out the plate.");
            return;
        }

        if (!hasKnife && !iceBroken)
        {
            knifeOffered = true;
            Say("PLATE: The one before you hid their memories in the cold. You can take the knife beside my plate.");
        }
        else
            Say("PLATE: In the cold. Even now they won't thaw.");
    }

    private void ToggleSettings()
    {
        HouseAudio.Play(HouseAudio.Cue.Click);
        settings = !settings;
        settingsDrop = 0f;
        dragged = Item.None;
    }

    private void Say(string line)
    {
        message = line;
        messageUntil = Time.unscaledTime + 12f;
    }

    private static string ItemName(Item item)
    {
        switch (item)
        {
            case Item.BrassKey: return "Brass Key";
            case Item.RedFuse: return "Red Fuse";
            case Item.ButterKnife: return "Butter Knife";
            case Item.VhsTape: return "VHS Tape";
            case Item.KeyPhoto: return "Key Photo";
            case Item.ParlorKey: return "Parlor Key";
            default: return "";
        }
    }

    private static Rect InRoom(Rect room, Rect relative)
    {
        return new Rect(room.x + room.width * relative.x, room.y + room.height * relative.y,
            room.width * relative.width, room.height * relative.height);
    }

    private void OnGUI()
    {
        GUISkin previous = GUI.skin;
        EnsureTheme();
        GUI.skin = theme;
        try
        {
            if (!DrawMenu())
            {
                if (keyPhotoOpen)
                    DrawKeyPhotoCloseup();
                else
                    DrawGameplay();
            }
        }
        finally
        {
            GUI.skin = previous;
        }
    }

    private void DrawGameplay()
    {
        if (view == View.House)
        {
            DimWorld(new Rect(0, 0, Screen.width, Screen.height));
            GUI.Box(new Rect(Screen.width - 121f, 13, 107, 27), "ESC   PAUSE", quietTag);
        }
        if (chest.puzzleActive)
            return;

        if (dialogueStyle == null)
        {
            dialogueStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            roomButton = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            stickyStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            stickyStyle.normal.textColor = new Color(.18f, .13f, .10f);
        }

        var area = new Rect(0, 0, Screen.width, Screen.height);
        var room = new Rect(0, 0, area.width, Mathf.Max(1, area.height - 116));
        if (InKitchen)
            DrawKitchen(area, room);
        else if (view == View.Keypad)
            DrawKeypad(area);
        else if (view == View.Bathroom || view == View.DoorExchange)
            DrawBathroomQuest(area, room);
        else if (view != View.House)
            DrawLaterActs(area, room);

        var e = Event.current;
        var point = e.mousePosition;
        bool messageVisible = Time.unscaledTime < messageUntil;
        bool pocketVisible =             (view == View.House || InKitchen || view == View.Parlor || view == View.Bathroom || view == View.DoorExchange) &&
            (hasKey || hasFuse || hasKnife || (hasTape && !tapeInserted) || hasKeyPhoto || hasParlorKey);
        bool wide = area.width >= 830f;
        var inventory = wide ? new Rect(area.width - 318f, area.height - 83, 306, 70)
            : new Rect(12, area.height - 52, Mathf.Min(306, area.width - 24), 41);
        float dialogueWidth = Mathf.Min(pocketVisible && wide ? area.width - 342f : area.width - 24f, 655f);
        var dialogue = new Rect(12, area.height - 111, dialogueWidth, wide ? 73 : 53);
        DrawHallMarker();
        if (view == View.House)
            DrawAvailablePickups(room);
        if (messageVisible)
        {
            DrawPlate(dialogue);
            Fill(new Rect(dialogue.x + 1, dialogue.y + 10, 2, dialogue.height - 20), Brass);
            GUI.Label(new Rect(dialogue.x + 12, dialogue.y + 7, dialogue.width - 24, dialogue.height - 12),
                message, area.width < 540 ? compactDialogue : dialogueStyle);
        }

        if (pocketVisible)
            DrawInventory(inventory);

        if (dragged != Item.None)
            GUI.Box(new Rect(point.x + 12, point.y + 12, 123, 28), ItemName(dragged));
        else if (view == View.House && e.type == EventType.Repaint &&
            (!pocketVisible || !inventory.Contains(point)) && (!messageVisible || !dialogue.Contains(point)) &&
            Raycast(point, out var hovered, out bool withinReach) && IsTarget(hovered))
        {
            string label = hovered == lockedFrontDoor ? "Locked front door" :
                hovered.gameObject == parlorDoor ? "Parlor door" : hovered.gameObject.name;
            string prompt = withinReach ? label : "Move closer";
            GUI.Box(new Rect(point.x + 12, point.y + 12, 150, 27), prompt);
        }

        if (e.type == EventType.MouseUp && e.button == 0 && dragged != Item.None)
        {
            Item item = dragged;
            dragged = Item.None;
            if (item == Item.KeyPhoto && pocketVisible && inventory.Contains(point))
                OpenKeyPhoto();
            else if (view == View.House && (!pocketVisible || !inventory.Contains(point)))
                DropInHouse(item, point);
            else if (view == View.Freezer && InRoom(room, Ice).Contains(point))
                DropOnIce(item);
            else if (view == View.Parlor && InRoom(room, Television).Contains(point))
                InsertTape(item);
            else if (view == View.DoorExchange)
                StartDoorExchange(item, point, room);
            e.Use();
        }
        else if (view == View.House && e.type == EventType.MouseDown && e.button == 0 &&
            (!pocketVisible || !inventory.Contains(point)) && (!messageVisible || !dialogue.Contains(point)) &&
            Raycast(point, out var target, out bool near) && IsTarget(target))
        {
            if (near) Inspect(target);
            else Say("Move closer to look.");
            e.Use();
        }
    }

    private void DrawInventory(Rect rect)
    {
        DrawPlate(rect);
        bool tall = rect.height > 50;
        GUI.Label(new Rect(rect.x + 12, rect.y + (tall ? 7 : 10), 52, 22), "POCKET", smallPrint);
        if (tall)
            GUI.Label(new Rect(rect.xMax - 124, rect.y + 7, 115, 20), "DRAG TO USE", smallPrint);
        float x = rect.x + (tall ? 11 : 59);
        if (hasKey) DrawItem(Item.BrassKey, ref x, rect);
        if (hasFuse) DrawItem(Item.RedFuse, ref x, rect);
        if (hasKnife) DrawItem(Item.ButterKnife, ref x, rect);
        if (hasTape && !tapeInserted) DrawItem(Item.VhsTape, ref x, rect);
        if (hasKeyPhoto) DrawItem(Item.KeyPhoto, ref x, rect);
        if (hasParlorKey) DrawItem(Item.ParlorKey, ref x, rect);
    }

    private void DrawItem(Item item, ref float x, Rect strip)
    {
        bool tall = strip.height > 50;
        var slot = new Rect(x, strip.y + (tall ? 29 : 5),
            Mathf.Min(136, (strip.width - (tall ? 25 : 73)) * .5f), 30);
        GUI.Box(slot, GUIContent.none, slot.Contains(Event.current.mousePosition) ? raisedTag : quietTag);
        GUI.DrawTexture(new Rect(slot.x + 6, slot.y + 6, 17, 17), itemIcons[(int)item]);
        GUI.Label(new Rect(slot.x + 26, slot.y + 3, slot.width - 28, 24), ItemName(item), pocketLabel);
        x += slot.width + 4;
        var e = Event.current;
        if (!settings && e.type == EventType.MouseDown && e.button == 0 && slot.Contains(e.mousePosition))
        {
            HouseAudio.Play(HouseAudio.Cue.Click);
            dragged = item;
            e.Use();
        }
    }

    private void ReadKeypad(Keyboard keyboard)
    {
        for (int i = 0; i < KeypadDigits.Length && digits.Length < 4; i++)
        {
            if (keyboard[KeypadDigits[i]].wasPressedThisFrame ||
                keyboard[(Key)((int)Key.Numpad0 + i)].wasPressedThisFrame)
            {
                HouseAudio.Play(HouseAudio.Cue.Keypad);
                digits += (char)('0' + i);
            }
        }
        if (keyboard.backspaceKey.wasPressedThisFrame && digits.Length > 0)
            digits = digits.Substring(0, digits.Length - 1);
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            SubmitCode();
    }

    private void DimWorld(Rect region)
    {
        if (brightness < 1f)
            Fill(region, new Color(.025f, .009f, .031f, .72f * (1f - brightness)));
    }

    private void DrawKeypad(Rect area)
    {
        float x = (area.width - 234) * .5f;
        float y = Mathf.Max(12f, (area.height - 330) * .5f);
        if (keypadWall)
            GUI.DrawTexture(area, keypadWall, ScaleMode.ScaleAndCrop);
        Fill(area, new Color(.09f, .055f, .08f, .40f));
        DimWorld(area);
        var housing = new Rect(x, y, 234, 254);
        DrawPlate(housing);
        if (keypadFace)
        {
            var previous = GUI.color;
            GUI.color = new Color(.56f, .45f, .40f);
            GUI.DrawTexture(new Rect(x + 2, y + 2, 230, 250), keypadFace, ScaleMode.StretchToFill);
            GUI.color = previous;
        }
        GUI.Label(new Rect(x + 22, y + 4, 190, 24), "CLOSET KEYPAD", smallPrint);
        GUI.Box(new Rect(x + 22, y + 29, 190, 35), digits.PadRight(4, '_'));
        for (int i = 0; i < 12; i++)
        {
            string key = i < 9 ? (i + 1).ToString() : i == 9 ? "Clear" : i == 10 ? "0" : "Enter";
            if (!GUI.Button(new Rect(x + 19 + i % 3 * 66, y + 72 + i / 3 * 33, 62, 29), key))
                continue;

            HouseAudio.Play(HouseAudio.Cue.Keypad);
            if (i == 9) digits = "";
            else if (i == 11)
                SubmitCode();
            else if (digits.Length < 4)
                digits += key;
        }
        if (PreviousRoomButton(new Rect(x + 45, y + 210, 144, 28)))
            ReturnToHouse();
    }

    private void DrawKitchen(Rect area, Rect room)
    {
        var previous = GUI.color;
        GUI.color = new Color(.09f, .07f, .08f);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;

        var art = view == View.Freezer ? (iceBroken ? emptyFreezerArt : freezerArt) : kitchenArt;
        if (art)
            GUI.DrawTexture(room, art, ScaleMode.StretchToFill);
        DimWorld(room);
        DrawAvailablePickups(room);

        if (view == View.Kitchen)
        {
            if (!settings && residentPhoto && Time.unscaledTime < messageUntil &&
                message.StartsWith("PLATE:", System.StringComparison.Ordinal))
            {
                var portrait = InRoom(room, new Rect(.025f, .13f, .25f, .36f));
                GUI.Box(new Rect(portrait.x - 4, portrait.y - 4, portrait.width + 8, portrait.height + 8),
                    GUIContent.none);
                GUI.DrawTexture(portrait, residentPhoto, ScaleMode.ScaleAndCrop);
            }

            if (!settings && dragged == Item.None)
            {
                RoomTarget(InRoom(room, Resident), "Talk to the plate", Talk);
                RoomTarget(InRoom(room, Fridge), "Look in the fridge", () => SetView(View.Freezer));
                RoomTarget(InRoom(room, new Rect(.85f, .12f, .14f, .79f)), "Barred parlor door",
                    () => Say("It's barred from this side. The parlor has another door in the hall."));
            }
            if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
                LeaveKitchen();
        }
        else
        {
            if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
                SetView(View.Kitchen);
            if (!settings && dragged == Item.None)
                RoomTarget(InRoom(room, Ice), iceBroken ? "Cracked ice" : "Inspect the ice",
                    () => Say(iceBroken ? "IT ONLY PLAYS IN THE DARK." : "Something black is frozen inside. The ice is too hard to break by hand."));
            stickyStyle.fontSize = Mathf.Clamp(Screen.width / 95, 9, 19);
            GUI.Label(InRoom(room, new Rect(.81f, .31f, .084f, .22f)), "IT ONLY\nPLAYS IN\nTHE DARK.", stickyStyle);
        }

        DrawSettings(area, room);
    }

    private void DrawSettings(Rect area, Rect room)
    {
        if (GUI.Button(new Rect(area.width - 130, 12, 118, 32), settings ? "Close settings" : "Settings"))
            ToggleSettings();

        if (!settings)
            return;

        float panelWidth = Mathf.Min(340, area.width - 32);
        var panel = new Rect((room.width - panelWidth) * .52f,
            Mathf.Lerp(-213f, room.height * .28f, settingsDrop), panelWidth, 200);
        DrawPlate(panel);
        GUI.Label(new Rect(panel.x + 18, panel.y + 14, panel.width - 36, 23), "SETTINGS", smallPrint);
        DrawSettingSliders(panel, 45f);
    }

    private void DrawSettingSliders(Rect panel, float offset)
    {
        GUI.Label(new Rect(panel.x + 18, panel.y + offset, panel.width - 36, 23),
            "Volume   " + Mathf.RoundToInt(volume * 100) + "%");
        SetVolume(GUI.HorizontalSlider(new Rect(panel.x + 22, panel.y + offset + 27, panel.width - 44, 24),
            volume, 0f, 1f));
        GUI.Label(new Rect(panel.x + 18, panel.y + offset + 65, panel.width - 36, 23),
            "Brightness   " + Mathf.RoundToInt(brightness * 100) + "%");
        SetBrightness(GUI.HorizontalSlider(new Rect(panel.x + 22, panel.y + offset + 92, panel.width - 44, 24),
            brightness, 0f, 1f));
    }

    private void RoomTarget(Rect bounds, string label, System.Action action)
    {
        var e = Event.current;
        if (!bounds.Contains(e.mousePosition) || e.mousePosition.y < 46)
            return;

        var tooltip = new Rect(bounds.center.x - 85, bounds.yMax - 29, 170, 28);
        GUI.Box(tooltip, label, roomButton);
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            HouseAudio.Play(HouseAudio.Cue.Click);
            action();
            e.Use();
        }
    }
}


