using UnityEngine;
using Mayday;
using Mayday.Flight;
using static CockpitLayout;

public static partial class CrewOps
{
    static Transform visor;
    static CockpitInstruments panel;

    public static void Mount(CockpitInstruments c)
    {
        panel = c;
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
            PruneCaptions();
            // The flat face of the original InstrumentPanel mesh sits at local Z ~.209.
            Dashboard.Rear = 16.817f + MainShiftZ;
            foreach (var t in panel.transform.root.GetComponentsInChildren<Transform>(true))
                if (t.name == "InstrumentPanel")
                {
                    float face = t.TransformPoint(new Vector3(0,0,.209f)).z;
                    if (face > 16.63f && face < 17.3f) Dashboard.Rear = face + .004f + MainShiftZ;
                    break;
                }
            var mid = new Vector3(Glare.X, Glare.Y, Glare.Z);
            visor = Node(panel.transform, "Козырёк", Vector3.zero);
            visor.position = mid;
            visor.rotation = Quaternion.identity;
            var scale = visor.lossyScale;
            visor.localScale = new Vector3(PanelScale / scale.x, PanelScale / scale.y, PanelScale / scale.z);
            Box(visor, new Vector3(0, 0, Glare.Face + Glare.Depth/2), new Vector3(CenterWidth / PanelScale, Glare.Height, Glare.Depth), metal);
        }
    }
}
