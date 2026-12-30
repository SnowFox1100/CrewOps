using UnityEngine;
using Mayday.Flight;
using static CockpitLayout;

// Implemented by the game's PlanePage. Keep its rendering and fault model in one place.
public interface IPilotDiagnostics
{
    void Build(RectTransform parent, Vector2 size);
    void OnShow(bool opened);
    void Tick(float dt);
    void OnHide();
    void Dispose();
}

public static partial class CrewOps
{
    public static void MountDiagnostics(RectTransform root, IPilotDiagnostics page)
    {
        root.gameObject.AddComponent<PilotDiagnostics>().page = page;
    }

    // Lives on KrokiLayout so camera mode and unmounting follow the native screen.
    public sealed class PilotDiagnostics : MonoBehaviour
    {
        internal IPilotDiagnostics page;
        RectTransform panel;
        bool shown;

        void Update()
        {
            bool unlocked = Mayday.Skills.Level(PilotSkill) > 0;
            if (unlocked && !panel)
            {
                panel = new GameObject("CrewOps Diagnostics", typeof(RectTransform)).GetComponent<RectTransform>();
                panel.SetParent(transform, false);
                // Keep the 1608 x 780 drawing undistorted. Extend only the sheet into the narrow margins.
                var glass = ((RectTransform)transform).rect.size;
                if (glass.x <= 0 || glass.y <= 0) glass = new Vector2(1024, 512);
                panel.sizeDelta = new Vector2(1608, 780);
                float scale = Mathf.Min(glass.x / 1608, glass.y / 780);
                panel.localScale = Vector3.one * scale;
                panel.anchoredPosition = Vector2.zero;
                page.Build(panel, panel.sizeDelta);
                var sheet = panel.Find("PlanePage/Sheet") as RectTransform;
                if (sheet) sheet.sizeDelta += glass / scale - panel.sizeDelta;
            }
            if (!panel) return;
            if (panel.gameObject.activeSelf != unlocked || (unlocked && !shown))
            {
                foreach (Transform child in transform)
                    if (child != panel)
                        child.gameObject.SetActive(!unlocked);
                panel.gameObject.SetActive(unlocked);
                if (unlocked)
                {
                    page.OnShow(true);
                    foreach (var child in panel.GetComponentsInChildren<Transform>(true))
                        child.gameObject.layer = gameObject.layer;
                }
                else page.OnHide();
                shown = unlocked;
            }
            if (shown) page.Tick(Time.unscaledDeltaTime);
        }

        void OnDisable()
        {
            if (shown) page.OnHide();
            shown = false;
        }

        void OnDestroy() => page?.Dispose();
    }


    static void FitTablet(Transform frame)
    {
        // The original display and camera button retain their local poses and animation.
        var hanger = Node(housing, "Подвес самолётика", Vector3.zero);
        hanger.position = overhead.TransformPoint(new Vector3(Roof.ToyX, Roof.ToyY, Roof.ToyZ));
        foreach (var child in frame.GetComponentsInChildren<Transform>(true))
            if (child.parent == frame && (child.name == "Decor_PlaneToy" || child.name == "ANCHOR_PlaneToy"))
            {
                // JuiceBobble writes its saved local rotation every frame.
                hanger.rotation = Quaternion.Inverse(child.localRotation);
                child.SetParent(hanger, false);
                child.localPosition = Vector3.zero;
            }

        frame.position = new Vector3(SideTablet.X, SideTablet.Y, SideTablet.Z);
        frame.rotation = Quaternion.Euler(SideTablet.Pitch, SideTablet.Yaw, 0);
        frame.localScale = Vector3.one * SideTablet.Scale;
        var button = frame.Find("OverheadCamButton");
        if (button)
        {
            var control = button.GetComponent<CockpitControl>();
            if (control)
                control.range = 3.2f;
        }

        var support = panel.yokeL;
        if (!support || !support.GetComponent<MeshFilter>() || !support.GetComponent<MeshRenderer>())
            return;
        var post = StockMesh(support, housing);
        post.name = "Стойка планшета";
        // Back socket on OverheadBezel and centre of the overhead collar on Yoke_L.
        var anchor = frame.TransformPoint(new Vector3(0, SideTablet.AnchorY, SideTablet.AnchorZ));
        var collar = new Vector3(0, .302f, -.657f);
        var foot = new Vector3(0, 0, .42f);
        var span = (foot - collar) * SideTablet.StandScale;
        float drop = anchor.y - SideTablet.FootY;
        float run = Mathf.Sqrt(Mathf.Max(0, span.sqrMagnitude - drop * drop));
        var direction = Quaternion.Euler(0, SideTablet.StandYaw, 0) * Vector3.forward;
        var target = direction * run - Vector3.up * drop;
        post.localScale = Vector3.one * SideTablet.StandScale;
        var yaw = Quaternion.Euler(0, SideTablet.StandYaw, 0);
        post.rotation = Quaternion.FromToRotation(yaw * span, target) * yaw;
        post.position = anchor - post.TransformVector(collar);
        // Overlap the rear socket and collar with a continuous joint.
        var joint = Box(housing, Vector3.zero, Vector3.one * .104f, metal, PrimitiveType.Sphere);
        joint.position = anchor;
        var shoe = Box(housing, Vector3.zero, new Vector3(.11f, .026f, .11f), metal);
        shoe.position = post.TransformPoint(foot);
        shoe.rotation = Quaternion.identity;
    }
}
