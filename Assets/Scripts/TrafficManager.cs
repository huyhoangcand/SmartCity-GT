using UnityEngine;
using UnityEngine.AI;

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

    void Start()
    {
        minSpeed = 20f / 3.6f; maxSpeed = 35f / 3.6f;
        if (!trafficCars) { Debug.LogError("Assign TrafficCars"); return; }
        if (!playerCar) { var p = GameObject.Find("PlayerCar"); if (p) playerCar = p.transform; }
        bool found = false;
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            var s = NavMesh.GetSettingsByIndex(i);
            if (NavMesh.GetSettingsNameFromID(s.agentTypeID) != "Car") continue;
            filter.agentTypeID = s.agentTypeID; found = true; break;
        }
        int area = NavMesh.GetAreaFromName(roadArea);
        if (!found || area < 0) { Debug.LogError("Check Car Agent Type and roadArea"); return; }
        filter.areaMask = 1 << area;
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
            a.angularSpeed = 120f; a.acceleration = 5f;
            var body = CityCollisionSetup.Body(car);
            a.radius = Mathf.Max(0.2f, body.bounds.extents.x); a.height = Mathf.Max(0.2f, body.bounds.size.y);
            a.stoppingDistance = 0.2f;
            a.autoBraking = false;
            a.avoidancePriority = Random.Range(20, 80);
            a.baseOffset = 0f;
            var rs = car.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                float bottom = rs[0].bounds.min.y;
                foreach (var r in rs) bottom = Mathf.Min(bottom, r.bounds.min.y);
                a.baseOffset = car.transform.position.y - bottom + carHeightOffset;
            }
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
        for (int i = 0; i < 80; i++)
        {
            Vector2 r = Random.insideUnitCircle * Mathf.Max(5f, cityRadius);
            if (!NavMesh.SamplePosition(c + new Vector3(r.x, 0, r.y), out var hit, 4f, filter)) continue;
            if (Mathf.Abs(hit.position.y - c.y) > groundTolerance) continue;
            if (spawn)
            {
                if (Physics.CheckSphere(hit.position + Vector3.up * 0.45f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Vector3.Distance(c, hit.position) < 4f) continue;
                bool busy = false;
                foreach (var a in agents)
                    if (a && a.isActiveAndEnabled && a.isOnNavMesh && Vector3.Distance(a.nextPosition, hit.position) < safeDistance) { busy = true; break; }
                if (busy) continue;
            }
            p = hit.position; return true;
        }
        p = default; return false;
    }

    bool Destination(NavMeshAgent a)
    {
        var path = new NavMeshPath();
        for (int i = 0; i < 12; i++)
        {
            if (!Point(out var p, false) || Vector3.Distance(a.nextPosition, p) < 5f) continue;
            if (a.CalculatePath(p, path) && path.status == NavMeshPathStatus.PathComplete && a.SetPath(path)) return true;
        }
        return false;
    }

    void Spawn(NavMeshAgent a)
    {
        if (!Point(out var p, true)) return;
        a.enabled = false;
        a.transform.position = p;
        a.gameObject.SetActive(true);
        a.enabled = true;
        if (a.Warp(p) && Destination(a)) return;
        a.enabled = false; a.gameObject.SetActive(false);
    }

    void Update()
    {
        if (agents == null || agents.Length == 0 || Time.time < nextRetry) return;
        nextRetry = Time.time + Mathf.Max(0.2f, spawnRetrySeconds);
        for (int i = 0; i < Mathf.Min(8, agents.Length); i++)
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
