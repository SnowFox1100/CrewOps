using UnityEngine;
using Mayday;
using Mayday.Flight;
using static CockpitLayout;

public static partial class CrewOps
{
    // Reuse the game's meshes and materials without registering extra Mirror switches.
    sealed class CockpitToggle
    {
        internal Transform root, bat;
        internal Renderer lens;
        internal Quaternion rest;
        int shown = -1;
        float start, angle, from;
        internal void Show(bool on)
        {
            if (!root || !bat) return;
            int goal = on ? 1 : 0;
            if (shown != goal)
            {
                from = shown < 0 ? goal : angle;
                start = Time.time - (shown < 0 ? .4f : 0);
                shown = goal;
            }
            if (float.IsNegativeInfinity(start)) return;
            float t = Time.time - start;
            angle = Mathf.LerpUnclamped(from, goal, DeckRules.ToggleEase(t / .13f));
            bat.localRotation = rest * Quaternion.AngleAxis(angle * CockpitSwitches.OnAngle, Vector3.right);
            float glow = 1 - .43f * Mathf.Pow(Mathf.Sin(t * 34), 2) * Mathf.Clamp01(1 - t / .32f);
            if (lens)
            {
                var tint = on ? new Color(.12f, 1, .38f) : new Color(1, .15f, .08f);
                Paint(lens, Color.Lerp(Color.black, tint, glow));
            }
            if (t >= .32f) start = float.NegativeInfinity;
        }
    }

    static CockpitToggle[] lightSwitches = new CockpitToggle[5];
    static CockpitToggle deckSwitch, lockSwitch, autopilotSwitch;
    static Transform callButton;

    static CockpitToggle CreateSwitch(CockpitSwitches source, Transform parent, string name, Vector3 pos, float scale)
    {
        var sw = new CockpitToggle();
        sw.root = StockMesh(source.transform, parent);
        sw.root.name = name;
        sw.root.localPosition = pos;
        sw.root.localRotation = Quaternion.Euler(0, 180, 0);
        sw.root.localScale = Vector3.one * scale;
        sw.bat = StockMesh(source.bat, sw.root);
        sw.rest = source.batRest;
        var lamp = source.transform.Find("Lamp_Ready1");
        if (lamp)
            sw.lens = StockMesh(lamp, sw.root).GetComponent<Renderer>();
        return sw;
    }

    static readonly float[] lampSlots =
    {
        Roof.Beacon,
        Roof.Strobe,
        Roof.Navigation,
        Roof.Landing,
        Roof.Taxi
    };

    static float LightX(int i)
    {
        return lampSlots[i];
    }

    static void MountSwitches(Transform front)
    {
        CockpitSwitches source = null;
        foreach (var sw in Object.FindObjectsByType<CockpitSwitches>(FindObjectsSortMode.None))
            if (sw.name == "Toggle_Ready1")
            {
                source = sw;
                break;
            }

        if (source && source.name == "Toggle_Ready1" && source.bat)
        {
            deckSwitch = CreateSwitch(source,overhead,"Flight deck light",new Vector3(Roof.DeckLightX,Roof.SwitchY,Roof.FaceZ),Roof.LampSize);
            LabelAt(overhead,"СВЕТ КАБИНА",Roof.DeckLightX,Roof.SwitchY+Roof.LabelOffset,.12f,.014f);
            for (int i = 0; i < 5; i++)
            {
                float x = LightX(i);
                lightSwitches[i] = CreateSwitch(source, overhead, lampNames[i], new Vector3(x, Roof.LampY, Roof.LampZ), Roof.LampSize);
                LabelAt(overhead, lampNames[i], x, Roof.LampY + Roof.LightLabelOffset, .061f, .014f);
            }

            lockSwitch = CreateSwitch(source, lockPad, "Замок", new Vector3(0, -.034f, -.015f), .62f);
            autopilotSwitch = CreateSwitch(source, front, "АП", new Vector3(0, Glare.ApLeverY, -.009f), Glare.ApScale);
        }
        else
            Debug.LogWarning("[CrewOps] Toggle_Ready1 missing");
        foreach (var ctrl in Object.FindObjectsByType<CockpitControl>(FindObjectsSortMode.None))
        {
            if (ctrl.name != "R_Button")
                continue;
            callButton = StockMesh(ctrl.transform, callPad, true);
            callButton.name = "Салон";
            callButton.localRotation = Quaternion.Euler(0, 180, 0);
            callButton.localScale = Vector3.one * .61f;
            callButton.localPosition = new Vector3(0, 0, Pedestal.CallUp);
            var cap = ctrl.transform.Find("Cap");
            if (cap)
                StockMesh(cap, callButton, true);
            break;
        }
    }
}
