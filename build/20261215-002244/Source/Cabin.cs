using UnityEngine;
using Mayday;
using Mayday.Systems;
using Mirror;
public static partial class CrewOps{
 static DoorSystem cabin;
 static Transform musicKey;
 static TMPro.TextMeshPro songText;
 static bool locked;
 static float inspectAt;
 static AudioClip song;
 static AudioSource speaker;
 static double started,playing;
 static bool cabinError;
 static float retryMusic;
 public static void FitDoor(DoorSystem d){
  if(!d||d.doors==null||d.doors.Length<=4||d.doors[4]==null)return;
  var leaf=d.cockpitLeaf;
  if(!leaf)foreach(var tr in d.transform.root.GetComponentsInChildren<Transform>(true))
   if(tr.name=="Door_Cockpit"){leaf=tr;break;}
  if(!leaf)return;
  d.cockpitLeaf=leaf;
  if(d.cockpitHingeDeck.sqrMagnitude<1)d.cockpitHingeDeck=leaf.position+Vector3.forward*.06f;
  if(d.cockpitHingeGalley.sqrMagnitude<1)d.cockpitHingeGalley=leaf.position;
  if(d.cockpitCurtain)d.cockpitCurtain.gameObject.SetActive(false);
  d.cockpitCurtain=null;
  leaf.gameObject.SetActive(true);
  cabin=d;cabinError=false;locked=false;started=playing=0;inspectAt=0;
  if(!leaf.GetComponent<BoxCollider>()){
   var c=leaf.gameObject.AddComponent<BoxCollider>();
   c.center=new Vector3(-.55f,1.25f,.03f);c.size=new Vector3(1.075f,2.46f,.074f);
  }
  Debug.Log("[CrewOps] cockpit door "+leaf.position+" hinges "+d.cockpitHingeDeck+" "+d.cockpitHingeGalley);
 }
 public static bool Deny(DoorId door,PlayerNet user){
  return door==DoorId.Cockpit && locked && cabin && !cabin.IsOpen(door);
 }
 static bool Inside(PlayerNet u){return u&&!u.IsDead&&u.EyePosition.z>14.03f&&Mathf.Abs(u.EyePosition.x)<3;}
 static void DoorAction(PlayerNet u,byte id){
  if(!cabin||!u||u.IsDead)return;
  if(id==10 && Inside(u)&&!cabin.IsOpen(DoorId.Cockpit))locked=!locked;
  if(id==9 && !locked && Vector3.Distance(u.EyePosition,cabin.cockpitLeaf.TransformPoint(new Vector3(-.55f,1.25f,0)))<2.8f)cabin.ServerToggle(DoorId.Cockpit,u);
 }

 static void DoorView(Transform view){
  if(!cabin||!cabin.cockpitLeaf)return;
  bool open=cabin.IsOpen(DoorId.Cockpit);
  if(NetworkServer.active && locked && Time.time>=inspectAt){
   inspectAt=Time.time+.5f;
   bool occupied=false;
   foreach(var c in NetworkServer.connections.Values)if(c.identity&&Inside(c.identity.GetComponent<PlayerNet>())){occupied=true;break;}
   if(open||!occupied)locked=false;
  }
  ShowDoorLight(cabin.cockpitLeaf,locked && !open);
  if(MenuUp||PlayerNet.Local.IsSeated)return;
  var leaf=cabin.cockpitLeaf;
  var col=leaf.GetComponent<BoxCollider>();
  RaycastHit hit;
  if(col && col.Raycast(new Ray(view.position,view.forward),out hit,2.4f)){
   Hint(leaf,locked?"Дверь заперта":open?"Закрыть дверь кабины":"Открыть дверь кабины");
   if(GameInput.InteractDown&&!locked)Request(9);
  }
 } static void Music(Transform view,bool accessible){
  if(!upper)return;
  if(!musicKey||musicKey.parent!=upper){
   musicKey=Node(upper,"ПИЗДЕЦ",new Vector3(.105f,-.015f,-.014f));
   Box(musicKey,Vector3.zero,new Vector3(.101f,.075f,.036f),new Color(.12f,.1f,.095f));
   Box(musicKey,new Vector3(0,0,-.038f),new Vector3(.097f,.05f,.027f),new Color(.88f,.045f,.017f));
   songText=Mark(musicKey,"ПИЗДЕЦ",.096f,.017f);songText.transform.localPosition=new Vector3(0,0,-.053f);
   speaker=musicKey.gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.spatialBlend=0;speaker.volume=.75f;speaker.priority=16;playing=0;
  }
  var hit=Aim(musicKey,view,-.053f);
  if(accessible&&!MenuUp&&DeckRules.MusicInReach(Vector3.Distance(view.position,musicKey.position))&&Mathf.Abs(hit.x)<.05f&&Mathf.Abs(hit.y)<.035f){Hint(musicKey,started>0?"Остановить музыку":"ПИЗДЕЦ • включить музыку");if(GameInput.InteractDown)Request(8);}
  if(started>0 && NetworkTime.time-started>=204.11 && NetworkServer.active)started=0;
  if(started!=playing && (started==0||Time.unscaledTime>=retryMusic)){
   speaker.Stop();playing=0;
   if(started>0){
    if(!song){
     byte[] bytes=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath,"..","CrewMusic.pcm"));
     var data=new float[bytes.Length/2];
     for(int i=0;i<data.Length;i++)data[i]=(short)(bytes[2*i]|bytes[2*i+1]<<8)/32768f;
     song=AudioClip.Create("smeshariki_01",data.Length,1,32000,false);
     if(!song.SetData(data,0)){UnityEngine.Object.Destroy(song);song=null;throw new System.Exception("PCM load failed");}
    }
    speaker.clip=song;
    speaker.time=Mathf.Clamp((float)(NetworkTime.time-started),0,song.length-.1f);
    speaker.Play();playing=started;Debug.Log("[CrewOps] Music started at "+speaker.time);
   }
  }
  songText.text=started>0?"СТОП":"ПИЗДЕЦ";
 }
 static void CabinView(Transform view,bool accessible){
  if(!cabinError)try{DoorView(view);}catch(System.Exception e){cabinError=true;Debug.LogWarning(e);}
  try{Music(view,accessible);}catch(System.Exception e){retryMusic=Time.unscaledTime+5;if(songText)songText.text="ОШИБКА";Debug.LogWarning("[CrewOps] Music "+e);}
 }
}


