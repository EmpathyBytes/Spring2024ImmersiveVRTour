using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class MapPanner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField]
    private RectTransform content;

    [SerializeField]
    private RectTransform viewport;

    [SerializeField]
    private InfoCard infoCard;

    [SerializeField]
    private TreeLoader treeLoader;

    [SerializeField]
    private float speed = 600;

    [Header("Drag")]
    [SerializeField]
    private float dragDeceleration = 0.08f;

    [Header("Zoom")]
    [SerializeField]
    private float initialZoom = 0.6f;

    [SerializeField]
    private float maxZoom = 2f;

    [SerializeField]
    private float scrollZoomSpeed = 0.15f;

    [SerializeField]
    private float buttonZoomFactor = 1.25f;

    public float Zoom => content.localScale.x;
    public event Action<float> ZoomChanged;

    private Vector2 direction = Vector2.zero;
    private float zoomFactor = 0;
    private Camera cam;

    private Coroutine flight;
    private bool dragAllowed;
    private bool isDragging;
    private Vector2 lastDragLocal;
    private Vector2 velocity;
    private float lastDragTime;

    public void Center() =>
        CenterOn(new Vector2(content.rect.width * 0.5f, -content.rect.height * 0.5f));

    public void CenterOn(Vector2 contentPoint, Action onDone = null)
    {
        velocity = Vector2.zero;
        if (flight != null)
            StopCoroutine(flight);
        flight = StartCoroutine(Fly(contentPoint, onDone));
    }

    private IEnumerator Fly(Vector2 q, Action onDone)
    {
        infoCard.Hide();
        var from = content.anchoredPosition;
        var to = ClampPosition(
            new Vector2(viewport.rect.width / 2, -viewport.rect.height / 2) - q * Zoom
        );

        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.45f)
        {
            float e = 1 - Mathf.Pow(1 - t, 3);
            content.anchoredPosition = Vector2.Lerp(from, to, e);
            yield return null;
        }
        content.anchoredPosition = to;
        onDone?.Invoke();
    }

    private float MinZoom =>
        Mathf.Max(
            viewport.rect.width / content.rect.width,
            viewport.rect.height / content.rect.height
        );

    private void Start()
    {
        var canvas = viewport.GetComponentInParent<Canvas>().rootCanvas;
        cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        float z = Mathf.Clamp(initialZoom, MinZoom, maxZoom);
        content.localScale = Vector3.one * z;
        content.anchoredPosition = ClampPosition(
            new Vector2(
                viewport.rect.width - content.rect.width * z,
                content.rect.height * z - viewport.rect.height
            ) * 0.5f
        );
        ZoomChanged?.Invoke(z);
    }

    private void Update()
    {
        if (zoomFactor != 0)
            ZoomAt(ViewportCenterOnScreen(), Zoom * Mathf.Pow(zoomFactor, Time.deltaTime));

        if (direction != Vector2.zero)
        {
            var pos = content.anchoredPosition + speed * Time.deltaTime * direction;
            content.anchoredPosition = ClampPosition(pos);
        }
        else if (!isDragging && velocity.sqrMagnitude > 1f)
        {
            float dt = Time.unscaledDeltaTime;
            velocity *= Mathf.Pow(dragDeceleration, dt);
            content.anchoredPosition = ClampPosition(content.anchoredPosition + velocity * dt);
            if (velocity.sqrMagnitude < 1f)
                velocity = Vector2.zero;
        }
    }

    private Vector2 ClampPosition(Vector2 pos)
    {
        float w = content.rect.width * Zoom;
        float h = content.rect.height * Zoom;
        pos.x = Mathf.Clamp(pos.x, viewport.rect.width - w, 0);
        pos.y = Mathf.Clamp(pos.y, 0, h - viewport.rect.height);
        return pos;
    }

    public void ZoomAt(Vector2 screenPoint, float target)
    {
        target = Mathf.Clamp(target, MinZoom, maxZoom);
        if (Mathf.Approximately(target, Zoom))
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            content,
            screenPoint,
            cam,
            out var before
        );
        content.localScale = Vector3.one * target;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            content,
            screenPoint,
            cam,
            out var after
        );

        content.anchoredPosition = ClampPosition(
            content.anchoredPosition + (after - before) * target
        );

        ZoomChanged?.Invoke(target);
    }

    public Vector2 ViewportCenterOnScreen() =>
        RectTransformUtility.WorldToScreenPoint(cam, viewport.TransformPoint(viewport.rect.center));

    public void Begin(Vector2 direction)
    {
        velocity = Vector2.zero;
        this.direction = direction;
        infoCard.Hide();
    }

    public void End() => direction = Vector2.zero;

    public void BeginZoom(float zoomFactor)
    {
        this.zoomFactor = zoomFactor;
        infoCard.Hide();
    }

    public void EndZoom() => zoomFactor = 1;

    public void OnBeginDrag(PointerEventData e)
    {
        var hit = e.pointerPressRaycast.gameObject;
        dragAllowed = hit != null && hit.transform.IsChildOf(viewport);
        if (!dragAllowed)
            return;

        if (flight != null)
        {
            StopCoroutine(flight);
            flight = null;
        }
        infoCard.Hide();
        velocity = Vector2.zero;
        lastDragTime = Time.unscaledTime;
        isDragging = TryGetDragLocalPoint(e, out lastDragLocal);
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragAllowed || !TryGetDragLocalPoint(e, out var cur))
            return;

        if (!isDragging)
        {
            lastDragLocal = cur;
            lastDragTime = Time.unscaledTime;
            isDragging = true;
            return;
        }

        Vector2 delta = cur - lastDragLocal;
        content.anchoredPosition = ClampPosition(content.anchoredPosition + delta);

        float dt = Time.unscaledDeltaTime;
        if (dt > 0.0001f)
            velocity = Vector2.Lerp(velocity, delta / dt, Mathf.Min(1f, dt * 20f));

        lastDragLocal = cur;
        lastDragTime = Time.unscaledTime;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragAllowed)
            return;

        dragAllowed = false;
        isDragging = false;
        if (Time.unscaledTime - lastDragTime > 0.08f)
            velocity = Vector2.zero;
    }

    private bool TryGetDragLocalPoint(PointerEventData e, out Vector2 local)
    {
        var parent = (RectTransform)content.parent;
        if (
            e.pointerCurrentRaycast.isValid
            && e.pointerCurrentRaycast.worldPosition != Vector3.zero
        )
        {
            Vector3 p = parent.InverseTransformPoint(e.pointerCurrentRaycast.worldPosition);
            local = new Vector2(p.x, p.y);
            return true;
        }

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            e.position,
            e.pressEventCamera != null ? e.pressEventCamera : cam,
            out local
        );
    }
}
