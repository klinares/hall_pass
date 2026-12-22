using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

/// <summary>
/// Phase 12.4 (HOMEROOM): day and night in Home12. The rooms are lit by baked ambient (lightmaps and probes, made once), so the time of day is a few cheap numbers
/// every half second from the game's clock (<see cref="GameClock"/>, the one the town reads; ?wt_test&amp;wt_time=night fixes it): the sun (warm and strong by day,
/// a cold weak moon at night), the ambient trilight (the yard, the neighbours' houses), the camera's sky colour, the exposure and white balance of the post volume
/// (night drops the baked fill, as the interiors' colour grade does), one real-time lamp per room (off by day), the glow of the bulbs and of the neighbours' windows.
/// Exactly one real-time light besides the sun is ever on (the active room's lamp). Logs WT_HOME12_TIME when the part of the day changes.
/// </summary>
public sealed class Home12Light : MonoBehaviour
{
    public Light sun;
    public Light[] lamps = new Light[0];
    public Volume volume;
    public Camera cam;
    public Renderer[] bulbs = new Renderer[0];
    public Renderer[] windows = new Renderer[0];

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock _mpb;
    float _next, _night = -1f;
    int _part = -1;
    ColorAdjustments _adjust;
    WhiteBalance _balance;
    Bloom _bloom;

    void Start()
    {
        if (volume != null)
        {
            VolumeProfile p = volume.profile;   // a copy: the asset on disk is never changed
            p.TryGet(out _adjust); p.TryGet(out _balance); p.TryGet(out _bloom);
        }
        if (cam == null) cam = Camera.main;
        Apply(true);
    }

    void Update()
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + 0.5f;
        Apply(false);
    }

    /// <summary>ART-E item 20: window renderers added at run time (Home12Space's street view) join the glow and take the present state at once.</summary>
    public void AddWindows(Renderer[] more)
    {
        if (more == null || more.Length == 0) return;
        var all = new Renderer[windows.Length + more.Length];
        windows.CopyTo(all, 0); more.CopyTo(all, windows.Length);
        windows = all;
        if (_night >= 0f) Set(_night, true);
    }

    /// <summary>0 = full day, 1 = full night (also the editor stills).</summary>
    public float Night { get { return _night; } }

    void Apply(bool force)
    {
        int part; float blend;
        DayLook look = GameClock.Now(out part, out blend);
        if (part != _part) { _part = part; Debug.Log("WT_HOME12_TIME part=" + DayLook.Names[part % 4] + " night=" + look.Night.ToString("0.00")); }
        Set(look.Night, force);
    }

    /// <summary>Puts the light at <paramref name="night"/> (0 day .. 1 night). Public for the editor stills.</summary>
    public void Set(float night, bool force = false)
    {
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        night = Mathf.Clamp01(night);
        if (!force && Mathf.Abs(night - _night) < 0.004f) return;
        _night = night;
        float d = 1f - night;
        if (sun != null)
        {
            sun.color = Color.Lerp(new Color(1f, 0.9f, 0.76f), new Color(0.5f, 0.62f, 1f), night);
            sun.intensity = Mathf.Lerp(1.45f, 0.28f, night);
            sun.shadowStrength = Mathf.Lerp(0.85f, 0.55f, night);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(50f, 40f, night), Mathf.LerpAngle(-26f, 168f, night), 0f);
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.78f, 0.86f, 1f), new Color(0.13f, 0.17f, 0.34f), night);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(1f, 0.93f, 0.85f), new Color(0.14f, 0.15f, 0.27f), night);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.52f, 0.46f, 0.42f), new Color(0.08f, 0.08f, 0.13f), night);
        RenderSettings.ambientIntensity = 1f;
        if (cam != null) cam.backgroundColor = Color.Lerp(new Color(0.66f, 0.82f, 0.97f), new Color(0.035f, 0.05f, 0.13f), night);
        if (_adjust != null) _adjust.postExposure.value = Mathf.Lerp(0.15f, -0.65f, night);
        if (_balance != null) _balance.temperature.value = Mathf.Lerp(6f, -14f, night);
        if (_bloom != null) _bloom.intensity.value = Mathf.Lerp(0.4f, 0.8f, night);
        float lamp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.8f, night));
        for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) { lamps[i].intensity = 4.5f * lamp; lamps[i].enabled = lamp > 0.01f; }
        _mpb.SetColor(Emission, new Color(2.4f, 1.9f, 1.25f) * Mathf.Lerp(0.35f, 1f, lamp));
        for (int i = 0; i < bulbs.Length; i++) if (bulbs[i] != null) bulbs[i].SetPropertyBlock(_mpb);
        _mpb.SetColor(Emission, Color.Lerp(new Color(0.05f, 0.07f, 0.1f), new Color(2.1f, 1.6f, 0.85f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.75f, night))));
        for (int i = 0; i < windows.Length; i++) if (windows[i] != null) windows[i].SetPropertyBlock(_mpb);
        _mpb.Clear();
    }
}
