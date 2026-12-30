using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

// Initialized by GameInput before it loads the player's saved overrides.
public static class CrewBindings
{
    static readonly (string action, Key key, string ru, string en)[] controls = {
        ("OpsFlapsLess", Key.LeftBracket, "Убрать закрылки на шаг", "Retract flaps one step"),
        ("OpsFlapsMore", Key.RightBracket, "Выпустить закрылки на шаг", "Extend flaps one step"),
        ("OpsSpoilersLess", Key.Semicolon, "Убрать щитки на шаг", "Retract spoilers one step"),
        ("OpsSpoilersMore", Key.Quote, "Выпустить щитки на шаг", "Extend spoilers one step"),
        ("OpsAutoSpoilers", Key.F5, "Автощитки", "Auto spoilers"),
        ("OpsLanding", Key.F6, "Посадочные фары", "Landing lights"),
        ("OpsBelts", Key.F7, "Табло ремней", "Seat belt sign"),
        ("OpsCabin", Key.F8, "Связь с салоном", "Cabin intercom"),
        ("OpsHints", Key.F10, "Подсказки пилота", "Pilot hints"),
        ("OpsCamera", Key.F9, "Свободная камера", "Free camera"),
        ("OpsLock", Key.F11, "Закрепить камеру", "Lock camera"),
        ("OpsFlyForward", Key.W, "Камера вперёд", "Camera forward"),
        ("OpsFlyBack", Key.S, "Камера назад", "Camera back"),
        ("OpsFlyLeft", Key.A, "Камера влево", "Camera left"),
        ("OpsFlyRight", Key.D, "Камера вправо", "Camera right"),
        ("OpsFlyDown", Key.Q, "Камера вниз", "Camera down"),
        ("OpsFlyUp", Key.E, "Камера вверх", "Camera up")
    };

    static readonly Dictionary<string, int> labels = new Dictionary<string, int>();

    public static string[] Register(string[] actions, Dictionary<string, Key> defaults)
    {
        int start = actions.Length;
        Array.Resize(ref actions, start + controls.Length);
        for (int i = 0; i < controls.Length; i++)
        {
            var item = controls[i];
            actions[start+i] = item.action;
            defaults.Add(item.action, item.key);
            labels["ui.action." + item.action.ToLowerInvariant()] = i;
        }
        return actions;
    }

    public static string Label(string key, bool ru)
    {
        if (!labels.TryGetValue(key, out int i)) return null;
        return "CrewOps · " + (ru ? controls[i].ru : controls[i].en);
    }

    public static int Group(string action)
    {
        if (action == null || !action.StartsWith("Ops", StringComparison.Ordinal)) return 0;
        if (action == "OpsCamera" || action == "OpsLock") return 2;
        return action.StartsWith("OpsFly", StringComparison.Ordinal) ? 3 : 1;
    }

    // Camera motion and normal gameplay are mutually exclusive. In particular,
    // the stock ExitSeat migration must not treat camera-down as occupying Q.
    public static bool SeparateCameraKeys(string a, string b)
    {
        if (a == null || b == null) return false;
        string other;
        if (a.StartsWith("OpsFly", StringComparison.Ordinal)) other = b;
        else if (b.StartsWith("OpsFly", StringComparison.Ordinal)) other = a;
        else return false;
        return !other.StartsWith("OpsFly", StringComparison.Ordinal) && other != "OpsCamera" && other != "OpsLock"
            && other != "Chat" && other != "Scoreboard" && other != "PushToTalk";
    }
}
