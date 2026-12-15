using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mayday.Service;
using Mirror;
using System.Collections.Generic;
using static CockpitLayout;

public static partial class CrewOps
{

    static void HideRetiredProps()
    {
        // Check respawned books independently of the holder, including checkpoint restores.
        foreach (var book in Object.FindObjectsByType<FlightManualItem>(FindObjectsSortMode.None))
        {
            if (book.IsHeld)
                continue;
            if (book.InSocket && book.Socket && book.Socket.name == "ManualSocket_R")
            {
                if (Mirror.NetworkServer.active)
                    book.Socket.ServerConsume();
                else
                    foreach (var r in book.GetComponentsInChildren<Renderer>(true))
                        r.forceRenderingOff = true;
            }
        }

        foreach (var phone in UnityEngine.Object.FindObjectsByType<PAHandset>(FindObjectsSortMode.None))
        {
            phone.enabled = false;
            foreach (var r in phone.GetComponentsInChildren<Renderer>(true))
                r.forceRenderingOff = true;
            foreach (var c in phone.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }
    }

    static void Ledge(int side)
    {
        var obj = Box(housing, Vector3.zero, Vector3.one, metal);
        obj.position = new Vector3(0, 0, 15);
        obj.rotation = Quaternion.identity;
        obj.name = "Бортовая консоль";
        var vertices = new Vector3[24];
        float[] zs =
        {
            -.93f,
            -.79f,
            .65f,
            1.39f
        }, xs =
        {
            2.49f,
            2.29f,
            2.21f,
            1.93f
        };
        var ids = new System.Collections.Generic.List<int>();
        for (int j = 0; j < 4; j++)
        {
            float x = xs[j], w = j == 3 ? 2.87f : 2.90f;
            // The underside tapers faster than the window sill.
            float baseWidth = j == 3 ? 2.60f : j == 2 ? 2.79f : 2.85f;
            float[] xx =
            {
                x + .11f,
                x,
                x,
                x + .055f,
                w,
                baseWidth
            }, yy =
            {
                2.23f,
                2.38f,
                2.83f,
                2.89f,
                2.89f,
                2.23f
            };
            for (int i = 0; i < 6; i++)
            {
                int a = j * 6 + i, b = j * 6 + (i + 1) % 6;
                vertices[a] = new Vector3(side * xx[i], yy[i], zs[j]);
                if (j < 3)
                    ids.AddRange(new[] { a, a + 6, b, b, a + 6, b + 6 });
            }
        }

        for (int i = 1; i < 5; i++)
            ids.AddRange(new[] { 0, i, i + 1, 18, 19 + i, 18 + i });
        if (side < 0)
            ids.Reverse();
        var m = new Mesh();
        m.vertices = vertices;
        m.triangles = ids.ToArray();
        m.RecalculateNormals();
        m.RecalculateBounds();
        obj.GetComponent<MeshFilter>().sharedMesh = m;
    }

    static void RemoveRightHolder(Transform holder)
    {
        foreach (var socket in holder.GetComponentsInChildren<ItemSocket>(true))
        {
            if (Mirror.NetworkServer.active && socket.Current is FlightManualItem)
                socket.ServerConsume();
            socket.allowPlace = false;
            socket.allowTake = false;
            socket.enabled = false;
        }

        foreach (var col in holder.GetComponentsInChildren<Collider>(true))
            col.enabled = false;
        foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = false;
            r.forceRenderingOff = true;
        }

        var mesh = holder.GetComponent<MeshFilter>();
        if (mesh)
            mesh.sharedMesh = null;
        holder.gameObject.SetActive(false);
    }

    static void MoveManuals()
    {
        foreach (var pocket in Object.FindObjectsByType<ManualPocket>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var socket = pocket.socket;
            if (!socket)
                continue;
            var holder = socket.transform.parent.parent;
            if (holder.name != "ManualPocket_L" && holder.name != "ManualPocket_R")
                continue;
            // Keep the left socket and its original inventory and return handlers.
            if (holder.name == "ManualPocket_R")
            {
                RemoveRightHolder(holder);
                continue;
            }

            holder.position = new Vector3(Pedestal.BookX, Pedestal.BookY, Pedestal.BookZ);
            holder.rotation = Quaternion.Euler(0, 180, 0);
            holder.localScale = Vector3.one * Pedestal.BookScale;
            socket.range = 3.2f;
            socket.allowTake = true;
            socket.allowPlace = true;
            foreach (var c in socket.GetComponents<Collider>())
                c.enabled = true;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
                r.forceRenderingOff = false;
            if (pocket.dockedLook)
                pocket.dockedLook.SetActive(!socket.IsEmpty);
        }
    }

    static void CordPart(Transform parent, Vector3 from, Vector3 to, float radius, Color shade)
    {
        var line = Box(parent, (from + to) * .5f, new Vector3(radius, (to - from).magnitude * .5f, radius), shade, PrimitiveType.Cylinder);
        line.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
    }

    static void MountHorn()
    {
        CockpitHorn shared = null;
        foreach (var h in Object.FindObjectsByType<CockpitHorn>(FindObjectsSortMode.None))
        {
            if (h.name != "HornButton_L" && h.name != "HornButton_R")
                continue;
            foreach (var r in h.GetComponentsInChildren<Renderer>(true))
                r.forceRenderingOff = true;
            foreach (var c in h.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            if (h.name == "HornButton_L")
                shared = h;
        }

        if (!shared)
            return;
        var t = shared.transform;
        t.SetParent(housing, false);
        t.position = new Vector3(Roof.HornX, Roof.HornY, Roof.HornZ);
        t.rotation = Quaternion.identity;
        t.localScale = Vector3.one;
        var hit = shared.GetComponent<BoxCollider>();
        hit.center = Vector3.zero;
        hit.size = new Vector3(.31f, .245f, .12f);
        hit.enabled = true;
        shared.range = 3.3f;
        shared.pressDir = Vector3.down;
        shared.pressDepth = .035f;
        Vector3 a = new Vector3(0, .105f, 0), b = new Vector3(-.125f, -.08f, 0), c2 = new Vector3(.125f, -.08f, 0);
        var brass = new Color(.94f, .59f, .16f);
        CordPart(t, a, new Vector3(0, .92f, 0), .018f, new Color(.63f, .44f, .24f));
        CordPart(t, a, b, .027f, brass);
        CordPart(t, a, c2, .027f, brass);
        CordPart(t, b, c2, .042f, new Color(.79f, .13f, .06f));
    }
}
