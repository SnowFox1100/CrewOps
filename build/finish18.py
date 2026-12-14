exec(open('build/edits17.py').read().split('for f in')[0])
edit('DeckRules.cs',(' public const float NoseRadius=.38f;', ''' public const float NoseRadius=.38f;
 public static float WheelY(float oldY,float axle,float radius){
  return axle-radius+(oldY-axle+radius)*(NoseRadius/radius);
 }
 public static bool MusicInReach(float distance){return distance>=0 && distance<=MusicReach;}'''))
edit('Air12.cs',('p.y=hubY-(r-DeckRules.NoseRadius)+(p.y-hubY)*ratio;', 'p.y=DeckRules.WheelY(p.y,hubY,r);'))
for name,eye in [('Cabin.cs','view.position'),('CrewNet.cs','user.EyePosition')]:
 check='Vector3.Distance('+eye+',musicKey.position)'
 edit(name,(check+'<=DeckRules.MusicReach','DeckRules.MusicInReach('+check+')'))
edit('DeckTests.cs',('  Check(DeckRules.Extension(0)==1);','''  foreach(float roll in new[]{-180f,-30f,15.1f,45f,179f}){
   Check(!DeckRules.LevelView(true,true,roll));
   Check(!DeckRules.LevelView(false,false,roll));
   Check(DeckRules.LevelView(false,true,roll));
  }
  Check(!DeckRules.LevelView(false,true,15));
  Check(DeckRules.MusicInReach(2.6f)&&!DeckRules.MusicInReach(2.7f)&&!DeckRules.MusicInReach(20));
  float bottom=DeckRules.WheelY(-1.99f,-1.49f,.5f);
  Check(Math.Abs(bottom+1.99f)<.0001f);
  Check(Math.Abs(DeckRules.WheelY(-.99f,-1.49f,.5f)-bottom-.76f)<.0001f);
  float run=(3.29f-1.10f)*DeckRules.StairScale;
  Check(Math.Atan2(2.44f,run)*180/Math.PI<40);
  for(int j=0;j<=100;j++){
   float t=j/100f;
   Check(Math.Abs(DeckRules.StairsY(t)+DeckRules.Lift-DeckRules.StairScale*1.8f*t)<.0001f);
  }
  Check(DeckRules.Extension(0)==1);'''),('Bank, ramps, lights, cockpit access, hose ownership and trim sync OK','Seated view, bank, wheel, stairs, music reach, lights, cockpit access, hose and trim OK'))
edit('Revision17.cs',('  Box(ports,new Vector3(0,-.045f,.21f),new Vector3(1.11f,.39f,.39f),metal);','  Box(ports,new Vector3(0,-.045f,.226f),new Vector3(1.11f,.39f,.40f),metal);'))
edit('Deck10.cs',('''   if(accessible && apTarget && interactor && object.ReferenceEquals(interactor.Target,apTarget))
    Hint(auto16.root,aircraft.ApEngaged?"Выключить автопилот":"Включить автопилот");''','''   if(accessible && apTarget){
    var aim=apTarget.GetComponent<BoxCollider>();
    RaycastHit apHit;
    bool targeted=interactor && object.ReferenceEquals(interactor.Target,apTarget);
    if(targeted || (aim && aim.Raycast(new Ray(view.position,view.forward),out apHit,apTarget.range)))
     Hint(auto16.root,aircraft.ApEngaged?"Выключить автопилот":"Включить автопилот");
   }'''))
