using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Service;
using Mayday.Passengers;
using Mirror;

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

    public static float HydraulicControl(float command) { return command * svc.Authority; }
    public static float FlapTravel(float step) { return step * svc.ActuatorSpeed; }
    public static bool KettleReady(bool powered) { return powered && svc.HasWater; }
    public static bool WaterAvailable() { return svc.HasWater; }
    public static bool WasteAvailable() { return svc.CanFlush; }

    public static float WheelBrake(float command) => Turnaround.WheelBrake(command);
    public static float AirframeDrag(FlightSim sim) => svc.Drag(sim.FlapPos, sim.GearPos);
    public static float RequiredAlpha(float normal, FlightSim sim) => normal * svc.MassRatio / svc.Lift(sim.FlapPos);
    public static float StallThreshold(float normal, FlightSim sim) => svc.StallSpeed(normal, sim.FlapPos);

    public static float NetAcceleration(float normal) => svc.Acceleration(normal);

    static float nextWeigh;
    static void WeighAircraft()
    {
        if (Time.unscaledTime < nextWeigh) return;
        nextWeigh = Time.unscaledTime + .5f;

        int crew = 0;
        foreach (var player in PlayerNet.All)
            if (player && !player.IsDead && PlaneLayout.IsInside(player.EyePosition))
                crew++;

        float payload = 0, equipment = 0;
        var hold = PlaneLayout.CargoHoldBounds;
        hold.Expand(.4f); // Same tolerance as GameDirector.UpdateCounters.
        foreach (var identity in NetworkServer.spawned.Values)
        {
            if (!identity) continue;
            var item = identity.GetComponent<Item>();
            if (!item || item.InWorld) continue;
            var position = item.transform.position;
            if (!PlaneLayout.IsInside(position) &&
                !(hold.Contains(position) && PlaneLayout.UnderBayDeckBy(position) <= .4f)) continue;
            var info = item.Info;
            if (info == null) continue;
            float kg = Mathf.Max(0, info.mass);
            if (item is EdibleItem || (info.category == ItemCategory.Galley &&
                info.id != "cup_sleeve" && info.id != "cup" && info.id != "trash"))
            {
                var pack = item as ContainerItem;
                if (pack && info.containsCount > 0)
                {
                    var unit = pack.ContentsInfo;
                    if (unit != null)
                        kg = Turnaround.PackKg(kg, unit.mass, info.containsCount, item.Count);
                }
                payload += kg;
            }
            else if (info.category == ItemCategory.Luggage || item is Mayday.Airport.CargoItem)
                payload += kg;
            else
                equipment += kg;
        }

        // Trolley bins store counts. Meals in sockets are already network items.
        var cart = DrinkTrolley.Instance;
        if (cart && PlaneLayout.IsInside(cart.transform.position))
        {
            var stock = cart.Stock;
            payload += stock.water * ItemCatalog.Get("water_bottle").mass
                     + stock.soda * ItemCatalog.Get("soda_can").mass
                     + stock.burger * ItemCatalog.Get("burger").mass;
            if (stock.beer > 0) payload += stock.beer * ItemCatalog.Get("beer_bottle").mass;
        }
        var cabin = PassengerDirector.Instance;
        svc.Weigh(cabin ? cabin.OnBoard : 0, crew, PlaneTelemetry.TotalFuel, payload, equipment);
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
        UpdateTailNav(rig);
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

    static float PortX(int index) => (index - 1) * .38f;

    static void BuildPorts()
    {
        GroundPanel();
        // 0.76 scale: 2 mm plate, raised sockets under the curved cowl.
        Box(ports, new Vector3(0,0,-.0013f), new Vector3(2*HatchHalfWidth,2*HatchHalfHeight,.0026f), new Color(.065f,.10f,.13f));
        var colors = new[]
        {
            new Color(.04f, .63f, .99f),
            new Color(.86f, .49f, .13f),
            new Color(.81f, .15f, .31f)
        };
        for (int i = 0; i < 3; i++)
        {
            float x = PortX(i);
            var socket = Node(ports, names[i], new Vector3(x, -.035f, -.015f));
            var ring = Box(socket, Vector3.zero, new Vector3(.21f, .013f, .21f), colors[i], PrimitiveType.Cylinder);
            ring.localRotation = Quaternion.Euler(90, 0, 0);
            var cap = Box(socket, new Vector3(0,0,-.024f), new Vector3(.15f,.012f,.15f), Color.gray, PrimitiveType.Cylinder);
            cap.localRotation = ring.localRotation;
            Box(socket, new Vector3(0,0,-.040f), new Vector3(.14f,.038f,.010f), colors[i]);
            bars[i] = Box(ports, new Vector3(x, -.19f, -.0032f), new Vector3(.3f, .03f, .001f), colors[i]);
            labels[i] = Mark(ports, names[i], .37f, .071f);
            labels[i].enableAutoSizing = true;
            labels[i].fontSizeMin = .24f;
            labels[i].fontSizeMax = .48f;
            labels[i].transform.localPosition = new Vector3(x, .159f, -.004f);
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
            nextWeigh = 0;
            oldGear = PlaneTelemetry.GearDownCommand;
            oldFlaps = p.FlapSetting;
            BindNetwork();
        }

        if (NetworkServer.active) WeighAircraft();
        SyncCrew();
        AdjustBoarding();
        if (!ports)
            BuildPorts();
        float dt = Mathf.Min(.25f, Time.deltaTime);
        if (NetworkServer.active)
        {
            UpdateLampWear(dt*FlightPace.FaultRate);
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
            svc.Step(dt, Parked(), !p.OnGroundNow, k && k.Flowing, oldGear != PlaneTelemetry.GearDownCommand, oldFlaps != p.FlapSetting);
            oldGear = PlaneTelemetry.GearDownCommand;
            oldFlaps = p.FlapSetting;
            Broadcast();
        }
        else
            svc.MoveSpoilers(dt);
        Spoilers();
        var local = PlayerNet.Local;
        if (!local)
            return;
        var cam = PlayerCamera(local);
        if (!cam)
            return;
        bool accessible = AtControls(local) && !GameInput.Blocked;
        UpdateFlightDeck(cam.transform, accessible);
        if (svc.brokenLamps != 0) AimLandingLamp(local, cam.transform);
        if (ports && UpdateServiceHatch(local, cam.transform))
            UpdatePorts(local, cam.transform);
    }

    static void UpdatePorts(PlayerNet local, Transform view)
    {
        var hit = Aim(ports, view, -.055f);
        for (int i = 0; i < 3; i++)
        {
            int value = Mathf.Clamp(Mathf.RoundToInt(i == 0 ? svc.water : i == 1 ? svc.waste : svc.hyd), 0, 100);
            float x = PortX(i);
            bool over = Mathf.Abs(hit.x - x) < .177f && Mathf.Abs(hit.y) < .22f;
            // Never render a zero-scale mesh at the empty end of the gauge.
            var bar = bars[i];
            if (value > 0)
            {
                bar.localScale = new Vector3(.003f * value, .03f, .001f);
                bar.localPosition = new Vector3(x - .15f + .0015f * value, -.19f, -.0032f);
            }
            if (bar.gameObject.activeSelf != (value > 0)) bar.gameObject.SetActive(value > 0);
            labels[i].text = !linked ? Tr("СВЯЗЬ") : (over && !Parked() ? Tr("ТОРМ.") : svc.work == i + 1 ? Tr("СТОП") : Tr(names[i])) + " " + value.ToString("0") + "%";
            if (!over) continue;
            bool parked = Parked();
            bool hose = parked && HasHose(local);
            Hint(ports.Find(names[i]), !parked ? Tr("Включите стояночный тормоз") : !hose ? Tr("Возьмите шланг топливозаправщика") : svc.work == i + 1 ? Tr("Остановить обслуживание") : i == 0 ? Tr("Заправить воду") : i == 1 ? Tr("Откачать отходы") : Tr("Обслужить гидравлику"));
            if (hose && GameInput.InteractDown)
                Request((byte)(i + 1));
        }
    }
}
