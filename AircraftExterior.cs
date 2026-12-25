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

    static void Beam(Transform parent, int side, bool nose)
    {
        int i = (nose ? 0 : 2) + (side > 0 ? 1 : 0);
        var t = Node(parent, "Фара", nose ? new Vector3(side * .142f, -.68f, .09f) : Vector3.zero);
        if (!nose)
            t.position = new Vector3(side * 4.475f, 1.615f, 5.25f);
        t.localRotation = Quaternion.Euler(nose ? 4 : 6, side * (nose ? 9 : 3), 0);
        Box(t, Vector3.zero, new Vector3(.165f, .056f, .165f), metal, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0);
        var lens = lenses[i] = Box(t, new Vector3(0, 0, .061f), new Vector3(.13f, .007f, .13f), Color.white, PrimitiveType.Cylinder);
        lens.localRotation = Quaternion.Euler(90, 0, 0);
        var l = taxi[i] = Node(t, "Луч", new Vector3(0, 0, .11f)).gameObject.AddComponent<Light>();
        l.type = LightType.Spot;
        l.spotAngle = nose ? 65 : 38;
        l.range = nose ? 65 : 175;
        l.intensity = nose ? 650 : 3400;
        l.color = new Color(1, .95f, .84f);
        l.enabled = false;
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
                bool power = EnabledLamp(i < 2 ? 4 : 3) && T.BatteryOn && !T.Crashed && (i >= 2 || T.GearPosition > .92f);
                taxi[i].enabled = power;
                lenses[i].gameObject.SetActive(power);
            }
    }
}
