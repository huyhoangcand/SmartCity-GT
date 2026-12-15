using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public class SmartCityVisuals : MonoBehaviour {
 Light sun; int mode; System.Collections.Generic.List<Light> lamps=new System.Collections.Generic.List<Light>();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){if(SceneManager.GetActiveScene().name=="SmartCity"&&!FindFirstObjectByType<SmartCityVisuals>())new GameObject("City Time").AddComponent<SmartCityVisuals>();}
 void Start(){foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))if(l.type==LightType.Directional){sun=l;break;}
 foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)){string n=t.name.ToLowerInvariant();if(!(n.Contains("streetlight")||n.Contains("street_light")||n.Contains("street lamp")||n.Contains("streetlamp")))continue;if(lamps.Count>=32)break;var r=t.GetComponentInChildren<Renderer>();if(!r)continue;var g=new GameObject("Sim street light");g.transform.SetParent(transform);g.transform.position=r.bounds.center+Vector3.up*r.bounds.extents.y;var l=g.AddComponent<Light>();l.type=LightType.Point;l.range=12;l.intensity=2;l.color=new Color(1,.78f,.48f);l.shadows=LightShadows.None;lamps.Add(l);}Apply();}
 void Apply(){if(sun){sun.intensity=mode==0?1.35f:mode==1?.65f:.12f;sun.color=mode==0?Color.white:mode==1?new Color(1,.65f,.35f):new Color(.45f,.58f,1);sun.transform.rotation=Quaternion.Euler(mode==0?50:mode==1?12:25,-35,0);}RenderSettings.ambientIntensity=mode==2?.35f:1;foreach(var l in lamps)if(l)l.enabled=mode!=0;}
 void Update(){if(FreeDriveMenu.IsOpen)return;if(Keyboard.current!=null&&Keyboard.current.f6Key.wasPressedThisFrame){mode=(mode+1)%3;Apply();}}
 void OnGUI(){if(FreeDriveMenu.IsOpen)return;var old=GUI.matrix;float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));float w=Screen.width/s;if(GUI.Button(new Rect(w-170,72,150,36),(mode==0?"DAY":mode==1?"SUNSET":"NIGHT")+" [F6]")){mode=(mode+1)%3;Apply();}GUI.matrix=old;}
}