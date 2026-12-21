using UnityEngine;
using System.Collections.Generic;

public static partial class CrewOps
{
    // Outlines in a 24 x 24 design grid, with round caps at HUD scale.
    static readonly Dictionary<string,Sprite> pilotSprites = new Dictionary<string,Sprite>();
    sealed class KeyArt
    {
        const int Size=96;
        readonly Color32[] pixels=new Color32[Size*Size];
        internal void Stroke(params int[] points)
        {
            for(int i=2;i<points.Length;i+=2)
            {
                var a=new Vector2(points[i-2]*4,Size-points[i-1]*4);
                var b=new Vector2(points[i]*4,Size-points[i+1]*4);
                var d=b-a;
                for(int y=(int)Mathf.Max(0,Mathf.Min(a.y,b.y)-5);y<Mathf.Min(Size,Mathf.Max(a.y,b.y)+5);y++)
                for(int x=(int)Mathf.Max(0,Mathf.Min(a.x,b.x)-5);x<Mathf.Min(Size,Mathf.Max(a.x,b.x)+5);x++)
                {
                    var q=new Vector2(x+.5f,y+.5f)-a;
                    float distance=(q-d*Mathf.Clamp01(Vector2.Dot(q,d)/d.sqrMagnitude)).magnitude;
                    byte alpha=(byte)(255*Mathf.Clamp01(4.5f-distance));
                    if(alpha>pixels[y*Size+x].a)pixels[y*Size+x]=new Color32(255,255,255,alpha);
                }
            }
        }
        internal Sprite Finish(string action)
        {
            var tex=new Texture2D(Size,Size,TextureFormat.RGBA32,true);
            tex.name="CrewOps "+action;
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return Sprite.Create(tex,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }
    }

    public static Sprite PilotIcon(Sprite original,string action)
    {
        if (string.IsNullOrEmpty(action) || MovingCamera || !InPilotSeat()) return original;
        Sprite cached;
        if (pilotSprites.TryGetValue(action,out cached) && cached) return cached;
        if (action!="LMB/RMB" && !action.StartsWith("Key:",System.StringComparison.Ordinal))return original;
        var art=new KeyArt();
        switch(action)
        {
            case "Key:Q/Key:E":
                art.Stroke(12,3,10,14,14,14,12,3); art.Stroke(3,14,21,14);
                art.Stroke(6,17,3,19,6,21); art.Stroke(3,19,21,19);art.Stroke(18,17,21,19,18,21); break;
            case "LMB/RMB":
                art.Stroke(5,9,5,16,8,21,16,21,19,16,19,8,16,3,8,3,5,9,19,9);
                art.Stroke(12,3,12,9);art.Stroke(9,6,10,6);art.Stroke(14,6,15,6); break;
            case "Key:LeftBracket/Key:RightBracket":
                art.Stroke(2,10,5,7,14,9,14,12,2,12,2,10); art.Stroke(15,12,21,18,22,15,17,10); break;
            case "Key:Semicolon/Key:Quote":
                art.Stroke(2,15,6,12,21,15,21,17,2,17,2,15);art.Stroke(9,12,14,5,16,7,12,13);break;
            case "Key:Minus/Key:Equals":
                art.Stroke(2,13,16,10,21,12);art.Stroke(6,9,6,3,3,6);art.Stroke(6,3,9,6);
                art.Stroke(16,15,16,21,13,18);art.Stroke(16,21,19,18);break;
            case "Key:Backslash":
                art.Stroke(4,10,6,6,11,3,16,4,20,8,21,13,19,18,14,21,9,20,6,17);
                art.Stroke(3,5,4,10,9,9);art.Stroke(9,13,16,13);break;
            case "Key:F5":
                art.Stroke(2,20,7,4,12,20);art.Stroke(4,14,10,14);
                art.Stroke(15,18,22,18);art.Stroke(15,14,19,7,21,9,18,14);break;
            case "Key:F6":
                art.Stroke(12,5,17,5,21,9,21,15,17,19,12,19,10,12,12,5);
                for(int n=6;n<=16;n+=5)art.Stroke(7,n,2,n+3);break;
            case "Key:F7":
                art.Stroke(3,4,9,10,6,13,12,19,18,13,12,7,9,10);
                art.Stroke(14,9,20,3);art.Stroke(3,20,8,15);art.Stroke(16,15,21,20);break;
            case "Key:F8":
                art.Stroke(2,9,8,9,16,4,16,18,8,14,2,14,2,9);art.Stroke(5,14,7,20,10,20,8,14);
                art.Stroke(20,8,22,11,20,14);break;
            case "Key:F9":
                art.Stroke(2,7,15,7,15,18,2,18,2,7);art.Stroke(15,11,22,7,22,18,15,14);break;
            case "Key:F10":
                art.Stroke(2,5,22,5,22,19,2,19,2,5);art.Stroke(7,15,17,15);
                for(int n=6;n<=18;n+=4)art.Stroke(n,9,n,10);break;
            default:return original;
        }
        return pilotSprites[action]=art.Finish(action);
    }
}
