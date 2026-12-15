public static partial class CrewOps {
 // Keep the factory hull, windows and bulkhead aligned at the galley seam.
 static float Smooth(float x){x=System.Math.Min(1,System.Math.Max(0,x));return x*x*(3-2*x);}
}
