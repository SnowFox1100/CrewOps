using UnityEngine;
using Mayday;
using Mayday.UI;
using Mayday.Flight;
using Mayday.World;
using T = Mayday.PlaneTelemetry;

public static partial class CrewOps
{
    static readonly FlightSafety safety = new FlightSafety();
    static bool onRunway, startingStand=true;
    static ulong remoteWarnings;
    static bool deckPowered;
    static float deckStart;

    public static bool ProtectBelts()
    {
        return T.SeatbeltSign && FlightSafety.BeltRequired(T.OnGround,onRunway,T.ParkingBrake,
            T.GroundSpeed,T.AGL,T.TargetSpeed,T.GearDownCommand,T.VerticalSpeed);
    }

    public static float BeltComplaintClock(float seconds) => ProtectBelts() ? 0f : seconds;
    public static bool BeltComplaintAllowed(bool sign) => sign && !ProtectBelts();

    // Applied only to the cockpit zone. Keep the original electrical and damage multipliers.
    public static float DeckLightLevel()
    {
        if (!EnabledLamp(5) || !T.BatteryOn || !PowerBus.IsPowered(PowerBusId.CabinLights))
        {
            deckPowered=false;
            return 0;
        }
        if (!deckPowered) { deckStart=Time.time; deckPowered=true; }
        float t=Time.time-deckStart;
        if (t>=.48f) return 1f;
        float pulse=Mathf.Sin(t*19.635f);
        return Mathf.SmoothStep(0,1,t/.055f)*(1-.68f*(1-t/.48f)*pulse*pulse);
    }

    public static void LimitSalonLight(Light light)
    {
        // The native interior uses a fixed Z plane at the cockpit bulkhead.
        if (!light || light.type != LightType.Point) return;
        float distance=13.95f-light.transform.position.z;
        if (distance>0 && light.range>distance)
            light.range=Mathf.Max(.01f,distance);
    }

    public static float InteriorLevel(float level, Light light)
    {
        LimitSalonLight(light);
        return light && light.transform.position.z >= 13.95f ? DeckLightLevel() : level;
    }

    public static string SafetyReason(string key)
    {
        switch (key)
        {
            case "faults.f.crewops_lamp_left": return Russian ? "Левая посадочная фара" : "Left landing light";
            case "faults.f.crewops_lamp_right": return Russian ? "Правая посадочная фара" : "Right landing light";
            case "ops.duration": return Russian ? "Длительность рейса" : "Flight duration";
            case "ops.faults": return Russian ? "Частота поломок" : "Fault frequency";
            case "ops.requests": return Russian ? "Запросы пассажиров" : "Passenger requests";
            case "ops.events": return Russian ? "События в полёте" : "In-flight events";
            case "ledger.crew.weather": return Russian ? "Прогноз погоды" : "Weather forecast";
            case "ledger.crew.taxi": return Russian ? "РУЛЁЖ выключены на РД" : "Taxi lights off on taxiway";
            case "ledger.crew.offtakeoff": return Russian ? "Взлёт вне ВПП" : "Takeoff outside runway";
            case "ledger.crew.offlanding": return Russian ? "Посадка вне ВПП" : "Landing outside runway";
            case "skill.branch.crewops": return "CrewOps";
            case "skill." + PilotSkill + ".name": return Russian ? "Диагностика пилота" : "Pilot diagnostics";
            case "skill." + PilotSkill + ".line": return Russian ? "Показывает неисправности на планшете первого пилота." : "Shows faults on the captain’s cockpit tablet.";
            case "skill." + PilotSkill + ".v1": return Russian ? "Схема самолёта и список неисправностей в кабине" : "Aircraft diagram and fault list in the cockpit";
            case "skill." + CrewSkillId + ".name": return Russian ? "Диагностика экипажа" : "Crew diagnostics";
            case "skill." + CrewSkillId + ".line": return Russian ? "Открывает вкладку «Самолёт» в личных планшетах всего экипажа." : "Unlocks the Plane tab on every crew member’s tablet.";
            case "skill." + CrewSkillId + ".v1": return Russian ? "Доступ к диагностике для всех игроков" : "Diagnostics for all players";
            case "skill." + DualSkill + ".name": return Russian ? "Доп. центральный дисплей" : "Additional centre display";
            case "skill." + DualSkill + ".line": return Russian ? "Выводите маршрут, системы или погоду на два экрана." : "Show route, systems or weather on two screens.";
            case "skill." + DualSkill + ".v1": return Russian ? "Два дисплея вместо одного в центре кабины" : "Two displays in the centre of the cockpit";
            case "ledger.crew.signals": return Russian ? "СТРОБ выключены" : "Strobes off";
            case "ledger.crew.nav": return Russian ? "БАНО выключены при движении" : "Moving with nav lights off";
            case "ledger.crew.beacon": return Russian ? "Двигатель работает без МАЯКА" : "Engine running with beacon off";
            case "ledger.crew.runway": return Russian ? "ПОСАД или РУЛЁЖ выключены" : "Landing or taxi lights off";
            case "ledger.crew.glare": return Russian ? "ПОСАД ослепляет парковщика" : "Landing lights dazzle marshaller";
            case "ledger.crew.strobe": return Russian ? "СТРОБ на стоянке" : "Strobes on at stand";
            case "ledger.crew.unbelted": return Russian ? "Пассажиры не пристёгнуты" : "Passengers not buckled up";
            case "ledger.crew.belts": return Russian ? "Табло ремней выключено" : "Seat belt sign off";
            default: return key != null && key.StartsWith("ui.action.ops", System.StringComparison.Ordinal)
                ? CrewBindings.Label(key, Russian) : null;
        }
    }

    public static bool OnStrip(Vector3 position,RunwayInfo runway,out bool pad,out bool taxi,out bool apron)
    {
        pad=taxi=apron=false;
        var axis=runway.thresholdB-runway.thresholdA;
        axis.y=0;
        float half=axis.magnitude*.5f;
        if(half<1)return false;
        axis/=half*2;
        var delta=position-runway.thresholdA;
        float x=Vector3.Dot(delta,axis)-half;
        float z=Airfield.Runway+delta.z*axis.x-delta.x*axis.z;
        var point=new Vector2(x,z);
        apron=AirportLayout.Apron.Contains(point) || AirportLayout.HangarApron.Contains(point)
            || AirportLayout.GaApron.Contains(point);
        pad=Airfield.TurnPad(half,x,z);
        taxi=!pad && (Airfield.Paved(half,x,z) || AirportLayout.TaxiJunction.Contains(point)
            || AirportLayout.InTaxiFillet(x,z));
        return Mathf.Abs(x)<=half && Mathf.Abs(z-Airfield.Runway)<=(runway.width>0 ? runway.width : 30)*.5f;
    }

    public static void CheckFlightSafety(FlightSim sim,float dt,ref FlightSim.StepResult result)
    {
        onRunway=false;
        var state=GameState.Instance;
        var world=WorldManager.Instance;
        if (!state || !world || T.Crashed || state.Phase==GamePhase.GameOver)
        {
            safety.Reset();
            return;
        }
        bool airborne=!sim.OnGround, runway=false, stand=false, taxi=false, strip=false;
        float speed=Mathf.Abs(sim.Speed);
        if (airborne || speed>1) startingStand=false;
        if (!airborne || result.liftoff || result.touchdown)
        {
            var pos=result.touchdown ? result.pos : sim.Pos;
            var site=world.FindAirportNear(pos,1500f);
            if (site)
            {
                bool pad,nosePad,noseTaxi;
                strip=OnStrip(pos,site.runway,out pad,out taxi,out stand);
                bool nose=OnStrip(StandPlan.NoseWheel(pos,sim.Heading),site.runway,out nosePad,out noseTaxi,out _);
                runway=!airborne && (strip || nose || pad || nosePad);
                taxi=(taxi || noseTaxi) && speed>.1f && !runway;
                if (!stand && !runway && !taxi && site.stand)
                {
                    Vector3 origin;
                    Quaternion orientation;
                    PlaneFlight.StandWorldPose(site,out origin,out orientation);
                    stand=StandPlan.InStand(Quaternion.Inverse(orientation)*(pos-origin),sim.Heading-orientation.eulerAngles.y);
                }
            }
        }
        bool guided=StandGuide.Active && StandGuide.Phase==StandPhase.Parked;
        stand=!airborne && FlightSafety.AtStand(runway,guided,stand,startingStand && !taxi,T.ParkingBrake,speed);
        onRunway=runway;
        bool landing=airborne && T.AGL<90 && (T.TargetSpeed==45 || T.TargetSpeed==55 || (T.GearDownCommand && T.VerticalSpeed<-.5f));
        bool power=T.ThrottleCmd!=null && System.Array.Exists(T.ThrottleCmd,x=>x>=.65f);
        bool required=safety.BeltPhase(dt,runway,airborne,landing,speed,power);
        bool secured=T.SeatbeltSign && CabinSeats.UnbeltedCount==0;
        int due=safety.Step(dt,state.Leg,lights,runway,airborne,landing,stand,required,secured,taxi,result.liftoff,result.touchdown,strip,
            night: Mayday.Passengers.PassengerDirector.SlNightNow, moving: speed>.1f,
            running: T.EngineRunning!=null && System.Array.IndexOf(T.EngineRunning,true)>=0);
        if ((due & FlightSafety.OffTakeoff)!=0) Fine(state,250,"ledger.crew.offtakeoff");
        if ((due & FlightSafety.OffLanding)!=0) Fine(state,250,"ledger.crew.offlanding");
        for (int i=0;i<FlightSafety.Count;i++)
            if ((due & (1<<i))!=0) Fine(state,fineAmounts[i],WarningKey(i));
    }

    static readonly string[] fineKeys = {"ledger.crew.signals","ledger.crew.runway","ledger.crew.glare","ledger.crew.strobe","ledger.crew.belts","ledger.crew.taxi","ledger.crew.nav","ledger.crew.beacon"};
    static readonly int[] fineAmounts = {150,100,75,50,100,50,150,150};
    static string WarningKey(int i) => (1<<i)==FlightSafety.Belts && T.SeatbeltSign ? "ledger.crew.unbelted" : fineKeys[i];
    sealed class WarningCard
    {
        public RectTransform plate, bar;
        public UIText title, reason;
        public UnityEngine.UI.Image fill;
        public int shown;
        public WarningCard(RectTransform parent,Color background)
        {
            plate=UIF.Rect("CrewSafety",parent);
            UIF.At(plate,Vector2.one,Vector2.one,Vector2.zero,new Vector2(380,68));
            plate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            UIF.ShadowFor(plate,12,6,-3,.24f);
            UIF.Stretch(UIF.Round(plate,"Bg",background,12,false).rectTransform,0,0,0,0);
            title=UIF.Text(plate,"Countdown","",19,Color.white,TMPro.TextAlignmentOptions.MidlineLeft,true,false);
            reason=UIF.Text(plate,"Words","",19,new Color(1,.97f,.92f),TMPro.TextAlignmentOptions.MidlineLeft,false,true);
            var left=Vector2.up;
            UIF.At(title.Rect,left,left,new Vector2(12,-3),new Vector2(356,26));
            UIF.At(reason.Rect,left,left,new Vector2(12,-28),new Vector2(356,26));
            fill=UIF.Round(plate,"Time",Color.white,2,false);
            bar=UIF.At(fill.rectTransform,left,left,new Vector2(12,-57),new Vector2(356,4));
        }
    }

    static readonly WarningCard[] warningCards=new WarningCard[FlightSafety.Count];
    public static void DrawSafetyWarnings(RectTransform root,float x,float top,float bottom,Color background)
    {
        ulong flags=Mirror.NetworkServer.active ? safety.Warnings : linked ? remoteWarnings : 0;
        if (!aircraft || T.Crashed || MenuUp) flags=0;
        float y=float.IsNaN(bottom) ? top : Mathf.Min(top,bottom-6);
        for(int i=0;i<warningCards.Length;i++)
        {
            var card=warningCards[i];
            int remaining=FlightSafety.Tenths(flags,i);
            if(remaining==0)
            {
                if(card!=null && card.plate && card.plate.gameObject.activeSelf) card.plate.gameObject.SetActive(false);
                continue;
            }
            if(card==null || !card.plate || card.plate.parent!=root)
                warningCards[i]=card=new WarningCard(root,background);
            if(!card.plate.gameObject.activeSelf) card.plate.gameObject.SetActive(true);
            card.plate.anchoredPosition=new Vector2(x,y);
            int seconds=(remaining+9)/10;
            int shown=Russian ? seconds : -seconds;
            if(card.shown!=shown)
            {
                card.shown=shown;
                card.title.Text=Russian ? "ШТРАФ ЧЕРЕЗ "+seconds+" С" : "FINE IN "+seconds+" S";
            }
            card.reason.Text=SafetyReason(WarningKey(i));
            var accent=remaining<=20 ? new Color(1,.35f,.27f) : new Color(1,.77f,.27f);
            card.title.Color=accent;
            card.fill.color=accent;
            card.bar.sizeDelta=new Vector2(356*remaining/(10*FlightSafety.Grace),4);
            y-=74;
        }
    }

    static void Fine(GameState state,int amount,string key)
    {
        int cost=EconomyRules.ChargePenalty(amount);
        if (cost>0) state.ServerAddMoneyOldWay(-cost,key);
    }
}
