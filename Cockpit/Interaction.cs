using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Rendering;
using UnityEngine.InputSystem;
using Mayday.UI;
using System.Collections.Generic;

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
    static string hintText, gaugeReading;

    public static bool PromptKey(bool show, string words)
    {
        return show && (gaugeReading == null || words != gaugeReading);
    }

    // Double apparent magnification, accounting for perspective at the current FOV.
    public static float FocusScale(float scale, float fov)
    {
        float half = Mathf.Clamp(fov,20,130)*.00872664626f;
        return Mathf.Atan(.5f*Mathf.Tan(half*scale))/half;
    }
    static bool hideKeys;

    public static void PilotPrompt(InputGlyph primary, InputGlyph alt, ref string words, ref string other, ref bool hold)
    {
        string action = InPilotSeat() ? "Mouse" : "Interact";
        if (primary && primary.Action != action) primary.Action = action;
        if (alt && alt.Action != action) alt.Action = action;
        if (!focus || string.IsNullOrEmpty(hintText) || MenuUp || GameInput.Blocked) return;
        words = hintText;
        other = null;
        hold = false;
    }

    static readonly ControlChip[] pilotExtras = {
        ControlChip.Tap("LMB/RMB", GlyphId.Mouse, "ops.Приборы"),
        ControlChip.Tap("Key:LeftBracket/Key:RightBracket", GlyphId.Plane, "ops.Закрылки − / +"),
        ControlChip.Tap("Key:Semicolon/Key:Quote", GlyphId.Brake, "ops.Щитки − / +"),
        ControlChip.Tap("Key:Minus/Key:Equals", GlyphId.VSpeed, "ops.Триммер − / +"),
        ControlChip.Tap("Key:Backslash", GlyphId.Refresh, "ops.Сброс триммера"),
        ControlChip.Tap("Key:F5", GlyphId.Autopilot, "ops.Автощитки"),
        ControlChip.Tap("Key:F6", GlyphId.Bulb, "ops.Посадочные фары"),
        ControlChip.Tap("Key:F7", GlyphId.Seat, "ops.Ремни"),
        ControlChip.Tap("Key:F8", GlyphId.Megaphone, "ops.Связь с салоном"),
        ControlChip.Tap("Key:F9", GlyphId.Camera, "ops.Свободная камера")
    };

    public static string DeckWord(string key)
    {
        return key.StartsWith("ops.", System.StringComparison.Ordinal) ? Tr(key.Substring(4)) : Loc.T(key);
    }

    static bool MovingCamera { get { return freecam && !cameraLocked; } }
    static float shownSpeed;
    static string speedLabel;

    public static bool CameraChips(List<ControlChip> chips)
    {
        if (!MovingCamera || MenuUp || !PhotoMode.Active) return false;
        if (speedLabel == null || shownSpeed != flySpeed)
        {
            shownSpeed = flySpeed;
            speedLabel = "ops." + Tr("Скорость  ") + flySpeed.ToString("0.##") + Tr(" м/с");
        }
        chips.Add(ControlChip.Tap("MoveWS", GlyphId.Arrow, "ops.Вперёд / назад"));
        chips.Add(ControlChip.Tap("MoveAD", GlyphId.Steering, "ops.Влево / вправо"));
        chips.Add(ControlChip.Tap("Key:Q/Key:E", GlyphId.VSpeed, "ops.Вниз / вверх"));
        chips.Add(ControlChip.Tap("Mouse", GlyphId.Eye, "ops.Поворот камеры"));
        chips.Add(ControlChip.Tap("Wheel", GlyphId.Speed, speedLabel));
        if (InPilotSeat()) chips.Add(ControlChip.Tap("Key:F11", GlyphId.Plane, "ops.Закрепить и пилотировать"));
        chips.Add(ControlChip.Tap("Key:F9", GlyphId.Camera, "ops.Выйти из камеры"));
        return true;
    }

    public static float DeckBottom(float normal)
    {
        return freecam || InPilotSeat() ? 36f : normal;
    }

    public static void PilotChips(List<ControlChip> chips)
    {
        if (!InPilotSeat() || !chips.Exists(c => c.action == "ThrottleUp/ThrottleDown" || c.action == "MoveWS")) return;
        for (int i = chips.Count - 1; i >= 0; i--)
        {
            var chip = chips[i];
            if (chip.action == "ExitSeat")
                chip.action = "Key:" + PilotKeyFor("ExitSeat");
            else if (chip.action == "MoveAD") chip.wordKey = "ops.Крен";
            else if (chip.action == "Interact") chip.action = "LMB/RMB";
            else if (chip.action == "RudderLeft" || chip.action == "RudderRight")
            {
                chips.RemoveAt(i);
                continue;
            }
            chips[i] = chip;
        }
        int turn = chips.FindIndex(c => c.action == "MoveAD");
        chips.Insert(turn < 0 ? System.Math.Min(2, chips.Count) : turn + 1,
            ControlChip.Tap("Key:Q/Key:E", GlyphId.Steering, "ops.Руль"));
        if (!hideKeys)
            foreach (var chip in pilotExtras)
                if (!cameraLocked || chip.action != "Key:F9") chips.Add(chip);
        if (cameraLocked) chips.Add(ControlChip.Tap("Key:F11", GlyphId.Camera, "ops.Двигать камеру"));
        chips.Add(ControlChip.Tap("Key:F10", GlyphId.Book, hideKeys ? "ops.Показать клавиши" : "ops.Скрыть доп. клавиши"));
    }

    public static float DeckMinimum(float normal, float height)
    {
        return height > 440 && InPilotSeat() ? .35f : normal;
    }

    static bool pinWords, wasPinned;
    public static bool RefreshPilotWords(bool languageChanged)
    {
        pinWords = MovingCamera || (!hideKeys && InPilotSeat());
        bool refresh = languageChanged || pinWords != wasPinned;
        wasPinned = pinWords;
        return refresh;
    }

    public static bool ShowPilotWords(bool force) { return force || pinWords; }
    public static float PilotWordAge(float age) { return pinWords ? Mathf.Min(age, 1f) : age; }

    public static bool InPilotSeat()
    {
        var local = PlayerNet.Local;
        return local && local.CurrentSeat is PilotSeat;
    }

    // Resolve bindings at the point of use. Never modify saved preferences.
    public static Key PilotKeyFor(string action)
    {
        var key = GameInput.KeyFor(action);
        if (!InPilotSeat()) return key;
        if (action == "RudderLeft") return Key.Q;
        if (action == "RudderRight") return Key.E;
        if (action == "Interact") return Key.None;
        if (key == Key.Q || key == Key.E)
        {
            if (action == "ExitSeat") return Key.X;
            if (action == "Drop") return Key.None;
        }
        return key;
    }

    public static string PilotLabel(string label, string action)
    {
        return action == "Interact" && InPilotSeat() ? Tr("[ЛКМ / ПКМ]") : label;
    }

    public static bool PilotMouse(int phase)
    {
        var mouse = Mouse.current;
        if (mouse == null || MenuUp || GameInput.Blocked || Time.timeScale <= 0) return false;
        var left = mouse.leftButton;
        var right = mouse.rightButton;
        if (phase == 0) return left.wasPressedThisFrame || right.wasPressedThisFrame;
        if (phase == 1) return left.isPressed || right.isPressed;
        return (left.wasReleasedThisFrame || right.wasReleasedThisFrame) && !left.isPressed && !right.isPressed;
    }

    static bool ReverseLever()
    {
        var mouse = Mouse.current;
        return InPilotSeat() && mouse != null && mouse.rightButton.wasPressedThisFrame;
    }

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
        if (marked && marked != gaugePanel)
        {
            parts.Clear();
            foreach (var r in marked.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.GetComponent<TMPro.TextMeshPro>() == null)
                    parts.Add(r);
            if (parts.Count > 0)
                Highlights.SetParts(highlightOwner, parts, HighlightKind.Normal);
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
