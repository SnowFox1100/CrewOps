using UnityEngine;
using Mayday;
using Mayday.Flight;
using static CockpitLayout;

public static partial class CrewOps
{
    static Transform visor;
    static Transform[] caps = new Transform[5];
    static TMPro.TextMeshPro status;
    static readonly string[] keys =
    {
        "−",
        "0",
        "+",
        "ТОЧН",
        "МАСС"
    };
    static CockpitInstruments panel;

    public static void Mount(CockpitInstruments c)
    {
        panel = c;
    }

    static Vector3 TrimPosition(int i)
    {
        return new Vector3(i < 3 ? Glare.TrimX : Glare.ModeX, i < 3 ? (i - 1) * Glare.TrimStep : (i - 3.5f) * Glare.ModeStep, Glare.TrimZ);
    }

    static void UpdateVisor()
    {
        var local = PlayerNet.Local;
        if (!panel || !local)
            return;
        if (!visor)
        {
            if (!panel.horizon && !panel.yokeL && !panel.yokeR)
                return;
            var mid = new Vector3(Glare.X, Glare.Y, Glare.Z);
            visor = Node(panel.transform, "Козырёк", Vector3.zero);
            visor.position = mid;
            visor.rotation = Quaternion.identity;
            var scale = visor.lossyScale;
            visor.localScale = new Vector3(PanelScale / scale.x, PanelScale / scale.y, PanelScale / scale.z);
            Box(visor, new Vector3(0, 0, .065f), new Vector3(CenterWidth / PanelScale, Glare.Height, Glare.Depth), metal);
            status = Mark(visor, "ТРИММЕР", .19f, .014f);
            status.transform.localPosition = new Vector3(Glare.TrimLabelX, Glare.TrimLabelY, -.011f);
            for (int i = 0; i < 5; i++)
            {
                var cap = caps[i] = new GameObject(keys[i]).transform;
                cap.SetParent(visor, false);
                cap.localPosition = TrimPosition(i);
                cap.localScale = Vector3.one * (i < 3 ? Glare.TrimScale : Glare.ModeScale);
                var button = Box(cap, Vector3.zero, new Vector3(.052f, .009f, .052f), i < 3 ? new Color(.15f, .34f, .48f) : new Color(.44f, .24f, .06f), PrimitiveType.Cylinder);
                button.localRotation = Quaternion.Euler(90, 0, 0);
                Mark(cap, keys[i], .054f, i < 3 ? .030f : .014f).transform.localPosition = new Vector3(0, 0, -.011f);
            }
        }

        var cam = Camera.main;
        if (!cam)
            cam = local.GetComponentInChildren<Camera>();
        if (!status)
            return;
        if (!cam)
            return;
        var view = cam.transform;
        var origin = visor.InverseTransformPoint(view.position);
        var dir = visor.InverseTransformDirection(view.forward);
        var hit = origin + dir * ((Glare.HoverZ - origin.z) / System.Math.Max(.001f, dir.z));
        for (int i = 0; i < 5; i++)
        {
            var pos = TrimPosition(i);
            bool hover = AtControls(local) && !GameInput.Blocked && !MenuUp && dir.z > .2f && origin.z < 0 && System.Math.Abs(hit.x - pos.x) < Glare.TrimHalfWidth && System.Math.Abs(hit.y - pos.y) < (i < 3 ? Glare.TrimStep * .5f : Glare.ModeStep * .5f);
            if (hover)
                Hint(caps[i], i == 0 ? "Триммер −2%" : i == 1 ? "Нейтраль триммера" : i == 2 ? "Триммер +2%" : i == 3 ? "Точное управление" : "Учёт массы");
            if (hover && GameInput.InteractDown)
            {
                Request((byte)(26 + i));
            }

            caps[i].localPosition = new Vector3(pos.x, pos.y, hover ? Glare.HoverZ : (i == 3 && fine || i == 4 && realism == 1) ? Glare.PressedZ : pos.z);
        }

        string msg = "ТРИММЕР " + trim.ToString("+0%;-0%;0%") + (fine ? "  ТОЧН" : "") + (realism == 1 ? "  МАСС" : "") + (PlaneTelemetry.AutopilotOn ? "  АП" : "");
        if (status.text != msg)
            status.text = msg;
    }
}
