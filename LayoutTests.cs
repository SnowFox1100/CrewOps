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
        Check(DisplayLayout.FaultPages(0)==1 && DisplayLayout.FaultPages(8)==1 && DisplayLayout.FaultPages(17)==3, "fault pages");
        Check(DisplayLayout.TapeY(80,80)==0 && DisplayLayout.TapeY(81,80)<0 && DisplayLayout.TapeY(79,80)>0, "speed tape");
        Check(DisplayLayout.TapeBound(80,0)==-DisplayLayout.TapeLimit && DisplayLayout.TapeBound(0,80)==DisplayLayout.TapeLimit, "tape limits");
        Check(DisplayLayout.TapeBound(110,55)==DisplayLayout.TapeBound(110,0), "stall zone out of view");
        Check(DisplayLayout.TapeBound(20,65)>DisplayLayout.TapeBound(20,50), "flap threshold");
        Check(DisplayLayout.LandingTape(false,false,45) && DisplayLayout.LandingTape(false,false,55) && !DisplayLayout.LandingTape(false,false,50) && !DisplayLayout.LandingTape(true,false,45) && !DisplayLayout.LandingTape(false,true,55), "landing tape");
        Check(DisplayLayout.TextZ < -DisplayLayout.Depth/2, "text above glass");
        Check(DisplayLayout.CenterZ(DisplayLayout.CenterScale) + DisplayLayout.TabZ*DisplayLayout.CenterScale < Dashboard.Face - DisplayLayout.BezelDepth, "tabs behind frame");
        Check(Math.Abs(DisplayLayout.SideZ + (.0015f+DisplayLayout.SideDepth)*DisplayLayout.SideScale - Dashboard.Rear)<.0001f, "PFD gap");
        Check(Math.Abs(Glare.Z + (Glare.Face+Glare.Depth)*PanelScale - Dashboard.Rear)<.0001f, "AP gap");
        Check(DisplayLayout.TabStep >= DisplayLayout.TabHeight, "tab overlap");
        foreach(bool dual in new[]{false,true})
        {
            for(int i=0;i<3;i++)
            {
                float x=DisplayLayout.ButtonX(i,dual), y=DisplayLayout.ButtonY(i,dual);
                foreach(float edge in new[]{-.49f,0,.49f})
                    Check(DisplayLayout.TabIndex(x+edge*DisplayLayout.TabWidth,y+edge*DisplayLayout.TabHeight,dual)==i,"tab hit");
            }
            Check(DisplayLayout.TabIndex(0,0,dual)==-1,"glass is not a button");
        }
        Check(DisplayLayout.TabIndex(DisplayLayout.TabX,-1.5f*DisplayLayout.TabStep,false)==-1,"removed flight tab");
        float half=(DisplayLayout.Width+.016f)*DisplayLayout.DualScale/2;
        Check(half<DisplayLayout.DualX && DisplayLayout.DualX+half<CenterWidth/2,"split display edges");
        Check(DisplayLayout.DualY+(DisplayLayout.ButtonY(0,true)-DisplayLayout.TabHeight/2)*DisplayLayout.DualScale>
              Dashboard.GearY+Dashboard.GearHeight/2,"dual buttons clear gear");
        Check(DisplayLayout.DualY+(DisplayLayout.Height/2+.008f)*DisplayLayout.DualScale<Dashboard.FaultY-.045f,"dual clears annunciators");
        Check(DisplayLayout.WeatherFraction > 0 && DisplayLayout.WeatherFraction <= 1, "radar height");
        Check(DisplayLayout.WeatherGap > 0, "radar behind glass");
        Check(Math.Abs(Roof.KeyRight - Roof.KeyLeft) >= 2 * Roof.KeyHalfWidth, "key overlap");
        Check(Roof.CabinLightX < Roof.BeltX && Roof.BeltX==0 && Roof.BeltX < Roof.MusicX, "belt row");
        Check(Roof.BeltY-Roof.SwitchY > .08f, "deck light clearance");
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
