using UnityEngine;
using Mayday;
using Mayday.World;
using Mayday.Flight;
using static CockpitLayout;

public static partial class CrewOps
{
    public static void AmbientWind(FlightSim sim)
    {
        if (!WeatherSystem.Instance || !WorldWeather.Valid) return;
        // The simulator applies WindFactor on liftoff and resets it at touchdown.
        sim.Wind = Vector3.ClampMagnitude(sim.Wind + WorldWeather.WindWorld, 18f);
    }

    partial class Display
    {
        Transform windPanel, windArrow;
        TMPro.TextMeshPro windSpeed;

        void WindIndicator(bool visible)
        {
            if (!visible)
            {
                if (windPanel && windPanel.gameObject.activeSelf) windPanel.gameObject.SetActive(false);
                return;
            }
            if (!windPanel)
            {
                windPanel = Node(root, "Wind", new Vector3(-.174f, -.084f, DisplayLayout.GlassZ - .008f));
                windArrow = Node(windPanel, "Direction", Vector3.up * .013f);
                Box(windArrow, Vector3.zero, new Vector3(.003f,.044f,.001f), cyan);
                for (int s = -1; s <= 1; s += 2)
                    Box(windArrow, new Vector3(.005f*s,.015f,0), new Vector3(.003f,.018f,.001f), cyan)
                        .localRotation = Quaternion.Euler(0,0,35*s);
                windSpeed = Caption(windPanel,0,-.026f,.089f,.024f,"",Color.white);
            }
            if (!windPanel.gameObject.activeSelf) windPanel.gameObject.SetActive(true);
            var plane = PlaneFlight.Instance;
            var wind = !PlaneTelemetry.OnGround && plane && plane.HasRender ? plane.Render.Wind : WorldWeather.WindWorld;
            int knots = Knots(wind.magnitude);
            windArrow.gameObject.SetActive(knots > 0);
            float bearing = Mathf.Atan2(wind.x,wind.z) * 57.29578f;
            windArrow.localRotation = Quaternion.Euler(0,0,PlaneTelemetry.Heading - bearing);
            windSpeed.SetText(Russian ? "{0} уз" : "{0} KT",knots);
        }
    }

    static Transform weatherScreen;
    static GameObject weatherSurface;
    static Renderer weatherFace;

    static void ShowWeather(bool show)
    {
        // Leave the network fault/repair component alive while switching the display itself.
        if (weatherSurface && weatherSurface.activeSelf != show)
            weatherSurface.SetActive(show);
        if (weatherFace)
            weatherFace.forceRenderingOff = !show;
    }
}
