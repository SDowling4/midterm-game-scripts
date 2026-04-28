using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
    [Header("Drag These In")]
    public GameObject player;
    public string sceneToLoad = "";
    public Image fadeOverlay;
    public ParticleSystem portalParticles;

    [Header("Settings")]
    public float fadeDuration = 1f;
    public Color particleColor = Color.cyan;

    [Header("Spin Settings")]
    public float spinSpeed = 90f;

    private bool triggered = false;

    private void Start()
    {
        if (fadeOverlay != null)
        {
            Color c = fadeOverlay.color;
            c.a = 0f;
            fadeOverlay.color = c;
        }

        if (portalParticles != null)
        {
            var main = portalParticles.main;
            main.startColor = particleColor;
        }
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == player && !triggered)
        {
            triggered = true;
            StartCoroutine(FadeAndLoad());
        }
    }

    private IEnumerator FadeAndLoad()
    {
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            if (fadeOverlay != null)
            {
                Color c = fadeOverlay.color;
                c.a = Mathf.Clamp01(timer / fadeDuration);
                fadeOverlay.color = c;
            }
            yield return null;
        }

        SceneManager.LoadScene(sceneToLoad);
    }
}