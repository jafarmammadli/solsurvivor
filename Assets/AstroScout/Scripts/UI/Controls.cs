using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstroScout
{
    // On-screen joystick (left thumb).
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob, ring;
        int pointer = -99;
        Vector2 center;
        const float Radius = 130f;   // thumb travel: about 8 mm on a 6-inch phone
        const float Dead = 0.15f;    // a resting thumb doesn't creep or cancel a scan
        public static readonly Vector2 Rest = new Vector2(260, 250);

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != -99) return;
            pointer = e.pointerId;
            Vector2 lp; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out lp);
            center = lp;
            ring.anchoredPosition = center; knob.anchoredPosition = center;
            ring.gameObject.SetActive(true);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            Vector2 lp; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out lp);
            Vector2 d = Vector2.ClampMagnitude(lp - center, Radius);
            knob.anchoredPosition = center + d;
            float m = d.magnitude / Radius;
            GameInput.UIStick = m < Dead ? Vector2.zero : d.normalized * ((m - Dead) / (1f - Dead));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -99; GameInput.UIStick = Vector2.zero;
            ring.anchoredPosition = knob.anchoredPosition = Rest;
        }

        void OnDisable() { pointer = -99; GameInput.UIStick = Vector2.zero; }
    }

    // Button that reports "held" (jump / jetpack).
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> onChange;
        bool down;
        public void OnPointerDown(PointerEventData e) { down = true; transform.localScale = Vector3.one * 0.92f; if (onChange != null) onChange(true); }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { if (down && e.pointerId < 0) Release(); }
        void Release() { if (!down) return; down = false; transform.localScale = Vector3.one; if (onChange != null) onChange(false); }
        void OnDisable() { Release(); }
    }

    // Transparent area behind the HUD: drag to turn the camera, pinch (or wheel) to zoom.
    public class CamPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        readonly Dictionary<int, Vector2> pts = new Dictionary<int, Vector2>();
        float lastPinch;

        public void OnPointerDown(PointerEventData e)
        {
            pts[e.pointerId] = e.position;
            if (pts.Count == 2) lastPinch = PinchDist();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!pts.ContainsKey(e.pointerId)) return;
            float scale = UI.Canvas != null ? Mathf.Max(0.01f, UI.Canvas.scaleFactor) : 1f;
            if (pts.Count == 1)
            {
                GameInput.UICamDelta += e.delta / scale * 0.9f;
            }
            pts[e.pointerId] = e.position;
            if (pts.Count == 2)
            {
                float d = PinchDist();
                GameInput.UIZoom -= (d - lastPinch) / scale * 0.004f;
                lastPinch = d;
            }
        }

        public void OnPointerUp(PointerEventData e) { pts.Remove(e.pointerId); if (pts.Count == 2) lastPinch = PinchDist(); }

        float PinchDist()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero; int i = 0;
            foreach (var kv in pts) { if (i == 0) a = kv.Value; else b = kv.Value; i++; }
            return (a - b).magnitude;
        }

        void OnDisable() { pts.Clear(); }
    }
}
