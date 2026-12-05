using UnityEngine;

public sealed partial class HallSearchPuzzles
{
    private GUIStyle pocketLabel;
    private GUIStyle compactDialogue;
    private Texture2D[] itemIcons;

    private void BuildQuestStyles()
    {
        pocketLabel = new GUIStyle(theme.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
        compactDialogue = new GUIStyle(theme.label) { fontSize = 14, wordWrap = true };
        itemIcons = new[]
        {
            null,
            MakeItemIcon(new Color32(239, 180, 83, 255), new[]
            {
                "  ###       ", " #   #      ", " #   ###### ", " #   #####  ",
                "  ###  # #  ", "            "
            }),
            MakeItemIcon(new Color32(218, 91, 75, 255), new[]
            {
                "            ", " ##      ## ", " ########## ", " ########## ",
                " ##      ## ", "            "
            }),
            MakeItemIcon(new Color32(218, 226, 225, 255), new[]
            {
                "            ", "    ######  ", " ########## ", " ####       ",
                " ##         ", "            "
            }),
            MakeItemIcon(new Color32(159, 188, 180, 255), new[]
            {
                "            ", " ########## ", " ##  ##  ## ", " ##  ##  ## ",
                " ########## ", "            "
            }),
            MakeItemIcon(new Color32(227, 198, 154, 255), new[]
            {
                " ########## ", " #        # ", " #  ####  # ", " # ##     # ",
                " #        # ", " ########## "
            }),
            MakeItemIcon(new Color32(174, 202, 200, 255), new[]
            {
                "  ####      ", " ##  #      ", " ##  ###### ", "  #### ###  ",
                "       # #  ", "            "
            })
        };
    }

    private Texture2D MakeItemIcon(Color ink, string[] pixels)
    {
        var icon = new Texture2D(12, 12, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point
        };
        icon.SetPixels(new Color[144]);
        for (int y = 0; y < pixels.Length; y++)
        for (int x = 0; x < pixels[y].Length; x++)
            if (pixels[y][x] == '#')
                icon.SetPixel(x, 8 - y, ink);
        icon.Apply();
        themeTextures.Add(icon);
        return icon;
    }

    private void DrawHallMarker()
    {
        if (view != View.House || !InHall)
            return;

        if (power && (!sawKitchen || NearKitchen()))
            DrawKitchenMarker();
    }

    private bool NearKitchen()
    {
        Vector3 distance = player.position - kitchenDoor.transform.position;
        return new Vector2(distance.x, distance.z).sqrMagnitude <= Reach * Reach;
    }

    private void DrawKitchenMarker()
    {
        var door = kitchenDoor.transform.position;
        var point = hallCamera.WorldToScreenPoint(door + new Vector3(0f, -.40f, -.42f));
        if (point.z <= 0)
            return;

        const float width = 144f;
        float maxX = Mathf.Max(8f, Screen.width - width - 8f);
        float x = Mathf.Clamp(point.x - width * .5f, 8f, maxX);
        float y = Mathf.Clamp(Screen.height - point.y - 43f, 76f, Screen.height - 137f);
        var marker = new Rect(x, y, width, 33f);
        bool near = NearKitchen();
        string text = near ? "Enter Kitchen" : "Kitchen";
        if (!near && point.x < width * .5f) text = "‹  " + text;
        if (!near && point.x > Screen.width - width * .5f) text += "  ›";

        if (dragged == Item.None && GUI.Button(marker, text))
        {
            if (near) EnterKitchen();
            else Say("Move along the hall toward the amber light.");
        }
    }

    private void DrawAvailablePickups(Rect room)
    {
        if (settings || dragged != Item.None)
            return;

        if (view == View.House && InHall)
        {
            if (keyExposed)
                DrawHallPickup(looseTile, Item.BrassKey);
            if (boxUnlocked && !hasFuse && !power)
                DrawHallPickup(tinBox, Item.RedFuse);
        }
        else if (view == View.Kitchen && knifeOffered && !hasKnife && !iceBroken)
        {
            var knife = InRoom(room, new Rect(.335f, .70f, .055f, .055f));
            GUI.DrawTexture(knife, itemIcons[(int)Item.ButterKnife], ScaleMode.ScaleToFit);
            DrawPickup(new Vector2(room.width * .37f, room.height * .79f), Item.ButterKnife, true, knife);
        }
        else if (view == View.Freezer && iceBroken && !hasTape)
        {
            DrawPickup(new Vector2(room.width * .56f, room.height * .86f), Item.VhsTape, true);
        }
    }

    private void DrawHallPickup(Collider prop, Item item)
    {
        Vector3 position = prop.bounds.center;
        Vector3 screen = hallCamera.WorldToScreenPoint(position + Vector3.up * .40f);
        if (screen.z <= 0 || screen.x < 0 || screen.x > Screen.width ||
            screen.y < 0 || screen.y > Screen.height)
            return;

        Vector3 offset = player.position - position;
        bool near = offset.x * offset.x + offset.z * offset.z <= Reach * Reach;
        DrawPickup(new Vector2(screen.x, Screen.height - screen.y), item, near);
    }

    private void DrawPickup(Vector2 point, Item item, bool near, Rect? picturedItem = null)
    {
        const float width = 126f;
        var bounds = new Rect(Mathf.Clamp(point.x - width * .5f, 8f, Screen.width - width - 8f),
            point.y - 16f, width, 32f);
        var e = Event.current;
        bool hover = bounds.Contains(e.mousePosition) ||
            (picturedItem.HasValue && picturedItem.Value.Contains(e.mousePosition));
        GUI.Box(bounds, GUIContent.none, hover ? raisedTag : quietTag);
        GUI.DrawTexture(new Rect(bounds.x + 5, bounds.y + 5, 22, 22), itemIcons[(int)item]);
        GUI.Label(new Rect(bounds.x + 31, bounds.y + 3, bounds.width - 34, 26), ItemName(item), pocketLabel);
        if (e.type != EventType.MouseDown || e.button != 0 || !hover)
            return;

        e.Use();
        if (!near)
        {
            Say("Move closer to pick that up.");
            return;
        }

        switch (item)
        {
            case Item.BrassKey:
                keyExposed = false;
                hasKey = true;
                break;
            case Item.RedFuse:
                hasFuse = true;
                break;
            case Item.ButterKnife:
                hasKnife = true;
                break;
            case Item.VhsTape:
                hasTape = true;
                break;
            case Item.KeyPhoto:
                keyPhotoTaken = true;
                hasKeyPhoto = true;
                OpenKeyPhoto();
                break;
            case Item.ParlorKey:
                parlorKeyTaken = true;
                hasParlorKey = true;
                break;
        }

        HouseAudio.Play(HouseAudio.Cue.Pickup);
        Say("Picked up: " + ItemName(item) + ".");
    }
}
