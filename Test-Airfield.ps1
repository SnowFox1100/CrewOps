# Run in a fresh pwsh process after installation. No scene or save is loaded.
param([string]$Game=(Split-Path $PSScriptRoot))
$ErrorActionPreference='Stop'
$d=Join-Path $Game 'MaydayAirways_Data\Managed'
foreach($file in 'UnityEngine.CoreModule','UnityEngine','Mirror','UnityEngine.UI','UnityEngine.UIModule','Unity.TextMeshPro','UnityEngine.PhysicsModule','Unity.InputSystem','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','Assembly-CSharp','CrewOps'){
    [void][Reflection.Assembly]::LoadFrom("$d\$file.dll")
}
$flags=[Reflection.BindingFlags]'Public,NonPublic,Instance,Static'
$assembly=[Mayday.World.AirportDef].Assembly
$legDistance=[Mayday.World.RouteGenerator].GetMethod('LegDistance',$flags)
$target=[Mayday.Airport.AirportEconomy].GetMethod('TargetDistance',$flags)
$fuel=[Mayday.Airport.AirportEconomy].GetMethod('FuelNeeded',$flags)
foreach($leg in 1,5,10,16,30){
    $nominal=[Math]::Min(10.,4.+.35*$leg)*4200
    foreach($variation in .92,1,1.08){
        $stock=[Math]::Clamp($nominal*$variation,15000.,40000.)
        $distance=$legDistance.Invoke($null,@([int]$leg,[single]$variation))
        if([Math]::Abs($distance-$stock) -gt .02){throw "Route distance at leg $leg"}
        if($variation -ne 1){continue}
        $planned=$target.Invoke($null,@([int]$leg))
        if([Math]::Abs($planned-$distance) -gt .02){throw "Route planner at leg $leg"}
        if($fuel.Invoke($null,@([single]$planned)) -ne [Math]::Ceiling($stock/70*.45*1.25+25)){
            throw "Fuel requirement at leg $leg"
        }
    }
}
function Measure-Leg($route,$i){
    $a=$route.Airport($i-1)
    $b=$route.Airport($i)
    [Math]::Sqrt([Math]::Pow($b.absX-$a.absX,2)+[Math]::Pow($b.absZ-$a.absZ,2))
}
$base=[Mayday.World.RouteGenerator]::new(222)
$lengths=1..3 | ForEach-Object {Measure-Leg $base $_}
foreach($duration in .75,1,1.25,1.5,1.75,2){
    [CrewOps]::RestoreRoute('')
    [FlightPace]::Duration=$duration
    $route=[Mayday.World.RouteGenerator]::new(222)
    for($i=1;$i -le 3;$i++){
        $null=$route.Airport($i)
        $expected=$lengths[$i-1]*$duration*@(1,1.5,2.5)[$i-1]
        $quote=[CrewOps]::OfferDistance($lengths[$i-1],$i,$i,$false)
        [FlightPace]::Book($i,$i)
        [CrewOps]::RefreshRoute([ref]$route)
        if([Math]::Abs((Measure-Leg $route $i)-$expected) -gt .02 -or [Math]::Abs($quote-$expected) -gt .02){throw "Ticket $i x$duration"}
        if([CrewOps]::OfferFuel($quote,$i) -ne $fuel.Invoke($null,@([single]$lengths[$i-1]))){throw "Fuel ticket $i"}
    }
    if([Math]::Abs((Measure-Leg $route 1)-$lengths[0]*$duration) -gt .02){throw 'First leg moved'}
}
$writer=[Mirror.NetworkWriter]::new()
[FlightPace]::Requests=.5
[FlightPace]::Faults=1.5
[FlightPace]::Events=1.75
[CrewOps]::WriteFlightOptions($writer)
[CrewOps]::RestoreRoute('')
[FlightPace]::Duration=[FlightPace]::Requests=[FlightPace]::Faults=[FlightPace]::Events=1
[CrewOps]::ReadFlightOptions([Mirror.NetworkReader]::new($writer.ToArraySegment()))
if([FlightPace]::Duration -ne 2 -or [FlightPace]::Requests -ne .5 -or [FlightPace]::Faults -ne 1.5 -or [FlightPace]::Events -ne 1.75 -or [FlightPace]::Distance -ne 5 -or [FlightPace]::Segment(2) -ne 3){throw 'Flight settings sync'}
[CrewOps]::RestoreRoute('')
[FlightPace]::Duration=[FlightPace]::Requests=[FlightPace]::Faults=[FlightPace]::Events=1
"Flight pace verified for 18 tickets, actual routes, fuel and Mirror settings."
foreach($name in 'UI.VoyageCard TicketLine','UI.RunLaunchScreen Build BuildHowPage Launch','Airport.GameDirector Add ServerChooseDestination AutoAssignDestination SaveTickets RestoreTickets','World.RouteGenerator EnsureChain','World.WorldManager Reconcile','Systems.FailureDirector DifficultyLegTargets','World.AirportPaving BuildPavement AddColliders BuildFixtures GroundLights AddTaxiLight','World.WorldManager GroundHeight','World.AirportBuilder+<PlaceLights>d__128 MoveNext','Flight.PlaneFlight SaPre ServerStep ClientPilotInput','Flight.FlightSim Step','GameInput get_WheelSteps','Players.PlayerLook UpdateFocus UpdateZoom SetZoom','Flight.StandRoute Step','Flight.TakeoffPlanner SetBase'){
    $parts=$name.Split(' ')
    $type=$assembly.GetType("Mayday."+$parts[0],$true)
    foreach($method in $parts[1..($parts.Length-1)]){
        $m=$type.GetMethod($method,$flags)
        [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($m.MethodHandle)
    }
}
function Assert-Airfield($condition,$name){
    if(!$condition){throw "Airfield check failed ($length m, $yaw degrees, $side direction) $name"}
}
$t=[Mayday.World.AirportDef].Assembly
$ins=[Reflection.BindingFlags]'Public,NonPublic,Instance'
$stat=[Reflection.BindingFlags]'Public,NonPublic,Static'
$route=[Activator]::CreateInstance($t.GetType("Mayday.Flight.NavRoute"),$true)
$onRunway=$route.GetType().GetMethod("OnRunway",$stat)
$airLeg=$route.GetType().GetMethod("AirLeg",$ins)
$ap=[Activator]::CreateInstance($t.GetType("Mayday.Flight.ApLandLogic"),$true)
$sim=[Activator]::CreateInstance($t.GetType("Mayday.Flight.FlightSim"),$true)
$measure=$ap.GetType().GetMethod("Measure",$ins)
$touch=$ap.GetType().GetMethod("Touchdown",$ins)
$phase=$ap.GetType().GetField('<Phase>k__BackingField',$ins)
$def=[Mayday.World.AirportDef]::new()
$def.island=[Mayday.World.IslandDef]::new()
$def.elevation=25
$rt=[Mayday.World.AirportRuntime]::new()
$rt.def=$def
$rt.rootX=3010
$rt.rootZ=-1995
$z=[Mayday.World.AirportLayout]::RunwayZ
Assert-Airfield ($z -eq 115) "runway centre"
foreach($length in 1200,1350,1500){
    $def.runwayLength=$length
    $half=$length/2
    $mesh=[Mayday.World.MeshBuilder]::new(2048)
    [CrewOps]::TaxiPavement($def,$mesh)
    Assert-Airfield ($mesh.VertexCount -gt 300) "pavement"
    $green=[Collections.Generic.List[UnityEngine.Vector3]]::new()
    $red=[Collections.Generic.List[UnityEngine.Vector3]]::new()
    $blue=[Collections.Generic.List[UnityEngine.Vector3]]::new()
    [Mayday.World.AirportPaving]::GroundLights($def,$green,$red,$blue)
    Assert-Airfield ($green.Count -eq 8 -and $red.Count -eq 8 -and $blue.Count -gt 60) "fixtures"
    foreach($lamp in $green+$red){Assert-Airfield ([Math]::Abs($lamp.z-$z) -lt 15) "threshold lamp"}
    foreach($lamp in $blue){Assert-Airfield (![Airfield]::Paved($half,$lamp.x,$lamp.z)) "blue light inside taxiway"}
    foreach($side in -1,1){
        $planner=[Activator]::CreateInstance($t.GetType("Mayday.Flight.TakeoffPlanner"),$true)
        foreach($full in $false,$true){
            $turn=[single](-$side*($half-20))
            $null=$planner.GetType().GetMethod('SetBase',$ins).Invoke($planner,@($side,$full,$turn,[single](-$half),[single]$half))
            $last=$planner.BasePts[$planner.BaseN-1]
            Assert-Airfield ($last.z -eq $z -and ($last.x*$side -lt 0) -eq $full) "departure"
            for($i=1;$i -lt $planner.BaseN;$i++){
                $v=$planner.BasePts[$i]
                Assert-Airfield (([CrewOps]::TaxiSurface($v.x,$v.z,$def) -or [Mayday.World.AirportPaving]::IsRunway($def,$v.x,$v.z)) -and $planner.BaseS[$i] -gt $planner.BaseS[$i-1]) "path point $i"
            }
        }
        $p=[UnityEngine.Vector3[]]::new(96)
        $s=[single[]]::new(96)
        $n=[Mayday.StandPlan]::ArrivalPath($side,$p,$s)
        $stop=$p[$n-1]
        Assert-Airfield ($p[0].z -eq $z -and $p[9].z -eq 98) "centre exit"
        $nose=[UnityEngine.Vector3]::new($side*($half-36),0,75)
        Assert-Airfield ([CrewOps]::ReturnViaTaxi($p,$s,$n,$nose)) "side exit"
        Assert-Airfield ($p[0].z -eq 75 -and $p[9].z -eq 58 -and $p[$n-1].z -eq $stop.z) "side exit arc"
        Assert-Airfield (![CrewOps]::ReturnViaTaxi($p,$s,$n,$nose)) "cached side exit"
        $null=[CrewOps]::ArrivalGuide($true,$side,$nose)
        Assert-Airfield ([Mayday.StandGuide]::PathLength -eq $s[$n-1]) "steering and guide length"
        $nose.z=$z
        Assert-Airfield ([CrewOps]::ReturnViaTaxi($p,$s,$n,$nose) -and $p[0].z -eq $z) "re-enter runway"
        foreach($yaw in 0,37,90,183,289){
            $def.island.SetYaw($yaw)
            $rw=[Mayday.RunwayInfo]::new()
            $rw.thresholdA=$rt.LocalToWorld([UnityEngine.Vector3]::new(-$side*$half,0,$z))
            $rw.thresholdB=$rt.LocalToWorld([UnityEngine.Vector3]::new($side*$half,0,$z))
            $rw.width=30
            $pad=$false
            $taxi=$apron=$false
            $atPad=$rt.LocalToWorld([UnityEngine.Vector3]::new($side*($half-45),0,143))
            $strip=[CrewOps]::OnStrip($atPad,$rw,[ref]$pad,[ref]$taxi,[ref]$apron)
            # AirportBuilder stores the thresholds in increasing local X order.
            if($side -eq 1){
                Assert-Airfield ($pad -and !$strip -and !$taxi) "turn pad outside the runway"
                $atTaxi=$rt.LocalToWorld([UnityEngine.Vector3]::new(0,0,75))
                $strip=[CrewOps]::OnStrip($atTaxi,$rw,[ref]$pad,[ref]$taxi,[ref]$apron)
                Assert-Airfield ($taxi -and !$strip -and !$pad -and !$apron) "taxi lights zone"
                foreach($az in -25,0,35,54){
                    $atApron=$rt.LocalToWorld([UnityEngine.Vector3]::new(0,0,$az))
                    $strip=[CrewOps]::OnStrip($atApron,$rw,[ref]$pad,[ref]$taxi,[ref]$apron)
                    Assert-Airfield ($apron -and !$pad -and !$strip) "apron lights at $az"
                }
                $exit=$rt.LocalToWorld([UnityEngine.Vector3]::new(0,0,56))
                $strip=[CrewOps]::OnStrip($exit,$rw,[ref]$pad,[ref]$taxi,[ref]$apron)
                Assert-Airfield (!$apron -and $taxi) "apron exit"
                $atEntry=$rt.LocalToWorld([UnityEngine.Vector3]::new(0,0,90))
                $nose=[Mayday.StandPlan]::NoseWheel($atEntry,$yaw)
                Assert-Airfield ([CrewOps]::OnStrip($nose,$rw,[ref]$pad,[ref]$taxi,[ref]$apron)) "nose entering runway"
            }
            $nav=[Mayday.Flight.NavInfo]::new()
            $nav.valid=$true
            $nav.thresholdA=$rw.thresholdA
            $nav.dir=$rw.Dir
            $nav.runwayLength=$length
            $nav.runwayElev=$def.elevation
            $nav.fix=$rt.LocalToWorld([UnityEngine.Vector3]::new(-$side*($half+3000),250,$z))
            $leg=[Mayday.Flight.NavRouteInput]::new()
            $leg.nav=$nav
            $leg.pos=$nav.fix
            $leg.vel=$nav.dir*60
            $leg.ias=60
            $call=@($leg,$false,[UnityEngine.Vector3]::zero,[UnityEngine.Vector3]::zero)
            $null=$airLeg.Invoke($route,$call)
            Assert-Airfield ([UnityEngine.Vector3]::Distance($call[2],$nav.AimPoint) -lt .01) "final approach target"
            foreach($offset in 0,-40){
                $sim.Pos=$rt.LocalToWorld([UnityEngine.Vector3]::new($side*(250-$half),0,$z+$offset))
                $inside=$onRunway.Invoke($null,@($sim.Pos,$rw,[single]0,[single]0))
                Assert-Airfield ($inside -eq ($offset -eq 0)) "runway vs taxi"
                $measure.Invoke($ap,@($sim,$nav))
                Assert-Airfield ([Math]::Abs($ap.Along-250) -lt .01 -and [Math]::Abs([Math]::Abs($ap.Cross)-[Math]::Abs($offset)) -lt .01) "AP tracking"
                $hit=[Activator]::CreateInstance($touch.GetParameters()[1].ParameterType.GetElementType())
                $hit.gearDown=$true
                $hit.pos=$sim.Pos
                $phase.SetValue($ap,[Enum]::ToObject($phase.FieldType,2))
                $ok=$touch.Invoke($ap,@($sim,$hit,$nav))
                Assert-Airfield ($ok -and [Math]::Abs($ap.TdCross-$ap.Cross) -lt .01 -and [Math]::Abs($ap.TdAlong-250) -lt .01) "touchdown offsets"
            }
        }
    }
}
"Installed DLL checks passed for 3 lengths, 5 rotations and 2 directions."
