using UnityEngine;
using UnityEditor;

public class AutoTrafficLights : EditorWindow
{
    private float roadHeight = 0f;
    private float roadWidth = 8f;
    private float cornerDistance = 10f;
    private bool placing = false;
    private float junctionYaw;

    [MenuItem("Smart City/Auto Traffic Lights")]
    static void Open()
    {
        GetWindow<AutoTrafficLights>("Auto Traffic Lights");
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnScene;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnScene;
    }

    void OnGUI()
    {
        GUILayout.Label("SMART CITY TRAFFIC",
            EditorStyles.boldLabel);

        roadHeight = EditorGUILayout.FloatField(
            "Road Height", roadHeight);

        roadWidth = EditorGUILayout.FloatField(
            "Road Half Width", roadWidth);

        cornerDistance = EditorGUILayout.FloatField(
            "Corner Distance", cornerDistance);

        junctionYaw = EditorGUILayout.FloatField("Junction Y Rotation", junctionYaw);

        if (GUILayout.Button(
            placing ? "Stop Placing" : "Start Placing",
            GUILayout.Height(35)))
        {
            placing = !placing;
        }

        EditorGUILayout.HelpBox(
            "Shift + Left Click at intersection center",
            MessageType.Info);
    }

    void OnScene(SceneView scene)
    {
        if (!placing || EditorApplication.isPlaying)
            return;

        Event e = Event.current;

        if (e.type == EventType.MouseDown &&
            e.button == 0 && e.shift)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(
                e.mousePosition);

            Plane plane = new Plane(
                Vector3.up,
                new Vector3(0, roadHeight, 0));

            if (plane.Raycast(ray, out float distance))
            {
                CreateIntersection(ray.GetPoint(distance));

                e.Use();
                scene.Repaint();
            }
        }
    }

    void CreateIntersection(Vector3 center)
    {
        GameObject root =
            GameObject.Find("CityTrafficLights");

        if (root == null)
        {
            root = new GameObject("CityTrafficLights");

            Undo.RegisterCreatedObjectUndo(
                root, "Create Traffic System");
        }

        GameObject junction = new GameObject(
            "Intersection_" +
            (root.transform.childCount + 1));

        junction.transform.SetParent(root.transform);
        junction.transform.position = center;
        junction.transform.rotation = Quaternion.Euler(0, junctionYaw, 0);

        Undo.RegisterCreatedObjectUndo(
            junction, "Create Intersection");

        CreateLight(junction.transform, "North",
            new Vector3(roadWidth, 0, cornerDistance),
            0, 0);

        CreateLight(junction.transform, "South",
            new Vector3(-roadWidth, 0, -cornerDistance),
            180, 0);

        CreateLight(junction.transform, "East",
            new Vector3(cornerDistance, 0, -roadWidth),
            90, 15);

        CreateLight(junction.transform, "West",
            new Vector3(-cornerDistance, 0, roadWidth),
            270, 15);

        Selection.activeGameObject = junction;
    }

    void CreateLight(Transform parent, string name,
        Vector3 position, float rotation, float offset)
    {
        GameObject obj = new GameObject(name);

        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;

        obj.transform.localRotation =
            Quaternion.Euler(0f, rotation, 0f);

        TrafficLight light =
            obj.AddComponent<TrafficLight>();

        light.redTime = 15f;
        light.greenTime = 12f;
        light.yellowTime = 3f;
        light.timeOffset = offset;
    }
}