using UnityEngine;
using UnityEngine.InputSystem;

public class CityVehicleEffects : MonoBehaviour
{
    public AudioClip engineClip, hornClip;
    public float headlightRange = 18f;
    public Vector3 frontLedOffset = Vector3.zero, rearLedOffset = Vector3.zero;
    public float ledWidth = .13f;
    public bool headlights = true;
    CityCar car;
    Light[] front = new Light[2];
    AudioSource engine, horn;
    public int signal;
    Light[,] indicators = new Light[2,2];
    AudioClip generated, tireClip, startClip, shiftClip, tickClip, impactClip;
    AudioSource tires, fx;
    int lastGear = 1;
    bool lastBlink, started;
    float lastImpact;
    Vector3 lastForward;
    AudioClip MakeSound(string name, float seconds, int kind) {
        const int rate=44100; float[] data=new float[Mathf.RoundToInt(rate*seconds)];
        var random=new System.Random(42+kind); float low=0;
        for(int i=0;i<data.Length;i++) {
            float t=i/(float)rate, n=(float)(random.NextDouble()*2-1); low=.94f*low+.06f*n;
            float env=Mathf.Clamp01(t/.015f)*Mathf.Clamp01((seconds-t)/.04f);
            float a=0;
            if(kind==0) { float phase=2*Mathf.PI*40*t; a=.30f*Mathf.Sin(phase)+.18f*Mathf.Sin(phase*2)+.10f*Mathf.Sin(phase*3)+.06f*Mathf.Sin(phase*5)+.12f*low; }
            if(kind==1) a=.20f*(n-low)+.10f*Mathf.Sin(2*Mathf.PI*720*t);
            if(kind==2) a=env*(.25f*Mathf.Sin(2*Mathf.PI*(35*t+55*t*t))+.35f*low);
            if(kind==3) a=env*Mathf.Exp(-12*t)*(.45f*low+.15f*n);
            if(kind==4) a=env*Mathf.Exp(-45*t)*(.35f*n+.20f*Mathf.Sin(2*Mathf.PI*1200*t));
            if(kind==5) a=env*Mathf.Exp(-9*t)*(.65f*low+.25f*n);
            data[i]=Mathf.Clamp(a,-.9f,.9f);
        }
        var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
    void OnCollisionEnter(Collision c) { if(fx && impactClip && Time.timeScale>0 && c.relativeVelocity.magnitude>2 && Time.time-lastImpact>.3f){lastImpact=Time.time;fx.PlayOneShot(impactClip,Mathf.Clamp01(c.relativeVelocity.magnitude/12f));} }
    public float RPM {get; private set;} = 850;
    public int DriveGear {get; private set;} = 1;
    public void ToggleSignal(int value){signal=signal==value?0:value;}
    float previousSpeed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() {
        foreach (CityCar c in Object.FindObjectsByType<CityCar>(FindObjectsSortMode.None))
            if (!c.GetComponent<CityVehicleEffects>()) c.gameObject.AddComponent<CityVehicleEffects>();
    }
    Light Lamp(string label, Vector3 pos, Color color, bool spot, float range, float intensity) {
        GameObject g = new GameObject(label); g.transform.SetParent(transform, false); g.transform.localPosition = pos;
        Light l = g.AddComponent<Light>(); l.type = spot ? LightType.Spot : LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        if (spot) { l.spotAngle = 35; l.innerSpotAngle = 20; g.transform.localRotation = Quaternion.Euler(9,0,0); }
        return l;
    }
    void Start() {
        car = GetComponent<CityCar>(); if (!car) { enabled = false; return; }
        Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool found = false;
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>()) {
            Bounds w = r.bounds;
            for(int i=0;i<8;i++) { Vector3 p = transform.InverseTransformPoint(w.center + Vector3.Scale(w.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))); if(!found){b=new Bounds(p,Vector3.zero);found=true;} else b.Encapsulate(p); }
        }
        if(!found) b = new Bounds(Vector3.up*.5f,new Vector3(2,1,4));
        for(int i=0;i<2;i++) {
            float x=b.center.x+(i==0?-1:1)*b.extents.x*.57f, y=b.min.y+b.size.y*.46f;
            Vector3 f=new Vector3(x,y,b.max.z+.012f), r=new Vector3(x,y,b.min.z-.012f);
            f += frontLedOffset; r += rearLedOffset;
            Color ice = new Color(.72f,.88f,1f);
            front[i]=Lamp("GT Headlight",f,ice,true,Mathf.Min(headlightRange,18f),0.65f);
            indicators[i,0]=Lamp("Front indicator",f,new Color(1,.4f,.02f),false,1.5f,1.5f);
            indicators[i,1]=Lamp("Rear indicator",r,new Color(1,.4f,.02f),false,1.5f,1.5f);
        }
        engine=gameObject.AddComponent<AudioSource>(); engine.loop=true; engine.playOnAwake=false; engine.spatialBlend=.5f;
        horn=gameObject.AddComponent<AudioSource>(); horn.playOnAwake=false; horn.spatialBlend=.5f;
        tires=gameObject.AddComponent<AudioSource>(); tires.loop=true; tires.playOnAwake=false; tires.spatialBlend=.3f;
        fx=gameObject.AddComponent<AudioSource>(); fx.playOnAwake=false; fx.spatialBlend=.15f;
        tireClip=MakeSound("Tire friction",1,1); tires.clip=tireClip; tires.volume=0;
        startClip=MakeSound("Ignition",.8f,2); shiftClip=MakeSound("Gear shift",.18f,3); tickClip=MakeSound("Indicator",.10f,4); impactClip=MakeSound("Impact",.45f,5);
        lastForward=transform.forward;
    }
    void OnDestroy(){if(generated)Destroy(generated);if(engine)Destroy(engine);if(horn)Destroy(horn);if(tires)Destroy(tires);if(fx)Destroy(fx);foreach(var c in new[]{tireClip,startClip,shiftClip,tickClip,impactClip})if(c)Destroy(c);}
    void Update() {
        if(!car)return;
        if(Time.timeScale==0 || FreeDriveMenu.IsOpen){if(engine.isPlaying)engine.Pause();if(tires)tires.Pause();if(fx)fx.Stop();return;}
        Keyboard k=Keyboard.current;
        if(k!=null){if(k.lKey.wasPressedThisFrame) headlights=!headlights; if(k.qKey.wasPressedThisFrame)signal=signal==1?0:1; if(k.eKey.wasPressedThisFrame)signal=signal==2?0:2; if(k.xKey.wasPressedThisFrame)signal=signal==3?0:3; if(k.bKey.wasPressedThisFrame && hornClip)horn.PlayOneShot(hornClip);}
        float speed=car.SpeedKmh;
        bool braking=car.TouchBrake || (k!=null && k.spaceKey.isPressed) || previousSpeed-speed>8f*Time.deltaTime;
        bool blink=Mathf.Repeat(Time.time,1f)<.5f;
        for(int i=0;i<2;i++){front[i].enabled=headlights; for(int j=0;j<2;j++)indicators[i,j].enabled=blink&&(signal==3||signal==i+1);}
        DriveGear=Mathf.Clamp(1+Mathf.FloorToInt(speed/16f),1,4);
        float targetRPM=850+Mathf.Repeat(speed,16f)*180;
        RPM=Mathf.Lerp(RPM,targetRPM,Time.deltaTime*5);
        if(!engineClip){if(!generated)generated=MakeSound("Sport engine",2,0);engineClip=generated;}
        if(!started){started=true;fx.PlayOneShot(startClip,.8f);}
        float accel=(speed-previousSpeed)/Mathf.Max(.001f,Time.deltaTime);
        float turn=Vector3.Angle(lastForward,transform.forward)/Mathf.Max(.001f,Time.deltaTime);
        lastForward=transform.forward;
        if(engine.clip!=engineClip)engine.clip=engineClip;
        if(!engine.isPlaying)engine.Play();
        engine.pitch=Mathf.Lerp(.65f,2.1f,Mathf.Clamp01((RPM-850)/3000f));
        engine.volume=Mathf.Lerp(engine.volume,.17f+.18f*Mathf.Clamp01(speed/60f)+.15f*Mathf.Clamp01(accel/12f),Time.deltaTime*5);
        if(!tires.isPlaying)tires.Play();
        float friction=Mathf.Clamp01(speed/35f)*Mathf.Max(braking?.65f:0,Mathf.Clamp01(turn/100f));
        tires.volume=Mathf.Lerp(tires.volume,friction*.35f,Time.deltaTime*8);
        if(lastGear!=DriveGear){fx.PlayOneShot(shiftClip,.5f);lastGear=DriveGear;}
        if(signal!=0 && blink!=lastBlink)fx.PlayOneShot(tickClip,.45f);
        lastBlink=blink;
        previousSpeed=speed;
    }
}
