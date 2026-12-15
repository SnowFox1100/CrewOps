using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Rendering;
using UnityEngine.InputSystem;

public static partial class CrewOps
{

    static Vector3 Aim(Transform root, Transform view, float depth)
    {
        var o = root.InverseTransformPoint(view.position);
        var d = root.InverseTransformDirection(view.forward);
        if (o.z >= depth || o.z < -4 || d.z < .18f)
            return Vector3.one * 99;
        return o + d * ((depth - o.z) / d.z);
    }

    static readonly object highlightOwner = new object ();
    static CockpitControl apTarget;
    static Transform focus, marked;
    static HighlightParts parts = new HighlightParts();
    static string hintText;
    static bool inSeat, hideKeys;

    static void Hint(Transform item, string label)
    {
        if (!item || MenuUp || GameInput.Blocked)
            return;
        focus = item;
        hintText = label;
    }

    static void AimDone()
    {
        if (marked == focus)
            return;
        Highlights.Clear(highlightOwner);
        marked = focus;
        if (marked)
        {
            parts.Clear();
            foreach (var r in marked.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.GetComponent<TMPro.TextMeshPro>() == null)
                    parts.Add(r);
            if (parts.Count > 0)
                Highlights.SetParts(highlightOwner, parts, HighlightKind.Normal);
        }
    }

    static void PilotHelp()
    {
        if (MenuUp || GameInput.Blocked)
            return;
        if (inSeat)
        {
            float x = Screen.width - 237;
            if (!hideKeys)
                GUI.Box(new Rect(x, Screen.height - 252, 226, 228), "УПРАВЛЕНИЕ   /   F10");
            if (!hideKeys)
            {
                string[] lines =
                {
                    "[   ]     Закрылки  − / +",
                    ";   '     Щитки  − / +",
                    "−   =     Триммер  − / +",
                    "\\        Сброс триммера",
                    "F5       Автощитки",
                    "F6       Посадочные фары",
                    "F7       Ремни",
                    "F8       Связь с салоном"
                };
                for (int i = 0; i < lines.Length; i++)
                    GUI.Label(new Rect(x + 14, Screen.height - 226 + i * 24, 208, 24), lines[i]);
            }
            else
                GUI.Box(new Rect(x, Screen.height - 50, 226, 26), "F10   Показать клавиши");
        }

        if (focus && !string.IsNullOrEmpty(hintText))
        {
            float x = Screen.width * .5f, y = Screen.height * .5f + 44;
            GUI.Box(new Rect(x - 178, y, 356, 38), "");
            GUI.Label(new Rect(x - 164, y + 7, 332, 28), "[ " + GameInput.Label("Interact") + " ]    " + hintText);
        }
    }

    static void Shortcuts()
    {
        var k = Keyboard.current;
        if (!AtControls(PlayerNet.Local) || MenuUp || GameInput.Blocked || k == null || Time.timeScale <= 0)
            return;
        if (k.f10Key.wasPressedThisFrame)
            hideKeys = !hideKeys;
        if (k.leftBracketKey.wasPressedThisFrame)
            Request(11);
        if (k.rightBracketKey.wasPressedThisFrame)
            Request(4);
        if (k.semicolonKey.wasPressedThisFrame)
            Request(12);
        if (k.quoteKey.wasPressedThisFrame)
            Request(5);
        if (k.minusKey.wasPressedThisFrame)
            Request(26);
        if (k.equalsKey.wasPressedThisFrame)
            Request(28);
        if (k.backslashKey.wasPressedThisFrame)
            Request(27);
        if (k.f5Key.wasPressedThisFrame && linked)
            Request(25);
        if (k.f6Key.wasPressedThisFrame)
            Request(23);
        if (k.f7Key.wasPressedThisFrame)
            Request(13);
        if (k.f8Key.wasPressedThisFrame)
            Request(6);
    }
}
