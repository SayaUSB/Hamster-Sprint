using TMPro;
using UnityEngine;

public sealed class GuardCues : MonoBehaviour
{
    public static readonly Color ChaseTint = new Color32(255, 57, 71, 255);
    public static readonly Color SearchTint = new Color32(255, 210, 46, 255);
    private static readonly Color PatrolTint = new Color32(165, 237, 224, 255);

    private const int Segments = 40;
    private Light beam;
    private Light alertGlow;
    private LineRenderer hearingRing;
    private TextMeshPro icon;
    private Material iconMaterial;
    private Material ringMaterial;
    private Transform viewCamera;
    private float hearingRange;
    private float nextRingSample;
    private float shownAt;
    private float pulseAt = -10f;
    private int groundMask;
    private EnemyMovement.Behaviour state;

    public void Configure(float distance, float angle, float hearing, Material signalMaterial)
    {
        hearingRange = hearing;
        groundMask = LayerMask.GetMask("ArenaGround");
        beam = new GameObject("Guard field of view", typeof(Light)).GetComponent<Light>();
        beam.transform.SetParent(transform, false);
        beam.transform.localPosition = new Vector3(0, .95f, .15f);
        beam.transform.localRotation = Quaternion.Euler(19, 0, 0);
        beam.type = LightType.Spot;
        beam.range = distance;
        beam.spotAngle = angle * 2;
        beam.innerSpotAngle = angle * 1.35f;
        beam.shadows = LightShadows.None;

        alertGlow = new GameObject("Guard hearing pulse", typeof(Light)).GetComponent<Light>();
        alertGlow.transform.SetParent(transform, false);
        alertGlow.transform.localPosition = Vector3.up * .48f;
        alertGlow.type = LightType.Point;
        alertGlow.range = hearing;
        alertGlow.shadows = LightShadows.None;
        alertGlow.intensity = 0;

        hearingRing = new GameObject("Hearing radius", typeof(LineRenderer)).GetComponent<LineRenderer>();
        hearingRing.transform.SetParent(transform, false);
        hearingRing.useWorldSpace = true;
        hearingRing.loop = true;
        hearingRing.positionCount = Segments;
        hearingRing.widthMultiplier = .045f;
        hearingRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hearingRing.receiveShadows = false;
        ringMaterial = new Material(signalMaterial);
        hearingRing.sharedMaterial = ringMaterial;

        icon = new GameObject("Guard alert symbol", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        icon.transform.SetParent(transform, false);
        icon.transform.localPosition = Vector3.up * 1.95f;
        icon.rectTransform.sizeDelta = new Vector2(2f, 2f);
        icon.fontSize = 9f;
        icon.fontStyle = FontStyles.Bold;
        icon.alignment = TextAlignmentOptions.Center;
        icon.raycastTarget = false;
        icon.font = TMP_Settings.defaultFontAsset;
        iconMaterial = new Material(icon.fontSharedMaterial);
        iconMaterial.EnableKeyword("OUTLINE_ON");
        iconMaterial.SetColor("_OutlineColor", Color.black);
        iconMaterial.SetFloat("_OutlineWidth", .31f);
        icon.fontSharedMaterial = iconMaterial;
        icon.UpdateMeshPadding();

        viewCamera = Camera.main != null ? Camera.main.transform : null;
        SetState(EnemyMovement.Behaviour.Patrol);
    }

    public void SetState(EnemyMovement.Behaviour value)
    {
        state = value;
        Color tint = value == EnemyMovement.Behaviour.Chase ? ChaseTint
            : value == EnemyMovement.Behaviour.Search ? SearchTint : PatrolTint;
        beam.color = tint;
        beam.intensity = value == EnemyMovement.Behaviour.Patrol ? .65f : 4.1f;
        alertGlow.color = tint;

        bool visible = value != EnemyMovement.Behaviour.Patrol;
        icon.gameObject.SetActive(visible);
        hearingRing.enabled = value == EnemyMovement.Behaviour.Search;
        if (!visible)
            return;

        icon.text = value == EnemyMovement.Behaviour.Chase ? "!" : "?";
        icon.color = tint;
        icon.transform.localScale = Vector3.zero;
        shownAt = Time.unscaledTime;
    }

    public void HeardNoise() => pulseAt = Time.unscaledTime;

    public void Hide()
    {
        icon.gameObject.SetActive(false);
        hearingRing.enabled = false;
        beam.enabled = false;
        alertGlow.enabled = false;
        enabled = false;
    }

    private void LateUpdate()
    {
        if (icon == null)
            return;

        if (icon.gameObject.activeSelf)
        {
            if (viewCamera == null && Camera.main != null)
                viewCamera = Camera.main.transform;
            float t = Mathf.Clamp01((Time.unscaledTime - shownAt) / .33f);
            float x = t - 1f;
            float scale = Mathf.Max(0, 1f + 2.9f * x * x * x + 1.9f * x * x);
            icon.transform.localScale = Vector3.one * scale;
            icon.transform.localPosition = Vector3.up * (1.95f + Mathf.Sin(t * Mathf.PI) * .27f);
            if (viewCamera != null)
                icon.transform.rotation = viewCamera.rotation * Quaternion.Euler(0, 0, (1f - t) * -17f);
        }

        float pulse = Mathf.Clamp01(1f - (Time.unscaledTime - pulseAt) / 1.1f);
        alertGlow.intensity = state == EnemyMovement.Behaviour.Search ? 1.1f + 4f * pulse : 0;
        if (!hearingRing.enabled || Time.time < nextRingSample)
            return;

        nextRingSample = Time.time + .10f;
        ringMaterial.SetColor("_BaseColor", SearchTint);
        ringMaterial.SetColor("_EmissionColor", SearchTint * (.55f + pulse));
        hearingRing.widthMultiplier = .036f + .04f * pulse;
        float radius = hearingRange * (1f - .25f * pulse);
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * (2 * Mathf.PI / Segments);
            Vector3 point = transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            if (Physics.Raycast(point + Vector3.up * 3.5f, Vector3.down, out var hit, 7, groundMask))
                point.y = hit.point.y;
            hearingRing.SetPosition(i, point + Vector3.up * .045f);
        }
    }

    private void OnDestroy()
    {
        if (iconMaterial != null)
            Destroy(iconMaterial);
        if (ringMaterial != null)
            Destroy(ringMaterial);
    }
}
