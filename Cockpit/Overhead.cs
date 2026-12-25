using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mirror;
using static CockpitLayout;

public static partial class CrewOps
{
    static Transform overhead;

    static void MountOverhead(Color dark)
    {
        overhead = Node(visor.parent, "Верхний пульт", Vector3.zero);
        overhead.position = new Vector3(Roof.X, Roof.Y, Roof.Z);
        overhead.rotation = Quaternion.Euler(Roof.Pitch, 0, 0);
        overhead.localScale = visor.localScale;
        Box(overhead, new Vector3(0, 0, .038f), new Vector3(Roof.Width, Roof.Height, Roof.Depth), dark);
        LabelAt(overhead, "МУЗЫКА", Roof.MusicX, Roof.MusicY + Roof.LabelOffset, .102f, .014f);
        for (int i = 0; i < 4; i++)
            Box(overhead, new Vector3((i % 2 == 0 ? 1 : -1) * (Roof.Width / 2 - .012f), (i < 2 ? 1 : -1) * (Roof.Height / 2 - .014f), -.009f), new Vector3(.009f, .009f, .004f), Color.gray);
    }

    static void MoveControl(Transform model, Transform basePlate, float x, float y, string text, float size)
    {
        var original = model.GetComponent<Interactable>();
        if (original)
            original.range = Mathf.Max(original.range, 3.2f);
        model.position = basePlate.TransformPoint(new Vector3(x, y, Roof.FaceZ));
        model.rotation = basePlate.rotation * Quaternion.Euler(0, 180, 0);
        LabelAt(basePlate, text, x, y + Roof.LabelOffset, size, .014f);
    }

    static Transform musicKey;
    static TMPro.TextMeshPro songText;

    static void Music(Transform view, bool accessible)
    {
        if (!overhead)
            return;
        if (!musicKey || musicKey.parent != overhead)
        {
            musicKey = Node(overhead, "Музыка", new Vector3(Roof.MusicX, Roof.MusicY, Roof.MusicZ));
            Box(musicKey, Vector3.zero, new Vector3(.101f, .075f, .036f), new Color(.12f, .1f, .095f));
            Box(musicKey, new Vector3(0, 0, -.0225f), new Vector3(.097f, .05f, .010f), new Color(.88f, .045f, .017f));
            songText = Mark(musicKey, "ВКЛ", .096f, .017f);
            songText.transform.localPosition = new Vector3(0, 0, Roof.MusicFace);
            speaker = musicKey.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            speaker.volume = .75f;
            speaker.priority = 16;
            playing = 0;
        }

        var hit = Aim(musicKey, view, Roof.MusicFace);
        if (accessible && !MenuUp && DeckRules.MusicInReach(Vector3.Distance(view.position, musicKey.position)) && Mathf.Abs(hit.x) < Roof.MusicHalfWidth && Mathf.Abs(hit.y) < Roof.MusicHalfHeight)
        {
            Hint(musicKey, started > 0 ? Tr("Остановить музыку") : Tr("Музыка • включить музыку"));
            if (GameInput.InteractDown)
                Request(8);
        }

        if (started > 0 && NetworkTime.time - started >= 204.11 && NetworkServer.active)
            started = 0;
        if (started != playing && (started == 0 || Time.unscaledTime >= retryMusic))
        {
            speaker.Stop();
            playing = 0;
            if (started > 0)
            {
                if (!song)
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "CrewMusic.pcm"));
                    var data = new float[bytes.Length / 2];
                    for (int i = 0; i < data.Length; i++)
                        data[i] = (short)(bytes[2 * i] | bytes[2 * i + 1] << 8) / 32768f;
                    song = AudioClip.Create("smeshariki_01", data.Length, 1, 32000, false);
                    if (!song.SetData(data, 0))
                    {
                        UnityEngine.Object.Destroy(song);
                        song = null;
                        throw new System.Exception("PCM load failed");
                    }
                }

                speaker.clip = song;
                speaker.time = Mathf.Clamp((float)(NetworkTime.time - started), 0, song.length - .1f);
                speaker.Play();
                playing = started;
                Debug.Log("[CrewOps] Music started at " + speaker.time);
            }
        }

        songText.text = started > 0 ? Tr("СТОП") : Tr("ВКЛ");
    }

    static void MountMasterSwitches()
    {
        var switches = UnityEngine.Object.FindObjectsByType<CockpitSwitches>(FindObjectsSortMode.None);
        var master = System.Array.Find(switches, s => s.name == "Toggle_Ready1");
        var lens = master ? master.transform.Find("Lamp_Ready1") : null;
        if (lens)
            lens.localPosition = new Vector3(0, .031f / Roof.LampSize, lens.localPosition.z);
        foreach (var sw in switches)
        {
            int id = (int)sw.kind;
            if (master && sw.bat)
            {
                var parent = sw.transform.parent;
                float scale = overhead.lossyScale.x * Roof.LampSize;
                sw.transform.localScale = Vector3.one * (parent ? scale / parent.lossyScale.x : scale);
                sw.bat.localScale = master.bat.localScale;
                sw.bat.localPosition = master.bat.localPosition;
                foreach (Transform child in sw.transform)
                {
                    if (!lens || !child.name.StartsWith("Lamp_")) continue;
                    child.localPosition = lens.localPosition;
                    child.localScale = lens.localScale;
                }
            }
            sw.range = Mathf.Max(sw.range, 3.15f);
            if (id >= 2 && id <= 5)
                MoveControl(sw.transform, overhead, (id - 3.5f) * Roof.MasterPitch, Roof.MasterY, "МАСТЕР " + (id - 1), .081f);
            else
                MoveControl(sw.transform, overhead, id == 0 ? Roof.WiperX : Roof.CabinLightX, id == 0 ? Roof.SwitchY : Roof.BeltY, id == 0 ? "ЩЁТКИ" : "СВЕТ САЛОН", .11f);
        }
    }
}
