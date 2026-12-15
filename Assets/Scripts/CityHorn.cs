using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CityHorn : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.35f;
    private AudioSource source;
    private readonly AudioClip[] clips = new AudioClip[3];
    private CityCar car;
    private int mode = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (SceneManager.GetActiveScene().name == "SmartCity" && !FindFirstObjectByType<CityHorn>())
            new GameObject("City Horn").AddComponent<CityHorn>();
    }
    bool Ready() => car && Time.timeScale > 0 && !FreeDriveMenu.IsOpen;
    void Update()
    {
        if (!car) car = FindFirstObjectByType<CityCar>();
        if (!Ready()) { StopSiren(); return; }
        if (source) source.volume = volume;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.hKey.wasPressedThisFrame) Toggle(0);
        if (kb.jKey.wasPressedThisFrame) Toggle(1);
        if (kb.kKey.wasPressedThisFrame) Toggle(2);
    }
    void Setup()
    {
        if (source) return;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = volume;
        clips[0] = Make("Arcade Wail", 3.2f, 0);
        clips[1] = Make("Arcade Yelp", 0.8f, 1);
        clips[2] = Make("Arcade Hi-Lo", 1.2f, 2);
    }
    AudioClip Make(string label, float duration, int type)
    {
        const int rate = 44100;
        float[] data = new float[Mathf.RoundToInt(rate * duration)];
        double phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            float u = i / (float)data.Length;
            float f = type == 2 ? Mathf.Lerp(440f, 660f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.5f + 5f * Mathf.Sin(2f * Mathf.PI * u)))) : 440f + 440f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * u));
            phase += 2 * System.Math.PI * f / rate;
            float env = Mathf.Clamp01(t / .008f) * Mathf.Clamp01((duration-t) / .008f);
            data[i] = env * (float)(.55 * System.Math.Sin(phase) + .13 * System.Math.Sin(2 * phase));
        }
        var clip = AudioClip.Create(label, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
    void Toggle(int requested)
    {
        if (!Ready()) return;
        Setup();
        if (mode == requested) { StopSiren(); return; }
        source.Stop(); mode = requested;
        source.clip = clips[mode]; source.loop = true; source.Play();
    }
    void StopSiren() { if (source && source.isPlaying) source.Stop(); mode = -1; }
    void OnGUI()
    {
        if (!Ready()) return;
        var old = GUI.matrix;
        var color = GUI.backgroundColor;
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float w = Screen.width / s, h = Screen.height / s;
        var style = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
        string[] labels = { "WAIL [H]", "YELP [J]", "HI-LO [K]" };
        for (int i = 0; i < 3; i++)
        {
            GUI.backgroundColor = mode == i ? Color.cyan : color;
            if (GUI.Button(new Rect(w / 2 - 165 + i * 112, h - 230, 106, 44), mode == i ? "STOP" : labels[i], style)) Toggle(i);
        }
        GUI.backgroundColor = color;
        GUI.matrix = old;
    }
    void OnDisable() { StopSiren(); }
    void OnDestroy() { foreach (var clip in clips) if (clip) Destroy(clip); }
}
