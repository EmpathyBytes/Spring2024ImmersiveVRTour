using UnityEngine;
using UnityEngine.EventSystems;

public class ZoomButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [SerializeField]
    private MapPanner panner;

    [SerializeField]
    private float zoomFactor;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (zoomFactor == 0)
            panner.Center();
        else
            panner.BeginZoom(zoomFactor);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (zoomFactor != 0)
            panner.EndZoom();
    }

    public void OnDrag(PointerEventData eventData) { }
}
