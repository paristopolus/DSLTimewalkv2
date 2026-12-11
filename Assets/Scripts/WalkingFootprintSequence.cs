using UnityEngine;

/// <summary>Reveals stationary footprints in array order. Public controls also work with Timeline signals.</summary>
[DisallowMultipleComponent]
public sealed class WalkingFootprintSequence : MonoBehaviour
{
    public Renderer[] steps = new Renderer[0];
    public bool playOnEnable = true;
    public bool loop = true;
    [Min(0.01f)] public float stepInterval = 0.5f;
    [Min(0.01f)] public float fadeIn = 0.08f;
    [Min(0f)] public float hold = 1.5f;
    [Min(0.01f)] public float fadeOut = 0.8f;
    [Min(0f)] public float loopPause = 2f;
    public Color color = Color.white;
    private MaterialPropertyBlock properties;
    private float elapsed;
    private bool playing;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private void OnEnable() { if (playOnEnable) Play(); else Stop(); }
    private void OnDisable() { Stop(); }
    public void Play() { elapsed = 0f; playing = true; Draw(); }
    public void Stop() { playing = false; Hide(); }
    private void Hide()
    {
        foreach (var step in steps) if (step != null) step.enabled = false;
    }
    private void Update()
    {
        if (!playing || steps.Length == 0) return;
        elapsed += Time.deltaTime;
        float duration = (steps.Length - 1) * Mathf.Max(0.01f, stepInterval)
            + Mathf.Max(0.01f, fadeIn) + Mathf.Max(0f, hold) + Mathf.Max(0.01f, fadeOut);
        if (elapsed >= duration + Mathf.Max(0f, loopPause))
        {
            if (!loop) { Stop(); return; }
            elapsed %= duration + Mathf.Max(0f, loopPause);
        }
        Draw();
    }
    private void Draw()
    {
        if (properties == null) properties = new MaterialPropertyBlock();
        for (int i = 0; i < steps.Length; i++)
        {
            var step = steps[i];
            if (step == null) continue;
            float age = elapsed - i * Mathf.Max(0.01f, stepInterval);
            float entry = Mathf.Max(0.01f, fadeIn);
            float alpha = age < 0f ? 0f : age < entry ? age / entry
                : 1f - Mathf.Clamp01((age - entry - Mathf.Max(0f, hold)) / Mathf.Max(0.01f, fadeOut));
            step.enabled = alpha > 0f;
            var tint = color;
            tint.a *= alpha;
            step.GetPropertyBlock(properties);
            properties.SetColor(BaseColor, tint);
            step.SetPropertyBlock(properties);
        }
    }
}
