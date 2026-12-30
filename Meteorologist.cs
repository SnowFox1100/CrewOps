using System.Collections.Generic;
using Mayday;
using Mayday.Characters;
using Mayday.World;
using W = FlightWeather;
using UnityEngine;

public static partial class CrewOps
{
    const int ForecastPrice = 500;
    static readonly List<HumanoidRig> observers = new List<HumanoidRig>();
    static readonly string[] weatherRu = { "ясно", "облачно", "дождь", "гроза", "туман", "снег" };
    static readonly string[] weatherEn = { "clear", "cloudy", "rain", "thunderstorms", "fog", "snow" };
    static readonly string[] lightRu = { "ясно, тихо", "малооблачно", "дождь, слабый ветер", "гроза, слабый ветер", "тихий туман", "снег, слабый ветер" };
    static readonly string[] lightEn = { "fair and quiet", "scattered clouds", "rain, light wind", "storm, lighter wind", "calm fog", "snow, light wind" };
    static readonly string[] windyRu = { "ясно, ветрено", "облачно, ветрено", "дождь с ветром", "гроза с ветром", "ветреный туман", "снег с ветром" };
    static readonly string[] windyEn = { "clear and windy", "windy overcast", "wind-driven rain", "windy storm", "windy fog", "wind-driven snow" };

    static int Variant(LegWeather leg) => W.Variant(WorldManager.Instance ? WorldManager.Instance.Seed : 0, leg.leg, leg.from, leg.to);

    public static void WeatherProfile(LegWeather leg, ref float speed, ref float cloud) =>
        W.Profile(Variant(leg), ref speed, ref cloud);

    static byte forecast; // zero until purchased, then WeatherKind + 1
    static int forecastLeg, forecastFrom, forecastTo;

    static bool WeatherReady()
    {
        var state = GameState.Instance;
        var world = WorldManager.Instance;
        var wx = WeatherSystem.Instance;
        return state && world && wx && state.Phase == GamePhase.Ground && world.DestinationIndex >= 0
            && wx.Leg == state.Leg + 1 && wx.LegFrom == world.CurrentIndex && wx.LegTo == world.DestinationIndex;
    }

    static void CheckForecast()
    {
        var wx = WeatherSystem.Instance;
        if (forecast != 0 && (!wx || wx.Leg != forecastLeg || wx.LegFrom != forecastFrom || wx.LegTo != forecastTo))
            forecast = 0;
    }

    static void BuyForecast(PlayerNet user)
    {
        CheckForecast();
        if (forecast != 0 || user.IsDead || user.IsSeated || !WeatherReady()) return;
        foreach (var npc in observers)
        {
            if (!npc || !npc.gameObject.activeInHierarchy ||
                (npc.transform.position + Vector3.up - user.EyePosition).sqrMagnitude > 12.25f) continue;
            var wx = WeatherSystem.Instance;
            var leg = wx.LiveLeg;
            var report = FlightOutlook(leg);
            bool cells = HasStormCells(wx);
            if (!GameState.Instance.ServerTrySpend(ForecastPrice, "ledger.crew.weather", user)) return;
            var front = wx.LiveFront.Kind;
            int active = front == FrontKind.None ? -1 : front == FrontKind.Wind ? W.Wind :
                front == FrontKind.Fog ? W.Bank : front == FrontKind.Storm ? W.Front : W.Count;
            outlook = W.Plan(report, codeRandom, leg.severity, active,
                cells, leg.Has(WeatherFlags.Icing));
            manualIce = manualTurbulence = false;
            weatherStarted = 0;
            weatherSeconds = retryTornado = 0;
            forecastLeg = wx.Leg;
            forecastFrom = wx.LegFrom;
            forecastTo = wx.LegTo;
            forecast = DeckRules.ForecastCode((int)wx.Kind, codeRandom.Next(100));
            return;
        }
    }

    static void WeatherDesks()
    {
        var local = PlayerNet.Local;
        for (int i = observers.Count - 1; i >= 0; i--)
        {
            var npc = observers[i];
            if (!npc) { observers.RemoveAt(i); continue; }
            if (!npc.gameObject.activeInHierarchy) continue;
            var head = npc.transform.position + Vector3.up * 1.25f;
            float best = 16f;
            Vector3? target = null;
            foreach (var player in PlayerNet.All)
            {
                if (!player || player.IsDead) continue;
                var eye = player.EyePosition;
                float distance = (eye - head).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = eye;
            }
            npc.LookAt = target;
            if (!local || local.IsDead || local.IsSeated || MenuUp || GameInput.Blocked || freecam ||
                (local.EyePosition - head).sqrMagnitude > 12.25f) continue;
            var cam = PlayerCamera(local);
            if (!cam || !UnityEngine.Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 3.2f,
                    ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform != npc.transform) continue;
            if (!WeatherReady())
                Hint(npc.transform, Russian ? "Ожидаю маршрут" : "Waiting for a route");
            else if (forecast > 0 && forecast <= weatherRu.Length)
            {
                Hint(npc.transform, null);
                showForecast = true;
            }
            else
                HintAction(npc.transform, (Russian ? "Прогноз на рейс · " : "Flight forecast · ") + Loc.Money(ForecastPrice), 39);
        }
    }

    static bool showForecast;
    static ulong outlook;
    static readonly (string id, string ru, string en)[] hazards = {
        ("front.wind", "Шквалы", "Wind front"),
        ("front.fog", "Полоса тумана", "Fog bank"),
        ("front.storm", "Грозовой фронт", "Storm front"),
        ("world.storm", "Грозовые очаги", "Storm cells"),
        ("world.fog", "Внезапный туман", "Sudden fog"),
        ("world.lightning", "Молнии", "Lightning"),
        ("world.turbulence", "Турбулентность", "Turbulence"),
        ("world.icing", "Обледенение", "Icing"),
        ("world.tornado", "Торнадо", "Tornado"),
        ("world.birds", "Замечены птицы на маршруте", "Birds spotted along the route"),
        ("world.birdwall", "Замечена большая стая птиц", "Large flock of birds spotted"),
        ("boss.pirates", "Замечен неизвестный воздушный объект", "Unknown airborne object spotted")
    };

    static bool HasStormCells(WeatherSystem wx) => wx.GetCells(new Vector3[1], new float[1], new float[1]) > 0;

    static ulong FlightOutlook(LegWeather leg)
    {
        var director = DirectorCore.Live;
        ulong events = 0;
        if (director != null)
        {
            // Availability alone is not a sighting. Only report events known at purchase.
            var expected = director.Expected;
            int Risk(string id, bool sighting)
            {
                var spec = director.Data.Find(id);
                if (spec == null) return 0;
                if (!spec.On || spec.MinCrew > Mathf.Max(1, director.Crew) || FailureBlock.BlocksId(id)
                    || director.IsOff(id) || director.DailyRefusesToday(id, director.Day, out _)) return 1;
                if (!sighting) return 2;
                if (director.IsOpen(id) || (id == "world.birds" && leg.Has(WeatherFlags.Birds))
                    || (id == "boss.pirates" && director.ShowcaseDayNum == director.Day
                        && director.ShowcaseToday == ShowcaseKind.Pirates)) return 3;
                foreach (var signal in expected)
                    if (signal.Id == id) return 3;
                return 1;
            }
            for (int i = 0; i < hazards.Length; i++)
            {
                string id = hazards[i].id;
                int risk = Risk(id, i >= W.Count);
                if (id == "boss.pirates") risk = Mathf.Max(risk, Risk("boss.caped", true));
                events |= (ulong)risk << (2*i);
            }
        }
        if (!leg.Has(WeatherFlags.Birds) || FailureBlock.BlocksId("world.birds")) return events;
        // Match LegBirdsTick and ServerSpawnFollow. Individual flock sizes roll only in flight.
        int flocks = RunDifficulty.Mul(DifficultyChannel.Birds).Count(
            Mathf.Max(1, Mathf.RoundToInt(2 * WeatherSystem.CrewScale)), 1);
        int floor = BirdRoughTuning.Glass(7) + BirdRoughTuning.Engine(2) + 4;
        float scale = RoughAir.LevelCol(BirdRoughTuning.CountLevel) * RoughAir.X(BirdRoughTuning.SizeKey);
        int low = Mathf.Clamp(Mathf.RoundToInt(BirdRoughTuning.CountMin * scale), floor, 24);
        int high = Mathf.Clamp(Mathf.RoundToInt(BirdRoughTuning.CountMax * scale), floor, 24);
        return DeckRules.WithFlocks(events, (byte)flocks, (byte)low, (byte)high);
    }

    static int weatherStarted;
    static float weatherSeconds, retryTornado;
    static string scheduledWeather;
    // Explicit host requests bypass the forecast while the game starts the event.
    static bool manualTrigger, manualIce, manualTurbulence;

    public static bool PaidWeather()
    {
        if (manualTrigger || forecast == 0 || !Mirror.NetworkServer.active) return false;
        CheckForecast();
        return forecast != 0;
    }

    // Keep unrelated incidents, including birds, on the vanilla director.
    public static bool HoldWeather(string id)
    {
        if (!PaidWeather() || scheduledWeather == id) return false;
        for (int i = W.Cells; i < W.Count; i++)
            if (hazards[i].id == id) return true;
        return false;
    }

    public static bool HideLightning() => PaidWeather() && !W.Yes(outlook, W.Bolt);
    public static bool HoldGust(string id) => id == "weather.gust" && PaidWeather() && !W.Yes(outlook, W.Wind);

    public static float ForecastTurbulence(float value) =>
        !manualTurbulence && PaidWeather() && !W.Yes(outlook, W.Turb) ? 0 : value;
    public static float ForecastIcing(float value) =>
        !manualIce && PaidWeather() && !W.Yes(outlook, W.Ice) ? 0 : value;

    // Called from WeatherSystem.ServerTick. FrontKind and the native lightning charge
    // are handled there so that their normal replication and visual cues stay intact.
    public static float FlightClockRate(float rate)
    {
        var state = GameState.Instance;
        return state && state.Phase == GamePhase.Flight ? FlightPace.Elapsed(rate) : rate;
    }

    public static int StepWeather(float dt)
    {
        if (!PaidWeather() || !PlaneTelemetry.Airborne || PlaneTelemetry.Crashed) return 0;
        weatherSeconds += dt * FlightPace.EventRate;
        int i = W.Due(outlook, weatherStarted, weatherSeconds);
        if (i < 0) return 0;
        var wx = WeatherSystem.Instance;
        if (i == W.Tornado && (weatherSeconds < retryTornado || !TornadoSystem.Instance)) return 0;
        weatherStarted |= 1 << i;
        if (i <= W.Front)
        {
            var kind = i == W.Wind ? FrontKind.Wind : i == W.Bank ? FrontKind.Fog : FrontKind.Storm;
            return wx.LiveFront.Kind == kind ? 0 : (int)kind;
        }
        if (i == W.Bolt) return 5;
        if (i == W.Cells && HasStormCells(wx)) return 0;
        scheduledWeather = hazards[i].id;
        try
        {
            if (i == W.Tornado)
            {
                var tornado = TornadoSystem.Instance;
                tornado.Trigger(scheduledWeather);
                if (tornado.ActiveCount == 0)
                {
                    weatherStarted &= ~(1 << i);
                    retryTornado = weatherSeconds + 5 * FlightPace.EventRate;
                }
            }
            else wx.Trigger(scheduledWeather);
        }
        finally { scheduledWeather = null; }
        return 0;
    }

    static GUIStyle forecastStyle;
    static Texture2D forecastPaper;
    static void DrawForecast()
    {
        if (forecast == 0 || forecast > weatherRu.Length || !WeatherReady()) return;
        if (!forecastPaper)
        {
            forecastPaper = new Texture2D(1, 1);
            forecastPaper.SetPixels32(new[] { new Color32(9, 23, 37, 238) });
            forecastPaper.Apply(false, true);
            forecastStyle = new GUIStyle(GUI.skin.label);
        }

        bool ru = Russian;
        var wx = WeatherSystem.Instance;
        var leg = wx.LiveLeg;
        var kind = (WeatherKind)(forecast - 1);
        var accent = new Color(.41f, .89f, .89f);
        var amber = new Color(1, .77f, .35f);
        var muted = new Color(.69f, .76f, .82f);
        float line = Mathf.Min(Screen.height / (hazards.Length + 16f), Screen.width / 39f, 35f);
        DeckRules.ReadFlocks(outlook, out int flocks, out int low, out int high);
        bool departureFog = leg.Has(WeatherFlags.DepFog), arrivalFog = leg.Has(WeatherFlags.DestFog);
        int events = W.VisibleEvents(outlook, hazards.Length);
        int rows = 5 + (departureFog ? 1 : 0) + (arrivalFog ? 1 : 0) + (kind == WeatherKind.Storm ? 1 : 0)
            + (flocks > 0 ? 2 : 0) + (events > 0 ? 1 + events : 0);
        float width = 15.6f * line, height = (rows + 1) * line;
        float x = Mathf.Min(Screen.width * .77f - width * .5f, Screen.width - width - .4f*line);
        float y = (Screen.height - height) * .5f;
        GUI.DrawTexture(new Rect(x, y, width, height), forecastPaper);
        y += .5f * line;
        forecastStyle.fontSize = Mathf.RoundToInt(line * .67f);
        void Row(string label, string value, Color color)
        {
            var rect = new Rect(x + .55f*line, y, width - 1.1f*line, line);
            forecastStyle.alignment = TextAnchor.MiddleLeft;
            forecastStyle.fontStyle = value == null ? FontStyle.Bold : FontStyle.Normal;
            forecastStyle.normal.textColor = value == null ? accent : value == "" ? color : muted;
            GUI.Label(rect, label, forecastStyle);
            if (!string.IsNullOrEmpty(value))
            {
                forecastStyle.alignment = TextAnchor.MiddleRight;
                forecastStyle.normal.textColor = color;
                GUI.Label(rect, value, forecastStyle);
            }
            y += line;
        }

        string metres = ru ? " м" : " m";
        Row(ru ? "ПРОГНОЗ НА РЕЙС" : "FLIGHT FORECAST", null, accent);
        int variant = Variant(leg);
        var names = variant == 0 ? (ru ? lightRu : lightEn) : variant == 2 ? (ru ? windyRu : windyEn) : (ru ? weatherRu : weatherEn);
        Row(ru ? "Погода" : "Conditions", names[forecast-1], Color.white);
        Row(ru ? "Освещение" : "Light", leg.Has(WeatherFlags.Dawn) ? (ru ? "рассвет" : "dawn")
            : leg.Has(WeatherFlags.Night) ? (ru ? "ночь" : "night") : (ru ? "день" : "day"), Color.white);
        Row(ru ? "Ветер сейчас" : "Current wind", Mathf.RoundToInt(WorldWeather.WindWorld.magnitude * 1.94384f) + (ru ? " уз" : " kt"), Color.white);
        if (departureFog) Row(ru ? "Туман на вылете" : "Departure fog", leg.depFogVis + metres, Color.white);
        if (arrivalFog) Row(ru ? "Туман на посадке" : "Arrival fog", leg.fogVis + metres, Color.white);
        Row(ru ? "Высота замерзания" : "Freezing altitude", WorldWeather.FreezingLevel >= WorldWeather.NoFreezingLevel ? "—"
            : Mathf.RoundToInt(WorldWeather.FreezingLevel) + metres, Color.white);
        if (kind == WeatherKind.Storm) Row(ru ? "Град" : "Hail", ru ? "возможен" : "possible", Color.white);
        if (flocks > 0)
        {
            Row(ru ? "Стаи по маршруту" : "Route flocks", W.FlockFrequency(flocks, ru), Color.white);
            Row(ru ? "Птиц в стае" : "Birds per flock", low == high ? low.ToString() : low + "–" + high, Color.white);
        }
        if (events == 0) return;
        Row(ru ? "СОБЫТИЯ В ПОЛЁТЕ" : "IN-FLIGHT EVENTS", null, accent);
        for (int i = 0; i < hazards.Length; i++)
        {
            if (!W.Yes(outlook, i)) continue;
            var hazard = hazards[i];
            Row(ru ? hazard.ru : hazard.en, "", i < W.Count ? amber : Color.white);
        }
    }

    static void WeatherHitbox(Transform item, Vector3 size)
    {
        item.gameObject.layer = Mathf.Max(0, LayerMask.NameToLayer("World"));
        var box = item.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        box.center = Vector3.up * (size.y * .5f);
    }

    static void MountMeteorologist(Transform airport)
    {
        // Gate is 1.2 m in front of ANCHOR_GateDoor. Terminal_CN posts are 5.5 and 8.25 m to the right.
        var station = Node(airport, "Weather desk", AirportLayout.Gate + new Vector3(-.48f, 0, 6.875f));
        station.localRotation = Quaternion.Euler(0, 90, 0);
        var frame = new Color(.09f, .16f, .21f);
        var teal = new Color(.04f, .31f, .35f);
        var oak = new Color(.68f, .39f, .17f);
        const float seat = .46f;
        var chair = Node(station, "Chair", Vector3.zero);
        var desk = Node(station, "Desk", new Vector3(0, 0, .66f));
        WeatherHitbox(desk, new Vector3(1.34f, .76f, .68f));
        for (int side = -1; side <= 1; side += 2)
        {
            for (int end = -1; end <= 1; end += 2)
            {
                Box(chair, new Vector3(side*.195f, .2f, end*.18f), new Vector3(.04f, .4f, .04f), frame);
                Box(desk, new Vector3(side*.57f, .35f, end*.245f), new Vector3(.065f, .7f, .065f), frame);
            }
            Box(chair, new Vector3(side*.195f, .62f, -.21f), new Vector3(.04f, .5f, .04f), frame);
        }
        Box(chair, new Vector3(0, seat-.035f, 0), new Vector3(.48f, .07f, .46f), teal);
        Box(chair, new Vector3(0, .8f, -.24f), new Vector3(.48f, .29f, .07f), teal);
        Box(desk, new Vector3(0, .73f, 0), new Vector3(1.34f, .06f, .68f), oak);
        Box(desk, new Vector3(0, .49f, .25f), new Vector3(1.14f, .42f, .04f), teal);
        Box(desk, new Vector3(0, .31f, .273f), new Vector3(1.13f, .018f, .008f), goldInk);

        // Sun and cloud in relief on the apron-facing panel.
        Box(desk, new Vector3(.068f, .55f, .275f), new Vector3(.15f, .15f, .025f), goldInk, PrimitiveType.Sphere);
        Box(desk, new Vector3(-.03f, .51f, .286f), new Vector3(.153f, .153f, .034f), Color.white, PrimitiveType.Sphere);
        Box(desk, new Vector3(0, .47f, .286f), new Vector3(.3f, .105f, .04f), Color.white, PrimitiveType.Sphere);

        var book = Node(desk, "Weather log", new Vector3(-.065f, .76f, -.09f));
        book.localRotation = Quaternion.Euler(0, -9, 0);
        Box(book, new Vector3(0, .008f, 0), new Vector3(.46f, .016f, .31f), frame);
        var paper = new Color(1, .95f, .79f);
        for (int side = -1; side <= 1; side += 2)
        {
            var page = Node(book, "Page", new Vector3(side*.11f, .033f, 0));
            Box(page, Vector3.zero, new Vector3(.214f, .034f, .29f), paper);
            Box(page, new Vector3(0, .018f, .104f), new Vector3(.18f, .002f, .019f), teal);
            for (int row = 0; row < 6; row++)
                Box(page, new Vector3(0, .018f, .068f-row*.034f), new Vector3(.18f, .002f, .003f), frame);
            Box(page, new Vector3(-.048f, .019f, -.016f), new Vector3(.003f, .002f, .2f), oak);
        }
        Box(book, new Vector3(0, .024f, -.151f), new Vector3(.014f, .004f, .074f), Color.red);

        var look = CharacterLook.Crew(2, new Color(.44f, .77f, .89f));
        look.acc = CharacterLook.AccGlasses;
        look.shoes = CharacterLook.ShoesDress;
        var observer = HumanoidRig.Create(station, look);
        if (!observer) return;
        observer.name = "Meteorologist";
        observer.seatHeight = seat;
        observer.Pose = RigPose.Sit;
        observer.SnapToPose();
        WeatherHitbox(observer.transform, new Vector3(.56f, 1.44f, .59f));
        observers.Add(observer);
    }
}
