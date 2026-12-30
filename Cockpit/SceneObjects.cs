using UnityEngine;
using Mayday.UI;
using static CockpitLayout;

public static partial class CrewOps
{

    static Transform Box(Transform parent, Vector3 pos, Vector3 size, Color color, PrimitiveType shape = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(shape);
        var c = g.GetComponent<Collider>();
        c.enabled = false;
        UnityEngine.Object.Destroy(c);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        var r = g.GetComponent<Renderer>();
        if (!surface)
        {
            var shader = Shader.Find("Mayday/Stylized");
            if (shader && shader.isSupported)
                surface = new Material(shader);
            else
                surface = Mayday.Airport.AssistShapes.Material(parent);
            if (surface)
                Debug.Log("[CrewOps] material=" + surface.shader.name);
        }

        if (surface)
            r.sharedMaterial = surface;
        else
            r.enabled = false;
        Paint(r, color, emission: false);
        return g.transform;
    }

    static TMPro.TextMeshPro Mark(Transform parent, string label, float width, float height)
    {
        var obj = new GameObject("Engraving", typeof(RectTransform), typeof(TMPro.TextMeshPro));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TMPro.TextMeshPro>();
        if (UIFonts.Body)
            text.font = UIFonts.Body;
        text.rectTransform.sizeDelta = new Vector2(width, height);
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.fontSize = height * 8;
        if (!string.IsNullOrEmpty(label) && English(label) != label)
            captions[text] = label;
        text.text = Tr(label);
        return text;
    }

    static void HideModel(Component item)
    {
        foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
            renderer.forceRenderingOff = true;
    }

    static void RetireControl(Component item)
    {
        HideModel(item);
        foreach (var collider in item.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
    }

    static Transform Node(Transform parent, string name, Vector3 pos)
    {
        var tr = new GameObject(name).transform;
        tr.SetParent(parent, false);
        tr.localPosition = pos;
        return tr;
    }

    static Color metal = new Color(.065f, .092f, .117f), goldInk = new Color(1, .74f, .34f);

    static void LabelAt(Transform par, string text, float x, float y, float width, float height)
    {
        var label = Mark(par, text, width, height);
        label.transform.localPosition = new Vector3(x, y, (par == gearPlate ? .048f - .095f/2 : .038f - Roof.Depth/2) - LabelGap);
        label.color = goldInk;
    }

    static void Paint(Renderer r, Color color, bool emission = true)
    {
        var block = new MaterialPropertyBlock();
        for (int n = 1; n <= 6; n++)
            block.SetColor("_Tint" + n, color);
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        if (emission) block.SetColor("_EmissionColor", color);
        r.SetPropertyBlock(block);
    }

    static Transform StockMesh(Transform src, Transform parent, bool black = false)
    {
        var t = Node(parent, src.name, src.localPosition);
        t.localRotation = src.localRotation;
        t.localScale = src.localScale;
        t.gameObject.layer = src.gameObject.layer;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials;
        if (black)
        {
            if (surface)
            {
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = surface;
                r.sharedMaterials = slots;
            }

            Paint(r, Color.black);
        }

        return t;
    }
}
