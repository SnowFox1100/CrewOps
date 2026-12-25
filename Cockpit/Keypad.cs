using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mirror;
using static CockpitLayout;

public static partial class CrewOps
{
    static readonly System.Random codeRandom = new System.Random();
    static string doorCode, entered = "";
    static Transform keypad;
    static Transform[] padButtons = new Transform[12];
    static TMPro.TextMeshPro digitLine, inputLine;
    static float errorUntil;
    static int lastDigit = -1;
    static string lastInput;

    static void SetDoorCode(string code)
    {
        if (doorCode == code)
            return;
        doorCode = code;
        entered = "";
        errorUntil = 0;
        lastDigit = -1;
    }

    static void SubmitCode(PlayerNet user, string entry)
    {
        if (!NetworkServer.active || !cabin || !keypad || user.IsDead || user.IsSeated || cabin.IsOpen(DoorId.Cockpit) || !DeckRules.CodeMatches(doorCode, entry))
            return;
        var eye = keypad.InverseTransformPoint(user.EyePosition);
        if (eye.z >= 0 || eye.sqrMagnitude > 2.4f * 2.4f)
            return;
        bool wasLocked = locked;
        locked = false;
        cabin.ServerToggle(DoorId.Cockpit, user);
        if (cabin.IsOpen(DoorId.Cockpit))
            SetDoorCode(null);
        else
            locked = wasLocked;
    }

    static void BuildKeypad(Transform wall)
    {
        keypad = Node(wall, "Кодовый замок", Vector3.zero);
        keypad.position = new Vector3(EntryPanel.X, EntryPanel.Y, EntryPanel.Z);
        keypad.rotation = Quaternion.identity;
        var light = new Color(.65f, .7f, .73f);
        Box(keypad, new Vector3(0, 0, .033f), new Vector3(.291f, .451f, .084f), metal);
        Box(keypad, new Vector3(0, 0, -.009f), new Vector3(.276f, .434f, .008f), light);
        Box(keypad, new Vector3(0, .15f, -.014f), new Vector3(.254f, .115f, .006f), Color.black);
        digitLine = Mark(keypad, "", .238f, .044f);
        digitLine.transform.localPosition = new Vector3(0, .17f, -.018f);
        inputLine = Mark(keypad, "", .246f, .023f);
        inputLine.transform.localPosition = new Vector3(0, .118f, -.018f);
        for (int i = 0; i < 12; i++)
        {
            var pos = new Vector3((i % 3 - 1) * EntryPanel.ColumnStep, EntryPanel.FirstRow - (i / 3) * EntryPanel.RowStep, EntryPanel.KeyZ);
            var key = padButtons[i] = Node(keypad, i == 9 ? "C" : i == 10 ? "0" : i == 11 ? "OK" : (i + 1).ToString(), pos);
            var color = i == 9 ? new Color(.74f, .09f, .07f) : i == 11 ? new Color(.04f, .55f, .29f) : new Color(.23f, .31f, .39f);
            Box(key, Vector3.zero, new Vector3(.075f, .061f, .012f), color);
            Mark(key, key.name, .071f, .04f).transform.localPosition = new Vector3(0, 0, -.007f);
        }

        lastDigit = -1;
        lastInput = null;
    }

    static bool KeypadView(Transform view, bool open)
    {
        if (!keypad || keypad.parent != cabin.cockpitLeaf.parent)
            BuildKeypad(cabin.cockpitLeaf.parent);
        bool ready = !open && linked && doorCode != null && doorCode.Length == DeckRules.CodeLength;
        int digit = ready ? DeckRules.DigitIndex(entered) : -1;
        if (digit != lastDigit || digit < 0)
        {
            digitLine.text = digit == DeckRules.CodeLength ? "16/16  OK" : ready ? (digit + 1).ToString("00") + "/16   " + doorCode[digit] : (open ? Tr("ОТКРЫТО") : "...");
            digitLine.color = locked ? goldInk : Color.green;
            lastDigit = digit;
        }

        bool error = Time.unscaledTime < errorUntil;
        inputLine.color = error ? Color.red : Color.cyan;
        string line = !ready ? null : error ? Tr("НЕВЕРНЫЙ КОД") : entered;
        if (line != lastInput)
        {
            lastInput = line;
            inputLine.text = line == null ? "" : error ? line : line.PadRight(16, '_');
        }

        if (!ready || MenuUp || GameInput.Blocked || PlayerNet.Local.IsSeated)
            return false;
        var eye = keypad.InverseTransformPoint(PlayerNet.Local.EyePosition);
        if (eye.z >= 0 || eye.sqrMagnitude > 2.4f * 2.4f)
            return false;
        var hit = Aim(keypad, view, EntryPanel.KeyFace);
        for (int i = 0; i < 12; i++)
        {
            var key = padButtons[i];
            var delta = hit - key.localPosition;
            if (Mathf.Abs(delta.x) > EntryPanel.KeyHalfWidth || Mathf.Abs(delta.y) > EntryPanel.KeyHalfHeight)
                continue;
            Hint(key, i == 9 ? Tr("Сбросить ввод") : i == 11 ? Tr("Подтвердить код") : Tr("Ввести ") + key.name);
            if (GameInput.InteractDown)
            {
                Sfx.Play("button_press",key.position,.8f,i==9?.96f:1.04f);
                errorUntil = 0;
                if (i != 11)
                    entered = DeckRules.KeyInput(entered, i);
                else if (!DeckRules.CodeMatches(doorCode, entered))
                {
                    entered = "";
                    errorUntil = Time.unscaledTime + 1.2f;
                }
                else
                {
                    if (NetworkServer.active)
                        ApplyAction(PlayerNet.Local, 36, entered);
                    else if (NetworkClient.ready)
                        NetworkClient.Send(new Action10 { id = 36, entry = entered });
                    entered = "";
                }
            }

            return true;
        }

        return false;
    }
}
