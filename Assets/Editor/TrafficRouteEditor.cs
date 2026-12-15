using UnityEngine;
using UnityEditor;

public class TrafficRouteEditor : EditorWindow
{
    private Transform route;
    private float roadY = 0.1f;
    private bool drawing;

    [MenuItem("Smart City/Draw Traffic Route")]
    static void Open()
    {
        GetWindow<TrafficRouteEditor>("Traffic Route");
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += DrawRoute;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= DrawRoute;
    }

    void OnGUI()
    {
        route = (Transform)EditorGUILayout.ObjectField(
            "Traffic Route", route,
            typeof(Transform), true);

        roadY = EditorGUILayout.FloatField(
            "Road Height", roadY);

        if (GUILayout.Button("Create New Route"))
        {
            GameObject obj = new GameObject("TrafficRoute");
            Undo.RegisterCreatedObjectUndo(obj, "Create Route");
            route = obj.transform;
            Selection.activeGameObject = obj;
        }

        if (GUILayout.Button(
            drawing ? "Stop Drawing" : "Start Drawing"))
        {
            drawing = !drawing;
        }

        EditorGUILayout.HelpBox(
            "Shift + Left Click: Add waypoint",
            MessageType.Info);

        if (route != null)
        {
            GUILayout.Label("Points: " + route.childCount);

            if (GUILayout.Button("Delete Last Point"))
            {
                if (route.childCount > 0)
                    Undo.DestroyObjectImmediate(
                        route.GetChild(route.childCount - 1)
                        .gameObject);
            }
        }
    }

    void DrawRoute(SceneView scene)
    {
        if (route == null) return;

        Handles.color = Color.green;

        for (int i = 0; i < route.childCount; i++)
        {
            Transform p = route.GetChild(i);

            Handles.SphereHandleCap(
                0, p.position, Quaternion.identity,
                1f, EventType.Repaint);

            Handles.Label(
                p.position + Vector3.up,
                (i + 1).ToString());

            if (route.childCount > 1)
            {
                Transform next = route.GetChild(
                    (i + 1) % route.childCount);

                Handles.DrawLine(p.position, next.position);
            }
        }

        if (!drawing) return;

        Event e = Event.current;

        if (e.type == EventType.MouseDown &&
            e.button == 0 && e.shift)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(
                e.mousePosition);

            Plane plane = new Plane(
                Vector3.up,
                new Vector3(0, roadY, 0));

            if (plane.Raycast(ray, out float distance))
            {
                GameObject point = new GameObject(
                    "Point_" + (route.childCount + 1));

                Undo.RegisterCreatedObjectUndo(
                    point, "Add Waypoint");

                point.transform.SetParent(route);
                point.transform.position =
                    ray.GetPoint(distance);

                e.Use();
                Repaint();
                scene.Repaint();
            }
        }
    }
}