using UnityEngine;
using UnityEngine.AI;

public class TrafficSignalAI : MonoBehaviour
{
    public Transform trafficCars;

    public float detectionDistance = 18f;
    public float stopDistance = 6f;
    public float laneWidth = 8f;

    private TrafficLight[] lights;
    private readonly System.Collections.Generic.Dictionary<NavMeshAgent, float> cruise = new System.Collections.Generic.Dictionary<NavMeshAgent, float>();
    public float followingGap = 5f;
    public float brakingDistance = 12f;

    void Start()
    {
        lights = FindObjectsByType<TrafficLight>(FindObjectsSortMode.None);
    }

    void Update()
    {
        if (trafficCars == null) return;

        foreach (Transform car in trafficCars)
        {
            NavMeshAgent agent =
                car.GetComponent<NavMeshAgent>();

            if (agent == null ||
                !agent.isActiveAndEnabled ||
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

                Vector3 forward = agent.hasPath ? agent.steeringTarget - agent.nextPosition : car.forward;
                forward.y = 0;
                forward.Normalize();

                float ahead =
                    Vector3.Dot(forward, direction);

                float side = Mathf.Abs(
                    Vector3.Dot(Vector3.Cross(Vector3.up, forward), direction));

                float facing = Vector3.Dot(
                    forward, light.transform.forward);

                if (ahead > 0 &&
                    ahead <= Mathf.Min(detectionDistance, Mathf.Max(stopDistance, agent.speed * 0.9f)) &&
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
                        Vector3 half = Vector3.Scale(body.size * 0.40f, car.lossyScale);
                        foreach (var hit in Physics.BoxCastAll(car.TransformPoint(body.center), half, dir.normalized, car.rotation, Mathf.Max(0.12f, agent.speed * 0.18f), ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.transform.IsChildOf(car)) continue;
                            if (hit.normal.y > 0.6f) continue;
                            if (!CityCollisionSetup.IsBuilding(hit.collider) && !hit.collider.GetComponentInParent<NavMeshAgent>() && !hit.collider.GetComponentInParent<CityCar>()) continue;
                            mustStop = true; break;
                        }
                    }
                }
            }
            if (!cruise.ContainsKey(agent)) cruise[agent] = agent.speed;
            float targetSpeed = cruise[agent];
            Vector3 heading = agent.hasPath ? agent.steeringTarget - agent.nextPosition : car.forward;
            heading.y = 0;
            if (heading.sqrMagnitude < 0.001f) heading = car.forward;
            heading.Normalize();
            foreach (Transform other in trafficCars)
            {
                if (other == car || !other.gameObject.activeInHierarchy) continue;
                Vector3 delta = other.position - car.position;
                if (Mathf.Abs(delta.y) > 2f) continue;
                delta.y = 0;
                float ahead = Vector3.Dot(heading, delta);
                float side = Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up, heading), delta));
                if (ahead <= 0 || ahead > brakingDistance || side > 2.2f) continue;
                if (ahead <= followingGap) mustStop = true;
                targetSpeed = Mathf.Min(targetSpeed, cruise[agent] * Mathf.InverseLerp(followingGap, brakingDistance, ahead));
            }
            agent.speed = Mathf.MoveTowards(agent.speed, mustStop ? 0f : targetSpeed, (targetSpeed < agent.speed || mustStop ? 8f : 2f) * Time.deltaTime);
            agent.isStopped = mustStop;
        }
    }
}