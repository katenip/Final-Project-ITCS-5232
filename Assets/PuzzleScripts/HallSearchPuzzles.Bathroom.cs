using UnityEngine;

public sealed partial class HallSearchPuzzles
{
    private enum ExchangeStage { WaitingForPhoto, SlidingIn, WaitingBehindDoor, SlidingOut, Delivered }

    private static readonly Rect BathTrash = new Rect(.60f, .49f, .24f, .44f);
    private static readonly Rect MailSlot = new Rect(.405f, .409f, .19f, .072f);
    private static readonly Rect MailSlotDropZone = new Rect(.36f, .36f, .28f, .19f);
    private Texture2D keyPhotoArt;
    private bool keyPhotoOpen;
    private bool movementBeforePhoto;
    private Collider lockedFrontDoor;
    private Collider bathroomDoor;
    private Texture2D bathroomArt;
    private Texture2D doorExchangeArt;
    private bool trashSearched;
    private bool keyPhotoTaken;
    private bool hasKeyPhoto;
    private bool parlorKeyTaken;
    private bool hasParlorKey;
    private bool scrapRead;
    private ExchangeStage exchangeStage;
    private float exchangePhaseBegan;

    private void PrepareBathroomQuest()
    {
        keyPhotoArt = Resources.Load<Texture2D>("BeforeYou/Key Photo");
        bathroomArt = Resources.Load<Texture2D>("BeforeYou/Bathroom");
        doorExchangeArt = Resources.Load<Texture2D>("BeforeYou/Door Exchange");
        Transform hall = hallCamera.transform.parent;
        var door = hall.Find("door (1)");
        if (door)
        {
            lockedFrontDoor = door.GetComponent<Collider>();
            Bounds front = lockedFrontDoor.bounds;
            var slotMetal = fusePanel.GetComponent<MeshRenderer>().sharedMaterial;
            AddPassageBox(door, "Mail slot",
                new Vector3(front.min.x - .018f, front.center.y + .16f, front.center.z),
                new Vector3(.047f, .15f, .53f), slotMetal, false);
        }

        var reference = kitchenDoor.GetComponent<MeshRenderer>();
        Vector3 size = reference.bounds.size;
        var wall = hall.Find("walls hall/wall1").GetComponent<MeshRenderer>();
        var center = new Vector3(wall.bounds.center.x, reference.bounds.center.y,
            reference.bounds.center.z);
        var assembly = new GameObject("Bathroom door frame");
        assembly.transform.SetParent(hall, false);

        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Bathroom door";
        panel.transform.position = center;
        panel.transform.localScale = size;
        panel.transform.SetParent(assembly.transform, true);
        panel.GetComponent<MeshRenderer>().sharedMaterial = reference.sharedMaterial;
        panel.GetComponent<MeshFilter>().sharedMesh = kitchenDoor.GetComponent<MeshFilter>().sharedMesh;
        bathroomDoor = panel.GetComponent<BoxCollider>();
        Bounds opening = panel.GetComponent<MeshRenderer>().bounds;
        CutDoorOpening(assembly.transform, wall, opening, true);
        var skirting = GameObject.Find("House trim and lighting/hall wall1 skirting");
        if (skirting)
            CutDoorOpening(assembly.transform, skirting.GetComponent<MeshRenderer>(), opening, false);

        var trim = GameObject.Find("House trim and lighting/door door jamb -1");
        var casing = trim ? trim.GetComponent<MeshRenderer>().sharedMaterial : reference.sharedMaterial;
        foreach (int side in new[] { -1, 1 })
            AddPassageBox(assembly.transform, "Door jamb",
                center + Vector3.right * (size.x * .5f + .054f),
                new Vector3(.108f, size.y + .10f, size.z + .12f), casing, false);

        AddPassageBox(assembly.transform, "Door header",
            center + Vector3.up * (size.y * .5f + .045f),
            new Vector3(size.x + .215f, .13f, size.z + .13f), casing, false);

        var handle = kitchenDoor.transform.Find("knob");
        if (handle && handle.TryGetComponent<MeshRenderer>(out var handleRenderer))
        {
            var knob = Instantiate(handle.gameObject, assembly.transform);
            knob.name = "Bathroom knob";
            knob.transform.SetPositionAndRotation(center + new Vector3(size.x * .32f, -.08f, -size.z * .5f - .043f),
                handle.rotation);
            knob.transform.localScale = handle.lossyScale;
            knob.GetComponent<MeshRenderer>().enabled = true;
            foreach (var collider in knob.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }
    }

    private void EnterBathroom()
    {
        HouseAudio.Play(HouseAudio.Cue.Door);
        LockMovement();
        SetView(View.Bathroom);
    }

    private void EnterLockedDoorView()
    {
        HouseAudio.Play(HouseAudio.Cue.Latch);
        LockMovement();
        SetView(View.DoorExchange);
        if (exchangeStage == ExchangeStage.WaitingForPhoto)
            Say("Locked. There’s a brass mail slot in the door.");
    }

    private void DrawBathroomQuest(Rect area, Rect room)
    {
        Fill(area, Ink);
        Texture2D art = view == View.Bathroom ? bathroomArt : doorExchangeArt;
        if (art)
            GUI.DrawTexture(room, art, ScaleMode.StretchToFill);
        DimWorld(room);
        if (PreviousRoomButton(new Rect(12, 12, 144, 32)))
        {
            ReturnToHouse();
            return;
        }

        if (view == View.Bathroom)
        {
            if (trashSearched && !keyPhotoTaken && dragged == Item.None)
            {
                var photo = InRoom(room, new Rect(.683f, .61f, .078f, .105f));
                if (keyPhotoArt)
                    GUI.DrawTexture(photo, keyPhotoArt, ScaleMode.StretchToFill);
                DrawPickup(new Vector2(room.width * .722f, room.height * .77f), Item.KeyPhoto, true, photo);
            }
            if (dragged == Item.None)
                RoomTarget(InRoom(room, BathTrash), "Search the trash", SearchBathroomTrash);
            return;
        }

        DrawDoorExchange(room);
    }

    private void SearchBathroomTrash()
    {
        if (keyPhotoTaken)
        {
            Say("Just damp paper left in the bin.");
            return;
        }

        trashSearched = true;
        HouseAudio.Play(HouseAudio.Cue.Tear);
        Say("A crumpled picture of a key is tucked beside the bin. On the back: FRONT DOOR. MAIL SLOT.");
    }

    private void StartDoorExchange(Item item, Vector2 point, Rect room)
    {
        if (exchangeStage != ExchangeStage.WaitingForPhoto || !InRoom(room, MailSlotDropZone).Contains(point))
            return;

        if (item != Item.KeyPhoto || !hasKeyPhoto)
        {
            HouseAudio.Play(HouseAudio.Cue.Reject);
            Say("That won’t fit through the mail slot.");
            return;
        }

        hasKeyPhoto = false;
        BeginExchangePhase(ExchangeStage.SlidingIn);
        HouseAudio.Play(HouseAudio.Cue.Tear);
    }

    private void BeginExchangePhase(ExchangeStage next)
    {
        exchangeStage = next;
        exchangePhaseBegan = Time.time;
    }

    private void UpdateDoorExchange()
    {
        float elapsed = Time.time - exchangePhaseBegan;
        if (exchangeStage == ExchangeStage.SlidingIn && elapsed >= .85f)
            BeginExchangePhase(ExchangeStage.WaitingBehindDoor);
        else if (exchangeStage == ExchangeStage.WaitingBehindDoor && elapsed >= .75f)
        {
            BeginExchangePhase(ExchangeStage.SlidingOut);
            if (view == View.DoorExchange)
                HouseAudio.Play(HouseAudio.Cue.Latch);
        }
        else if (exchangeStage == ExchangeStage.SlidingOut && elapsed >= .95f)
        {
            BeginExchangePhase(ExchangeStage.Delivered);
            if (view == View.DoorExchange)
                Say("A key and a scrap of paper slide back out.");
        }
    }

    private void DrawDoorExchange(Rect room)
    {
        DrawMailSlot(room);
        float elapsed = Time.time - exchangePhaseBegan;
        if (exchangeStage == ExchangeStage.SlidingIn)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .85f));
            DrawExchangePaper(room, Mathf.Lerp(.76f, MailSlot.center.y, t), .50f, 1f - t * t, true);
        }
        else if (exchangeStage == ExchangeStage.SlidingOut)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .95f));
            if (t < 1f)
            {
                DrawExchangePaper(room, Mathf.Lerp(MailSlot.center.y, .84f, t), .57f, t, false);
                DrawReturningKey(room, Mathf.Lerp(MailSlot.center.y, .82f, t), t);
            }
        }
        else if (exchangeStage == ExchangeStage.Delivered && dragged == Item.None)
        {
            if (!parlorKeyTaken)
                DrawPickup(new Vector2(room.width * .43f, room.height * .82f), Item.ParlorKey, true);

            var scrap = InRoom(room, new Rect(.55f, .76f, .19f, .17f));
            DrawExchangePaper(room, .84f, .59f, 1f, false);
            if (GUI.Button(new Rect(scrap.x, scrap.yMax - 26f, scrap.width, 26f),
                scrapRead ? "Read again" : "Read scrap"))
            {
                scrapRead = true;
                HouseAudio.Play(HouseAudio.Cue.Tear);
                Say("One word is written on the scrap: PARLOR.");
            }
        }
        else if (exchangeStage == ExchangeStage.WaitingForPhoto && dragged == Item.None)
        {
            RoomTarget(InRoom(room, MailSlotDropZone), "Mail slot", () =>
                Say("The flap lifts. A flat photograph would fit."));
        }
    }

    private void DrawExchangePaper(Rect room, float y, float x, float alpha, bool photo)
    {
        var rect = InRoom(room, new Rect(x - .035f, y - .025f, .07f, .068f));
        Matrix4x4 previous = GUI.matrix;
        GUIUtility.RotateAroundPivot(photo ? -12f : 9f, rect.center);
        Fill(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, .45f * alpha));
        Fill(rect, new Color(.79f, .68f, .48f, alpha));
        if (photo)
        {
            Color color = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 2f, rect.width - 8f, rect.height - 4f),
                keyPhotoArt ? keyPhotoArt : itemIcons[(int)Item.KeyPhoto], ScaleMode.ScaleToFit);
            GUI.color = color;
        }
        else
        {
            for (int line = 0; line < 3; line++)
                Fill(new Rect(rect.x + rect.width * .17f, rect.y + rect.height * (.26f + line * .18f),
                    rect.width * .55f, 1f), new Color(.25f, .18f, .13f, alpha));
        }
        GUI.matrix = previous;
    }

    private void DrawReturningKey(Rect room, float y, float alpha)
    {
        Color color = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(InRoom(room, new Rect(.40f, y - .018f, .07f, .045f)),
            itemIcons[(int)Item.ParlorKey], ScaleMode.ScaleToFit);
        GUI.color = color;
    }

    private static void DrawMailSlot(Rect room)
    {
        var slot = InRoom(room, MailSlot);
        Fill(new Rect(slot.x + 3f, slot.y + 4f, slot.width, slot.height), new Color(0f, 0f, 0f, .62f));
        Fill(slot, new Color(.43f, .28f, .13f));
        DrawOutline(slot);
        Fill(new Rect(slot.x + slot.width * .075f, slot.y + slot.height * .37f,
            slot.width * .85f, slot.height * .27f), Ink);
        Fill(new Rect(slot.x + slot.width * .075f, slot.y + slot.height * .66f,
            slot.width * .85f, 1f), Brass);
    }

    private void OpenKeyPhoto()
    {
        movementBeforePhoto = playerMovement.canMove;
        playerMovement.canMove = false;
        keyPhotoOpen = true;
    }

    private void CloseKeyPhoto()
    {
        playerMovement.canMove = movementBeforePhoto;
        keyPhotoOpen = false;
    }

    private void DrawKeyPhotoCloseup()
    {
        var area = new Rect(0f, 0f, Screen.width, Screen.height);
        Fill(area, new Color(.065f, .045f, .06f));
        float width = Mathf.Min(area.width * .82f, area.height * .84f, 460f);
        float height = width * .71f;
        var panel = new Rect((area.width - width) * .5f, (area.height - height - 82f) * .5f, width, height + 82f);
        DrawPlate(panel);
        var photo = new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, height - 13f);
        GUI.DrawTexture(photo, keyPhotoArt ? keyPhotoArt : itemIcons[(int)Item.KeyPhoto], ScaleMode.ScaleToFit);
        GUI.Label(new Rect(panel.x + 14f, panel.y + height + 5f, panel.width - 28f, 30f),
            "On the back: FRONT DOOR. MAIL SLOT.", pocketLabel);
        if (GUI.Button(new Rect(panel.center.x - 68f, panel.yMax - 41f, 136f, 29f), "Put away"))
            CloseKeyPhoto();
    }
}
