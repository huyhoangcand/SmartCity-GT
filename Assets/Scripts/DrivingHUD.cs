using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class DrivingHUD : MonoBehaviour
{
    public Transform playerCar, trafficCars;
    public CityCamera cityCamera;
    public float maxDisplaySpeed = 120f;
    public float mapRange = 35f;
    Camera map;
    RenderTexture rt;
    CityCar car;
    bool visible = true, paused;
    Color accent = new Color(.25f,1f,.78f);
    Color panel = new Color(.025f,.045f,.065f,.82f);
    float nextRender;
    void Start() {
        if (!playerCar) { var p=GameObject.Find("PlayerCar"); if(p) playerCar=p.transform; }
        if (!trafficCars) { var p=GameObject.Find("TrafficCars"); if(p) trafficCars=p.transform; }
        if (!cityCamera) cityCamera=FindFirstObjectByType<CityCamera>();
        if (!playerCar) return;
        car=playerCar.GetComponent<CityCar>();
        rt=new RenderTexture(768,768,24); rt.filterMode=FilterMode.Bilinear; rt.Create();
        map=new GameObject("SmartCity MiniMap Camera").AddComponent<Camera>();
        map.enabled=false; map.orthographic=true; map.aspect=1f; map.targetTexture=rt;
        map.clearFlags=CameraClearFlags.SolidColor; map.backgroundColor=new Color(.19f,.23f,.26f,1f);
        map.nearClipPlane=.1f; map.farClipPlane=180f;
        var data=map.GetUniversalAdditionalCameraData(); data.renderPostProcessing=false; data.renderShadows=false;
    }
    void Update(){
        var k=Keyboard.current;
        if(k!=null){if(k.mKey.wasPressedThisFrame) visible=!visible;
            if(k.equalsKey.wasPressedThisFrame) mapRange=Mathf.Max(12,mapRange-8);
            if(k.minusKey.wasPressedThisFrame) mapRange=Mathf.Min(100,mapRange+8);}
        if(map && playerCar && visible && Time.unscaledTime>=nextRender){
            nextRender=Time.unscaledTime+.15f;
            map.transform.SetPositionAndRotation(playerCar.position+Vector3.up*100,Quaternion.Euler(90,0,0));
            map.orthographicSize=mapRange; map.aspect=1f; map.rect=new Rect(0,0,1,1); map.Render();
        }
    }
    void Fill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    void Label(Rect r,string s,int size,Color c){var st=new GUIStyle(GUI.skin.label);st.fontSize=size;st.fontStyle=FontStyle.Bold;st.alignment=TextAnchor.MiddleCenter;st.normal.textColor=c;GUI.Label(r,s,st);}
    bool Hold(Rect r,string s){return GUI.RepeatButton(r,s,ControlStyle());}
    GUIStyle controls;
    GUIStyle ControlStyle(){if(controls==null){controls=new GUIStyle(GUI.skin.button);controls.fontSize=20;controls.fontStyle=FontStyle.Bold;controls.normal.textColor=Color.white; controls.alignment=TextAnchor.MiddleCenter;controls.hover.textColor=accent;controls.active.textColor=accent;}return controls;}
    Texture2D dial;
    float shownSpeed;
    void DrawGauge(Vector2 center, float speed){
        if(!dial) dial=Resources.Load<Texture2D>("SmartCityDial");
        if(Event.current.type==EventType.Repaint) shownSpeed=Mathf.Lerp(shownSpeed,speed,1-Mathf.Exp(-12*Time.unscaledDeltaTime));
        if(dial) GUI.DrawTexture(new Rect(center.x-128,center.y-128,256,256),dial);
        for(int i=0;i<=8;i++){
            float a=(135+i*33.75f)*Mathf.Deg2Rad;
            Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*82;
            Label(new Rect(p.x-17,p.y-10,34,20),(i*10).ToString(),17,Color.white);
        }
        float angle=135+270*Mathf.Clamp01(shownSpeed/80f);
        Matrix4x4 m=GUI.matrix;
        Vector2 tip=center+new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad))*96;
        for(int j=0;j<=96;j++){Vector2 pt=Vector2.Lerp(center,tip,j/96f); Fill(new Rect(pt.x-1.8f,pt.y-1.8f,3.6f,3.6f),new Color(1f,.36f,.25f));}
        GUI.matrix=m;
        Fill(new Rect(center.x-5,center.y-5,10,10),accent);
        Label(new Rect(center.x-30,center.y-56,60,28),car?car.Gear:"N",20,accent);
        Label(new Rect(center.x-65,center.y+18,130,50),Mathf.RoundToInt(speed).ToString("00"),42,Color.white);
        Label(new Rect(center.x-45,center.y+64,90,20),"KM/H",14,accent);
        Label(new Rect(center.x-100,center.y+108,200,18),"CITY MODE  /  60 MAX",12,accent);
    }
    void OnGUI(){
        if(!playerCar || FreeDriveMenu.IsOpen)return;
        var old=GUI.matrix; float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        float w=Screen.width/scale, h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        Fill(new Rect(20,18,220,42),panel); Label(new Rect(20,18,220,42),"SMART CITY GT",20,accent);
        for(int i=0;i<6;i++) if(GUI.Button(new Rect(w/2-300+i*100,18,94,44),"CAM "+(i+1),ControlStyle()) && cityCamera) cityCamera.cameraMode=i;
        if(GUI.Button(new Rect(w-140,18,120,42),paused?"RESUME":"PAUSE",ControlStyle())){var menu=FindFirstObjectByType<FreeDriveMenu>();if(menu)menu.ShowMenu();else{paused=!paused;Time.timeScale=paused?0:1;}}
        if(visible && rt){
            Rect r=new Rect(28,108,248,248); Fill(new Rect(20,72,264,326),panel);
            Label(new Rect(28,76,248,28),"NAVIGATION   /   N",19,accent);
            GUI.DrawTexture(r,rt,ScaleMode.StretchToFill,false);
            if(trafficCars) foreach(Transform t in trafficCars){var agent=t.GetComponent<UnityEngine.AI.NavMeshAgent>(); if(!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh)continue; Vector3 d=map.WorldToViewportPoint(t.position); if(d.x<.02f||d.x>.98f||d.y<.02f||d.y>.98f)continue; Fill(new Rect(r.x+d.x*r.width-3,r.y+(1-d.y)*r.height-3,6,6),new Color(1,.65f,.2f));}
            // Rotate the icon mathematically in GUI coordinates, not GUI.matrix.
            Vector2 c=r.center;
            float yaw=playerCar.eulerAngles.y*Mathf.Deg2Rad;
            Vector2 f=new Vector2(Mathf.Sin(yaw),-Mathf.Cos(yaw));
            Vector2 side=new Vector2(-f.y,f.x);
            for(int j=0;j<18;j++) {
                float t=j/17f;
                Vector2 pt=c+f*(12-22*t);
                float half=8*t;
                for(float q=-half;q<=half;q+=1.5f){Vector2 px=pt+side*q;Fill(new Rect(px.x-1,px.y-1,2,2),accent);}
            }
            if(GUI.Button(new Rect(28,362,62,28),"-",ControlStyle()))mapRange=Mathf.Min(100,mapRange+8);
            Label(new Rect(90,362,124,28),Mathf.RoundToInt(mapRange*2)+" m",17,Color.white);
            if(GUI.Button(new Rect(214,362,62,28),"+",ControlStyle()))mapRange=Mathf.Max(12,mapRange-8);
        }
        if(GUI.Button(new Rect(20,visible?404:72,264,34),visible?"HIDE MAP [M]":"SHOW MAP [M]",ControlStyle()))visible=!visible;
        DrawGauge(new Vector2(w-158,h-155),car?car.SpeedKmh:0f);
        float y=h-142;
        Fill(new Rect(20,y-30,278,152),panel); Label(new Rect(20,y-30,278,30),"STEERING  /  A D",18,accent);
        bool l=Hold(new Rect(30,y+8,124,92),"< LEFT"), rr=Hold(new Rect(164,y+8,124,92),"RIGHT >");
        float x=w/2-150;
        Fill(new Rect(x,y-30,300,152),panel); Label(new Rect(x,y-30,300,30),"PEDALS  /  W S SPACE",18,accent);
        bool rev=Hold(new Rect(x+10,y+8,86,92),"REV"), brake=Hold(new Rect(x+106,y+8,86,92),"BRAKE"), gas=Hold(new Rect(x+202,y+8,88,92),"GAS");
        if(car){car.TouchSteer=(rr?1:0)-(l?1:0);car.TouchThrottle=(gas?1:0)-(rev?1:0);car.TouchBrake=brake;}
        var fx=car?car.GetComponent<CityVehicleEffects>():null;
        if(fx){
            Label(new Rect(w-270,h-310,240,26),"RPM "+Mathf.RoundToInt(fx.RPM)+"  /  "+(car.Gear=="D"?"D"+fx.DriveGear:car.Gear),19,accent);
            Fill(new Rect(w-260,h-280,220,8),panel);Fill(new Rect(w-260,h-280,220*Mathf.Clamp01(fx.RPM/4200f),8),accent);
            if(GUI.Button(new Rect(w/2-210,h-290,100,40),"LEFT [Q]",ControlStyle()))fx.ToggleSignal(1);
            if(GUI.Button(new Rect(w/2-100,h-290,100,40),"RIGHT [E]",ControlStyle()))fx.ToggleSignal(2);
            if(GUI.Button(new Rect(w/2+10,h-290,100,40),"HAZARD",ControlStyle()))fx.ToggleSignal(3);
            if(GUI.Button(new Rect(w/2+120,h-290,100,40),"LIGHT [L]",ControlStyle()))fx.headlights=!fx.headlights;
        }
        DrawWheel(new Vector2(158,h-220),car?car.TouchSteer:0);
        GUI.matrix=old;
    }
    float wheelAngle;
    void DrawWheel(Vector2 c,float steer){
        var k=Keyboard.current;if(k!=null){if(k.aKey.isPressed||k.leftArrowKey.isPressed)steer=-1;if(k.dKey.isPressed||k.rightArrowKey.isPressed)steer=1;}
        if(Event.current.type==EventType.Repaint)wheelAngle=Mathf.Lerp(wheelAngle,steer*100,Time.unscaledDeltaTime*9);
        for(int i=0;i<120;i++){float a=i*Mathf.PI*2/120;Vector2 q=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*42;Fill(new Rect(q.x-3,q.y-3,6,6),accent);}
        for(int j=0;j<3;j++){float a=(wheelAngle+j*120+30)*Mathf.Deg2Rad;for(int i=0;i<40;i++){Vector2 q=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*i;Fill(new Rect(q.x-2,q.y-2,4,4),accent);}}
    }
    void OnDisable(){if(paused)Time.timeScale=1;if(car){car.TouchThrottle=0;car.TouchSteer=0;car.TouchBrake=false;}}
    void OnDestroy(){if(map)Destroy(map.gameObject);if(rt){rt.Release();Destroy(rt);}}
}
