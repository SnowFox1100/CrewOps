using UnityEngine;
using Mayday;
using Mayday.Flight;
using T = Mayday.PlaneTelemetry;
using Label = TMPro.TextMeshPro;
using static CockpitLayout;

public static partial class CrewOps
{
    partial class Display
    {
        Transform systems, tape;
        Label[] values, faults;
        Label indicated, ground;
        Transform[] ticks;
        Label[] numbers;
        float pageStart;

        static Label Caption(Transform parent, float x, float y, float width, float height, string text, Color color)
        {
            var label = Mark(parent, text, width, height);
            label.transform.localPosition = new Vector3(x,y,DisplayLayout.TextZ);
            label.color = color;
            return label;
        }

        void BuildSystems()
        {
            systems = Node(pageRoot, "Системы", Vector3.zero);
            Box(systems, new Vector3(0,0,-.0017f), new Vector3(.002f,.197f,.0003f), Color.gray);
            string[] names = {
                "РУД 1", "ТОПЛ", "РУД 2",
                "ОБР 1", "ГИДР", "ОБР 2",
                "ТЕМП 1", "ВОД", "ТЕМП 2",
                null, "СТОКИ", null
            };
            values = new Label[names.Length];
            for (int i=0; i<names.Length; i++)
            {
                if (names[i] == null) continue;
                float x = -.181f + .071f*(i%3), y = .084f - .05f*(i/3);
                var title = Caption(systems,x,y,.069f,.018f,names[i],cyan);
                values[i] = Caption(systems,x,y-.022f,.069f,.021f,"",Color.white);
                foreach (var label in new[]{title, values[i]})
                {
                    label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = .084f;
                    label.fontSizeMax = label.fontSize;
                }
            }
            faults = new Label[DisplayLayout.FaultRows];
            for (int i=0; i<faults.Length; i++)
            {
                var line = Caption(systems,.111f,.084f-i*.024f,.205f,.022f,"",new Color(1,.15f,.12f));
                line.alignment = TMPro.TextAlignmentOptions.Left;
                line.enableAutoSizing = true;
                line.fontSizeMin = .115f;
                line.fontSizeMax = .16f;
                line.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                line.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                faults[i] = line;
            }
        }

        void Gauge(int i, float percent, float caution)
        {
            bool known = linked || i == 1;
            float leftOver = i == 10 ? 100-percent : percent;
            values[i].text = i == 1 ? T.TotalFuel.ToString("0") + (Russian ? " Л" : " L")
                : known ? percent.ToString("0")+"%" : "—";
            values[i].color = !known ? Color.gray : leftOver<=10 ? Color.red : leftOver<caution ? gold : green;
        }

        void ShowSystems()
        {
            for (int engine=0; engine<2; engine++)
            {
                int column = engine*2;
                values[column].text = Power(engine);
                values[3+column].text = T.EngineRPM != null && engine < T.EngineRPM.Length
                    ? (100*Mathf.Clamp01(T.EngineRPM[engine])).ToString("0")+"%" : "—";
                var cell = values[6+column];
                bool known = T.EngineTemp != null && engine < T.EngineTemp.Length;
                // Native telemetry is normalized. CrewOps displays it on a 0–100 °C scale.
                float heat = known ? Mathf.Clamp01(T.EngineTemp[engine]) : 0;
                cell.text = known ? (100*heat).ToString("0")+"°C" : "—";
                cell.color = heat >= .85f ? Color.red : Color.white;
            }
            Gauge(1,T.FuelFraction*100,25);
            Gauge(4,svc.hyd,50);
            Gauge(7,Mathf.Ceil(svc.water),25);
            Gauge(10,Mathf.Floor(svc.waste),25);
            PlaneFaults.Want(.5f);
            PlaneFaults.Update(Time.unscaledTime);
            int lampRows = svc.brokenLamps == 0 ? 0 : 1;
            int count = PlaneFaults.Count + lampRows, pages = DisplayLayout.FaultPages(count);
            if (pages == 1) pageStart = Time.unscaledTime;
            int page = (int)((Time.unscaledTime-pageStart)/5f)%pages;
            for (int i=0; i<faults.Length; i++)
            {
                int index = page*faults.Length+i;
                faults[i].text = index < lampRows ? LampFault()
                    : index<count ? PlaneFaults.Get(index-lampRows).label : "";
            }
            baseLine.text = Tr("ТОПЛИВО ") + T.TotalFuel.ToString("0") + Tr(" Л   ") +
                (pages>1 ? Tr("ОТКАЗЫ ") + (page+1) + "/" + pages : T.SeatbeltSign ? Tr("РЕМНИ ВКЛ") : Tr("РЕМНИ ВЫКЛ"));
        }

        static readonly string[] phases = {"TO","FIN","CLB","APP/DES","CRZ"};
        static readonly float[] referenceSpeeds = {FlightTuning.RotateSpeed,FlightTuning.ApproachSpeed,50,55};
        static readonly Color tapeInk = new Color(.038f,.052f,.071f);
        static Material redGlass;
        Transform[] bugs;
        Transform stallBand;
        Label[] tags;

        void BuildBand()
        {
            if (!redGlass)
            {
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
                if (shader) redGlass = new Material(shader) {color = new Color(1,0,0,.1f)};
            }
            stallBand = Box(tape,Vector3.zero,Vector3.one,Color.Lerp(tapeInk,Color.red,.1f),PrimitiveType.Quad);
            if (redGlass)
            {
                var r = stallBand.GetComponent<Renderer>();
                r.SetPropertyBlock(null);
                r.sharedMaterial = redGlass;
            }
        }

        void UpdateBand(float knots,float flap,float nativeStall)
        {
            float low = DisplayLayout.TapeBound(knots,0), high = low;
            if (DisplayLayout.LandingTape(T.OnGround,T.Crashed,T.TargetSpeed))
                high = DisplayLayout.TapeBound(knots,svc.StallSpeed(nativeStall,flap)*(float)KnotsPerMps);
            float height = high-low;
            if (stallBand.gameObject.activeSelf != (height>0)) stallBand.gameObject.SetActive(height>0);
            if (height<=0) return;
            stallBand.localScale = new Vector3(.035f,height,1);
            stallBand.localPosition = new Vector3(.0175f,(high+low)*.5f,-.0024f);
        }

        void BuildTape()
        {
            tape = Node(pageRoot,"Скорость",new Vector3(-.146f,0,0));
            Box(tape,new Vector3(0,0,-.00165f),new Vector3(.07f,.146f,.0003f),tapeInk);
            BuildBand();
            ticks = new Transform[11];
            numbers = new Label[ticks.Length];
            for (int i=0;i<ticks.Length;i++)
            {
                ticks[i] = Box(tape,Vector3.zero,new Vector3(.011f,.0016f,.0002f),Color.white);
                numbers[i] = Caption(tape,-.006f,0,.05f,.017f,"",Color.white);
            }
            bugs = new Transform[phases.Length];
            tags = new Label[phases.Length];
            for (int i=0;i<bugs.Length;i++)
            {
                bugs[i] = Node(tape,phases[i],Vector3.zero);
                Box(bugs[i],new Vector3(.038f,0,-.0022f),new Vector3(.008f,.0017f,.0002f),green);
                tags[i] = Caption(bugs[i],.061f,0,.036f,.012f,phases[i],green);
                tags[i].alignment = TMPro.TextAlignmentOptions.Left;
                tags[i].textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
            // Opaque foreground masks only the covered part of each passing digit.
            Box(tape,new Vector3(-.006f,0,-.0028f),new Vector3(.059f,.033f,.0002f),Color.white);
            Box(tape,new Vector3(.023f,0,-.0028f),new Vector3(.015f,.015f,.0002f),Color.white).localRotation=Quaternion.Euler(0,0,45);
            Box(tape,new Vector3(-.006f,0,-.0032f),new Vector3(.056f,.03f,.0002f),ink);
            indicated = Caption(tape,-.006f,0,.055f,.025f,"",Color.white);
            indicated.transform.localPosition = new Vector3(-.006f,0,-.00365f);
            ground = Caption(tape,0,-.088f,.101f,.017f,"",Color.white);
            Caption(tape,0,.088f,.07f,.016f,"KT",cyan);
        }

        void MoveTape()
        {
            float knots = Mathf.Max(0,T.Airspeed*(float)KnotsPerMps);
            var plane = PlaneFlight.Instance;
            float flap = plane && plane.HasRender ? plane.Render.Flap02 : T.Flaps;
            float nativeStall = FlightTuning.StallSpeed(flap);
            UpdateBand(knots,flap,nativeStall);
            float scale = svc.SpeedMarkScale(flap,nativeStall,FlightTuning.StallSpeed(1));
            for (int i=0;i<bugs.Length;i++)
            {
                float speed = i < referenceSpeeds.Length ? referenceSpeeds[i]*scale : FlightTuning.CruiseSpeed;
                float offset = DisplayLayout.TapeY(knots,speed*(float)KnotsPerMps);
                bool show = !T.Crashed && Mathf.Abs(offset)<.068f;
                if (bugs[i].gameObject.activeSelf != show) bugs[i].gameObject.SetActive(show);
                if (show) bugs[i].localPosition = new Vector3(0,offset,0);
            }
            int anchor = Mathf.FloorToInt(knots/10)*10;
            for (int i=0; i<ticks.Length; i++)
            {
                int mark = anchor + (i-5)*10;
                float y = DisplayLayout.TapeY(knots,mark);
                float distance = Mathf.Abs(y);
                bool visible = mark>=0 && distance<.072f;
                if (ticks[i].gameObject.activeSelf != visible) ticks[i].gameObject.SetActive(visible);
                if (visible) ticks[i].localPosition = new Vector3(.029f,y,-.0021f);
                bool numbered = visible && mark%20==0 && distance<.065f;
                if (numbers[i].enabled != numbered) numbers[i].enabled = numbered;
                if (!numbered) continue;
                numbers[i].transform.localPosition = new Vector3(-.006f,y,-.0022f);
                numbers[i].SetText("{0}",mark);
            }
            indicated.SetText("{0}",Mathf.Round(knots));
            ground.SetText("GS {0}",Knots(T.GroundSpeed));
        }
    }
}
