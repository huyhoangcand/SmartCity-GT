using UnityEngine;
[DefaultExecutionOrder(9000)]
public class CityBoundary : MonoBehaviour {
    Rigidbody body;
    Bounds limits;
    Renderer[] roads;
    Vector3 last;
    bool ready;
    public float edgeMargin = 0.5f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){var p=GameObject.Find("PlayerCar");if(p && !p.GetComponent<CityBoundary>())p.AddComponent<CityBoundary>();}
    void Start(){
        body=GetComponent<Rigidbody>();
        var city=GameObject.Find("PQ_Remake_AKIHABARA"); if(!city)return;
        var list=new System.Collections.Generic.List<Renderer>();
        foreach(var r in city.GetComponentsInChildren<Renderer>()){
            string n=r.name.ToLowerInvariant();
            if(n.Contains("roadcityhighway")||n.Contains("roadslick")||n.Contains("roadstrip")||n=="pq_road"||n.Contains("sidewalk")||n=="pq_ground")list.Add(r);
        }
        roads=list.ToArray(); if(roads.Length==0){Debug.LogWarning("CityBoundary: no road renderers found");return;}
        limits=roads[0].bounds;foreach(var r in roads)limits.Encapsulate(r.bounds);
        last=transform.position;ready=Inside(last);
        if(!ready)Debug.LogWarning("CityBoundary: initial car outside road bounds");
    }
    bool Inside(Vector3 p){return p.x>=limits.min.x+edgeMargin && p.x<=limits.max.x-edgeMargin && p.z>=limits.min.z+edgeMargin && p.z<=limits.max.z-edgeMargin;}
    void FixedUpdate(){if(roads==null||roads.Length==0||!body)return;
        Vector3 p=body.position;
        if(Inside(p)){last=p;ready=true;}else if(ready){body.position=last;body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;return;}
        if(ready&&!Inside(p+body.linearVelocity*Time.fixedDeltaTime)){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
    }
}
