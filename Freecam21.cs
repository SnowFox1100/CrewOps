using UnityEngine;
using UnityEngine.InputSystem;
using Mayday;

public static partial class CrewOps {
 static bool freecam,cameraQueued,cameraLocked;
 static float flySpeed=4f,flyYaw,flyPitch;
 static Vector3 flyPosition;
 static Quaternion flyRotation;
 static Camera flyCamera;
 static PlayerNet flyPlayer;
 public static bool CameraBlocksInput(bool blocked){
  return blocked || (freecam && !cameraLocked && PhotoMode.Active && flyPlayer && flyCamera);
 }
 static void EndFreecam(){
  cameraQueued=cameraLocked=false;
  bool restore=freecam;
  freecam=false;
  flyCamera=null;flyPlayer=null;
  if(restore && PhotoMode.Active)PhotoMode.Cam("off");
 }
 static void ToggleFreecam(){
  if(freecam||cameraQueued){EndFreecam();return;}
  if(PlayerNet.Local && !PhotoMode.Active)cameraQueued=true;
 }
 static void BeginFreecam(Camera cam){
  cameraQueued=false;
  if(PhotoMode.Active)return;
  flyCamera=cam;flyPlayer=PlayerNet.Local;
  flyPosition=cam.transform.position;
  var angles=cam.transform.eulerAngles;
  flyYaw=angles.y;flyPitch=Mathf.Clamp(Mathf.DeltaAngle(0,angles.x),-89.5f,89.5f);
  flyRotation=Quaternion.Euler(flyPitch,flyYaw,0);
  // Let the game save the current camera and lens once. ApplyFreecam supplies
  // subsequent poses in LateUpdate without moving the player or doing casts.
  Vector3 target=flyPosition+flyRotation*Vector3.forward;
  PhotoMode.Cam(string.Format(System.Globalization.CultureInfo.InvariantCulture,
   "{0} {1} {2} {3} {4} {5} {6}",flyPosition.x,flyPosition.y,flyPosition.z,
   target.x,target.y,target.z,cam.fieldOfView));
  freecam=PhotoMode.Active;
  if(freecam)ApplyFreecam(cam);
 }
 public static void ApplyFreecam(Camera cam){
  if(!freecam)return;
  if(!flyPlayer || flyPlayer!=PlayerNet.Local || !flyCamera || flyCamera!=cam){
   EndFreecam();return;
  }
  cam.transform.SetPositionAndRotation(flyPosition,flyRotation);
  cam.nearClipPlane=.025f;
 }
 static int Axis21(Key positive,Key negative){
  var k=Keyboard.current;
  return (k[positive].isPressed?1:0)-(k[negative].isPressed?1:0);
 }
 static void UpdateFreecam(){
  var k=Keyboard.current;
  var local=PlayerNet.Local;
  if(!local || local.IsDead || (freecam && (!PhotoMode.Active || local!=flyPlayer))){
   if(freecam||cameraQueued)EndFreecam();
   return;
  }
  if(k!=null && k.f9Key.wasPressedThisFrame && (freecam||cameraQueued||!UIState.BlocksGameplay))ToggleFreecam();
  if(MenuUp || UIState.BlocksGameplay || !Application.isFocused)return;
  if(cameraQueued && Camera.main)BeginFreecam(Camera.main);
  if(!freecam || k==null)return;
  if(!InPilotSeat())cameraLocked=false;
  else if(k.f11Key.wasPressedThisFrame){
   cameraLocked=!cameraLocked;
   if(cameraLocked)hideKeys=false;
  }
  if(cameraLocked)return;
  var mouse=Mouse.current;
  if(mouse!=null){
   Vector2 delta=mouse.delta.ReadValue();
   flyYaw+=delta.x*.11f;
   flyPitch=Mathf.Clamp(flyPitch-delta.y*.11f,-89.5f,89.5f);
   flySpeed=DeckRules.CameraSpeed(flySpeed,mouse.scroll.ReadValue().y);
  }
  flyRotation=Quaternion.Euler(flyPitch,flyYaw,0);
  Vector3 direction=flyRotation*new Vector3(Axis21(Key.D,Key.A),0,Axis21(Key.W,Key.S))
                    +Vector3.up*Axis21(Key.E,Key.Q);
  flyPosition+=direction.normalized*(flySpeed*Mathf.Min(Time.unscaledDeltaTime,.1f));
 }
}
