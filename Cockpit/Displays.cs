using UnityEngine;
using Mayday;
using Mayday.Systems;
using T = Mayday.PlaneTelemetry;
using Label = TMPro.TextMeshPro;
using static CockpitLayout;

public static partial class CrewOps
{
    static Display[] screens = new Display[3];
    static Display weatherOwner;
    static float lastVs, landingVs, floatTime, landUntil;
    static bool screenError;

    static void UpdateDisplays(Transform view, bool accessible)
    {
        if (screenError)
            return;
        try
        {
            if (!T.OnGround)
            {
                lastVs = T.VerticalSpeed;
                floatTime += Time.deltaTime;
            }
            else
            {
                if (floatTime > 1 && T.GroundSpeed > 8)
                {
                    landingVs = lastVs;
                    landUntil = Time.time + 14;
                }

                floatTime = 0;
            }

            var nav = CockpitDisplay.Find("nav");
            bool hasPower = T.BatteryOn && PowerBus.IsPowered(PowerBusId.Avionics) && (!nav || nav.Powered);
            bool dual = Skills.Level(DualSkill) > 0;
            int count = dual ? 4 : 3;
            if (screens.Length != count)
            {
                for (int i = 2; i < screens.Length; i++)
                    if (screens[i] != null && screens[i].root) Object.Destroy(screens[i].root.gameObject);
                screens[2] = null;
                System.Array.Resize(ref screens, count);
            }
            for (int i = 0; i < count; i++)
                if (screens[i] == null || !screens[i].root || screens[i].root.parent != visor.parent)
                    screens[i] = new Display(i, dual);

            if (hasPower && Avionics && accessible && !MenuUp)
            {
                screens[2].SelectPage(view, dual ? screens[3] : null);
                if (dual) screens[3].SelectPage(view, screens[2]);
            }

            // There is one live radar surface. Moving it swaps the previous page onto the other display.
            Display radar = dual && screens[3].Mode == 3 ? screens[3] : screens[2];
            bool show = hasPower && weatherScreen && (radar.Mode == 3 || (NavScreenFault.Instance && NavScreenFault.Instance.Broken));
            if (weatherScreen && weatherOwner != radar)
            {
                radar.FitWeather(weatherScreen);
                weatherOwner = radar;
            }
            ShowWeather(show);
            for (int i = 0; i < count; i++)
                screens[i].Refresh(hasPower, show && radar == screens[i]);
        }
        catch (System.Exception e)
        {
            screenError = true;
            Debug.LogWarning(e);
        }
    }

    const double KnotsPerMps = 1.94384449;

    public static int Knots(float v)
    {
        return (int)System.Math.Round(v * KnotsPerMps);
    }

    public static int Feet(float h)
    {
        return (int)System.Math.Round(h * 3.2808399);
    }

    static string Heading(float h)
    {
        return (((int)System.Math.Round(h) % 360 + 360) % 360).ToString("000") + "°";
    }

    partial class Display
    {
        public Transform root;
        Transform art, horizon, arrow, pageRoot;
        public void FitWeather(Transform nav)
        {
            // Share the actual display glass. Only the text and graphics switch between pages.
            nav.position = pageRoot.TransformPoint(Vector3.back * (DisplayLayout.Depth * .5f + DisplayLayout.WeatherGap));
            nav.rotation = pageRoot.rotation * Quaternion.Euler(0, 180, 0);
            float diameter = DisplayLayout.Height * pageRoot.lossyScale.y * DisplayLayout.WeatherFraction;
            var parentScale = nav.parent.lossyScale;
            float scale = diameter / .3932f;
            nav.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, .25f / parentScale.z);
        }

        bool central;
        Label top, baseLine, left, right, info, center;
        Label[] tabs;
        public int Mode => mode;
        int mode;
        float refresh;
        static Color ink = new Color(.014f, .029f, .046f), cyan = new Color(.33f, .92f, 1), green = new Color(.42f, 1, .6f), gold = new Color(1, .75f, .22f);
        Label Text(float x, float y, float width, float height, string val, Color color)
        {
            var txt = Mark(pageRoot, val, width, height);
            txt.transform.localPosition = new Vector3(x, y, DisplayLayout.TextZ);
            txt.color = color;
            return txt;
        }

        public Display(int i, bool dual)
        {
            central = i >= 2;
            mode = i == 3 ? 1 : central ? 2 : 0;
            root = Node(visor.parent, "Бортовой дисплей " + i, Vector3.zero);
            int side = i == 0 ? -1 : 1;
            root.position = new Vector3(side * DisplayLayout.SideX, DisplayLayout.SideY, DisplayLayout.SideZ);
            root.rotation = Quaternion.identity;
            root.localScale = visor.localScale / PanelScale;
            if (central)
            {
                float scale = dual ? DisplayLayout.DualScale : DisplayLayout.CenterScale;
                float offset = i == 2 ? -DisplayLayout.DualX : DisplayLayout.DualX;
                root.position = new Vector3(dual ? Dashboard.X + offset : DisplayLayout.CenterX,
                    dual ? DisplayLayout.DualY : DisplayLayout.CenterY, DisplayLayout.CenterZ(scale));
                root.localScale *= scale;
                float depth = DisplayLayout.BezelDepth / scale;
                Box(root, new Vector3(0, 0, DisplayLayout.GlassZ + (DisplayLayout.Depth + depth)/2),
                    new Vector3(DisplayLayout.Width + .016f, DisplayLayout.Height + .016f, depth), Color.black);
                string[] pages = { "МАРШРУТ", "СИСТЕМЫ", "ПОГОДА" };
                tabs = new Label[pages.Length];
                for (int k = 0; k < tabs.Length; k++)
                {
                    float x = DisplayLayout.ButtonX(k, dual);
                    float y = DisplayLayout.ButtonY(k, dual);
                    Box(root, new Vector3(x, y, DisplayLayout.TabZ), new Vector3(DisplayLayout.TabWidth, DisplayLayout.TabHeight, DisplayLayout.TabDepth), new Color(.13f, .19f, .22f)).name = "Страница" + k;
                    tabs[k] = Mark(root, pages[k], .105f, .019f);
                    tabs[k].transform.localPosition = new Vector3(x, y, DisplayLayout.TabFace);
                }
            }
            else
            {
                root.localScale *= DisplayLayout.SideScale;
                Box(root, new Vector3(0, 0, .0015f + DisplayLayout.SideDepth/2), new Vector3(.394f, .312f, DisplayLayout.SideDepth), metal);
            }

            pageRoot = Node(root, "Страница", central ? new Vector3(0, 0, DisplayLayout.GlassZ) : Vector3.zero);
            Box(root, pageRoot.localPosition, new Vector3(central ? DisplayLayout.Width : DisplayLayout.SideWidth, DisplayLayout.Height, DisplayLayout.Depth), ink);
            if (central) BuildSystems();
            else BuildTape();
            top = Text(0, .122f, .36f, .023f, "", green);
            baseLine = Text(0, -.116f, .365f, .023f, "", cyan);
            left = Text(-.127f, 0, .109f, .19f, "", Color.white);
            right = Text(.127f, 0, .109f, .19f, "", Color.white);
            left.fontSize = right.fontSize = .171f;
            center = Text(0, .086f, .15f, .022f, "", gold);
            info = Text(0, -.087f, .17f, .021f, "", Color.white);
            if (!central)
            {
                art = Node(pageRoot, "Горизонт", new Vector3(0, 0, -.0026f));
                horizon = Node(art, "Линия горизонта", Vector3.zero);
                Box(horizon, Vector3.zero, new Vector3(.137f, .004f, .002f), Color.white);
                for (int j = -2; j <= 2; j++)
                    if (j != 0)
                        Box(horizon, new Vector3(0, j * .017f, 0), new Vector3(Mathf.Abs(j) == 2 ? .058f : .034f, .002f, .002f), j > 0 ? cyan : gold);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(art, new Vector3(sign * .039f, 0, -.0015f), new Vector3(.041f, .005f, .002f), gold);
                    Box(art, new Vector3(sign * .019f, -.005f, -.0015f), new Vector3(.004f, .014f, .002f), gold);
                }

                return;
            }
            arrow = Node(pageRoot, "Пеленг", new Vector3(0, 0, -.0026f));
            Box(arrow, Vector3.zero, new Vector3(.004f, .116f, .002f), green);
            for (int s = -1; s <= 1; s += 2)
                Box(arrow, new Vector3(.009f * s, .045f, 0), new Vector3(.004f, .031f, .002f), green).localRotation = Quaternion.Euler(0, 0, 35 * s);
        }

        static string Power(int k)
        {
            if (T.EngineRunning == null || T.EngineRunning.Length <= k)
                return "—";
            if (!T.EngineRunning[k])
                return Tr("СТОП");
            if (T.ThrottleCmd == null || T.ThrottleCmd.Length <= k)
                return Tr("ВКЛ");
            return (100 * T.ThrottleCmd[k]).ToString("0") + "%";
        }

        public void SelectPage(Transform view, Display other)
        {
            var hit = Aim(root, view, DisplayLayout.TabFace);
            int k = DisplayLayout.TabIndex(hit.x, hit.y, other != null);
            if (k < 0) return;
            Hint(root.Find("Страница" + k), Tr("Дисплей • ") + tabs[k].text);
            if (!GameInput.InteractDown) return;
            Sfx.Play("button_press",tabs[k].transform.position,.8f,1.04f);
            if (k + 1 == 3 && other != null && other.mode == 3)
            {
                other.mode = mode;
                other.refresh = 0;
            }
            mode = k + 1;
            refresh = 0;
        }

        public void Refresh(bool hasPower, bool weather)
        {
            bool powered = hasPower && Avionics;
            if (pageRoot.gameObject.activeSelf != (powered && !weather))
            {
                pageRoot.gameObject.SetActive(powered && !weather);
                refresh = 0;
            }

            if (central) WindIndicator(powered && weather && mode == 3 && !(NavScreenFault.Instance && NavScreenFault.Instance.Broken));
            if (powered && mode == 0) MoveTape();
            if (Time.unscaledTime < refresh)
                return;
            refresh = Time.unscaledTime + .08f;
            if (central)
            {
                for (int k = 0; k < tabs.Length; k++)
                    tabs[k].color = !powered ? Color.gray : k + 1 == mode ? green : cyan;
                if (!pageRoot.gameObject.activeSelf)
                    return;
            }

            bool route = T.DistanceToDestination > 1;
            if (central) arrow.gameObject.SetActive(powered && mode == 1 && route);
            if (!powered)
            {
                top.text = baseLine.text = left.text = right.text = info.text = center.text = "";
                return;
            }

            int vs = Feet(T.VerticalSpeed * 60);
            string gear = T.GearPosition > .97f ? Tr("ВЫП") : T.GearPosition < .03f ? Tr("УБР") : Tr("ХОД");
            string warning = T.Stalling ? Tr("СВАЛИВАНИЕ") : T.AutopilotFault ? Tr("ОТКАЗ АП") : !T.OnGround && T.AGL < 60 && T.VerticalSpeed < -1 && T.GearPosition < .97f ? Tr("ВЫПУСТИ ШАССИ") : !T.OnGround && T.AGL < 90 && vs < -1100 ? Tr("СНИЖЕНИЕ") : null;
            top.color = warning != null ? gold : green;
            top.text = warning ?? ((aircraft.ApEngaged ? Tr("АП") : Tr("РУЧН")) + "    " + Heading(T.Heading) + "    " + (T.OnGround ? Tr("ЗЕМЛЯ") : Tr("ПОЛЁТ")));
            baseLine.text = Tr("ШАССИ ") + gear + Tr("   ЗАКР ") + T.Flaps + Tr("   ЩИТ ") + (svc.spoiler * 50) + "%";
            if (central) systems.gameObject.SetActive(mode == 2);
            if (mode == 0)
            {
                horizon.localRotation = Quaternion.Euler(0, 0, T.Roll);
                horizon.localPosition = horizon.localRotation * new Vector3(0, -Mathf.Clamp(T.Pitch, -18, 18) * .0017f, 0);
                left.text = "";
                right.text = "FT\n" + Feet(T.Altitude) + "\n\nFPM\n" + vs.ToString("+0;-0;0");
                center.text = "AGL " + Feet(T.AGL);
                info.text = Time.time < landUntil ? Tr("КАС ") + Feet(landingVs * 60) : Tr("КРЕН ") + T.Roll.ToString("0") + "°";
            }
            else if (mode == 1)
            {
                arrow.localRotation = Quaternion.Euler(0, 0, -T.BearingToDestination);
                left.text = "NM\n" + (route ? (T.DistanceToDestination / 1852).ToString("0.0") : "—") + "\n\nGS\n" + Knots(T.GroundSpeed);
                float closing = T.GroundSpeed * Mathf.Cos(T.BearingToDestination * 0.017453293f);
                right.text = "BRG\n" + (route ? Heading(T.Heading + T.BearingToDestination) : "—") + Tr("\n\nМИН\n") + (route && closing > 2 ? (T.DistanceToDestination / closing / 60).ToString("0.0") : "—");
                center.text = route ? Tr("НА ЦЕЛЬ") : Tr("НЕТ ЦЕЛИ");
                info.text = route ? T.BearingToDestination.ToString("+0;-0;0") + "°" : "—";
            }
            else
            {
                left.text = right.text = center.text = info.text = "";
                ShowSystems();
            }
        }
    }
}
