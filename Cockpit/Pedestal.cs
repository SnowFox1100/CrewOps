using UnityEngine;
using Mayday;
using Mayday.Systems;
using static CockpitLayout;

public static partial class CrewOps
{
    static Transform levers;
    static Transform[] handles = new Transform[2];
    static Transform callPad, lockPad;
    static TMPro.TextMeshPro autoFlap, autoSpoiler;

    static Transform PedestalPad(string name, float x, float z)
    {
        var pad = Node(visor.parent, name, Vector3.zero);
        pad.position = new Vector3(x, Pedestal.PadY, z);
        pad.rotation = Quaternion.Euler(Pedestal.PadPitch, 0, 0);
        pad.localScale = visor.localScale / PanelScale;
        Box(pad, new Vector3(0, 0, .03f), new Vector3(Pedestal.PadWidth, Pedestal.PadHeight, Pedestal.PadDepth), metal);
        return pad;
    }

    static TMPro.TextMeshPro[] communicationLabels = new TMPro.TextMeshPro[2], gates = new TMPro.TextMeshPro[2];

    static void UpdatePedestal(Transform view, bool accessible)
    {
        if (!visor)
            return;
        var dark = new Color(.065f, .09f, .12f);
        if (!overhead || overhead.parent != visor.parent)
        {
            MountOverhead(dark);
            callPad = PedestalPad("Вызов", Pedestal.CallX, Pedestal.CallZ);
            lockPad = PedestalPad("Блокировка", Pedestal.LockX, Pedestal.LockZ);
            for (int i = 0; i < 2; i++)
            {
                communicationLabels[i] = Mark(i == 0 ? callPad : lockPad, "", .215f, .032f);
                communicationLabels[i].transform.localPosition = new Vector3(0, i == 0 ? .071f : .065f, -.013f);
            }
        }

        UpdateCallAndLock(view, accessible);
        EnsureLeverModels(dark);
        autoSpoiler.text = armed ? Tr("АВТО ВКЛ") : Tr("АВТО ВЫКЛ");
        autoFlap.text = svc.mode == 0 ? Tr("АВТО ВКЛ") : Tr("АВТО ВЫКЛ");
        var autoHit = Aim(levers, view, Pedestal.AutoFace);
        bool onGrip = OnSpoilerGrip(view);
        bool autoOver = !onGrip && accessible && !MenuUp && Mathf.Abs(Mathf.Abs(autoHit.x) - Pedestal.LeverX) < Pedestal.AutoHalfWidth && Mathf.Abs(autoHit.y - Pedestal.AutoY) < Pedestal.AutoHalfHeight;
        if (autoOver)
        {
            bool flaps = autoHit.x > 0;
            Hint(levers.Find(flaps ? "Автозакрылки" : "Автощитки"), flaps ? Tr("Автоматическое управление закрылками") : Tr("Автовыпуск щитков при касании"));
            if (linked && GameInput.InteractDown)
                Request((byte)(flaps ? 35 : 25));
        }

        int flapStop = DeckRules.FlapStop(svc.mode, aircraft.FlapSetting);
        var face = Aim(levers, view, Pedestal.SlotFace);
        var hand = Aim(levers, view, Pedestal.GripAim);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? Pedestal.LeverX : -Pedestal.LeverX;
            float y = Pedestal.StopStart - Pedestal.Travel * (i == 0 ? flapStop * .5f : svc.spoiler * .5f);
            bool atSlot = Mathf.Abs(face.x - x) < Pedestal.SlotHalfWidth && Mathf.Abs(face.y) < Pedestal.SlotHalfHeight;
            bool atFlap = i == 0 && Mathf.Abs(hand.x - x - Pedestal.FlapOffsetX) < Pedestal.GripHalfWidth && Mathf.Abs(hand.y - y) < Pedestal.GripHalfHeight;
            bool over = onGrip ? i == 1 : atSlot || atFlap;
            handles[i].localPosition = new Vector3(x, y, over ? Pedestal.HoverZ : Pedestal.RestZ);
            if (accessible && over && !MenuUp && !autoOver)
            {
                Hint(handles[i], i == 0 ? Tr("Закрылки • ") + Tr(modes[flapStop + 1]) : Tr("Щитки • ") + (50 * svc.spoiler) + "%");
                if (GameInput.InteractDown)
                    Request((byte)(i + (ReverseLever() ? 11 : 4)));
            }

            gates[i].text = !linked ? Tr("СВЯЗЬ") : i == 0 ? Tr(modes[flapStop + 1]) : (50 * svc.spoiler) + "%";
        }
    }

    static void EnsureLeverModels(Color dark)
    {
        if (!levers || levers.parent != visor.parent)
        {
            levers = Node(visor.parent, "Механизация крыла", Vector3.zero);
            levers.position = new Vector3(Pedestal.X, Pedestal.Y, Pedestal.Z);
            levers.rotation = Quaternion.Euler(Pedestal.Pitch, 0, 0);
            levers.localScale = visor.localScale / PanelScale;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? Pedestal.LeverX : -Pedestal.LeverX;
                Box(levers, new Vector3(x, 0, .048f), new Vector3(Pedestal.LeverWidth, Pedestal.LeverLength, Pedestal.LeverDepth), dark);
                Box(levers, new Vector3(x * .74f, 0, .095f), new Vector3(.14f, .38f, .06f), dark);
                Box(levers, new Vector3(x, -.035f, -.014f), new Vector3(.045f, .258f, .012f), Color.black);
                Mark(levers, i == 0 ? "ЗАКРЫЛКИ" : "ЩИТКИ", .21f, .033f).transform.localPosition = new Vector3(x, .18f, -.014f);
                gates[i] = Mark(levers, "", .20f, .04f);
                gates[i].transform.localPosition = new Vector3(x, .132f, -.014f);
                int stops = 3;
                for (int n = 0; n < stops; n++)
                    Box(levers, new Vector3(x - .063f, Pedestal.StopStart - Pedestal.Travel * n / (stops - 1), -.016f), new Vector3(.048f, .009f, .009f), Color.white);
                var h = handles[i] = Node(levers, i == 0 ? "Закрылки" : "Щитки", new Vector3(x, 0, Pedestal.RestZ));
                LeverGrip(h, i == 0);
            }
        }

        if (!autoSpoiler || autoSpoiler.transform.parent != levers)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Pedestal.LeverX;
                Box(levers, new Vector3(x, Pedestal.AutoY - .004f, .012f), new Vector3(.208f, .092f, .085f), dark);
                Box(levers, new Vector3(x, Pedestal.AutoY, Pedestal.AutoZ), new Vector3(.187f, .065f, .02f), new Color(.14f, .29f, .32f)).name = side < 0 ? "Автощитки" : "Автозакрылки";
                var label = Mark(levers, "АВТО", .18f, .035f);
                label.transform.localPosition = new Vector3(x, Pedestal.AutoY, Pedestal.AutoFace);
                if (side < 0)
                    autoSpoiler = label;
                else
                    autoFlap = label;
            }
        }
    }

    static void UpdateCallAndLock(Transform view, bool accessible)
    {
        if (accessible && !MenuUp)
        {
            var call = Aim(callPad, view, Pedestal.CallAimZ);
            var latch = Aim(lockPad, view, Pedestal.LockAimZ);
            if (Mathf.Abs(call.x) < Pedestal.CallHalfWidth && Mathf.Abs(call.y) < Pedestal.CallHalfHeight)
            {
                Hint(callButton, Tr("Громкая связь"));
                if (GameInput.InteractDown)
                    Request(6);
            }
            else if (lockSwitch != null && Mathf.Abs(latch.x) < Pedestal.LockHalfWidth && Mathf.Abs(latch.y + .018f) < Pedestal.LockHalfHeight)
            {
                Hint(lockSwitch.root, locked ? Tr("Отпереть кабину") : Tr("Запереть закрытую дверь"));
                if (GameInput.InteractDown)
                    Request(10);
            }
        }

        communicationLabels[0].text = !linked ? Tr("ТАБ") : PublicAddress.IsHolder(PlayerNet.Local.netId) ? Tr("ОТБОЙ") : PublicAddress.HolderNetId != 0 ? Tr("ЗАНЯТО") : Tr("ВЫЗОВ");
        communicationLabels[1].text = locked ? Tr("ЗАПЕРТО") : Tr("ЗАМОК");
    }
}
