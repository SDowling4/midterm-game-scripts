using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Plays an intro sequence on a black screen:
///   1. Screen starts fully black
///   2. Text fades in
///   3. Holds for a moment
///   4. Text fades out
///   5. (Optional) Black background fades out to reveal the game
///
/// SETUP:
///   1. Create a Canvas (GameObject > UI > Canvas).
///   2. Attach this script to the Canvas.
///   3. Hit Play the script should auto-creates everything it needs.

/// </summary>
public class IntroFadeText : MonoBehaviour
{
    [Header("Text Settings")]
    [Tooltip("The text displayed on screen.")]
    public string displayText = "Your Game Title";
    public float fontSize = 60f;
    public Color textColor = Color.white;
    public TMP_FontAsset customFont;

    [Header("Timing")]
    [Tooltip("Seconds to wait before the text starts fading in.")]
    public float initialDelay = 0.5f;
    [Tooltip("Seconds for the text to fully fade in.")]
    public float fadeInDuration = 1.5f;
    [Tooltip("Seconds the text stays fully visible.")]
    public float holdDuration = 2f;
    [Tooltip("Seconds for the text to fade out.")]
    public float fadeOutDuration = 1.5f;
    [Tooltip("Seconds to wait after text fades before background fades.")]
    public float postTextDelay = 0.5f;

    [Header("Background")]
    [Tooltip("If true, the black background also fades out after the text.")]
    public bool fadeOutBackground = true;
    [Tooltip("Seconds for the background to fade out.")]
    public float backgroundFadeDuration = 1f;

    [Header("Options")]
    [Tooltip("Destroy this Canvas when the intro finishes.")]
    public bool destroyOnComplete = true;
    [Tooltip("Allow the player to skip by pressing any key.")]
    public bool allowSkip = true;

    // Private
    private Image backgroundImage;
    private TextMeshProUGUI textComponent;
    private bool isSkipping;

    private void Start()
    {
        SetupUI();
        StartCoroutine(PlayIntroSequence());
    }

    private void Update()
    {
        if (allowSkip && !isSkipping && Input.anyKeyDown)
        {
            isSkipping = true;
        }
    }

    // UI Setup

    private void SetupUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = gameObject.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // render on top of everything

        if (GetComponent<CanvasScaler>() == null)
        {
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        //  Black Background 
        GameObject bgObj = new GameObject("IntroBackground");
        bgObj.transform.SetParent(transform, false);

        backgroundImage = bgObj.AddComponent<Image>();
        backgroundImage.color = Color.black;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        //  Text 
        GameObject textObj = new GameObject("IntroText");
        textObj.transform.SetParent(transform, false);

        textComponent = textObj.AddComponent<TextMeshProUGUI>();
        textComponent.text = displayText;
        textComponent.fontSize = fontSize;
        textComponent.color = new Color(textColor.r, textColor.g, textColor.b, 0f); // start invisible
        textComponent.alignment = TextAlignmentOptions.Center;

        if (customFont != null)
            textComponent.font = customFont;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    //  Intro Sequence 

    private IEnumerator PlayIntroSequence()
    {
        // Initial delay
        yield return WaitOrSkip(initialDelay);

        // Fade text in
        yield return FadeText(0f, 1f, fadeInDuration);

        // Hold
        yield return WaitOrSkip(holdDuration);

        // Fade text out
        yield return FadeText(1f, 0f, fadeOutDuration);

        // Post-text delay
        yield return WaitOrSkip(postTextDelay);

        // Fade background out
        if (fadeOutBackground)
            yield return FadeBackground(1f, 0f, backgroundFadeDuration);

        // Cleanup
        if (destroyOnComplete)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    //  Fade Helpers 

    private IEnumerator FadeText(float fromAlpha, float toAlpha, float duration)
    {
        float elapsed = 0f;
        Color c = textComponent.color;

        while (elapsed < duration)
        {
            if (isSkipping) { duration = 0f; break; }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t); // smoothstep easing

            c.a = Mathf.Lerp(fromAlpha, toAlpha, t);
            textComponent.color = c;
            yield return null;
        }

        c.a = toAlpha;
        textComponent.color = c;
    }

    private IEnumerator FadeBackground(float fromAlpha, float toAlpha, float duration)
    {
        float elapsed = 0f;
        Color c = backgroundImage.color;

        while (elapsed < duration)
        {
            if (isSkipping) { duration = 0f; break; }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t); // smoothstep easing

            c.a = Mathf.Lerp(fromAlpha, toAlpha, t);
            backgroundImage.color = c;
            yield return null;
        }

        c.a = toAlpha;
        backgroundImage.color = c;
    }

    private IEnumerator WaitOrSkip(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (isSkipping) yield break;
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
}