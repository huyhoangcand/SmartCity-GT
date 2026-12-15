using UnityEngine;

public class TrafficLight : MonoBehaviour
{
    public float redTime = 15f;
    public float greenTime = 12f;
    public float yellowTime = 3f;
    public float timeOffset = 0f;

    public int SecondsRemaining { get; private set; }
    public bool CanGo { get; private set; }
    private int previousState = -1;

    private Renderer red, yellow, green;
    private TextMesh countdown;

    void Start()
    {
        redTime = 15f; greenTime = 12f; yellowTime = 3f;
        CreatePart("Pole",
            new Vector3(0, 1.5f, 0),
            new Vector3(0.12f, 1.5f, 0.12f),
            Color.gray, PrimitiveType.Cylinder);

        CreatePart("Housing",
            new Vector3(0, 3.3f, 0),
            new Vector3(0.55f, 1.4f, 0.4f),
            Color.black, PrimitiveType.Cube);

        red = CreatePart("Red",
            new Vector3(0, 3.75f, 0.23f),
            Vector3.one * 0.32f,
            Color.red, PrimitiveType.Sphere);

        yellow = CreatePart("Yellow",
            new Vector3(0, 3.3f, 0.23f),
            Vector3.one * 0.32f,
            Color.yellow, PrimitiveType.Sphere);

        green = CreatePart("Green",
            new Vector3(0, 2.85f, 0.23f),
            Vector3.one * 0.32f,
            Color.green, PrimitiveType.Sphere);
        var label = new GameObject("Countdown");
        label.transform.SetParent(transform, false);
        label.transform.localPosition = new Vector3(0, 4.25f, 0.25f);
        label.transform.localRotation = Quaternion.Euler(0, 180, 0);
        countdown = label.AddComponent<TextMesh>();
        countdown.anchor = TextAnchor.MiddleCenter;
        countdown.fontSize = 48; countdown.characterSize = 0.055f;
        Update();
    }

    Renderer CreatePart(string partName,
        Vector3 position, Vector3 size,
        Color color, PrimitiveType type)
    {
        GameObject obj = GameObject.CreatePrimitive(type);

        obj.name = partName;
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;

        Destroy(obj.GetComponent<Collider>());

        Renderer r = obj.GetComponent<Renderer>();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material mat = new Material(shader);

        mat.color = color;
        mat.EnableKeyword("_EMISSION");

        r.material = mat;

        return r;
    }

    void SetLamp(Renderer lamp, Color color, bool active)
    {
        lamp.material.color =
            active ? color : color * 0.12f;

        lamp.material.SetColor("_EmissionColor",
            active ? color * 1.5f : Color.black);
    }

    void Update()
    {
        if (red == null) return;

        float cycle = Mathf.Max(0.1f, redTime + greenTime + yellowTime);

        float t = Mathf.Repeat(
            Time.time + timeOffset, cycle);

        bool isRed = t < redTime;

        bool isGreen = t >= redTime &&
            t < redTime + greenTime;

        bool isYellow = !isRed && !isGreen;

        int state = isRed ? 0 : isGreen ? 1 : 2;
        CanGo = isGreen;
        SecondsRemaining = Mathf.CeilToInt((isRed ? redTime : isGreen ? redTime + greenTime : cycle) - t);
        if (countdown) { countdown.text = SecondsRemaining.ToString("00"); countdown.color = isRed ? Color.red : isGreen ? Color.green : Color.yellow; }
        if (state == previousState) return;
        previousState = state;
        SetLamp(red, Color.red, isRed);
        SetLamp(yellow, Color.yellow, isYellow);
        SetLamp(green, Color.green, isGreen);

        CanGo = isGreen;
    }
}