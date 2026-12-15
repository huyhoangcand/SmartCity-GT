using UnityEngine;
using UnityEngine.AI;

public static class CityCollisionSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Setup; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Setup; }
    static void Setup(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name != "SmartCity") return;
        var player = GameObject.Find("PlayerCar");
        var traffic = GameObject.Find("TrafficCars");
        int count = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!mf.sharedMesh || !mf.GetComponent<MeshRenderer>() || !mf.GetComponent<MeshRenderer>().enabled) continue;
            if ((player && mf.transform.IsChildOf(player.transform)) || (traffic && mf.transform.IsChildOf(traffic.transform))) continue;
            if (mf.GetComponentInParent<Rigidbody>() || mf.GetComponentInParent<NavMeshAgent>()) continue;
            var b = mf.GetComponent<MeshRenderer>().bounds;
            if (b.size.y < 0.15f || b.size.x + b.size.z < 0.3f) continue;
            bool solid = false;
            foreach (var col in mf.GetComponents<Collider>()) if (col.enabled && !col.isTrigger) solid = true;
            if (solid) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; count++;
        }
        Physics.SyncTransforms();
        Debug.Log("SmartCity: added static colliders: " + count);
    }
    static bool HasName(Transform t, string value)
    {
        for (; t != null; t = t.parent)
            if (t.name.ToLowerInvariant().Contains(value)) return true;
        return false;
    }
    public static bool IsBuilding(Collider col)
    {
        if (!col || col.isTrigger) return false;
        Transform t = col.transform;
        if (!HasName(t, "pq_remake_akihabara")) return false;
        foreach (string n in new[] { "road", "sidewalk", "ground", "curb", "kerb", "pavement", "water", "train", "prop", "facili" })
            if (HasName(t, n)) return false;
        if (col.bounds.size.y < 0.8f) return false;
        return HasName(t, "block_") || HasName(t, "building") || HasName(t, "wall");
    }
    public static void ConfigurePlayer(GameObject player)
    {
        foreach (var own in player.GetComponentsInChildren<Collider>())
            foreach (var other in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (other.transform.IsChildOf(player.transform)) continue;
                if (!other.enabled || other.isTrigger) continue;
                Physics.IgnoreCollision(own, other, !IsBuilding(other));
            }
    }
    public static BoxCollider Body(GameObject car)
    {
        var box = car.GetComponent<BoxCollider>();
        if (!box) box = car.AddComponent<BoxCollider>();
        bool first = true; Bounds bounds = default;
        foreach (var r in car.GetComponentsInChildren<MeshRenderer>(true))
        {
            var b = r.bounds;
            for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
            {
                var p = car.transform.InverseTransformPoint(b.center + Vector3.Scale(b.extents,new Vector3(x,y,z)));
                if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
            }
        }
        if(!first){box.center=bounds.center;box.size=Vector3.Max(bounds.size*0.92f,Vector3.one*0.05f);}
        box.isTrigger=false; box.enabled=true; return box;
    }
}
