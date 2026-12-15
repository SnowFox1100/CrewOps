using UnityEngine;
using Mayday;

public static partial class CrewOps
{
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
