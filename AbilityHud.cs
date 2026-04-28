using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Ability HUD — compact top-left triangle HUD.
/// - Three ability orbs at triangle vertices; selected always rotates to top.
/// - Cooldown countdown displayed in the centre of the triangle.
/// - Health orbs displayed to the right of the triangle.
/// - Wisp mode countdown bar shown when Ability 3 is active.
///
/// </summary>
public class AbilityHUD : MonoBehaviour
{
    //  Inspector 

    [Header("Ability Slots")]
    [SerializeField] private Sprite[] abilityIcons = new Sprite[3];
    [SerializeField] private Color[]  abilityColors = new Color[]
    {
        new Color(0.40f, 0.85f, 1.00f),
        new Color(1.00f, 0.50f, 0.20f),
        new Color(0.60f, 0.30f, 1.00f),
    };

    [Header("Layout")]
    [SerializeField] private float   triangleSize = 75f;
    [SerializeField] private float   orbRadius    = 17f;

    [Header("Health Bar")]
    [SerializeField] private Sprite healthOrbSprite;           // optional custom sprite
    [SerializeField] private int    maxHealth       = 3;
    [SerializeField] private Color  healthFullColor = new Color(0.90f, 0.25f, 0.25f);
    [SerializeField] private Color  healthEmptyColor= new Color(0.25f, 0.10f, 0.10f);
    [SerializeField] private float  healthOrbSize   = 16f;
    [SerializeField] private float  healthOrbGap    = 6f;

    [Header("Lines")]
    [SerializeField] private float lineThickness   = 2f;
    [SerializeField] private Color lineBaseColor   = new Color(1f, 1f, 1f, 0.20f);
    [SerializeField] private Color lineActiveColor = new Color(1f, 1f, 1f, 0.70f);

    [Header("Animation")]
    [SerializeField] private float          rotateDuration = 0.26f;
    [SerializeField] private AnimationCurve rotateCurve    = AnimationCurve.EaseInOut(0, 0, 1, 1);

    //  Statics 

    private static readonly Color   InactiveOrbColor  = new Color(0.30f, 0.32f, 0.38f, 1f);
    private static readonly Color   InactiveRingColor = new Color(1f, 1f, 1f, 0.10f);
    private static readonly float[] SlotTargetAngle   = { 0f, 120f, -120f };

    //  Runtime 

    private Canvas        _canvas;
    private RectTransform _root;
    private RectTransform _trianglePivot;
    private Image[]       _orbs     = new Image[3];
    private Image[]       _orbRings = new Image[3];
    private Image[]       _lines    = new Image[3];
    private Text[]        _labels   = new Text[3];
    private Vector2[]     _orbPos   = new Vector2[3];

    private Text          _cooldownText;
    private Image[]       _healthOrbs;
    private int           _currentHealth;

    // Wisp timer
    private RectTransform _wispBar;
    private Image         _wispBarFill;
    private Text          _wispBarText;

    private int   _activeSlot   = 0;
    private float _currentAngle = 0f;
    private bool  _isRotating   = false;
    private Sprite _circleSpr;

    //  Lifecycle 

    private void Awake()  => BuildHUD();
    private void Update() => HandleInput();

    //  Input 

    private void HandleInput()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) SelectSlot(2);
        }
        var gp = Gamepad.current;
        if (gp != null)
        {
            if (gp.dpad.right.wasPressedThisFrame) SelectSlot((_activeSlot + 1) % 3);
            if (gp.dpad.left.wasPressedThisFrame)  SelectSlot((_activeSlot + 2) % 3);
        }
    }

    //  Slot selection 

    public void SelectSlot(int slot)
    {
        if (slot == _activeSlot || _isRotating) return;
        _activeSlot = slot;
        StartCoroutine(RotateTo(SlotTargetAngle[slot]));
        RefreshVisuals();
    }

    //  Public API 

    public int ActiveSlot => _activeSlot;

    /// <summary>Call every frame from AbilitySystem to update the cooldown number.</summary>
    public void SetCooldown(float remaining, float total)
    {
        if (_cooldownText == null) return;
        if (remaining <= 0f)
        {
            _cooldownText.text  = "";
            _cooldownText.color = Color.white;
        }
        else
        {
            _cooldownText.text  = Mathf.CeilToInt(remaining).ToString();
            float t = remaining / total;
            _cooldownText.color = Color.Lerp(new Color(1f,0.8f,0.2f), new Color(1f,0.2f,0.2f), t);
        }
    }

    /// <summary>Update health orbs. current = filled orbs.</summary>
    public void SetHealth(int current, int max)
    {
        _currentHealth = current;
        if (_healthOrbs == null || _healthOrbs.Length != max) RebuildHealthOrbs(max);
        for (int i = 0; i < _healthOrbs.Length; i++)
            _healthOrbs[i].color = (i < current) ? healthFullColor : healthEmptyColor;
    }

    /// <summary>Show the wisp mode countdown bar.</summary>
    public void ShowWispTimer(float remaining, float total)
    {
        if (_wispBar == null) return;
        _wispBar.gameObject.SetActive(true);
        float t = Mathf.Clamp01(remaining / total);
        _wispBarFill.rectTransform.localScale = new Vector3(t, 1f, 1f);
        _wispBarFill.color = Color.Lerp(new Color(1f,0.3f,0.8f), new Color(0.6f,0.3f,1f), t);
        if (_wispBarText != null)
            _wispBarText.text = $"WISP  {remaining:0.0}s";
    }

    /// <summary>Hide the wisp mode bar.</summary>
    public void HideWispTimer() { if (_wispBar != null) _wispBar.gameObject.SetActive(false); }

    //  Rotation 

    private IEnumerator RotateTo(float target)
    {
        _isRotating = true;
        float start = _currentAngle, delta = Mathf.DeltaAngle(start, target), elapsed = 0f;
        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;
            SetPivotAngle(start + delta * rotateCurve.Evaluate(Mathf.Clamp01(elapsed / rotateDuration)));
            yield return null;
        }
        SetPivotAngle(target);
        _currentAngle = target;
        _isRotating   = false;
    }

    private void SetPivotAngle(float angle)
    {
        _trianglePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        Quaternion counter = Quaternion.Euler(0f, 0f, -angle);
        for (int i = 0; i < 3; i++) _orbs[i].rectTransform.localRotation = counter;
    }

    //  Visuals 

    private void RefreshVisuals()
    {
        for (int i = 0; i < 3; i++)
        {
            bool  active = (i == _activeSlot);
            Color col    = i < abilityColors.Length ? abilityColors[i] : Color.white;
            _orbs[i].color     = active ? col        : InactiveOrbColor;
            _orbRings[i].color = active ? Color.white : InactiveRingColor;
            if (_labels[i] != null)
                _labels[i].color = active ? Color.white : new Color(1f,1f,1f,0.5f);
            if (active) StartCoroutine(PulseOrb(_orbs[i]));
        }
        int[][] edges = { new[]{0,1}, new[]{1,2}, new[]{2,0} };
        for (int e = 0; e < 3; e++)
        {
            bool lit = edges[e][0] == _activeSlot || edges[e][1] == _activeSlot;
            _lines[e].color = lit ? lineActiveColor : lineBaseColor;
        }
    }

    private IEnumerator PulseOrb(Image orb)
    {
        float d = 0.13f, t = 0f;
        while (t < d) { t += Time.deltaTime; orb.rectTransform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.28f, t/d); yield return null; }
        t = 0f;
        while (t < d) { t += Time.deltaTime; orb.rectTransform.localScale = Vector3.Lerp(Vector3.one * 1.28f, Vector3.one, t/d); yield return null; }
        orb.rectTransform.localScale = Vector3.one;
    }

    //  Builder 

    private void BuildHUD()
    {
        _canvas = GetComponent<Canvas>();
        if (_canvas == null)
        {
            _canvas = gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<CanvasScaler>();
            gameObject.AddComponent<GraphicRaycaster>();
        }
        _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 10;

        // Root — top-left anchor, pivot top-left
        _root = new GameObject("HUD_Root").AddComponent<RectTransform>();
        _root.SetParent(_canvas.transform, false);
        _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0f, 1f);
        float pad  = orbRadius + 4f;
        float size = triangleSize + pad * 2f;
        _root.sizeDelta        = Vector2.one * size;
        _root.anchoredPosition = new Vector2(10f, -10f);

        // Pivot (rotates)
        _trianglePivot = new GameObject("TrianglePivot").AddComponent<RectTransform>();
        _trianglePivot.SetParent(_root, false);
        _trianglePivot.sizeDelta        = Vector2.one * triangleSize;
        _trianglePivot.anchoredPosition = Vector2.zero;

        // Triangle graphics
        var border = new GameObject("TriBorder").AddComponent<TriangleGraphic>();
        border.rectTransform.SetParent(_trianglePivot, false);
        border.rectTransform.sizeDelta = Vector2.one * (triangleSize + 5f);
        border.rectTransform.anchoredPosition = Vector2.zero;
        border.color = new Color(0.55f, 0.65f, 1f, 0.28f);
        border.rectTransform.SetAsFirstSibling();

        var fill = new GameObject("TriFill").AddComponent<TriangleGraphic>();
        fill.rectTransform.SetParent(_trianglePivot, false);
        fill.rectTransform.sizeDelta = Vector2.one * triangleSize;
        fill.rectTransform.anchoredPosition = Vector2.zero;
        fill.color = new Color(0.07f, 0.09f, 0.16f, 0.88f);

        // ── Cooldown text 
        var cdGO = new GameObject("CooldownText");
        _cooldownText = cdGO.AddComponent<Text>();
        _cooldownText.rectTransform.SetParent(_root, false);
        _cooldownText.rectTransform.sizeDelta        = Vector2.one * 40f;
        _cooldownText.rectTransform.anchoredPosition = Vector2.zero; // centre of root = centre of triangle
        _cooldownText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _cooldownText.fontSize  = 18;
        _cooldownText.fontStyle = FontStyle.Bold;
        _cooldownText.alignment = TextAnchor.MiddleCenter;
        _cooldownText.color     = Color.white;
        _cooldownText.text      = "";

        // Orb positions
        float r   = triangleSize * 0.5f;
        _orbPos[0] = new Vector2(0f,           r);
        _orbPos[1] = new Vector2( r * 0.866f, -r * 0.5f);
        _orbPos[2] = new Vector2(-r * 0.866f, -r * 0.5f);

        // Lines
        int[][] edges = { new[]{0,1}, new[]{1,2}, new[]{2,0} };
        for (int e = 0; e < 3; e++)
        {
            Vector2 a = _orbPos[edges[e][0]], b = _orbPos[edges[e][1]];
            _lines[e] = new GameObject($"Line_{e}").AddComponent<Image>();
            _lines[e].rectTransform.SetParent(_trianglePivot, false);
            _lines[e].rectTransform.sizeDelta        = new Vector2(Vector2.Distance(a,b) - orbRadius * 2.2f, lineThickness);
            _lines[e].rectTransform.anchoredPosition = (a + b) * 0.5f;
            _lines[e].rectTransform.localRotation    = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y-a.y, b.x-a.x) * Mathf.Rad2Deg);
            _lines[e].color = lineBaseColor;
        }

        // Ability orbs
        for (int i = 0; i < 3; i++)
        {
            Color col = i < abilityColors.Length ? abilityColors[i] : Color.white;

            _orbRings[i] = new GameObject($"Ring_{i}").AddComponent<Image>();
            _orbRings[i].rectTransform.SetParent(_trianglePivot, false);
            _orbRings[i].rectTransform.sizeDelta        = Vector2.one * (orbRadius * 2f + 6f);
            _orbRings[i].rectTransform.anchoredPosition = _orbPos[i];
            _orbRings[i].color = i == 0 ? Color.white : InactiveRingColor;
            SetCircle(_orbRings[i]);

            _orbs[i] = new GameObject($"Orb_{i}").AddComponent<Image>();
            _orbs[i].rectTransform.SetParent(_trianglePivot, false);
            _orbs[i].rectTransform.sizeDelta        = Vector2.one * orbRadius * 2f;
            _orbs[i].rectTransform.anchoredPosition = _orbPos[i];
            _orbs[i].color = i == 0 ? col : InactiveOrbColor;
            SetCircle(_orbs[i]);

            if (abilityIcons != null && i < abilityIcons.Length && abilityIcons[i] != null)
            {
                var icon = new GameObject($"Icon_{i}").AddComponent<Image>();
                icon.rectTransform.SetParent(_orbs[i].rectTransform, false);
                icon.rectTransform.sizeDelta        = Vector2.one * orbRadius * 1.1f;
                icon.rectTransform.anchoredPosition = Vector2.zero;
                icon.sprite = abilityIcons[i];
                icon.color  = Color.white;
            }
            else
            {
                _labels[i] = new GameObject($"Label_{i}").AddComponent<Text>();
                _labels[i].rectTransform.SetParent(_orbs[i].rectTransform, false);
                _labels[i].rectTransform.sizeDelta        = Vector2.one * orbRadius * 2f;
                _labels[i].rectTransform.anchoredPosition = Vector2.zero;
                _labels[i].text      = (i + 1).ToString();
                _labels[i].font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _labels[i].fontSize  = Mathf.RoundToInt(orbRadius * 0.9f);
                _labels[i].fontStyle = FontStyle.Bold;
                _labels[i].alignment = TextAnchor.MiddleCenter;
                _labels[i].color     = i == 0 ? Color.white : new Color(1f,1f,1f,0.5f);
            }
        }

        //  Health orbs (to the right of the triangle group) 
        BuildHealthOrbs();

        //  wanted to add this later so I have this
        BuildWispBar();

        _currentAngle = 0f;
        RefreshVisuals();
    }

    //  Health orbs 

    private RectTransform _healthContainer;

    private void BuildHealthOrbs()
    {
        _healthContainer = new GameObject("HealthBar").AddComponent<RectTransform>();
        _healthContainer.SetParent(_canvas.transform, false);
        _healthContainer.anchorMin = _healthContainer.anchorMax = _healthContainer.pivot = new Vector2(0f, 1f);

        // Position: same Y as triangle centre, X = right edge of root + gap
        float rootRight = 10f + (_root.sizeDelta.x);
        _healthContainer.anchoredPosition = new Vector2(rootRight + 8f, -10f - _root.sizeDelta.y * 0.5f + healthOrbSize * 0.5f);

        RebuildHealthOrbs(maxHealth);
    }

    private void RebuildHealthOrbs(int max)
    {
        // Clear old children
        if (_healthContainer != null)
            foreach (Transform t in _healthContainer) Destroy(t.gameObject);

        _healthOrbs = new Image[max];
        float totalW = max * (healthOrbSize + healthOrbGap) - healthOrbGap;
        _healthContainer.sizeDelta = new Vector2(totalW, healthOrbSize);

        for (int i = 0; i < max; i++)
        {
            var go  = new GameObject($"HP_{i}");
            var img = go.AddComponent<Image>();
            img.rectTransform.SetParent(_healthContainer, false);
            img.rectTransform.sizeDelta        = Vector2.one * healthOrbSize;
            img.rectTransform.anchoredPosition = new Vector2(i * (healthOrbSize + healthOrbGap), 0f);
            img.rectTransform.pivot            = new Vector2(0f, 0.5f);

            if (healthOrbSprite != null) img.sprite = healthOrbSprite;
            else SetCircle(img);

            img.color   = healthFullColor;
            _healthOrbs[i] = img;
        }
        _currentHealth = max;
    }

    // Wisp bar

    private void BuildWispBar()
    {
        _wispBar = new GameObject("WispBar").AddComponent<RectTransform>();
        _wispBar.SetParent(_canvas.transform, false);
        _wispBar.anchorMin = _wispBar.anchorMax = _wispBar.pivot = new Vector2(0f, 1f);
        _wispBar.sizeDelta        = new Vector2(160f, 22f);
        _wispBar.anchoredPosition = new Vector2(10f, -10f - _root.sizeDelta.y - 8f);

        // Background
        var bg = new GameObject("WispBG").AddComponent<Image>();
        bg.rectTransform.SetParent(_wispBar, false);
        bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.sizeDelta = Vector2.zero;
        bg.color = new Color(0.07f, 0.04f, 0.14f, 0.88f);

        // Fill (scales on X from left pivot)
        var fillGO = new GameObject("WispFill");
        _wispBarFill = fillGO.AddComponent<Image>();
        _wispBarFill.rectTransform.SetParent(_wispBar, false);
        _wispBarFill.rectTransform.anchorMin = Vector2.zero; _wispBarFill.rectTransform.anchorMax = Vector2.one;
        _wispBarFill.rectTransform.sizeDelta = Vector2.zero;
        _wispBarFill.rectTransform.pivot     = new Vector2(0f, 0.5f);
        _wispBarFill.color = new Color(0.6f, 0.3f, 1f, 0.85f);

        // Label
        var lblGO = new GameObject("WispLabel");
        _wispBarText = lblGO.AddComponent<Text>();
        _wispBarText.rectTransform.SetParent(_wispBar, false);
        _wispBarText.rectTransform.anchorMin = Vector2.zero; _wispBarText.rectTransform.anchorMax = Vector2.one;
        _wispBarText.rectTransform.sizeDelta = Vector2.zero;
        _wispBarText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _wispBarText.fontSize  = 11;
        _wispBarText.fontStyle = FontStyle.Bold;
        _wispBarText.alignment = TextAnchor.MiddleCenter;
        _wispBarText.color     = Color.white;
        _wispBarText.text      = "WISP";

        _wispBar.gameObject.SetActive(false);
    }

    // Circle sprite helper 

    private void SetCircle(Image img)
    {
        if (_circleSpr == null)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            float c = S * 0.5f, rad = c - 1f;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f,
                    Mathf.Clamp01(rad - Vector2.Distance(new Vector2(x,y), new Vector2(c,c)) + 0.5f)));
            tex.Apply();
            _circleSpr = Sprite.Create(tex, new Rect(0,0,S,S), Vector2.one * 0.5f);
        }
        img.sprite = _circleSpr;
    }
}