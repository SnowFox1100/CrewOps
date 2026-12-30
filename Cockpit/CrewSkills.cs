using Mayday;
using UnityEngine;
using System.Collections.Generic;

public static partial class CrewOps
{
    const string DualSkill = "crewops.dual";

    const string PilotSkill = "crewops.pilot";
    const string CrewSkillId = "crewops.diagnostics";

    public static SkillFileRow CrewSkill(SkillFileRow file)
    {
        if (file?.nodes == null) return file;
        AddSkill(file, DualSkill, "displays", "skill_crewops_dual", 750);
        AddSkill(file, PilotSkill, "diagnostics", "skill_crewops_pilot", 750);
        AddSkill(file, CrewSkillId, "diagnostics", "skill_crewops_crew", 1500, PilotSkill + ":1");
        return file;
    }

    static void AddSkill(SkillFileRow file, string id, string sub, string icon, int price, params string[] requires)
    {
        if (file.nodes.Exists(n => n != null && n.id == id)) return;
        file.nodes.Add(new SkillNodeRow {
            id = id, branch = "crewops", sub = sub, tier = requires.Length + 1, owner = "crew",
            wired = true, icon = icon,
            levels = new List<SkillLevelRow> { new SkillLevelRow { value = 1, price = price } },
            prereqs = requires, legacy = new string[0], was = new string[0]
        });
    }

    public static bool AllowTabletTab(int tab) => tab != (int)PanelTab.Plane || Skills.Level(CrewSkillId) > 0;

    // Include the purchase in the existing layout cache so an open tablet refreshes immediately.
    public static int TabletLayoutVersion(int language) =>
        AllowTabletTab((int)PanelTab.Plane) ? ~language : language;

    public static void CrewBranch(ref string[] ids, ref string[] keys, ref string[] icons,
        ref Vector2[] directions, ref Color[] colours, ref Color[] locked, ref Color[] rims)
    {
        Append(ref ids, "crewops");
        Append(ref keys, "skill.branch.crewops");
        Append(ref icons, "skill_hub_crewops");
        // Stock hubs are at (+/-1,+/-1). Keep their radius on the horizontal axis.
        Append(ref directions, new Vector2(1.414214f, 0));
        Append(ref colours, new Color(.02f,.68f,.65f));
        Append(ref locked, new Color(.13f,.34f,.36f));
        Append(ref rims, new Color(.64f,.96f,.92f));
    }

    static void Append<T>(ref T[] items, T item)
    {
        System.Array.Resize(ref items, items.Length + 1);
        items[items.Length - 1] = item;
    }

    public static Sprite CrewSkillIcon(string id)
    {
        if (id != "skill_hub_crewops" && id != "skill_crewops_dual" &&
            id != "skill_crewops_pilot" && id != "skill_crewops_crew") return null;
        if (pilotSprites.TryGetValue(id, out var cached) && cached) return cached;
        var art = new KeyArt();
        if (id == "skill_hub_crewops")
        {
            art.Stroke(4,14,4,10,6,6,10,4,14,4,18,6,20,10,20,15,18,18,13,19);
            art.Stroke(4,11,7,11,7,17,4,17,3,16,3,12,4,11);
            art.Stroke(20,11,17,11,17,16,20,16,21,15,21,12,20,11);
            art.Stroke(11,19,14,19);
        }
        else if (id == "skill_crewops_pilot")
        {
            art.Stroke(2,12,7,12,10,5,14,19,17,12,22,12);
        }
        else if (id == "skill_crewops_crew")
        {
            art.Stroke(8,3,16,3,16,9,8,9,8,3);
            art.Stroke(12,9,12,13,5,13,5,16);
            art.Stroke(12,13,19,13,19,16);
            for (int x = 2; x <= 16; x += 14)
                art.Stroke(x,16,x+6,16,x+6,21,x,21,x,16);
        }
        else
        {
            for (int x = 2; x <= 14; x += 12)
            {
                art.Stroke(x,6,x+8,6,x+8,16,x,16,x,6);
                art.Stroke(x+4,16,x+4,19);
                art.Stroke(x+2,19,x+6,19);
            }
        }
        return pilotSprites[id] = art.Finish(id);
    }
}
