using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mayday.Service;
using Mayday.Rendering;
using static CockpitLayout;

public static partial class CrewOps
{
    static byte lights = DeckRules.DefaultLights;

    public static bool LandingPower()
    {
        return EnabledLamp(3) && PlaneTelemetry.BatteryOn && !PlaneTelemetry.Crashed;
    }

    static Transform housing;
    static readonly string[] lampNames =
    {
        "МАЯК",
        "СТРОБ",
        "БАНО",
        "ПОСАД",
        "РУЛЁЖ"
    };
    static readonly string[] lampTips =
    {
        "Проблесковый маяк",
        "Стробоскопы",
        "Бортовые огни",
        "Посадочные фары",
        "Рулёжные фары"
    };
    static TMPro.TextMeshPro autopilotInfo;
    static float nextClean;

    static bool EnabledLamp(int i)
    {
        return (lights & (1 << i)) != 0;
    }

    public static float Boost(float value, int slot)
    {
        return EnabledLamp(slot < 2 ? slot : slot < 4 ? 2 : 3) ? value * (slot == 2 ? 5f : 1f) : 0;
    }

    public static float SwitchLight(float value, Light l)
    {
        if (!outside || !l)
            return value;
        int i = l == outside.beaconLight || l == outside.beaconBellyLight ? 0 : l == outside.navLeftLight || l == outside.navRightLight ? 2 : l == outside.landingLeftLight || l == outside.landingRightLight ? 3 : 1;
        if (i == 1) SetFlashRange(l);
        return EnabledLamp(i) ? value * (i == 1 ? 5f : l == outside.navLeftLight ? 2.5f : 1f) : 0;
    }

    static void MountCockpit()
    {
        housing = Node(visor.parent, "Каркас потолка", Vector3.zero);
        housing.position = new Vector3(0, 4.49f, 16.06f);
        housing.rotation = visor.rotation;
        housing.localScale = visor.localScale / PanelScale;
        Ledge(-1);
        Ledge(1);

        MountMainPanel();
        MoveManuals();
        MountHorn();
        foreach (var obj in UnityEngine.Object.FindObjectsByType<PlaneExteriorLights>(FindObjectsSortMode.None))
            outside = obj;
        MountMasterSwitches();
        MountKeys();
        var front = Node(housing, "Автопилот", Vector3.zero);
        front.position = visor.TransformPoint(new Vector3(Glare.ApX, Glare.ApY, Glare.ApZ));
        front.rotation = visor.rotation;
        autopilotInfo = Mark(front, "АП", .142f, .025f);
        autopilotInfo.transform.localPosition = new Vector3(Glare.ApLabelX, Glare.ApLabelY, (Glare.Face - Glare.ApZ)*PanelScale - LabelGap);
        foreach (var ctrl in UnityEngine.Object.FindObjectsByType<CockpitControl>(FindObjectsSortMode.None))
        {
            if (ctrl.name == "ApButton")
            {
                apTarget = ctrl;
                ctrl.transform.position = front.TransformPoint(new Vector3(0, Glare.ApHitY, -.008f));
                ctrl.transform.rotation = Quaternion.Euler(0, 180, 0);
                ctrl.range = 3.2f;
                foreach (var r in ctrl.GetComponentsInChildren<Renderer>(true))
                    r.forceRenderingOff = true;
                var aim = ctrl.GetComponent<BoxCollider>();
                if (aim)
                {
                    aim.center = new Vector3(0, 0, .03f);
                    aim.size = new Vector3(Glare.ApHitWidth, Glare.ApHitHeight, Glare.ApHitDepth);
                }
            }

            if (ctrl.name == "BeltButton")
            {
                MoveControl(ctrl.transform, overhead, Roof.BeltX, Roof.BeltY, "РЕМНИ", .062f);
                ctrl.transform.localScale = Vector3.one * (Roof.BeltScale / ctrl.transform.parent.lossyScale.x);
            }
        }

        MountSwitches(front);
        // Change only the original reverse button after copying the round PA button.
        foreach (var ctrl in UnityEngine.Object.FindObjectsByType<CockpitControl>(FindObjectsSortMode.None))
            if (ctrl.name == "R_Button")
                RectangleReverse(ctrl.transform);
        if (panel.buttons != null)
            foreach (var b in panel.buttons)
                if (b != null && b.t && (b.t.name == "ApButton" || b.t.name == "BeltButton"))
                    b.restPos = b.t.localPosition;
        Debug.Log("[CrewOps] overhead controls mounted");
    }

    static void UpdateCockpit(Transform view, bool accessible)
    {
        if (!overhead || !visor)
            return;
        if (!housing || housing.parent != visor.parent)
            MountCockpit();
        if (Time.unscaledTime >= nextClean)
        {
            nextClean = Time.unscaledTime + 1;
            HideRetiredProps();
        }

        if (autopilotSwitch != null)
        {
            autopilotSwitch.Show(aircraft.ApEngaged);
            var interactor = PlayerNet.Local.Interactor;
            if (accessible && apTarget)
            {
                var aim = apTarget.GetComponent<BoxCollider>();
                RaycastHit apHit;
                bool targeted = interactor && object.ReferenceEquals(interactor.Target, apTarget);
                if (targeted || (aim && aim.Raycast(new Ray(view.position, view.forward), out apHit, apTarget.range)))
                    Hint(autopilotSwitch.root, aircraft.ApEngaged ? Tr("Выключить автопилот") : Tr("Включить автопилот"));
            }
        }

        if (lockSwitch != null)
            lockSwitch.Show(locked);
        if (callButton)
            callButton.localPosition = new Vector3(0, 0, PublicAddress.IsHolder(PlayerNet.Local.netId) ? Pedestal.CallDown : Pedestal.CallUp);
        if (autopilotInfo)
        {
            autopilotInfo.text = aircraft.ApEngaged ? Tr("АП  ВКЛ") : Tr("АП  ВЫКЛ");
            autopilotInfo.color = aircraft.ApEngaged ? Color.green : goldInk;
        }

        var hit = Aim(overhead, view, Roof.LampHitZ);
        if (deckSwitch != null && deckSwitch.root)
        {
            bool deckOn = EnabledLamp(5);
            deckSwitch.Show(deckOn);
            if (accessible && !MenuUp && Mathf.Abs(hit.x-Roof.DeckLightX)<.046f && Mathf.Abs(hit.y-Roof.SwitchY)<.039f)
            {
                Hint(deckSwitch.root,Tr(deckOn ? "Выключить свет в кабине" : "Включить свет в кабине"));
                if (GameInput.InteractDown) Request(38);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            bool on = EnabledLamp(i);
            var sw = lightSwitches[i];
            if (sw == null)
                continue;
            sw.Show(on);
            if (accessible && !MenuUp && Mathf.Abs(hit.x - LightX(i)) < Roof.LampHalfWidth && Mathf.Abs(hit.y - Roof.LampHitY) < Roof.LampHalfHeight)
            {
                Hint(sw.root, Tr(lampTips[i]) + (on ? Tr(" • выключить") : Tr(" • включить")));
                if (GameInput.InteractDown)
                    Request((byte)(20 + i));
            }
        }

        UpdateKeys(view, accessible);
        UpdateMainPanel(view, accessible);
    }

    static void UpdateFlightDeck(Transform view, bool accessible)
    {
        if (visor)
        {
            UpdatePedestal(view, accessible);
            UpdateDisplays(view, accessible);
            CabinView(view, accessible);
            UpdateCockpit(view, accessible);
        }
    }
}
