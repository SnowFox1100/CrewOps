using System.Collections.Generic;
using Mayday;
using Mayday.Airport;
using Mayday.Flight;
using Mayday.Passengers;
using Mayday.Service;
using Mayday.Systems;
using Mayday.UI;
using Mayday.World;
using UnityEngine;

public static partial class CrewOps
{
    static readonly string[] lampKeys = { "crewops.lamp.left", "crewops.lamp.right" };
    static UIButton triggerButton;
    static UIText faultNote;
    static bool choosingFault;

    public static void RegisterLampFaults(List<FaultToggleRow> rows, Dictionary<string,FaultToggleRow> index)
    {
        for (int i=0; i<lampKeys.Length; i++)
        {
            string key = lampKeys[i];
            if (index.ContainsKey(key)) continue;
            var row = new FaultToggleRow {
                Row=key+"*", Key=key, NameKey=FaultToggles.NameKeyOf(key),
                Group=FaultGroup.Systems, Owner=true, Order=100+i
            };
            rows.Add(row);
            index.Add(key,row);
        }
    }

    static void UpdateLampWear(float dt)
    {
        int enabled = 0;
        for (int i=0; i<lampKeys.Length; i++)
            if (FaultToggles.IsOn(lampKeys[i])) enabled |= 1<<i;
            else if (svc.LampBroken(i)) svc.ReplaceLamp(i);
        svc.RunLamps(dt,LandingPower(),codeRandom,enabled);
    }

    static bool CanTrigger => Mirror.NetworkServer.active && FaultToggles.Live &&
        FaultToggles.CanEdit && FaultToggles.Known;

    public static void OpenFaultMenu(UIButton done, UIText note)
    {
        choosingFault = false;
        faultNote = note;
        var footer = done.transform.parent;
        if (!triggerButton || triggerButton.transform.parent != footer)
        {
            triggerButton = UIF.Button(footer,"CrewTrigger","Trigger",ChooseFault,ButtonStyle.Secondary,
                216,76,null,28,24);
            UIF.At((RectTransform)triggerButton.transform,UIF.Right,new Vector2(-316,0),new Vector2(216,76));
        }
        bool active = CanTrigger;
        triggerButton.gameObject.SetActive(active);
        ((RectTransform)note.transform.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,active ? 484 : 708);
        triggerButton.Label.Text = Russian ? "Вызвать" : "Trigger";
    }

    static void ChooseFault()
    {
        choosingFault = !choosingFault;
        triggerButton.Label.Text = choosingFault ? (Russian ? "Отмена" : "Cancel") : (Russian ? "Вызвать" : "Trigger");
        faultNote.Text = choosingFault ? (Russian ? "Выберите событие для запуска" : "Select an event to trigger")
            : Loc.T("faults.note.host");
    }

    public static bool TryTriggerFault(string key)
    {
        if (!choosingFault) return false;
        ChooseFault();
        var row = FaultToggles.RowOf(key);
        if (!CanTrigger || !aircraft || PlaneTelemetry.Crashed || row==null)
        {
            faultNote.Text = Russian ? "Запуск сейчас недоступен" : "Unavailable right now";
            return true;
        }
        if (!FaultToggles.IsOn(key))
        {
            faultNote.Text = Russian ? "Сначала включите событие" : "Enable this event first";
            return true;
        }
        try
        {
            manualTrigger = true;
            string result = TriggerFault(key) ?? "";
            Debug.Log("[CrewOps] "+key+" "+result);
            if (result.Contains("no source") || result.Contains("not started") || result.Contains("cannot happen")
                || result.Contains("failed") || result.StartsWith("usage:"))
                faultNote.Text = Russian ? "Сейчас нет условий для запуска" : "Conditions not met";
            else
            {
                if (key=="world.icing") manualIce = true;
                if (key=="world.turbulence" || key=="weather.turbulence") manualTurbulence = true;
                faultNote.Text = (Russian ? "Вызов • " : "Requested • ") + Loc.T(row.NameKey);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            faultNote.Text = Russian ? "Не удалось вызвать событие" : "Could not trigger event";
        }
        finally { manualTrigger = false; }
        return true;
    }

    // Only fixed, local game actions. Each source retains its own crew, target and phase checks.
    static string TriggerFault(string key)
    {
        int lamp = System.Array.IndexOf(lampKeys,key);
        if (lamp>=0)
        {
            svc.brokenLamps |= 1<<lamp;
            refreshState=0;
            return LampFault();
        }
        switch (key)
        {
            case "engine.heat": return EngineUnit.DevHeat("limit L");
            case "engine.blaze": return EngineUnit.DevFire("ignite L");
            case "engine.stages": return EngineUnit.DevBlow("L");
            case "engine.oil": return EngineUnit.DevOil("empty L");
            case "engine.battery": return EngineUnit.DevBattery("flat L");
            case "wing.cap": return FailureDirector.DevChaos47("cap");
            case "wing.split": return WingIceHard.DevIceHard("split R");
            case "wing.blaze":
                foreach (var wing in UnityEngine.Object.FindObjectsByType<WingFire>(FindObjectsSortMode.None))
                    if (wing.ServerIgnite(WingIgnite.Dev,1)) return Russian ? "Пожар крыла" : "Wing fire";
                return Russian ? "Пожар крыла недоступен" : "Wing fire unavailable";
            case "door.jam": return DoorSystem.DevDoor("jamshut main");
            case "tyre.flat": return PlaneFlight.DevTyre("burst r");
            case "bulb.burst": return ElectricalSystem.DevBulbs("burst cabin");
            case "elec.battery": return ElectricalSystem.DevElecParts("bat flat");
            case "elec.blaze": return ElectricalSystem.DevElecParts("blaze");
            case "ap.plug": return ElectricalSystem.DevApModule("plug 0");
            case "ap.modfuse": return ElectricalSystem.DevApModule("fuse 0");
            case "ap.blaze": return ElectricalSystem.DevApModule("blaze");
            case "ap.module": return ElectricalSystem.DevApModule("blow");
            case "cabin.blaze": return GalleySystem.DevMachineLife("burn oven 30");
            case "galley.coffee_dead": return GalleySystem.DevMachineLife("kill coffee");
            case "galley.oven_dead": return GalleySystem.DevMachineLife("kill oven");
            case "galley.hotwater_dead": return GalleySystem.DevMachineLife("kill hotwater");
            case "animal.meet": return LooseAnimals.DevMeet("now");
            case "cargo.croc": return CrocCageItem.DevCroc("burst");
            case "cargo.monkey": return LooseMonkey.DevMonkey("escape");
            case "cargo.bees": return BeehiveCargo.DevBees("pop");
            case "karate": return PassengerDirector.DevKarate("angry");
            case "pax.drunk": return PassengerDirector.DevDrunkPax("start");
            case "pax.smoker": return PassengerDirector.DevPaxSmoke("light");
            case "pax.spill": return PassengerDirector.DevPaxMess("spill");
            case "pax.vomit": return PassengerDirector.DevPaxMess("vomit");
            case "pax.belt_rage": return PassengerDirector.DevBelt("rage near");
            case "pax.accident": return PassengerDirector.DevBelt("pee near");
            case "pax.toilet_rush": return PassengerDirector.DevEventJobs("rush");
            case "pax.panic_attack": return PassengerDirector.DevEventJobs("panic");
            case "pax.coffee_wave": return Passenger.DevCoffeeWave("start");
            case "world.traffic": return TrafficSystem.DevTraffic("now");
            case "front.wind": return WeatherSystem.DevFront("wind");
            case "front.fog": return WeatherSystem.DevFront("fog");
            case "front.storm": return WeatherSystem.DevFront("storm");
            case "weather.turbulence": return WeatherSystem.DevTurb("start");
            case "weather.gust": return NativeEvent("gust");
            case "world.lightning": return NativeEvent("lightning");
            case "hull.breach": return NativeEvent("hull nearest");
            case "hull.panel": return NativeEvent("panel now");
            case "lav.dirty": return NativeEvent("lavdirty");
            case "door.loose": key="door.loose.main"; break;
            case "engine.bird": case "engine.cooling": case "engine.flameout":
            case "engine.oil_leak": case "cowl.loose": case "fuel.leak": case "elec.trip":
                key+=".0"; break;
            case "elec.plug": key="elec.plug.6"; break;
            case "elec.fuse": key="elec.fuse.galley"; break;
        }
        return FailureDirector.DevChaos47("fire "+key);
    }

    static string NativeEvent(string command)
    {
        var ctx=ConsoleCtx.Capturing(null);
        ConsoleEvents.Run(ctx,("event "+command).Split(' '));
        return ctx.TakeOutput();
    }
}
