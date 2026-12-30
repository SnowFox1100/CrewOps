using T = Mayday.PlaneTelemetry;
using UnityEngine;
using Mayday;
using Mayday.Rendering;
using Mayday.Flight;

public static partial class CrewOps
{
    static Transform[] lenses = new Transform[4];
    static PlaneExteriorLights outside;

    public static bool NavOn() { return EnabledLamp(2); }
    public static bool StrobeOn() { return EnabledLamp(1); }
    public static bool BeaconOn() { return EnabledLamp(0); }

    static Light tailNav;
    static Renderer tailLens;
    static MaterialPropertyBlock tailPaint;
    static ExteriorAnimator tailRig;

    static void SetFlashRange(Light light)
    {
        if (light && light.range < 22f) light.range = 22f;
    }

    static void UpdateTailNav(ExteriorAnimator rig)
    {
        if (!tailNav || tailRig != rig)
        {
            if (rig.flapR == null || !rig.flapR.t) return;
            var root = rig.flapR.t.parent;
            var strobe = root.Find("Strobe_Tail");
            if (!strobe) return;
            tailRig = rig;
            SetFlashRange(rig.strobeGlowL);
            SetFlashRange(rig.strobeGlowR);
            SetFlashRange(rig.strobeGlowTail);
            if (tailPaint == null) tailPaint = new MaterialPropertyBlock();
            var lens = StockMesh(strobe, root);
            lens.name = "БАНО • хвост";
            lens.localPosition += new Vector3(0, -.169f, .006f);
            lens.localScale *= .86f;
            tailLens = lens.GetComponent<Renderer>();
            tailNav = Node(root, "Белый хвостовой огонь", lens.localPosition + Vector3.back * .105f).gameObject.AddComponent<Light>();
            tailNav.type = LightType.Point;
            tailNav.range = 4;
            tailNav.color = Color.white;
            tailNav.intensity = 3.25f;
            tailNav.enabled = !NavOn();
            if (rig.navLightL != null) rig.navLightL.onBoost = Mathf.Max(5f,rig.navLightL.onBoost);
        }
        bool on = NavOn();
        if (tailNav.enabled == on) return;
        tailNav.enabled = on;
        tailPaint.SetFloat("_EmissionBoost", on ? 5f : 0f);
        tailPaint.SetColor("_Tint1", on ? Color.white : Color.gray);
        tailLens.SetPropertyBlock(tailPaint);
    }

    // Keep the native hinge damping and use the server snapshot for observers.
    public static float RudderTarget(float network)
    {
        var plane = PlaneFlight.Instance;
        if (!plane || !InPilotSeat() || PlaneTelemetry.Crashed) return network;
        float local = plane.LocalYawInput;
        return Mathf.Abs(local) > .01f ? local : network;
    }

    public static Vector3 TowerSite(Vector3 origin, bool main)
    {
        return main ? origin : origin + Vector3.right * 24;
    }
    public static GameObject ScaleTower(GameObject tower)
    {
        if (tower) tower.transform.localScale *= 3;
        return tower;
    }
    public static Bounds TowerBounds(Bounds bounds)
    {
        return new Bounds(bounds.center * 3, bounds.size * 3);
    }
    static Light[] taxi = new Light[4];

    static readonly Transform[] wingLamps = new Transform[2];

    static Transform LampDisc(Transform parent, Vector3 centre, float diameter, float depth, Color color)
    {
        var disc = Box(parent, centre, new Vector3(diameter, depth*.5f, diameter), color, PrimitiveType.Cylinder);
        disc.localRotation = Quaternion.Euler(90, 0, 0);
        return disc;
    }

    static void Beam(Transform parent, int side, bool nose)
    {
        int i = (nose ? 0 : 2) + (side > 0 ? 1 : 0);
        var t = Node(parent, "Фара", Vector3.zero);
        if (nose)
        {
            t.localPosition = new Vector3(side * .142f, -.68f, .09f);
            t.localRotation = Quaternion.Euler(4, side * 9, 0);
            LampDisc(t, Vector3.zero, .165f, .112f, metal);
            lenses[i] = LampDisc(t, new Vector3(0,0,.061f), .13f, .014f, Color.white);
        }
        else
        {
            wingLamps[i-2] = t;
            const float span = 8.25f;
            WingGeometry.EdgeAt(span, out float top, out float leading, out _);
            t.position = new Vector3(side * span, top-.41f, leading);
            // Follow leading-edge sweep and dihedral, independent of the beam direction.
            t.rotation = Quaternion.Euler(0, side*6, side*5);
            var trim = new Color(.52f,.59f,.64f);
            var glass = new Color(.11f,.21f,.27f);
            LampDisc(t, Vector3.back*.031f, .29f, .155f, metal);
            LampDisc(t, Vector3.forward*.048f, .285f, .032f, trim);
            LampDisc(t, Vector3.forward*.065f, .244f, .016f, glass);
            var lit = lenses[i] = LampDisc(t, Vector3.forward*.078f, .216f, .014f, Color.white);
            Paint(lit.GetComponent<Renderer>(), Color.white*2);
        }
        var l = taxi[i] = Node(t, "Луч", new Vector3(0, 0, .11f)).gameObject.AddComponent<Light>();
        l.type = LightType.Spot;
        // Inner edge 13 degrees towards the centreline, outer edge 45 degrees outboard.
        if (!nose) l.transform.rotation = Quaternion.Euler(6, side*16, 0);
        l.spotAngle = nose ? 65 : 58;
        l.range = nose ? 65 : 175;
        l.intensity = nose ? 650 : 3400;
        l.color = new Color(1, .95f, .84f);
        l.enabled = false;
    }

    static string LampFault()
    {
        if (svc.brokenLamps == 3) return Russian ? "Обе посадочные фары • лампы" : "Both landing lights • bulbs";
        if (svc.LampBroken(0)) return Russian ? "Левая посадочная фара • лампа" : "Left landing light • bulb";
        return Russian ? "Правая посадочная фара • лампа" : "Right landing light • bulb";
    }

    static bool HasBulb(Item item) => item && (item.ItemId == "bulb" ||
        (item is ContainerItem && item.ItemId == "bulb_pack" && item.Count > 0));

    static bool NearLamp(PlayerNet user, int side) =>
        svc.LampBroken(side) && wingLamps[side] && !user.IsDead && !user.IsSeated && user.Inventory &&
        (user.EyePosition-wingLamps[side].position).sqrMagnitude <= 3.2f*3.2f;

    static void AimLandingLamp(PlayerNet user, Transform view)
    {
        if (MenuUp || GameInput.Blocked || freecam) return;
        for (int side=0; side<2; side++)
        {
            if (!NearLamp(user,side)) continue;
            var lamp = wingLamps[side];
            // Reach the housing from either the leading edge or the top of the wing.
            var ray = new Ray(lamp.InverseTransformPoint(view.position),lamp.InverseTransformDirection(view.forward));
            if (!new Bounds(Vector3.up*.15f,new Vector3(.42f,.7f,.48f)).IntersectRay(ray,out float distance)
                || distance > 3.2f) continue;
            if (HasBulb(user.Inventory.Held))
                HintAction(lamp, Russian ? "Заменить лампочку посадочной фары" : "Replace landing light bulb", (byte)(40+side));
            else Hint(lamp, Russian ? "Посадочная фара • нужна лампочка" : "Landing light • bulb needed");
            return;
        }
    }

    static void ReplaceLandingLamp(PlayerNet user, int side)
    {
        if (!NearLamp(user,side)) return;
        var held = user.Inventory.Held;
        if (!HasBulb(held)) return;
        if (Item.UseLock?.Invoke(held,user) != null)
        {
            Item.UseRefused?.Invoke(held,user);
            return;
        }
        if (held is ContainerItem) held.NetworkCount = held.Count-1;
        else user.Inventory.ServerConsumeActive();
        svc.ReplaceLamp(side);
        ControlSound(user,wingLamps[side],"switch_click",true);
    }

    static void FitExteriorPart(Transform t, string n)
    {
        if (n == "Gear_Nose" || n == "Gear_Main_L" || n == "Gear_Main_R")
        {
            bool nose = n == "Gear_Nose";
            if (!nose)
            {
                var pivot = t.localPosition;
                pivot.z = PlaneLayout.MainGear[n == "Gear_Main_L" ? 0 : 1].z;
                t.localPosition = pivot;
            }

            if (!t.Find("Амортизатор"))
            {
                ExtendGear(t, nose);
                var strut = Node(t, "Амортизатор", Vector3.zero);
                float d = nose ? .204f : .264f;
                Box(strut, new Vector3(0, -.37f, 0), new Vector3(d, .53f, d), Color.gray, PrimitiveType.Cylinder);
                Box(strut, new Vector3(0, -.86f, 0), new Vector3(d * 1.14f, .044f, d * 1.14f), metal, PrimitiveType.Cylinder);
                Box(strut, new Vector3(0, -1.08f, 0), new Vector3(d * .72f, nose ? .26f : .34f, d * .72f), Color.white, PrimitiveType.Cylinder);
            }

            if (nose)
            {
                Box(t, new Vector3(0, -.68f, .025f), new Vector3(.295f, .05f, .07f), metal);
                Beam(t, -1, true);
                Beam(t, 1, true);
            }

            legs[nose ? 0 : n.EndsWith("_L") ? 1 : 2] = t.GetComponentsInChildren<Renderer>(true);
        }

        if (!t.parent || Mathf.Abs(t.localPosition.x) < 12 || Mathf.Abs(t.localPosition.x) > 16)
            return;
        if ((t.parent.name == "PlaneExterior" && (n.StartsWith("Nacelle_") || n.StartsWith("Prop_") || n.StartsWith("PropDisc_") || n.StartsWith("Cowl_") || n.StartsWith("EngineBay_") || n.StartsWith("BaySolids_") || n.StartsWith("ANCHOR_"))) || n == "Engine_L" || n == "Engine_R")
        {
            if (!t.Find("CrewMount11"))
            {
                t.localPosition -= Vector3.forward * 1.42f;
                Node(t, "CrewMount11", Vector3.zero);
            }
        }
    }

    static void UpdateLandingLights()
    {
        for (int i = 0; i < 4; i++)
            if (taxi[i])
            {
                bool power = i < 2 ? EnabledLamp(4) && T.BatteryOn && !T.Crashed && T.GearPosition > .92f
                    : LandingPower() && !svc.LampBroken(i-2);
                taxi[i].enabled = power;
                lenses[i].gameObject.SetActive(power);
            }
    }
}
