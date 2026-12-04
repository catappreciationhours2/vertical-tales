using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Drop this on any object in your GAME scene. When the scene starts it fades in from black,
// so the cutscene -> game transition feels smooth. It builds its own black overlay, no setup needed.
public class SceneFadeIn : MonoBehaviour
{
    [SerializeField] private float duration = 2f;

    private IEnumerator Start()
    {
        GameObject canvasGO = new GameObject("FadeInOverlay");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject imageGO = new GameObject("Black");
        imageGO.transform.SetParent(canvasGO.transform, false);
        Image img = imageGO.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;

        RectTransform rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            img.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / duration));
            yield return null;
        }

        Destroy(canvasGO);
    }
}
