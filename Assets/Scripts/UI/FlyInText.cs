using System.Collections;
using TMPro;
using UnityEngine;

public class FlyInText : MonoBehaviour
{
    public enum Direction { Left, Right, Top, Bottom }

    [Header("Motion")]
    public Direction enterFrom = Direction.Left;
    public Direction exitTo = Direction.Right;
    public float flyInTime = 0.6f;
    public float holdTime = 2f;
    public float flyOutTime = 0.6f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Options")]
    public bool playOnStart = true;
    public bool useUnscaledTime = true;
    public float margin = 100f;
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private TextMeshProUGUI fgText;
    [SerializeField] AudioSource audioSource;

    RectTransform rect;
    RectTransform canvasRect;
    TMP_Text tmp;
    CanvasGroup group;
    Coroutine routine;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        tmp = GetComponentInChildren<TMP_Text>();

        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f; // hidden until the animation starts
    }

    void Start()
    {
        if (playOnStart) Show("Penis!");
    }

    public void Show(string pText)
    {
        if (routine != null) StopCoroutine(routine);
        
        if(audioSource!=null)
        {
            audioSource.Play();
        }
        
        text.text = pText;
        fgText.text = pText;
        routine = StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        group.alpha = 0f;
        yield return null; // wait a frame so Canvas/Scaler/TMP have finished layout

        Canvas.ForceUpdateCanvases();
        if (tmp != null) tmp.ForceMeshUpdate();
        canvasRect = GetComponentInParent<Canvas>().rootCanvas.GetComponent<RectTransform>();

        // Force centered anchors/pivot, keeping the current size
        Vector2 size = rect.rect.size;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Vector2 start = OffscreenPosition(enterFrom);
        Vector2 end = OffscreenPosition(exitTo);

        rect.anchoredPosition = start;
        group.alpha = 1f;

        yield return Move(start, Vector2.zero, flyInTime);

        float t = 0f;
        while (t < holdTime) { t += Delta(); yield return null; }

        yield return Move(Vector2.zero, end, flyOutTime);

        group.alpha = 0f;
        routine = null;
    }

    IEnumerator Move(Vector2 from, Vector2 to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Delta();
            rect.anchoredPosition = Vector2.LerpUnclamped(from, to, ease.Evaluate(Mathf.Clamp01(t / duration)));
            yield return null;
        }
        rect.anchoredPosition = to;
    }

    float Delta() => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    Vector2 OffscreenPosition(Direction dir)
    {
        Vector2 half = canvasRect.rect.size * 0.5f;
        Vector2 size = rect.rect.size;

        if (tmp != null)
        {
            size.x = Mathf.Max(size.x, tmp.preferredWidth);
            size.y = Mathf.Max(size.y, tmp.preferredHeight);
        }

        switch (dir)
        {
            case Direction.Left:   return new Vector2(-(half.x + size.x * 0.5f + margin), 0);
            case Direction.Right:  return new Vector2(half.x + size.x * 0.5f + margin, 0);
            case Direction.Top:    return new Vector2(0, half.y + size.y * 0.5f + margin);
            default:               return new Vector2(0, -(half.y + size.y * 0.5f + margin));
        }
    }
}