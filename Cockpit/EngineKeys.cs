using UnityEngine;
using Mayday;
using Mayday.Systems;
using Mayday.Service;
using Mirror;
using static CockpitLayout;

public static partial class CrewOps
{
    static Transform[] engineKeys = new Transform[2];
    static int holdingKey = -1;
    static float keyTime;
    static bool keyStop;
    static float[] keyNext = new float[2];

    static float KeyX(int i)
    {
        return i == 0 ? Roof.KeyLeft : Roof.KeyRight;
    }

    static Transform keySection;

    static void MountKeys()
    {
        if (keySection && keySection.parent == overhead && engineKeys[0] && engineKeys[1])
            return;
        if (keySection)
            Object.Destroy(keySection.gameObject);
        keySection = Node(overhead, "CrewOps_EngineKeys", Vector3.zero);
        Transform src = null;
        var switches = Object.FindObjectsByType<IgnitionKey>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var stock in switches)
        {
            var candidate = stock.key ? stock.key : stock.transform.Find("Key");
            if (!candidate)
                continue;
            foreach (var f in candidate.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh && f.GetComponent<MeshRenderer>() && (f.transform == candidate || f.name == "Key"))
                {
                    src = f.transform;
                    break;
                }
            }

            if (src)
                break;
        }

        LabelAt(keySection, "ЗАПУСК", Roof.KeyCenter, Roof.KeyY + Roof.LightLabelOffset, .112f, .014f);
        for (int i = 0; i < 2; i++)
        {
            float x = KeyX(i);
            var key = Node(keySection, "ДВИГ " + (i + 1), new Vector3(x, Roof.KeyY, Roof.KeyZ));
            // The collar attaches the movable key to the face of the overhead panel.
            var collar = Box(keySection, new Vector3(x, Roof.KeyY, -.013f), new Vector3(.033f, .009f, .033f), new Color(.14f, .16f, .19f), PrimitiveType.Cylinder);
            collar.localRotation = Quaternion.Euler(90, 0, 0);
            if (src)
            {
                var blade = StockMesh(src, key);
                blade.localPosition = Vector3.zero;
                blade.localRotation = Quaternion.identity;
                blade.localScale = Vector3.one * .46f;
                blade.gameObject.layer = key.gameObject.layer;
            }
            else
            {
                Box(key, new Vector3(0, 0, -.009f), new Vector3(.008f, .011f, .023f), Color.gray);
                Box(key, Vector3.zero, new Vector3(.014f, .037f, .012f), new Color(.82f, .79f, .69f));
            }

            key.localRotation = Quaternion.Euler(0, 180, 0);
            engineKeys[i] = key;
            LabelAt(keySection, "ДВИГ " + (i + 1), x, Roof.KeyY + Roof.KeyNumberOffset, .058f, .012f);
        }

        foreach (var stock in switches)
        {
            stock.transform.position = overhead.TransformPoint(new Vector3(Roof.KeyCenter, Roof.KeyY, -.015f));
            foreach (var r in stock.GetComponentsInChildren<Renderer>(true))
                r.forceRenderingOff = true;
            foreach (var c in stock.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }

        holdingKey = -1;
        Debug.Log("[CrewOps] two engine keys mounted, source=" + (src ? src.name : "fallback"));
    }

    static void UpdateKeys(Transform view, bool accessible)
    {
        if (!keySection || !engineKeys[0] || !engineKeys[1])
            MountKeys();
        var hit = Aim(overhead, view, Roof.KeyZ);
        int target = -1;
        for (int i = 0; i < 2; i++)
        {
            var key = engineKeys[i];
            var e = SysRefs.Engine(i);
            if (!key || !e)
                continue;
            float angle = e.State == EngineState.Starting ? 90 : e.Running ? 45 : 0;
            key.localRotation = Quaternion.RotateTowards(key.localRotation, Quaternion.Euler(0, 180, angle), Time.deltaTime * 420);
            if (!accessible || MenuUp || GameInput.Blocked || Vector3.Distance(view.position, key.position) > 3.2f || Mathf.Abs(hit.x - KeyX(i)) > Roof.KeyHalfWidth || Mathf.Abs(hit.y - Roof.KeyY) > Roof.KeyHalfHeight)
                continue;
            target = i;
            bool stop = e.Running;
            if (e.State == EngineState.Starting || e.State == EngineState.Dead)
            {
                Hint(key, Tr("Двигатель ") + (i + 1) + (e.State == EngineState.Starting ? Tr(" • запуск") : Tr(" • неисправен")));
                holdingKey = -1;
                continue;
            }

            float duration = IgnitionSystem.HoldFor(stop ? IgnitionAction.Off : IgnitionAction.Start);
            if (duration <= 0)
            {
                holdingKey = -1;
                Hint(key, (stop ? Tr("Остановить") : Tr("Запустить")) + Tr(" двигатель ") + (i + 1));
                if (GameInput.InteractDown)
                    Request(DeckRules.KeyCommand(i, stop));
                continue;
            }

            if (GameInput.InteractDown)
            {
                holdingKey = i;
                keyStop = stop;
                keyTime = 0;
            }

            bool held = holdingKey == i && keyStop == stop && GameInput.InteractHeld;
            if (held)
                keyTime += Time.deltaTime;
            Hint(key, (stop ? Tr("Остановить") : Tr("Запустить")) + Tr(" двигатель ") + (i + 1) + (held ? " • " + Mathf.Min(100, (int)(100 * keyTime / duration)) + "%" : Tr(" • удерживать")));
            if (held && keyTime >= duration)
            {
                Request(DeckRules.KeyCommand(i, stop));
                holdingKey = -1;
            }
        }

        if (target != holdingKey || !GameInput.InteractHeld)
            holdingKey = -1;
    }

    static void EngineKeyAction(PlayerNet user, byte id)
    {
        int i = DeckRules.KeyEngine(id);
        var key = engineKeys[i];
        if (!NetworkServer.active || !key || Vector3.Distance(user.EyePosition, key.position) > 3.2f || Time.time < keyNext[i])
            return;
        var e = SysRefs.Engine(i);
        if (!e)
            return;
        keyNext[i] = Time.time + .25f;
        if (DeckRules.KeyStop(id))
        {
            if (e.Running)
            {
                ControlSound(user,key,"key_turn",false);
                e.ServerStopRequest(user);
            }
        }
        else if (e.State == EngineState.Off)
        {
            ControlSound(user,key,"key_turn",true);
            e.ServerStartRequest(user, true);
        }
    }
}
