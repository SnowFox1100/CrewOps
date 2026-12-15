using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mayday.Service;
using Mirror;
using System.Collections.Generic;

public static partial class CrewOps
{
    static Turnaround svc = new Turnaround();
    static Transform ports;
    static Transform[] bars = new Transform[3];
    static TMPro.TextMeshPro[] labels = new TMPro.TextMeshPro[3];
    static readonly string[] names =
    {
        "ВОДА",
        "СТОКИ",
        "ГИДР."
    };
    static readonly string[] modes =
    {
        "АВТО",
        "УБР",
        "ВЗЛ",
        "ПОС"
    };
    static PlaneFlight aircraft;
    static bool oldGear;
    static int oldFlaps;

    static bool Parked()
    {
        return aircraft && aircraft.OnGroundNow && Mathf.Abs(aircraft.AlongNoseSpeed) < .5f && PlaneTelemetry.ParkingBrake;
    }

    public static float GearTime(float normal)
    {
        return svc.GearTime(normal);
    }

    public static float Drag(float normal)
    {
        return svc.Drag(normal);
    }

    public static void Flush()
    {
        svc.Flush();
    }

    public static bool Manual(PlaneFlight p)
    {
        if (svc.mode == 0 || p.ApLandFlying || p.ApLandArmed)
            return false;
        byte val = (byte)(svc.mode - 1);
        if (p.FlapSetting != val)
            p.NetworkflapSetting = val;
        return true;
    }

    static Transform[] original = new Transform[2];
    static Vector3[] home = new Vector3[2];

    public static void Extend(ExteriorAnimator rig, float setting)
    {
        float t = Mathf.Clamp01(setting * .5f);
        for (int i = 0; i < 2; i++)
        {
            var h = i == 0 ? rig.flapL : rig.flapR;
            if (h == null || !h.t || !h.t.parent)
                continue;
            var part = h.t;
            if (original[i] != part)
            {
                original[i] = part;
                home[i] = part.localPosition;
                Debug.Log("[CrewOps] flap " + part.name + " " + part.position);
            }

            var delta = new Vector3(0, -.045f * t * t, -.28f * t);
            part.localPosition = home[i] + part.parent.InverseTransformVector(delta);
        }
    }

    static Transform speedRoot;

    static void BuildPorts()
    {
        GroundPanel();
        Box(ports, new Vector3(0, 0, .098f), new Vector3(1.13f, .48f, .19f), new Color(.23f, .27f, .28f));
        Box(ports, Vector3.zero, new Vector3(1.17f, .52f, .09f), new Color(.065f, .10f, .13f));
        var colors = new[]
        {
            new Color(.04f, .63f, .99f),
            new Color(.86f, .49f, .13f),
            new Color(.81f, .15f, .31f)
        };
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * .38f;
            var socket = Node(ports, names[i], new Vector3(x, -.035f, -.062f));
            var ring = Box(socket, Vector3.zero, new Vector3(.21f, .048f, .21f), colors[i], PrimitiveType.Cylinder);
            ring.localRotation = Quaternion.Euler(90, 0, 0);
            var cap = Box(socket, new Vector3(0, 0, -.055f), new Vector3(.15f, .032f, .15f), Color.gray, PrimitiveType.Cylinder);
            cap.localRotation = ring.localRotation;
            Box(socket, new Vector3(0, 0, -.097f), new Vector3(.14f, .038f, .04f), colors[i]);
            bars[i] = Box(ports, new Vector3(x, -.19f, -.05f), new Vector3(.3f, .03f, .012f), colors[i]);
            labels[i] = Mark(ports, names[i], .37f, .071f);
            labels[i].enableAutoSizing = true;
            labels[i].fontSizeMin = .24f;
            labels[i].fontSizeMax = .48f;
            labels[i].transform.localPosition = new Vector3(x, .159f, -.064f);
        }

        Debug.Log("[CrewOps] service ports " + ports.position);
    }

    static bool armed, hadAir;

    public static float Touch(float strength)
    {
        return strength * (1 + .45f * System.Math.Min(1, strength * 2));
    }

    static void Systems()
    {
        var p = PlaneFlight.Instance;
        if (!p)
        {
            aircraft = null;
            return;
        }

        if (aircraft != p)
        {
            if (ports)
                UnityEngine.Object.Destroy(ports.gameObject);
            ports = null;
            ResetLocalDeck();
            aircraft = p;
            svc = new Turnaround();
            oldGear = PlaneTelemetry.GearDownCommand;
            oldFlaps = p.FlapSetting;
            BindNetwork();
        }

        SyncCrew();
        AdjustBoarding();
        if (!ports)
            BuildPorts();
        float dt = Mathf.Min(.25f, Time.deltaTime);
        if (NetworkServer.active)
        {
            ServiceWatch();
            if (!Avionics)
                armed = false;
            if (armed && hadAir && p.OnGroundNow)
            {
                if (!PlaneTelemetry.Crashed && PlaneTelemetry.GroundSpeed > 8)
                    svc.spoiler = 2;
                armed = false;
            }

            hadAir = !p.OnGroundNow;
            var k = HotWaterMachine.Current;
            svc.UpdateFlaps(dt, p.FlapSetting);
            svc.Step(dt, Parked(), !p.OnGroundNow, k && k.Flowing, oldGear != PlaneTelemetry.GearDownCommand, oldFlaps != p.FlapSetting);
            oldGear = PlaneTelemetry.GearDownCommand;
            oldFlaps = p.FlapSetting;
            Broadcast();
        }
        else
            svc.brake = Mathf.MoveTowards(svc.brake, svc.spoiler * .5f, dt);
        Spoilers();
        var local = PlayerNet.Local;
        if (!local)
            return;
        var cam = Camera.main;
        if (!cam)
            cam = local.GetComponentInChildren<Camera>();
        if (!cam)
            return;
        bool accessible = AtControls(local) && !GameInput.Blocked;
        UpdateFlightDeck(cam.transform, accessible);
        if (!ports)
            return;
        var hit = Aim(ports, cam.transform, -.14f);
        for (int i = 0; i < 3; i++)
        {
            float value = i == 0 ? svc.water : i == 1 ? svc.waste : svc.hyd;
            float x = (i - 1) * .38f;
            bool over = Mathf.Abs(hit.x - x) < .177f && Mathf.Abs(hit.y) < .22f && !MenuUp && !GameInput.Blocked && NearPorts(local);
            bars[i].localScale = new Vector3(.003f * value, .03f, .012f);
            bars[i].localPosition = new Vector3(x - .15f + .0015f * value, -.19f, -.05f);
            labels[i].text = !linked ? "СВЯЗЬ" : (over && !Parked() ? "ТОРМ." : svc.work == i + 1 ? "СТОП" : names[i]) + " " + value.ToString("0") + "%";
            if (over)
                Hint(ports.Find(names[i]), !Parked() ? "Включите стояночный тормоз" : !HasHose(local) ? "Возьмите шланг топливозаправщика" : svc.work == i + 1 ? "Остановить обслуживание" : i == 0 ? "Заправить воду" : i == 1 ? "Откачать отходы" : "Обслужить гидравлику");
            if (over && Parked() && HasHose(local) && GameInput.InteractDown)
                Request((byte)(i + 1));
        }
    }
}
