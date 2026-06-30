using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(WorldGuidePoster))]
public class ElectricityPuzzleBannerPreset : MonoBehaviour
{
    [Header("Banner Copy")]
    public string bannerTitle = "CONDUCT THE CURRENT";

    [TextArea(5, 10)]
    public string bannerBody =
        "Use your water traits to fix the broken circuit.\n\n" +
        "- Become liquid and carry power through the glowing routes.\n" +
        "- Connect each symbol to its matching symbol.\n" +
        "- Power both correct routes to open the safe.\n\n" +
        "Careful: wrong routes flash red and reset the charge.";

    [Header("Banner Size")]
    public Vector2 bannerSize = new Vector2(5.2f, 3.0f);

    private WorldGuidePoster poster;

    void Awake()
    {
        ApplyPreset();
    }

    void OnEnable()
    {
        ApplyPreset();
    }

    void OnValidate()
    {
        ApplyPreset();
    }

    [ContextMenu("Apply Electricity Banner Preset")]
    public void ApplyPreset()
    {
        poster = GetComponent<WorldGuidePoster>();
        if (poster == null)
        {
            return;
        }

        poster.posterSize = bannerSize;
        poster.title = bannerTitle;
        poster.body = bannerBody;
        poster.titleFontSize = 48f;
        poster.bodyFontSize = 25f;
        poster.backgroundColor = new Color(0.055f, 0.065f, 0.075f, 0.96f);
        poster.borderColor = new Color(0.18f, 0.72f, 0.78f, 1f);
        poster.titleColor = new Color(0.88f, 0.98f, 1f, 1f);
        poster.accentColor = new Color(1f, 0.72f, 0.16f, 1f);
        poster.bodyColor = new Color(0.92f, 0.97f, 1f, 1f);
        poster.RebuildPoster();
    }
}
