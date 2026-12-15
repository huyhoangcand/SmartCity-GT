using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class FreeDriveMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    CityCar car; Transform traffic; DrivingHUD hud;
    Vector3 spawn; Quaternion rotation;
    readonly List<Transform> choices = new List<Transform>();
    readonly List<GameObject> visuals = new List<GameObject>();
    int page, selected; bool started; float volume;
    Vector2 scroll; GUIStyle title, button, label;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() {
        if (SceneManager.GetActiveScene().name != "SmartCity") return;
        if (!FindFirstObjectByType<FreeDriveMenu>()) new GameObject("Free Drive Menu").AddComponent<FreeDriveMenu>();
    }
    void Start() {
        car=FindFirstObjectByType<CityCar>(); if(!car) { Destroy(gameObject); return; }
        hud=FindFirstObjectByType<DrivingHUD>();
        spawn=car.transform.position; rotation=car.transform.rotation;
        var t=GameObject.Find("TrafficCars"); if(t) traffic=t.transform;
        choices.Add(car.transform); if(traffic) foreach(Transform c in traffic) choices.Add(c);
        volume=PlayerPrefs.GetFloat("FreeDriveVolume",1f); AudioListener.volume=volume;
        Open();
    }
    public void ShowMenu(){Open();}
    void Open(){ IsOpen=true; page=0; Time.timeScale=0; car.TouchThrottle=0;car.TouchSteer=0;car.TouchBrake=false; }
    void Play(){ started=true; IsOpen=false; Time.timeScale=1; }
    void Update(){var k=Keyboard.current; if(k!=null && k.escapeKey.wasPressedThisFrame){if(IsOpen && page!=0)page=0;else if(IsOpen && started)Play();else if(!IsOpen)Open();}}
    void ResetCar(){var rb=car.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.position=spawn;rb.rotation=rotation;}else car.transform.SetPositionAndRotation(spawn,rotation);Physics.SyncTransforms();}
    // Copy render geometry only; never clone AI, colliders or scripts.
    void SelectCar(int index){
        if(index==selected || !car || !choices[index])return;
        foreach(var g in visuals) if(g){g.SetActive(false);Destroy(g);} visuals.Clear();
        foreach(var r in car.GetComponentsInChildren<MeshRenderer>(true))r.enabled=true;
        if(index!=0){
            var source=choices[index]; var renderers=source.GetComponentsInChildren<MeshRenderer>(true);
            var root=new GameObject("Garage visual");root.transform.SetParent(car.transform,false);visuals.Add(root);
            Bounds b=default;bool first=true;
            foreach(var r in renderers){var mf=r.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
                var g=new GameObject(r.name);g.transform.SetParent(root.transform,false);
                g.transform.localPosition=source.InverseTransformPoint(r.transform.position);
                g.transform.localRotation=Quaternion.Inverse(source.rotation)*r.transform.rotation;
                var s=r.transform.lossyScale;var p=source.lossyScale;g.transform.localScale=new Vector3(s.x/Mathf.Max(.0001f,Mathf.Abs(p.x)),s.y/Mathf.Max(.0001f,Mathf.Abs(p.y)),s.z/Mathf.Max(.0001f,Mathf.Abs(p.z)));
                g.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;g.AddComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;
                var bounds=g.GetComponent<MeshRenderer>().bounds;if(first){b=bounds;first=false;}else b.Encapsulate(bounds);
            }
            if(first){root.SetActive(false);Destroy(root);visuals.Clear();selected=0;return;}
            Bounds original=default;bool has=false;
            foreach(var r in car.GetComponentsInChildren<MeshRenderer>(true)){if(r.transform.IsChildOf(root.transform))continue;if(!has){original=r.bounds;has=true;}else original.Encapsulate(r.bounds);r.enabled=false;}
            if(has){float ratio=Mathf.Max(original.size.x,original.size.z)/Mathf.Max(.01f,Mathf.Max(b.size.x,b.size.z));root.transform.localScale*=ratio;
                Bounds nb=default;bool f=true;foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){if(f){nb=r.bounds;f=false;}else nb.Encapsulate(r.bounds);}root.transform.position+=new Vector3(original.center.x-nb.center.x,original.min.y-nb.min.y,original.center.z-nb.center.z);}
        }
        selected=index;
        // Keep the existing player body and light positions to avoid breaking driving.
    }
    void Fill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    void OnGUI(){
        if(!IsOpen||!car)return;
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=42,fontStyle=FontStyle.Bold};title.normal.textColor=Color.white;button=new GUIStyle(GUI.skin.button){fontSize=23,fontStyle=FontStyle.Bold};label=new GUIStyle(GUI.skin.label){fontSize=20};label.normal.textColor=Color.white;}
        var old=GUI.matrix;int depth=GUI.depth;GUI.depth=-100;float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));float w=Screen.width/s,h=Screen.height/s;
        Fill(new Rect(0,0,w,h),new Color(.015f,.035f,.065f,.78f));Fill(new Rect(35,35,490,h-70),new Color(.025f,.07f,.12f,.96f));Fill(new Rect(35,35,5,h-70),new Color(0,.8f,1));
        GUI.Label(new Rect(65,65,460,65),"SMART CITY GT",title);GUI.Label(new Rect(68,130,440,40),"FREE DRIVE  /  AKIHABARA",label);
        GUILayout.BeginArea(new Rect(65,195,430,h-245));
        if(page==0){if(GUILayout.Button(started?"CONTINUE":"PLAY",button,GUILayout.Height(65)))Play();if(GUILayout.Button("GARAGE",button,GUILayout.Height(65)))page=1;if(GUILayout.Button("SETTINGS",button,GUILayout.Height(65)))page=2;if(GUILayout.Button("RESET CAR",button,GUILayout.Height(65))){ResetCar();Play();}if(GUILayout.Button("EXIT",button,GUILayout.Height(65)))Application.Quit();}
        else if(page==1){GUILayout.Label("SELECT VEHICLE  /  "+choices.Count,label);scroll=GUILayout.BeginScrollView(scroll,GUILayout.Height(Mathf.Max(100,h-365)));for(int i=0;i<choices.Count;i++)if(choices[i]&&GUILayout.Button((i==selected?"[SELECTED] ":"")+choices[i].name,button,GUILayout.Height(44)))SelectCar(i);GUILayout.EndScrollView();if(GUILayout.Button("BACK",button,GUILayout.Height(48)))page=0;}
        else {GUILayout.Label("MASTER VOLUME  "+Mathf.RoundToInt(volume*100)+"%",label);float v=GUILayout.HorizontalSlider(volume,0,1);if(v!=volume){volume=v;AudioListener.volume=v;PlayerPrefs.SetFloat("FreeDriveVolume",v);}GUILayout.Label("GRAPHICS QUALITY",label);for(int i=0;i<QualitySettings.names.Length;i++)if(GUILayout.Button((QualitySettings.GetQualityLevel()==i?"[ACTIVE] ":"")+QualitySettings.names[i],button,GUILayout.Height(40)))QualitySettings.SetQualityLevel(i,true);if(GUILayout.Button("BACK",button,GUILayout.Height(48))){PlayerPrefs.Save();page=0;}}
        GUILayout.EndArea();GUI.matrix=old;GUI.depth=depth;
    }
    void OnDestroy(){if(IsOpen){IsOpen=false;Time.timeScale=1;}}
}
