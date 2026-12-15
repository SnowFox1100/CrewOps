using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mayday.Service;
using Mirror;
using System.Collections.Generic;
using T = Mayday.PlaneTelemetry;
using static CockpitLayout;

public static partial class CrewOps
{
    static bool Avionics => T.BatteryOn && (!NavScreenFault.Instance || !NavScreenFault.Instance.Broken);

    static Transform selector, brake, gearPlate, parkPlate;

    static Transform Plate(string name, Vector3 pos, float angle, float width, float height, float slotX)
    {
        var t = Node(housing, name, Vector3.zero);
        t.position = pos;
        t.rotation = Quaternion.Euler(angle, 0, 0);
        Box(t, new Vector3(0, 0, .048f), new Vector3(width, height, .095f), metal);
        Box(t, new Vector3(slotX, 0, -.003f), new Vector3(.033f, height * .73f, .009f), Color.black);
        return t;
    }

    static Renderer gearUpLamp, gearDownLamp;

    static Renderer GearLens(float y)
    {
        var lens = Box(gearPlate, new Vector3(Dashboard.LampX, y, -.011f), new Vector3(.033f, .006f, .033f), Color.white, PrimitiveType.Cylinder);
        lens.localRotation = Quaternion.Euler(90, 0, 0);
        return lens.GetComponent<Renderer>();
    }

    static Renderer[] scopes;

    static void MountMainPanel()
    {
        var radars = new System.Collections.Generic.List<Renderer>();
        var center = Node(housing, "Центральная панель", Vector3.zero);
        center.position = new Vector3(Dashboard.X, Dashboard.Y, Dashboard.Z);
        center.rotation = Quaternion.identity;
        Box(center, new Vector3(0, 0, .032f), new Vector3(CenterWidth, Dashboard.Height, Dashboard.Depth), metal);
        Box(center, new Vector3(DisplayLayout.CenterX - Dashboard.X, DisplayLayout.CenterY - Dashboard.Y, DisplayLayout.CenterZ - Dashboard.Z + .059f), new Vector3(.56f, .324f, .023f), Color.black);
        gearPlate = Plate("Шасси", new Vector3(Dashboard.GearX, Dashboard.GearY, Dashboard.GearZ), 0, Dashboard.GearWidth, Dashboard.GearHeight, Dashboard.SelectorX);
        LabelAt(gearPlate, "УБР", .082f, Dashboard.LampY, .09f, .028f);
        LabelAt(gearPlate, "ВЫП", .082f, -Dashboard.LampY, .09f, .028f);
        gearUpLamp = GearLens(Dashboard.LampY);
        gearDownLamp = GearLens(-Dashboard.LampY);
        selector = Node(gearPlate, "Селектор", Vector3.zero);
        Box(selector, new Vector3(0, 0, -.045f), new Vector3(.022f, .023f, .09f), Color.gray);
        Box(selector, new Vector3(0, 0, -.099f), new Vector3(.089f, .026f, .089f), Color.black, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0, 0, 90);
        parkPlate = Plate("Стояночный тормоз", new Vector3(Pedestal.BrakeX, Pedestal.BrakeY, Pedestal.BrakeZ), Pedestal.BrakePitch, Pedestal.BrakeWidth, Pedestal.BrakeHeight, Pedestal.HandleX);
        brake = Node(parkPlate, "Ручка", new Vector3(Pedestal.HandleX, 0, 0));
        Box(brake, new Vector3(0, 0, .039f), new Vector3(.019f, .019f, .088f), Color.gray);
        Box(brake, Vector3.zero, new Vector3(.133f, .074f, .028f), new Color(.19f, .21f, .23f));
        Mark(brake, "ТОРМОЗ", .122f, .026f).transform.localPosition = new Vector3(0, 0, -.016f);
        MountBrakeLight();
        foreach (var t in panel.transform.root.GetComponentsInChildren<Transform>(true))
        {
            var n = t.name;
            if (n == "PA_Sign_Galley")
            {
                t.gameObject.SetActive(false);
                continue;
            }

            if (n == "OverheadBezel")
                FitTablet(t);
            if (n == "NavScreen")
            {
                weatherScreen = t;
                var surfaceNode = t.Find("NavDisplaySurface");
                weatherSurface = surfaceNode ? surfaceNode.gameObject : null;
                weatherFace = t.GetComponent<Renderer>();
                if (screens[2] != null && screens[2].root)
                    screens[2].FitWeather(t);
                ShowWeather(false);
            }

            if (n == "Gauge_Airspeed2" || n.StartsWith("ANCHOR_Plate_speed_R"))
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.forceRenderingOff = true;
                foreach (var col in t.GetComponentsInChildren<Collider>(true))
                    col.enabled = false;
            }

            if (t.parent && t.parent.name == "InstrumentPanel")
            {
                if (n == "RadarScope_L" || n == "RadarScope_R")
                {
                    t.position = new Vector3(n.EndsWith("_L") ? -Dashboard.RadarX : Dashboard.RadarX, Dashboard.RadarY, Dashboard.RadarZ);
                    t.localScale = Vector3.one * Dashboard.RadarScale;
                    var socket = Box(center, Vector3.zero, new Vector3(.358f, .104f, .358f), metal, PrimitiveType.Cylinder);
                    socket.position = t.position + Vector3.forward * .109f;
                    socket.rotation = Quaternion.Euler(90, 0, 0);
                }

                if (n.StartsWith("FaultLamp_") && n.Length == 12)
                {
                    int index = n[11] - '1' + (n[10] == 'R' ? 3 : 0);
                    if (index >= 0 && index < 6)
                    {
                        float x = MainShiftX + (index - 2.5f) * Dashboard.FaultStep;
                        t.position = new Vector3(x, Dashboard.FaultY, Dashboard.FaultZ);
                        t.localScale = Vector3.one * Dashboard.FaultScale;
                        Mark(center, (index + 1).ToString(), .026f, .027f).transform.localPosition = new Vector3(x - Dashboard.X - .056f, Dashboard.FaultY - Dashboard.Y + .001f, Dashboard.FaultZ - Dashboard.Z - .026f);
                    }
                }

                if (n == "Gauge_Fuel" || n == "Gauge_Attitude" || n == "Gauge_Airspeed")
                {
                    t.position = new Vector3(n == "Gauge_Fuel" ? Dashboard.FuelX : n == "Gauge_Attitude" ? Dashboard.HorizonX : Dashboard.SpeedX, Dashboard.GaugeY, Dashboard.GaugeZ);
                    t.localScale = Vector3.one * (n == "Gauge_Airspeed" ? Dashboard.SpeedScale : Dashboard.GaugeScale);
                }

                if (n.StartsWith("ANCHOR_Plate_fuel") || n.StartsWith("ANCHOR_Plate_speed_L"))
                    t.position = new Vector3(n.Contains("fuel") ? Dashboard.FuelX : Dashboard.SpeedX, Dashboard.GaugeY - .102f, Dashboard.GaugeZ - .006f);
            }

            if (n == "ManualPocket_R")
            {
                RemoveRightHolder(t);
                continue;
            }

            if (n == "RadarScope_L" || n == "RadarScope_R")
                radars.AddRange(t.GetComponentsInChildren<Renderer>(true));
            if (n == "GearButton" || n == "Handbrake")
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.forceRenderingOff = true;
                foreach (var c in t.GetComponentsInChildren<Collider>(true))
                    c.enabled = false;
            }

            FitExteriorPart(t, n);
        }

        scopes = radars.ToArray();
        Beam(aircraft.transform, -1, false);
        Beam(aircraft.transform, 1, false);
    }

    static void UpdateMainPanel(Transform view, bool accessible)
    {
        StowNose();
        bool failed = NavScreenFault.Instance && NavScreenFault.Instance.Broken;
        if (scopes != null)
            foreach (var r in scopes)
                if (r)
                    r.forceRenderingOff = failed;
        if (!Avionics)
        {
            armed = false;
            autopilotInfo.text = "";
            if (failed)
            {
                fine = false;
                trim = 0;
                status.text = "";
            }

            if (Mirror.NetworkServer.active && aircraft.ApEngaged)
            {
                var p = PlaneFlight.FindPilot() ?? PlaneFlight.FindCopilot();
                if (p)
                    aircraft.ServerDisengageAp(p, p.EyePosition);
            }
        }

        UpdateLandingLights();
        bool down = T.GearDownCommand, on = T.ParkingBrake;
        selector.localPosition = new Vector3(Dashboard.SelectorX, down ? -Dashboard.SelectorTravel : Dashboard.SelectorTravel, 0);
        brake.localPosition = new Vector3(Pedestal.HandleX, 0, on ? Pedestal.BrakeOn : Pedestal.BrakeOff);
        ShowBrakeLight(on);
        if (gearUpLamp)
            Paint(gearUpLamp, T.BatteryOn && T.GearPosition < .03f ? Color.white : metal);
        if (gearDownLamp)
            Paint(gearDownLamp, T.BatteryOn && T.GearPosition > .97f ? Color.green : metal);
        if (!accessible || MenuUp || GameInput.Blocked)
            return;
        var g = Aim(gearPlate, view, Dashboard.GearAimZ);
        var b = Aim(parkPlate, view, brake.localPosition.z);
        if (Mathf.Abs(g.x - Dashboard.SelectorX) < Dashboard.GearHalfWidth && Mathf.Abs(g.y) < Dashboard.GearHalfHeight)
        {
            Hint(selector, down ? "Убрать шасси" : "Выпустить шасси");
            if (GameInput.InteractDown)
                Request(14);
        }
        else if (Mathf.Abs(b.x - Pedestal.HandleX) < Pedestal.BrakeHalfWidth && Mathf.Abs(b.y) < Pedestal.BrakeHalfHeight)
        {
            Hint(brake, on ? "Снять со стояночного тормоза" : "Включить стояночный тормоз");
            if (GameInput.InteractDown)
                Request(15);
        }
    }
}
