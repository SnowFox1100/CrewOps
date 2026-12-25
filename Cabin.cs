using UnityEngine;
using Mayday.Service;
using Mayday;
using Mayday.Systems;
using Mirror;

public static partial class CrewOps
{
    static DoorSystem cabin;
    static bool locked;
    static AudioClip song;
    static AudioSource speaker;
    static double started, playing;
    static bool cabinError;
    static float retryMusic;

    public static void FitDoor(DoorSystem d)
    {
        if (!d || d.doors == null || d.doors.Length <= 4 || d.doors[4] == null)
            return;
        var leaf = d.cockpitLeaf;
        if (!leaf)
            foreach (var tr in d.transform.root.GetComponentsInChildren<Transform>(true))
                if (tr.name == "Door_Cockpit")
                {
                    leaf = tr;
                    break;
                }

        if (!leaf)
            return;
        d.cockpitLeaf = leaf;
        if (d.cockpitHingeDeck.sqrMagnitude < 1)
            d.cockpitHingeDeck = leaf.position + Vector3.forward * .06f;
        if (d.cockpitHingeGalley.sqrMagnitude < 1)
            d.cockpitHingeGalley = leaf.position;
        if (d.cockpitCurtain)
            d.cockpitCurtain.gameObject.SetActive(false);
        d.cockpitCurtain = null;
        leaf.gameObject.SetActive(true);
        cabin = d;
        cabinError = false;
        locked = false;
        started = playing = 0;
        SetDoorCode(null);
        if (!leaf.GetComponent<BoxCollider>())
        {
            var c = leaf.gameObject.AddComponent<BoxCollider>();
            c.center = new Vector3(-.55f, 1.25f, .03f);
            c.size = new Vector3(1.075f, 2.46f, .074f);
        }

        Debug.Log("[CrewOps] cockpit door " + leaf.position + " hinges " + d.cockpitHingeDeck + " " + d.cockpitHingeGalley);
    }

    public static bool Deny(DoorId door, PlayerNet user)
    {
        return door == DoorId.Cockpit && locked && cabin && !cabin.IsOpen(door);
    }

    static bool Inside(PlayerNet u)
    {
        return u && !u.IsDead && u.EyePosition.z > 14.03f && Mathf.Abs(u.EyePosition.x) < 3;
    }

    static void DoorAction(PlayerNet u, byte id)
    {
        if (!cabin || !u || u.IsDead)
            return;
        if (id == 10 && Inside(u) && !cabin.IsOpen(DoorId.Cockpit))
        {
            locked = !locked;
            ControlSound(u,lockPad,"switch_click",locked);
        }
        if (id == 9 && !locked && Vector3.Distance(u.EyePosition, cabin.cockpitLeaf.TransformPoint(new Vector3(-.55f, 1.25f, 0))) < 2.8f)
            cabin.ServerToggle(DoorId.Cockpit, u);
    }

    static void DoorView(Transform view)
    {
        if (!cabin || !cabin.cockpitLeaf)
            return;
        bool open = cabin.IsOpen(DoorId.Cockpit);
        ShowDoorLight(cabin.cockpitLeaf, locked && !open);
        if (KeypadView(view, open) || MenuUp || PlayerNet.Local.IsSeated)
            return;
        var leaf = cabin.cockpitLeaf;
        var col = leaf.GetComponent<BoxCollider>();
        RaycastHit hit;
        if (col && col.Raycast(new Ray(view.position, view.forward), out hit, 2.4f))
        {
            Hint(leaf, locked ? Tr("Дверь заперта") : open ? Tr("Закрыть дверь кабины") : Tr("Открыть дверь кабины"));
            if (GameInput.InteractDown && !locked)
                Request(9);
        }
    }

    static void CabinView(Transform view, bool accessible)
    {
        if (!cabinError)
            try
            {
                DoorView(view);
            }
            catch (System.Exception e)
            {
                cabinError = true;
                Debug.LogWarning(e);
            }

        try
        {
            Music(view, accessible);
        }
        catch (System.Exception e)
        {
            retryMusic = Time.unscaledTime + 5;
            if (songText)
                songText.text = Tr("ОШИБКА");
            Debug.LogWarning("[CrewOps] Music " + e);
        }
    }

    public static float PilotViewLimit(float limit, Mayday.Players.PlayerSeating seat)
    {
        return DeckRules.SeatYaw(limit, seat.IsPilotSeat);
    }

    public static void CheckGalley(DoorSystem doors)
    {
        if (!NetworkServer.active || !doors.IsOpen(DoorId.Cockpit))
            return;
        doors.NetworkcockpitSwingIn = false;
        foreach (var fridge in Object.FindObjectsByType<FridgeStation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            for (int i = 0; i < 2; i++)
                if (fridge.DoorOpen(i))
                    fridge.ServerToggleDoor(i);
    }

    public static bool BlockFridge(bool opening)
    {
        return cabin && DeckRules.FridgeBlocked(opening, cabin.IsOpen(DoorId.Cockpit));
    }
}
