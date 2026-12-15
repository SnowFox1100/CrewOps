using UnityEngine;
using Mayday;
using System.Collections.Generic;
using static CockpitLayout;

public static partial class CrewOps
{

    static void LeverLink(Transform h, Vector3 start, Vector3 end, float width, float depth, Color color)
    {
        var delta = end - start;
        var link = Box(h, (start + end) * .5f, new Vector3(width, depth, delta.magnitude + .005f), color);
        link.localRotation = Quaternion.FromToRotation(Vector3.forward, delta);
    }

    static Transform spoilerGrip;

    static bool OnSpoilerGrip(Transform view)
    {
        if (!spoilerGrip)
            return false;
        var ray = new Ray(spoilerGrip.InverseTransformPoint(view.position), spoilerGrip.InverseTransformDirection(view.forward));
        float distance;
        return new Bounds(Vector3.zero, new Vector3(.064f, .154f, .054f)).IntersectRay(ray, out distance) && distance <= 3.2f;
    }

    static void LeverGrip(Transform h, bool flap)
    {
        var steel = new Color(.32f, .39f, .46f);
        var ivory = new Color(.95f, .91f, .80f);
        var bend = new Vector3(0, 0, -.077f);
        var neck = new Vector3(flap ? Pedestal.FlapOffsetX : 0, flap ? 0 : .013f, -.119f);
        LeverLink(h, Vector3.zero, bend, .026f, .039f, steel);
        LeverLink(h, bend, neck, .026f, .039f, steel);
        LeverLink(h, neck, neck + Vector3.back * .035f, .023f, .034f, steel);
        var head = Node(h, flap ? "FLAP" : "SPD BRK", new Vector3(neck.x, neck.y, Pedestal.GripZ));
        if (flap)
            head.localRotation = Quaternion.Euler(9, 0, 0);
        else
        {
            // The pedestal slopes forward. Keep the grip vertical and seat its base on the stem.
            head.rotation = Quaternion.identity;
            head.localPosition += head.localRotation * Vector3.up * .061f;
            spoilerGrip = head;
        }

        float w = flap ? .124f : .052f, d = flap ? .082f : .146f;
        var grip = Box(head, Vector3.zero, Vector3.one, ivory);
        // Three octagonal profiles give the grip bevelled edges and a tapered neck.
        var verts = new Vector3[24];
        var indices = new List<int>();
        for (int row = 0; row < 3; row++)
        {
            float scale = row == 0 ? .79f : row == 1 ? 1 : .91f;
            float x = w * .5f * scale, y = d * .5f * scale, z = row == 0 ? .024f : row == 1 ? -.012f : -.021f;
            float c = .007f;
            var ring = new[]
            {
                new Vector3(-x + c, -y, z),
                new Vector3(x - c, -y, z),
                new Vector3(x, -y + c, z),
                new Vector3(x, y - c, z),
                new Vector3(x - c, y, z),
                new Vector3(-x + c, y, z),
                new Vector3(-x, y - c, z),
                new Vector3(-x, -y + c, z)
            };
            ring.CopyTo(verts, row * 8);
            if (row < 2)
                for (int k = 0; k < 8; k++)
                {
                    int a = row * 8 + k, b = row * 8 + (k + 1) % 8;
                    indices.AddRange(new[] { a, a + 8, b, b, a + 8, b + 8 });
                }
        }

        for (int k = 1; k < 7; k++)
            indices.AddRange(new[] { 0, k, k + 1, 16, 17 + k, 16 + k });
        var mesh = new Mesh();
        mesh.vertices = verts;
        mesh.triangles = indices.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        grip.GetComponent<MeshFilter>().sharedMesh = mesh;
        var label = Mark(head, head.name, .108f, .026f);
        label.color = Color.black;
        label.transform.localPosition = new Vector3(0, 0, -.022f);
        if (!flap)
            label.transform.localRotation = Quaternion.Euler(0, 0, 90);
    }

    static void RectangleReverse(Transform root)
    {
        var hit = root.GetComponent<BoxCollider>();
        if (hit)
            hit.size = new Vector3(Pedestal.ReverseHitWidth, .158f, hit.size.z);
        foreach (var part in new[]
        {
            root,
            root.Find("Cap")
        })
        {
            if (!part)
                continue;
            var f = part.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh || f.sharedMesh.name == "Reverse24")
                continue;
            if (!f.sharedMesh.isReadable)
                continue;
            var mesh = Object.Instantiate(f.sharedMesh);
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                float radius = Mathf.Sqrt(v.x * v.x + v.y * v.y);
                float edge = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
                if (edge < .0001f)
                    continue;
                float factor = Mathf.Lerp(1, radius / edge, .94f);
                vertices[i] = new Vector3(v.x * factor * Pedestal.ReverseStretch, v.y * factor, v.z);
            }

            mesh.name = "Reverse24";
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            f.sharedMesh = mesh;
        }
    }
}
