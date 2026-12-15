using UnityEngine;
using UnityEngine.AI;

public class TrafficSignalAI : MonoBehaviour
{
    public Transform trafficCars;

    public float detectionDistance = 18f;
    public float stopDistance = 6f;
    public float laneWidth = 8f;

    private TrafficLight[] lights;

    void Start()
    {
        lights = FindObjectsByType<TrafficLight>();
    }

    void Update()
    {
        if (trafficCars == null) return;

        foreach (Transform car in trafficCars)
        {
            NavMeshAgent agent =
                car.GetComponent<NavMeshAgent>();

            if (agent == null ||
                !agent.enabled ||
                !agent.isOnNavMesh)
                continue;

            bool mustStop = false;

            foreach (TrafficLight light in lights)
            {
                if (light == null || light.CanGo)
                    continue;

                Vector3 direction =
                    light.transform.position - car.position;

                direction.y = 0;

                float distance = direction.magnitude;

                if (distance > detectionDistance)
                    continue;

                Vector3 forward = car.forward;
                forward.y = 0;
                forward.Normalize();

                float ahead =
                    Vector3.Dot(forward, direction);

                float side = Mathf.Abs(
                    Vector3.Dot(car.right, direction));

                float facing = Vector3.Dot(
                    forward, light.transform.forward);

                if (ahead > 0 &&
                    ahead <= stopDistance &&
                    side <= laneWidth &&
                    facing < -0.7f)
                {
                    mustStop = true;
                    break;
                }
            }

            if (!mustStop && agent.hasPath)
            {
                var body = car.GetComponent<BoxCollider>();
                if (body)
                {
                    Vector3 dir = agent.steeringTarget - car.position; dir.y = 0;
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        Vector3 half = Vector3.Scale(body.size * 0.45f, car.lossyScale);
                        foreach (var hit in Physics.BoxCastAll(car.TransformPoint(body.center), half, dir.normalized, car.rotation, Mathf.Max(0.12f, agent.speed * 0.18f), ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.transform.IsChildOf(car)) continue;
                            if (hit.normal.y > 0.6f) continue;
                            mustStop = true; break;
                        }
                    }
                }
            }
            agent.isStopped = mustStop;
        }
    }
}