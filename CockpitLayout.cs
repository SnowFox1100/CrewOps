// CrewOps 0.28 — компоновка кабины. Значения в единицах Unity, углы в градусах.
// XYZ корневых объектов — position в игровой сцене. X вправо, Y вверх, Z к носу.
// Дочерние координаты локальны для указанного пульта. Отрицательный Z выступает к пилоту.
// Идентификаторы соответствуют Cockpit-0.23.json. Порядок команд в сети не менять.
internal static class CockpitLayout
{
    // Смещение группы в сцене. Для переноса одного прибора меняется его собственная координата.
    internal const float MainShiftX = 0, MainShiftY = 0, MainShiftZ = 0;
    internal const float ConsoleShiftX = 0, ConsoleShiftY = 0, ConsoleShiftZ = 0;
    internal const float PanelScale = 2.18f;
    internal const float LabelGap = .0005f;
    internal const float CenterWidth = .928f;
    // N6 · Верхний пульт, локальные координаты от центра основания.
    internal static class Roof
    {
        internal const float FaceZ = -.015f, LabelOffset = .056f;
        internal const float MusicFace = -.0275f - LabelGap, MusicHalfWidth = .05f, MusicHalfHeight = .035f;
        internal const float LightLabelOffset = .053f, KeyNumberOffset = -.037f;
        internal const float X = 0, Y = 4.59f, Z = 16.33f, Pitch = -59;
        internal const float Width = .49f, Height = .45f, Depth = .092f;
        // R06–R09 · мастеры
        internal const float MasterPitch = .117f, MasterY = .142f;
        // L09–L11 · щётки, свет салона, ремни. L03 · музыка
        internal const float WiperX = .069f, DeckLightX = -.069f, CabinLightX = -.145f, SwitchY = -.055f;
        internal const float BeltX = 0, BeltY = .044f, BeltScale = .56f;
        internal const float MusicX = .145f, MusicY = .044f, MusicZ = -.014f;
        // L04–L08 · порядок команд — маяк, строб, БАНО, посадочные, рулёжные
        internal const float Beacon = .207f, Strobe = .081f, Navigation = .144f, Landing = -.207f, Taxi = -.144f;
        internal const float LampY = -.168f, LampZ = -.015f, LampSize = .42f;
        internal const float LampHitY = LampY + .010f, LampHitZ = -.046f, LampHalfWidth = .030f, LampHalfHeight = .033f;
        // L12–L13 · оба ключа и их зоны удержания
        internal const float KeyLeft = -.054f, KeyRight = .012f, KeyY = -.168f, KeyZ = -.035f;
        internal const float KeyCenter = (KeyLeft + KeyRight) * .5f, KeyHalfWidth = .028f, KeyHalfHeight = .026f;
        // H03–H04 · подвес локальный, ручка гудка в сцене
        internal const float ToyX = 0, ToyY = -.224f, ToyZ = -.009f;
        internal const float HornX = 0, HornY = 4.065f, HornZ = 15.65f;
    }

    // N4 · Козырёк. Ширина совпадает с N9. Триммер R01–R05 и АП P01.
    internal static class Glare
    {
        internal const float TrimHalfWidth = .016f, TrimScale = .34f, ModeScale = .42f;
        internal const float ApHitWidth = .117f, ApHitHeight = .116f, ApHitDepth = .086f;
        internal const float X = 0, Y = 3.712f, Height = .064f, Depth = .146f/3;
        internal const float Face = -.008f;
        internal static float Z => Dashboard.Rear - (Depth + Face)*PanelScale;
        internal const float TrimX = -.187f, ModeX = -.151f, TrimStep = .020f, ModeStep = .024f;
        internal const float TrimZ = -.018f, PressedZ = -.015f, HoverZ = -.021f;
        internal const float TrimLabelX = -.024f, TrimLabelY = 0;
        internal const float ApX = .176f, ApY = 0, ApZ = -.009f;
        internal const float ApLeverY = -.026f, ApHitY = -.005f, ApScale = .53f;
        internal const float ApLabelX = -.118f, ApLabelY = 0;
    }

    // M1, M3, H01 · дисплеи, вкладки и погода. Вкладки снизу вверх.
    internal static class DisplayLayout
    {
        internal const float SideX = .852f, SideY = 3.407f, SideScale = 1.32f;
        internal const float SideDepth = .163f/3, BezelDepth = .023f/3;
        internal static float SideZ => Dashboard.Rear - (.0015f + SideDepth)*SideScale;
        internal const float CenterX = .045f + MainShiftX, CenterY = 3.355f + MainShiftY, CenterScale = 1.24f;
        internal static float CenterZ => Dashboard.Face - BezelDepth - (GlassZ + Depth/2)*CenterScale;
        internal const float SideWidth = .37f, Width = .445f, Height = .283f, Depth = .008f / 3, TextZ = -Depth / 2 - LabelGap, GlassZ = .033f;
        internal const float TabX = -.281f, TabY = 0, TabZ = GlassZ - TabDepth/2, TabStep = .065f;
        internal const float TabWidth = .107f, TabHeight = .055f, TabDepth = .016f / 3;
        internal const float TabFace = TabZ - TabDepth * .5f - LabelGap, TabHalfHit = TabWidth * .5f + .0015f;
        internal static float TabCenter(int index) => TabY + (index - 1.5f) * TabStep;
        internal const int FaultRows = 8;
        internal static int FaultPages(int count) => System.Math.Max(1, (count + FaultRows - 1) / FaultRows);
        internal static float TapeY(float knots, float mark) => (mark - knots) * .00155f;
        internal const float TapeLimit = .073f;
        internal static float TapeBound(float knots, float mark) => System.Math.Max(-TapeLimit, System.Math.Min(TapeLimit, TapeY(knots,mark)));
        internal static bool LandingTape(bool ground, bool crashed, float target) =>
            !ground && !crashed && (target == 45 || target == 55);
        internal static bool ContainsTab(float x, float y) => System.Math.Abs(x - TabX) < TabHalfHit && System.Math.Abs(y - TabY) < 2 * TabStep;
        internal static int TabIndex(float y) => System.Math.Max(0, System.Math.Min(3, (int)System.Math.Floor((y - TabY) / TabStep + 2)));
        internal const float WeatherFraction = .90f, WeatherGap = .0006f;
    }

    // N9 · центральное основание, штатные приборы, F01–F06 и шасси.
    internal static class Dashboard
    {
        internal const float GearAimZ = -.095f, GearHalfWidth = .084f, GearHalfHeight = .137f;
        internal const float X = 0 + MainShiftX, Y = 3.307f + MainShiftY, Height = .694f, Depth = .244f/3;
        internal static float Rear = 16.817f;
        internal static float Face => Rear - Depth;
        internal static float Z => Face + Depth/2;
        internal static float FaultZ => Face - .014f;
        internal static float GaugeZ => Face - .011f;
        internal static float GearZ => Face - .023f;
        internal const float RadarX = 1.305f, RadarY = 3.40f, RadarZ = 16.59f, RadarScale = .88f;
        internal const float FaultStep = .146f, FaultY = 3.586f + MainShiftY, FaultScale = .76f;
        internal const float FuelX = -.348f + MainShiftX, HorizonX = -.143f + MainShiftX, SpeedX = .052f + MainShiftX, GaugeY = 3.075f + MainShiftY;
        internal const float SpeedScale = 1.03f, GaugeScale = .74f;
        internal const float GearX = .306f + MainShiftX, GearY = 3.066f + MainShiftY, GearWidth = .30f, GearHeight = .223f;
        internal const float SelectorX = -.04f, SelectorTravel = .073f, LampY = .063f, LampX = -.112f;
    }

    // Планшет слева. Anchor — точка на задней стенке в координатах рамки.
    internal static class SideTablet
    {
        internal const float X = -1.742f, Y = 3.29f, Z = 16.182f, Pitch = -12, Yaw = 126, Scale = .78f;
        internal const float AnchorY = .172f, AnchorZ = -.163f, FootY = 2.9f, StandYaw = -90, StandScale = .68f;
    }

    // H · пьедестал. C04–C06, N1. Знак X выбирает сторону рычага.
    internal static class Pedestal
    {
        internal const float CallAimZ = -.052f, CallHalfWidth = .085f, CallHalfHeight = .076f;
        internal const float LockAimZ = -.065f, LockHalfWidth = .078f, LockHalfHeight = .071f;
        internal const float BrakeHalfWidth = .095f, BrakeHalfHeight = .086f;
        internal const float SlotFace = -.018f, SlotHalfWidth = .103f, SlotHalfHeight = .204f;
        internal const float GripAim = GripZ - .037f, GripHalfWidth = .073f, GripHalfHeight = .052f;
        internal const float PadWidth = .238f, PadHeight = .196f, PadDepth = .075f;
        internal const float X = 0 + ConsoleShiftX, Y = 2.77f + ConsoleShiftY, Z = 16.38f + ConsoleShiftZ, Pitch = 78;
        internal const float LeverX = .341f, StopStart = .070f, Travel = .214f, RestZ = -.016f, HoverZ = -.025f;
        internal const float LeverWidth = .214f, LeverLength = .43f, LeverDepth = .12f;
        internal const float AutoY = -.249f, AutoZ = -.039f, AutoFace = -.051f;
        internal const float AutoHalfWidth = .10f, AutoHalfHeight = .04f;
        internal const float FlapOffsetX = .039f, GripZ = -.156f;
        // C10, C11 и L01, L02 · ручка тормоза, вызов и замок
        internal const float BrakeWidth = .245f, BrakeHeight = .196f;
        internal const float BrakeX = -.125f + ConsoleShiftX, BrakeY = 2.5308f + ConsoleShiftY, BrakeZ = 15.765f + ConsoleShiftZ, BrakePitch = 91.4f;
        internal const float HandleX = -.04f, BrakeOn = -.081f, BrakeOff = -.026f;
        internal const float BrakeLampX = .072f, BrakeLampY = 0, BrakeLampZ = -.001f;
        internal const float CallX = .125f + ConsoleShiftX, CallZ = 15.765f + ConsoleShiftZ, LockX = 0 + ConsoleShiftX, LockZ = 15.45f + ConsoleShiftZ, PadY = 2.54f + ConsoleShiftY, PadPitch = 91.4f;
        internal const float CallUp = -.021f, CallDown = -.014f;
        // C09 и C12 · реверс сохраняет штатное крепление, руководство в сцене
        internal const float ReverseStretch = 2.15f, ReverseHitWidth = .341f;
        internal const float BookX = 0 + ConsoleShiftX, BookY = 2.325f + ConsoleShiftY, BookZ = 15.198f + ConsoleShiftZ, BookScale = .71f;
    }

    // J · клавиатура на перегородке и лампа в координатах створки.
    internal static class EntryPanel
    {
        internal const float KeyHalfWidth = .04f, KeyHalfHeight = .034f;
        internal const float X = -.831f, Y = 3.246f, Z = 13.956f;
        internal const float ColumnStep = .085f, RowStep = .071f, FirstRow = .046f, KeyZ = -.016f, KeyFace = -.023f;
        internal const float LampX = -1.025f, LampY = 1.093f, LampZ = .004f;
    }
}
