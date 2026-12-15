using UnityEngine;
using UnityEngine.UI;
public static partial class CrewOps {
 static RawImage logo;
 static Texture2D texture;
 static float since;
 static bool finished;
 public static float Fade(float t){
  float k=System.Math.Max(0,System.Math.Min(1,System.Math.Min(t/.8f,(2.8f-t)/.9f)));
  return k*k*(3-2*k);
 }
 public static void PrepareLogo(){
  if(texture || finished)return;
  try{
   var path=System.IO.Path.Combine(Application.dataPath,"..","CrewLogo.png");
   if(!System.IO.File.Exists(path)){finished=true;return;}
   texture=new Texture2D(2,2);
   if(!ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(path)))finished=true;
  }catch(System.Exception e){Debug.LogWarning(e);finished=true;}
 }
 public static bool Logo(CanvasGroup group){
  if(finished||!group)return false;
  try{
   if(!logo){
    if(!texture)return false;
    var bg=new GameObject("Crew intro",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
    bg.transform.SetParent(group.transform,false);
    var rt=bg.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.sizeDelta=Vector2.zero;rt.anchoredPosition=Vector2.zero;
    bg.color=Color.black;
    logo=new GameObject("Crew logo",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
    logo.transform.SetParent(rt,false);logo.texture=texture;
    float ratio=(float)texture.width/texture.height;
    float h=.77f*Mathf.Min(rt.rect.height,rt.rect.width/ratio);
    logo.rectTransform.sizeDelta=new Vector2(h*ratio,h);
    since=Time.realtimeSinceStartup-.09f;
    Debug.Log("[CrewOps] logo started");
   }
   float t=Time.realtimeSinceStartup-since;
   group.alpha=1;float value=Fade(t);
   logo.color=new Color(value,value,value,1);
   if(t<2.8f)return true;
   finished=true;group.alpha=0;UnityEngine.Object.Destroy(texture);return false;
  }catch(System.Exception ex){Debug.LogWarning(ex);finished=true;return false;}
 }
}

