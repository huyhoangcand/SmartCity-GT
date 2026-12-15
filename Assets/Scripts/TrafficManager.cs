using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class TrafficManager : MonoBehaviour
{
    public Transform trafficCars, cityCenter, playerCar;
    public float cityRadius = 60f, minSpeed = 4f, maxSpeed = 8f;
    public float safeDistance = 2f, carHeightOffset = 0f;
    public string roadArea = "Walkable";
    public float spawnRetrySeconds = 2f;
    public float groundTolerance = 1f;
    private NavMeshAgent[] agents;
    private NavMeshQueryFilter filter;
    private float nextRetry;
    private int cursor;
    private NavMeshDataInstance roadInstance;
    private NavMeshData roadData;
    private readonly List<Vector3> points = new List<Vector3>();
    // Dedicated area bit isolates this runtime mesh from the old Walkable mesh.
    private const int RoadAreaIndex = 30;
    private readonly Dictionary<NavMeshAgent, Vector3> headings = new Dictionary<NavMeshAgent, Vector3>();
    private float nextReport;
    private readonly HashSet<Collider> roadColliders = new HashSet<Collider>();
    private readonly Dictionary<NavMeshAgent, float> pivotOffsets = new Dictionary<NavMeshAgent, float>();
    private readonly List<Collider> addedColliders = new List<Collider>();

    bool RoadHeight(Vector3 p, out float y)
    {
        y = p.y;
        float best = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!roadColliders.Contains(hit.collider) || hit.normal.y < 0.45f) continue;
            float d = Mathf.Abs(hit.point.y - p.y);
            if (d < best) { best = d; y = hit.point.y; }
        }
        return !float.IsPositiveInfinity(best);
    }

    void LateUpdate()
    {
        if (agents == null) return;
        foreach (var a in agents)
        {
            if (!a || !a.isActiveAndEnabled || !a.isOnNavMesh) continue;
            Vector3 p = a.nextPosition;
            if (RoadHeight(p, out float y)) p.y = y;
            p.y += pivotOffsets[a] + carHeightOffset + 0.04f;
            a.transform.position = p;
        }
    }

    bool BuildRoads(NavMeshBuildSettings settings)
    {
        var sources = new List<NavMeshBuildSource>();
        Bounds bounds = default; bool first = true;
        foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!mf.sharedMesh || !mf.GetComponent<MeshRenderer>()) continue;
            bool road = false, excluded = false;
            for (Transform t = mf.transform; t; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("sidewalk") || n.Contains("water") || n.Contains("train") || n.Contains("roadstrip") || n.Contains("roadstick") || n.Contains("roadslick") || n.Contains("road_prop")) excluded = true;
                if (n.Contains("roadcityhighway") || n == "pq_road") road = true;
            }
            if (!road || excluded) continue;
            MeshCollider mc = mf.GetComponent<MeshCollider>();
            if (!mc || mc.sharedMesh != mf.sharedMesh || !mc.enabled || mc.isTrigger || mc.convex)
            {
                mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                addedColliders.Add(mc);
            }
            roadColliders.Add(mc);
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mf.sharedMesh, transform = mf.transform.localToWorldMatrix, area = RoadAreaIndex });
            var b = mf.GetComponent<MeshRenderer>().bounds;
            if (first) { bounds = b; first = false; } else bounds.Encapsulate(b);
        }
        if (first) { Debug.LogError("Traffic: no road meshes found. Check roadcityhighway / PQ_Road names."); return false; }
        Physics.SyncTransforms();
        bounds.Expand(4f);
        settings.agentRadius = 0.65f;
        settings.agentClimb = 0.35f;
        settings.agentSlope = 25f;
        settings.minRegionArea = 0.5f;
        roadData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (!roadData) return false;
        roadInstance = NavMesh.AddNavMeshData(roadData);
        filter.areaMask = 1 << RoadAreaIndex;
        // Sample only triangles belonging to the dedicated road area.
        var tri = NavMesh.CalculateTriangulation();
        for (int i = 0; i < tri.areas.Length; i++)
        {
            if (tri.areas[i] != RoadAreaIndex) continue;
            Vector3 a = tri.vertices[tri.indices[i*3]], b = tri.vertices[tri.indices[i*3+1]], c = tri.vertices[tri.indices[i*3+2]];
            int count = Mathf.Clamp(Mathf.CeilToInt(Vector3.Cross(b-a,c-a).magnitude / 8f), 1, 80);
            for (int j=0;j<count;j++)
            {
                float u=Random.value,v=Random.value;
                if(u+v>1f){u=1f-u;v=1f-v;}
                Vector3 q=a+(b-a)*u+(c-a)*v;
                if(NavMesh.SamplePosition(q,out var hit,0.4f,filter)) points.Add(hit.position);
            }
        }
        Debug.Log($"Traffic road-only: {sources.Count} meshes, {points.Count} samples");
        return points.Count > 1;
    }

    void OnDestroy()
    {
        if (roadInstance.valid) roadInstance.Remove();
        if (roadData) Destroy(roadData);
        foreach (var c in addedColliders) if (c) Destroy(c);
    }

    void Start()
    {
        minSpeed = 20f / 3.6f; maxSpeed = 35f / 3.6f;
        if (!trafficCars) { Debug.LogError("Assign TrafficCars"); return; }
        if (!playerCar) { var p = GameObject.Find("PlayerCar"); if (p) playerCar = p.transform; }
        bool found = false; NavMeshBuildSettings settings = default;
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            var s = NavMesh.GetSettingsByIndex(i);
            if (NavMesh.GetSettingsNameFromID(s.agentTypeID) != "Car") continue;
            filter.agentTypeID = s.agentTypeID; settings = s; found = true; break;
        }
        if (!found) { Debug.LogError("Traffic: Car Agent Type missing"); return; }
        if (!BuildRoads(settings)) { Debug.LogError("Traffic: road-only mesh unavailable"); return; }
        agents = new NavMeshAgent[trafficCars.childCount];
        for (int i = 0; i < agents.Length; i++)
        {
            var car = trafficCars.GetChild(i).gameObject;
            var a = car.GetComponent<NavMeshAgent>();
            if (!a) a = car.AddComponent<NavMeshAgent>();
            a.enabled = false;
            a.agentTypeID = filter.agentTypeID;
            a.areaMask = filter.areaMask;
            a.speed = Random.Range(minSpeed, maxSpeed);
            a.angularSpeed = 75f; a.acceleration = 5f;
            var body = CityCollisionSetup.Body(car);
            a.radius = Mathf.Clamp(body.bounds.extents.x, 0.35f, 0.9f); a.height = Mathf.Max(0.2f, body.bounds.size.y);
            a.stoppingDistance = 0.2f;
            a.autoBraking = true;
            a.avoidancePriority = 20 + (i % 70);
            a.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            a.baseOffset = 0f;
            a.updatePosition = false;
            float bottom = float.PositiveInfinity;
            foreach (var mf in car.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.GetComponent<MeshRenderer>()) continue;
                Bounds mb = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    bottom = Mathf.Min(bottom, mf.transform.TransformPoint(corner).y);
                }
            }
            pivotOffsets[a] = float.IsPositiveInfinity(bottom) ? 0f : car.transform.position.y - bottom;
            agents[i] = a;
            car.SetActive(false);
        }
        foreach (var a in agents) Spawn(a);
        Report();
    }

    Vector3 Center() => playerCar ? playerCar.position : (cityCenter ? cityCenter.position : transform.position);

    bool Point(out Vector3 p, bool spawn)
    {
        Vector3 c = Center();
        for (int i = 0; i < 120 && points.Count > 0; i++)
        {
            Vector3 candidate = points[Random.Range(0, points.Count)];
            if (spawn)
            {
                if (playerCar && Vector3.Distance(playerCar.position, candidate) < 6f) continue;
                bool busy = false;
                foreach (var a in agents)
                    if (a && a.isActiveAndEnabled && a.isOnNavMesh && Vector3.Distance(a.nextPosition, candidate) < Mathf.Max(5f, safeDistance)) { busy = true; break; }
                if (busy) continue;
            }
            p = candidate; return true;
        }
        p = default; return false;
    }

    bool Destination(NavMeshAgent a)
    {
        var path = new NavMeshPath();
        Vector3 origin = a.nextPosition;
        Vector3 heading = headings.TryGetValue(a,out var h) ? h : Vector3.zero;
        var candidates = new List<Vector3>();
        foreach(var p in points)
        {
            float d=(p-origin).sqrMagnitude;
            if(d>=36f && d<=1600f) candidates.Add(p);
        }
        Vector3 best=default; float score=-10000f; bool found=false;
        for(int i=0;i<Mathf.Min(100,candidates.Count);i++)
        {
            int k=Random.Range(i,candidates.Count);
            Vector3 p=candidates[k]; candidates[k]=candidates[i]; candidates[i]=p;
            if(!a.CalculatePath(p,path) || path.status!=NavMeshPathStatus.PathComplete || path.corners.Length<2) continue;
            Vector3 dir=(path.corners[1]-origin).normalized;
            float length=0; for(int j=1;j<path.corners.Length;j++) length+=Vector3.Distance(path.corners[j-1],path.corners[j]);
            if(length>Vector3.Distance(origin,p)*1.8f) continue;
            float value=Vector3.Dot(heading,dir)*25f + Mathf.Min(length,25f) - (path.corners.Length-2)*4f;
            if(value>score){score=value;best=p;found=true;}
        }
        if(!found || !a.CalculatePath(best,path) || !a.SetPath(path)) return false;
        headings[a]=(path.corners[path.corners.Length-1]-path.corners[path.corners.Length-2]).normalized;
        return true;
    }

    void Spawn(NavMeshAgent a)
    {
        for(int attempt=0;attempt<12;attempt++)
        {
            if (!Point(out var p, true)) return;
            a.enabled = false;
            a.transform.position = p;
            a.gameObject.SetActive(true);
            a.enabled = true;
            headings.Remove(a);
            if (a.Warp(p) && a.isOnNavMesh && Destination(a))
            {
                Vector3 dir=a.steeringTarget-a.nextPosition;dir.y=0;
                if(dir.sqrMagnitude>0.01f)a.transform.rotation=Quaternion.LookRotation(dir);
                return;
            }
            a.enabled = false; a.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (agents == null || agents.Length == 0) return;
        if(Time.time >= nextReport){nextReport=Time.time+10f;Report();}
        if(Time.time < nextRetry) return;
        nextRetry = Time.time + Mathf.Max(0.2f, spawnRetrySeconds);
        for (int i = 0; i < Mathf.Min(3, agents.Length); i++)
        {
            var a = agents[cursor++ % agents.Length];
            if (!a) continue;
            if (!a.isActiveAndEnabled || !a.isOnNavMesh) { Spawn(a); continue; }
            if (!a.isStopped && !a.pathPending && (!a.hasPath || a.remainingDistance < 1f)) Destination(a);
        }
    }

    [ContextMenu("Report Traffic")]
    public void Report()
    {
        if (agents == null) return;
        int active = 0, routed = 0;
        foreach (var a in agents) if (a && a.isActiveAndEnabled && a.isOnNavMesh) { active++; if (a.hasPath) routed++; }
        Debug.Log($"Traffic: {active}/{agents.Length} on NavMesh; {routed} with path");
    }
}
