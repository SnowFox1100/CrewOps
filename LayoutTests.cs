using System;
using static CockpitLayout;

internal static class LayoutTests
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("Cockpit layout: " + message);
    }

    static void Main()
    {
        Check(PanelScale > 0 && CenterWidth > 0, "panel dimensions");
        Check(DisplayLayout.TabStep >= DisplayLayout.TabHeight, "tab overlap");
        for (int i = 0; i < 4; i++)
        {
            float y = DisplayLayout.TabCenter(i);
            foreach (float edge in new[] { -0.49f, 0, 0.49f })
            {
                float hitY = y + edge * DisplayLayout.TabHeight;
                Check(DisplayLayout.ContainsTab(DisplayLayout.TabX, hitY), "tab hit area");
                Check(DisplayLayout.TabIndex(hitY) == i, "wrong tab");
            }
        }
        Check(!DisplayLayout.ContainsTab(DisplayLayout.TabX + 2 * DisplayLayout.TabHalfHit, DisplayLayout.TabY), "outside tab");
        Check(DisplayLayout.WeatherFraction > 0 && DisplayLayout.WeatherFraction <= 1, "radar height");
        Check(DisplayLayout.WeatherGap > 0, "radar behind glass");
        Check(Math.Abs(Roof.KeyRight - Roof.KeyLeft) >= 2 * Roof.KeyHalfWidth, "key overlap");
        var lamps = new[] { Roof.Beacon, Roof.Strobe, Roof.Navigation, Roof.Landing, Roof.Taxi };
        foreach (float x in lamps)
        {
            Check(Math.Abs(x) + Roof.LampHalfWidth <= Roof.Width / 2, "lamp outside panel");
            foreach (float key in new[] { Roof.KeyLeft, Roof.KeyRight })
                Check(Math.Abs(x - key) >= Roof.LampHalfWidth + Roof.KeyHalfWidth ||
                      Math.Abs(Roof.LampHitY - Roof.KeyY) >= Roof.LampHalfHeight + Roof.KeyHalfHeight, "key and lamp overlap");
        }
        Check(Math.Abs(Pedestal.LeverX) >= Pedestal.AutoHalfWidth, "auto overlap");
        Check(Math.Abs(Dashboard.SelectorX) < Dashboard.GearWidth / 2, "gear selector");
        Check(Math.Abs(Pedestal.HandleX) < Pedestal.BrakeWidth / 2, "parking brake");
        Check(SideTablet.Scale > 0 && SideTablet.Y > SideTablet.FootY, "tablet support");
        Console.WriteLine("Cockpit layout and tab hit tests OK");
    }
}
