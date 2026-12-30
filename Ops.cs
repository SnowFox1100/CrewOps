using System;
using UnityEngine;
using Mayday;
using Mayday.UI;
using System.Collections.Generic;
using MaydayCrew;
using Mayday.World;
using Mayday.Flight;

public static partial class CrewOps
{
    const string ModVersion = "0.30";
    static bool MenuUp
    {
        get
        {
            return TabPanel.TabletUp || TabPanel.IsOpen;
        }
    }

    static Material surface;
    static bool running, visible, drawn;
    static bool reported, deckError;
    static bool map;
    static int selected;
    static float next;

    static bool dirt(AirportDef d)
    {
        return d.index > 0 && d.index % 4 == 1;
    }

    static PilotAxes pilotAxes;
    static int lastPilotFrame;
    public static float Controls(float throttle, ref float pitch, ref float roll, ref float yaw, float dt)
    {
        if (Time.frameCount-lastPilotFrame > 1 || PlaneTelemetry.AutopilotOn || GameInput.Blocked)
            pilotAxes = default(PilotAxes);
        lastPilotFrame = Time.frameCount;
        if (PlaneTelemetry.AutopilotOn || GameInput.Blocked)
            return throttle;
        return pilotAxes.Filter(dt, PlaneTelemetry.OnGround, throttle, ref pitch, ref roll, ref yaw);
    }

    public static void Tick()
    {
        try
        {
            RefreshLanguage();
            if (!running)
            {
                running = true;
                Debug.Log("[CrewOps] " + ModVersion + " active");
            }

            UpdateFreecam();
            if (visible != MenuUp)
            {
                visible = MenuUp;
                map = visible;
                drawn = false;
                Debug.Log("[CrewOps] tablet=" + TabPanel.TabletUp + " panel=" + TabPanel.IsOpen);
            }

            focus = null;
            showForecast = false;
            hintText = gaugeReading = null;
            try
            {
                Shortcuts();
            }
            catch (Exception e)
            {
                Debug.LogWarning(e);
            }

            try
            {
                UpdateVisor();
            }
            catch (Exception e)
            {
                if (!deckError)
                {
                    deckError = true;
                    Debug.LogWarning(e);
                }
            }

            try
            {
                Systems();
                WeatherDesks();
            }
            catch (Exception ex)
            {
                if (!reported)
                {
                    reported = true;
                    Debug.LogWarning(ex);
                }
            }

            AimDone();
            AirfieldBirds();
            var p = PlaneFlight.Instance;
            if (!p)
            {
                task = null;
                bus = null;
            }

            if (p && task != null && !done)
            {
                if (!PlaneTelemetry.OnGround)
                    departed = true;
                if (departed && (PlaneTelemetry.Crashed || (PlaneTelemetry.OnGround && Math.Abs(p.AlongNoseSpeed) < 3)))
                    done = true;
                float dt = Time.deltaTime;
                if (dt > 0 && !float.IsNaN(PlaneTelemetry.Roll))
                    task.Tick(Math.Min(1, dt), 0, Mathf.Clamp(PlaneTelemetry.Roll, -180, 180), !PlaneTelemetry.OnGround);
            }

            if (bus && trip < 1)
            {
                trip = Mathf.Min(1, trip + Time.deltaTime / 24);
                var from = AirportLayout.Gate;
                var to = AirportLayout.Stand;
                from.y = to.y = 0;
                var v = to - from;
                bus.localPosition = Vector3.Lerp(from, to, .08f + .76f * Mathf.SmoothStep(0, 1, trip));
                if (v.sqrMagnitude > .1f)
                    bus.localRotation = Quaternion.FromToRotation(Vector3.right, v.normalized);
            }

            var w = WorldManager.Instance;
            if (!w || Time.time < next)
                return;
            next = Time.time + 2;
            foreach (var a in w.LiveAirports)
            {
                if (a == null || !a.contentBuilt || !a.content || a.def == null || a.content.transform.Find("CrewOps"))
                    continue;
                Decor(a);
            }
        }
        catch (Exception e)
        {
            next = float.PositiveInfinity;
            Debug.LogWarning(e);
        }
    }

    static void Decor(AirportRuntime a)
    {
        var root = Node(a.content.transform, "CrewOps", Vector3.zero);
        var d = a.def;
        var amber = new Color(1, .52f, .08f);
        var glass = new Color(.07f, .18f, .24f);
        if (dirt(d))
        {
            for (int i = 0; i < 12; i++)
                foreach (int s in new[]
                {
                    -1,
                    1
                })
                {
                    var v = new Vector3(Mathf.Lerp(d.XA, d.XB, i / 11f), .45f, Airfield.Runway + s * (AirportLayout.RunwayWidth * .5f + 2));
                    if (Airfield.Paved(d.XB,v.x,v.z)) continue;
                    Box(root, v, new Vector3(.35f, .9f, .35f), amber);
                    Box(root, v + Vector3.up * .35f, new Vector3(.38f, .16f, .38f), Color.white);
                }
        }
        else if (d.runwayLength >= 1200)
        {
            var p = AirportLayout.Parking.center;
            var coach = Node(root, "Apron bus", new Vector3(p.x, 0, p.y));
            Box(coach, new Vector3(0, 1, 0), new Vector3(10, 1.3f, 2.6f), amber);
            Box(coach, new Vector3(0, 2, 0), new Vector3(9.9f, 1, 2.55f), glass);
            Box(coach, new Vector3(0, 2.6f, 0), new Vector3(10, .2f, 2.6f), Color.white);
            for (int i = -4; i <= 4; i += 2)
                Box(coach, new Vector3(i, 2, 0), new Vector3(.12f, 1, 2.6f), Color.white);
            foreach (int x in new[]
            {
                -3,
                3
            })
                foreach (int z in new[]
                {
                    -1,
                    1
                })
                    Box(coach, new Vector3(x, .46f, z * 1.14f), new Vector3(.92f, .92f, .4f), Color.black);
        }

        MountMeteorologist(root);
    }

    static int page;
    static Flight task;
    static bool departed, done;
    static Transform bus;
    static float trip;
    static List<DestCard> cards = new List<DestCard>();
    static float refresh;
    static readonly string[] pages =
    {
        "Проверки",
        "Карта",
        "Рейсы",
        "Задачи",
        "Книга"
    };
    static readonly string[] notes =
    {
        "Tab → CREW OPS открывает панель экипажа.",
        "Мастеры и запуск над головой. Клавиши в настройках управления.",
        "При движении включите БАНО.",
        "При работающих двигателях включите МАЯК.",
        "На ВПП и в воздухе включите СТРОБ.",
        "Замок над пилотами. Открытие прямо на двери.",
        "Рейсы: выбор маршрута у диспетчера.",
        "АВТО рядом со щитками — выпуск при касании.",
        "Груз: закрепите паллеты перед взлётом.",
        "Крен свыше 25° снижает комфорт.",
        "На стоянке проверьте итог в «Задачах».",
        "Экраны: маршрут, системы, погода.",
        "На стоянке выключите СТРОБ.",
        "Закрылки слева от тяги, щитки справа.",
        "Щитки 0 / 50 / 100%. На взлёте 0.",
        "У топливной горловины: вода и стоки.",
        "ГИДР. — обслуживание гидравлики.",
        "На стоянке включите тормоз. Нажмите штуцер."
    };

    public static void Book(string[] bodies)
    {
        for (int i = 0; i < notes.Length && i < bodies.Length; i++)
        {
            if (string.IsNullOrEmpty(bodies[i])) continue;
            string note = Tr(notes[i]);
            string old = Russian ? English(notes[i]) : notes[i];
            bodies[i] = bodies[i].Replace("\n" + old, "");
            if (!bodies[i].Contains(note)) bodies[i] += "\n" + note;
        }
    }

    static bool B(int x, int y, int width, string label)
    {
        return GUI.Button(new Rect(x, y, width, 30), label, GUI.skin.button);
    }

    static void L(int y, string label)
    {
        GUI.Label(new Rect(14, y, 488, 44), label);
    }

    static GUIStyle versionStyle;

    public static void DrawMenuVersion()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (versionStyle == null)
            versionStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold
            };
        int px = Mathf.Clamp(Screen.height / 60, 13, 28);
        versionStyle.fontSize = px;
        var rect = new Rect(Screen.width - 16 * px - 16, Screen.height - 2 * px - 6, 16 * px, 2 * px);
        const string caption = "CrewOps " + ModVersion;
        versionStyle.normal.textColor = Color.black;
        GUI.Label(rect, caption, versionStyle);
        rect.x -= 1;
        rect.y -= 1;
        versionStyle.normal.textColor = Color.white;
        GUI.Label(rect, caption, versionStyle);
    }

    public static void Draw()
    {
        var w = WorldManager.Instance;
        if (!w)
            return;
        if (!MenuUp)
        {
            if (showForecast && Event.current.type == EventType.Repaint) DrawForecast();
            return;
        }
        if (!drawn)
        {
            drawn = true;
            Debug.Log("[CrewOps] drawing panel");
        }

        int depth = 0;
        GUI.depth = -100;
        int left = Math.Max(0, Screen.width - 526);
        if (GUI.Button(new Rect(Screen.width - 164, 8, 150, 34), map ? "CREW OPS " + ModVersion + "  ×" : "CREW OPS " + ModVersion + "  +", GUI.skin.button))
            map = !map;
        if (PlayerNet.Local && GUI.Button(new Rect(Screen.width - 399, 8, 226, 34), GameInput.Label("OpsCamera") + "   " + Tr(freecam || cameraQueued ? "Вернуться к игроку" : "Свободная камера"), GUI.skin.button))
            ToggleFreecam();
        if (!map)
        {
            GUI.depth = depth;
            return;
        }

        GUI.BeginGroup(new Rect(left, 46, 514, 390), new GUIContent(), GUI.skin.box);
        try
        {
            GUI.DrawTexture(new Rect(0, 0, 514, 390), Texture2D.blackTexture);
            for (int i = 0; i < 5; i++)
                if (B(7 + 100 * i, 8, 98, (page == i ? "• " : "") + Tr(pages[i])))
                    page = i;
            if (page == 0)
            {
                L(54, Tr("ПЕРЕД ВЫРУЛИВАНИЕМ    /    Показания самолёта"));
                if (!PlaneFlight.Instance)
                {
                    L(100, Tr("Ожидание самолёта"));
                    return;
                }

                Check(92, Tr("Батарея включена"), PlaneTelemetry.BatteryOn);
                Check(124, Tr("Стояночный тормоз установлен"), PlaneTelemetry.ParkingBrake);
                Check(156, Tr("Топливный шланг отсоединён"), !PlaneTelemetry.FuelHoseConnected);
                Check(188, Tr("Трап убран"), !PlaneTelemetry.StairsDocked);
                Check(220, Tr("Дверь и рампа закрыты"), !PlaneTelemetry.MainDoorOpen && !PlaneTelemetry.RampOpen);
                Check(252, Tr("Табло ремней включено"), PlaneTelemetry.SeatbeltSign);
                if (!linked)
                {
                    if (B(14, 298, 460, Tr("Запросить данные у хоста Crew Ops ") + ModVersion))
                        Request(0);
                }
                else
                {
                    L(260, Tr("Масса самолёта ") + svc.massKg.ToString("0") + Tr(" кг"));
                    L(288, Tr("Вода ") + svc.water.ToString("0") + Tr("%    Отходы ") + svc.waste.ToString("0") + Tr("%    Гидравлика ") + svc.hyd.ToString("0") + "%");
                    L(318, Tr("Закрылки ") + Tr(modes[svc.mode]) + Tr("    Щитки ") + (svc.spoiler * 50) + "%    " + (svc.work == 0 ? "" : Tr("Обслуживание")));
                }
            }
            else if (page == 1)
                Chart(w);
            else if (page == 2)
            {
                L(54, Tr("ДИСПЕТЧЕРСКАЯ   /   Выбор рейса в штатном меню"));
                if (Time.unscaledTime >= refresh)
                {
                    refresh = Time.unscaledTime + 1;
                    DispatchData.Read(cards);
                }

                if (cards.Count == 0)
                    L(100, Tr("Сейчас нет доступных предложений."));
                for (int i = 0; i < Math.Min(cards.Count, 4); i++)
                {
                    var d = cards[i];
                    L(100 + i * 66, d.code + "   " + d.name + "    " + d.km.ToString("0.0") + Tr(" км\n") + DispatchData.ContractName(d.contract) + "    •    " + d.pax + Tr(" пасс.    •    ") + d.estPay);
                }
            }
            else if (page == 3)
                Tasks(w);
            else
                for (int i = 0; i < notes.Length; i++)
                    L(44 + i * 19, Tr(notes[i]));
        }
        finally
        {
            GUI.EndGroup();
            GUI.depth = depth;
        }
    }

    static void Check(int y, string label, bool ok)
    {
        L(y, (ok ? "[OK]    " : "[  ]       ") + label);
    }

    static void Chart(WorldManager w)
    {
        var list = w.LiveAirports;
        if (list == null || list.Count == 0)
        {
            L(60, Tr("Ожидание аэродромов"));
            return;
        }

        double x = double.MaxValue, z = x, X = double.MinValue, Z = X;
        int n = 0;
        foreach (var a in list)
        {
            if (a == null || a.def == null)
                continue;
            var d = a.def;
            n++;
            x = Math.Min(x, d.absX);
            X = Math.Max(X, d.absX);
            z = Math.Min(z, d.absZ);
            Z = Math.Max(Z, d.absZ);
        }

        if (n == 0)
            return;
        double scale = Math.Min(408 / Math.Max(1, X - x), 180 / Math.Max(1, Z - z));
        int j = 0;
        foreach (var a in list)
        {
            if (a == null || a.def == null)
                continue;
            var d = a.def;
            int u = 215 + (int)((d.absX - (X + x) / 2) * scale), v = 146 - (int)((d.absZ - (Z + z) / 2) * scale);
            if (B(u, v, 84, (j == selected % n ? "• " : "") + d.code))
                selected = j;
            if (j++ == selected % n)
                L(282, d.name + "   /   " + d.code + Tr("    ВПП ") + d.runwayLength.ToString("0") + Tr(" м    Высота ") + d.elevation.ToString("0") + Tr(" м\n") + (dirt(d) ? Tr("Полевая разметка") : d.elevation >= 1000 ? Tr("Высокогорный") : d.runwayLength >= 1200 ? Tr("Большой аэропорт") : Tr("Региональный")));
        }

        if (B(14, 340, 220, Tr("Следующий аэродром")))
            selected = (selected + 1) % n;
    }

    static void Tasks(WorldManager w)
    {
        L(53, Tr("УЧЕБНЫЙ РЕЙС   /   Локальная оценка без выплат"));
        var p = PlaneFlight.Instance;
        bool parked = p && p.OnGroundNow && Math.Abs(p.AlongNoseSpeed) < 1;
        if (parked && (task == null || done))
        {
            var cabin = Mayday.Passengers.PassengerDirector.Instance;
            int seats = cabin ? cabin.SeatCapacity : 12;
            if (B(14, 88, 150, Tr("Пассажиры • ") + seats))
                Start(Mission.Passenger, seats, 0);
            if (B(170, 88, 150, Tr("12 паллет")))
                Start(Mission.Cargo, 0, 12);
            if (B(326, 88, 166, seats / 2 + Tr(" мест + 6 паллет")))
                Start(Mission.Combi, seats / 2, 6);
        }

        if (task != null)
        {
            L(128, (done ? Tr("Итог") : departed ? Tr("В полёте") : Tr("Подготовка")) + "    " + (PlaneTelemetry.Crashed ? 0 : task.BonusFraction * 100).ToString("0") + Tr("%    Пассажиры: ") + task.Occupied + Tr("    Паллеты: ") + task.Pallets);
            L(158, Tr("Повреждения: ") + task.Damage.ToString("0") + Tr("%    Дискомфорт: ") + task.Discomfort.ToString("0") + "%");
            if (parked && !departed && task.Loose > 0 && B(14, 195, 240, Tr("Закрепить паллету • ещё ") + task.Loose))
                task.SecureOne();
            if (parked && B(275, 195, 180, Tr("Снять задачу")))
                task = null;
        }
        else if (!parked)
            L(130, Tr("Для выбора остановите самолёт на земле."));
        L(245, Tr("Перронный автобус • демонстрация без посадки пассажиров"));
        if (bus && trip < 1)
        {
            L(284, Tr("К самолёту: ") + trip.ToString("0%"));
            return;
        }

        if (parked && w.LiveAirports != null)
            foreach (var a in w.LiveAirports)
            {
                if (a == null || !a.content || !a.site || Mayday.Airport.AirportSites.PlaneDistanceTo(a.site) > 350)
                    continue;
                var coach = a.content.Find("CrewOps/Apron bus");
                if (coach)
                {
                    if (B(14, 290, 320, Tr("Отправить автобус • ") + a.def.code))
                    {
                        bus = coach;
                        trip = 0;
                    }

                    return;
                }
            }

        L(290, Tr("Доступен у стоянки крупного аэропорта."));
    }

    static void Start(Mission m, int n, int k)
    {
        task = new Flight(m, 1, n, k);
        departed = done = false;
    }
}
