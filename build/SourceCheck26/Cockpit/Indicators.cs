using UnityEngine;
using Mayday.Systems;
using Mayday;
using static CockpitLayout;

public static partial class CrewOps
{
    // Only the perimeter moves. Keep both handles and the hinge in their stock positions.
    static Mesh fittedLeaf;

    static void FitLeaf(Transform leaf)
    {
        var filter = leaf.GetComponent<MeshFilter>();
        if (!filter || !filter.sharedMesh || filter.sharedMesh == fittedLeaf || !filter.sharedMesh.isReadable)
            return;
        var mesh = Object.Instantiate(filter.sharedMesh);
        var v = mesh.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].x < -1.08f)
                v[i].x -= .007f;
            else if (v[i].x > -.02f)
                v[i].x += .007f;
            if (v[i].y < .03f)
                v[i].y -= .01f;
            else if (v[i].y > 2.48f)
                v[i].y += .006f;
        }

        mesh.vertices = v;
        mesh.RecalculateBounds();
        filter.sharedMesh = fittedLeaf = mesh;
    }

    sealed class RampIndicator
    {
        public Transform root;
        Mesh lens;
        Color[] lit, dark;
        Light glow;
        public RampIndicator(Transform parent, string name, Vector3 position, float scale, float range, float intensity)
        {
            var factory = typeof(RampFx).GetMethod("LampMesh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            lens = Object.Instantiate((Mesh)factory.Invoke(null, null));
            lit = lens.colors;
            dark = lens.colors;
            for (int i = 0; i < lit.Length; i++)
            {
                if (lit[i].a > .3f)
                    continue;
                lit[i] = new Color(1, .025f, .012f, .12f);
                dark[i] = new Color(.23f, .016f, .01f, .9f);
            }

            lens.colors = dark;
            root = Node(parent, name, position);
            root.localRotation = Quaternion.Euler(-90, 0, 0);
            root.localScale = Vector3.one * scale;
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = lens;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            var fx = Object.FindFirstObjectByType<RampFx>(FindObjectsInactive.Include);
            renderer.sharedMaterial = fx && fx.beaconMaterial ? fx.beaconMaterial : surface;
            glow = Node(root, "Свечение", Vector3.up * .21f).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = range;
            glow.intensity = intensity;
            glow.color = Color.red;
            glow.enabled = false;
        }

        public void Show(bool on)
        {
            if (!glow || glow.enabled == on)
                return;
            lens.colors = on ? lit : dark;
            glow.enabled = on;
        }

        public void Dispose()
        {
            if (root)
                Object.Destroy(root.gameObject);
            if (lens)
                Object.Destroy(lens);
        }
    }

    static RampIndicator brakeLamp, doorLamp;

    static void MountBrakeLight()
    {
        if (brakeLamp != null)
            brakeLamp.Dispose();
        brakeLamp = new RampIndicator(parkPlate, "Фонарь тормоза", new Vector3(Pedestal.BrakeLampX, Pedestal.BrakeLampY, Pedestal.BrakeLampZ), .235f, .18f, .25f);
    }

    static void ShowBrakeLight(bool on)
    {
        if (brakeLamp != null)
            brakeLamp.Show(on);
    }

    static void ShowDoorLight(Transform leaf, bool on)
    {
        if (doorLamp == null || !doorLamp.root || doorLamp.root.parent != leaf)
        {
            if (doorLamp != null)
                doorLamp.Dispose();
            FitLeaf(leaf);
            doorLamp = new RampIndicator(leaf, "Индикатор замка", new Vector3(EntryPanel.LampX, EntryPanel.LampY, EntryPanel.LampZ), .13f, .095f, .075f);
        }

        doorLamp.Show(on);
    }
}
