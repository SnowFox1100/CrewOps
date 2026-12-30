using Mayday;
using Mayday.Airport;
using Mayday.UI;
using Mayday.World;
using Mirror;
using UnityEngine;
using System.Collections.Generic;
using P = FlightPace;

public static partial class CrewOps
{
    static readonly string[] paceKeys = { "ops.duration", "ops.faults", "ops.requests", "ops.events" };

    static int PaceSetting(int i) => Mathf.Clamp(PlayerPrefs.GetInt(paceKeys[i], 4), i == 0 ? 3 : 1, 8);

    static string Factor(float value) => "×" + value.ToString("0.##");

    public static void BuildFlightOptions(RectTransform page)
    {
        for (int i = 0; i < paceKeys.Length; i++)
        {
            int id = i;
            var cell = UIF.Rect(paceKeys[i], page);
            UIF.At(cell, UIF.Top, new Vector2((i - 1.5f)*262, -490), new Vector2(246, 78));
            var label = UIF.KText(cell, "Title", paceKeys[i], 22, UITheme.Ink,
                TMPro.TextAlignmentOptions.Center, true, false);
            UIF.At(label.Rect, UIF.Top, Vector2.zero, new Vector2(246, 30));
            var slider = UIF.Slider(cell, "Scale", i == 0 ? 3 : 1, 8, PaceSetting(i), true,
                v => Factor(v*.25f), v => PlayerPrefs.SetInt(paceKeys[id], (int)v), 246);
            UIF.At((RectTransform)slider.transform.parent, UIF.Top, new Vector2(0,-32), new Vector2(246,44));
        }
    }

    public static void StartFlightOptions()
    {
        PlayerPrefs.Save();
        P.Duration = PaceSetting(0)*.25f;
        P.Faults = PaceSetting(1)*.25f;
        P.Requests = PaceSetting(2)*.25f;
        P.Events = PaceSetting(3)*.25f;
        RestoreRoute("");
    }

    public static void RestoreRoute(string path)
    {
        P.Path = path ?? "";
        P.Distance = 1;
    }

    public static float OfferDistance(float metres, byte tier, int airport, bool virtualSite)
    {
        return metres * P.Ticket(tier) / (virtualSite ? 1 : P.Segment(airport));
    }

    public static string TicketDistance(string label, byte tier) => label + " " + Factor(P.Ticket(tier));

    // The game caps major incidents and weather fronts separately per flight.
    public static int EventCount(int count)
    {
        if (P.Events <= 1) return count;
        float target = count * P.Events;
        int whole = (int)target;
        return whole + (UnityEngine.Random.value < target - whole ? 1 : 0);
    }

    public static int OfferFuel(float metres, byte tier) =>
        AirportEconomy.FuelNeeded(metres / P.Ticket(tier));

    public static void BookRoute(DestOption option)
    {
        P.Book(option.airport,option.tier);
    }

    // A destination can already have been built while the ticket board was open.
    // Rebuild the generator only when a segment changed. Reconcile keeps unchanged scenery.
    static string appliedPath = "";
    public static void RefreshRoute(ref RouteGenerator route)
    {
        if (appliedPath == P.Path) return;
        appliedPath = P.Path;
        var next = new RouteGenerator(route.seed);
        next.AdoptHome(route.Airport(0));
        route = next;
    }

    public static bool KeepAirport(bool wanted, AirportRuntime live, RouteGenerator route)
    {
        if (!wanted) return false;
        var def = route.Airport(live.def.index);
        return live.def.absX == def.absX && live.def.absZ == def.absZ;
    }

    public static bool KeepIsland(Dictionary<int,IslandDef> wanted, IslandRuntime live)
    {
        return wanted.TryGetValue(live.def.id, out var def) &&
            live.def.absX == def.absX && live.def.absZ == def.absZ;
    }

    // Sent in the initial world snapshot as well as on destination changes.
    public static void WriteFlightOptions(NetworkWriter writer)
    {
        writer.WriteString(P.Path);
        writer.WriteByte((byte)(P.Duration*4));
        writer.WriteByte((byte)(P.Faults*4));
        writer.WriteByte((byte)(P.Requests*4));
        writer.WriteByte((byte)(P.Events*4));
        writer.WriteByte((byte)(P.Distance*8));
    }

    public static void ReadFlightOptions(NetworkReader reader)
    {
        P.Path = reader.ReadString() ?? "";
        P.Duration = reader.ReadByte()*.25f;
        P.Faults = reader.ReadByte()*.25f;
        P.Requests = reader.ReadByte()*.25f;
        P.Events = reader.ReadByte()*.25f;
        P.Distance = reader.ReadByte()*.125f;
    }
}
