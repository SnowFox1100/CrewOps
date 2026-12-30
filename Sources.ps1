# Shared input for both compilers. Keep tools and tests outside Cockpit.
$src = @(
    'Acro.cs'
    'Air12.cs'
    'Cabin.cs'
    'CrewNet.cs'
    'Flight.cs'
    'Nose.cs'
    'Ops.cs'
    'Ramp19.cs'
    'Revision17.cs'
    'DeckRules.cs'
    'Revision16.cs'
    'Freecam21.cs'
    'Systems.cs'
    'Turnaround.cs'
    'AircraftExterior.cs'
    'Airfield.cs'
    'Meteorologist.cs'
    'CockpitLayout.cs'
)
$src += @(Get-ChildItem -LiteralPath "$PSScriptRoot/Cockpit" -File -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { "Cockpit/$($_.Name)" })
