using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FishingSim
{
    /// <summary>Touch target that reports holding and tapping, and shrinks a little while pressed.</summary>
    public class Press : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public bool Held { get; private set; }
        public Action tapped;
        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerClick(PointerEventData e) => tapped?.Invoke();
        void OnDisable() { Held = false; transform.localScale = Vector3.one; }
        void Update() => transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (Held ? .93f : 1), Time.unscaledDeltaTime * 18);
    }

    /// <summary>Thumb stick. The knob follows the finger up to the rim.</summary>
    public class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public Vector2 Value { get; private set; }
        const float Radius = 92;
        public void OnPointerDown(PointerEventData e) => OnDrag(e);
        public void OnPointerUp(PointerEventData e) => Value = Vector2.zero;
        void OnDisable() => Value = Vector2.zero;
        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            p -= ((RectTransform)transform).rect.center;
            var v = Vector2.ClampMagnitude(p / Radius, 1);
            Value = v.magnitude < .12f ? Vector2.zero : v;
        }
        public void Show(Vector2 v) => knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, v * Radius, Time.unscaledDeltaTime * 22);
    }

    /// <summary>Empty area behind the controls. Dragging it turns the camera.</summary>
    public class LookArea : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e) => CameraRig.Instance.drag += e.delta * (150f / Screen.height);
    }

    /// <summary>Shared drawing helpers. Anchors are explicit, so nothing depends on layout groups.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(.020f, .045f, .065f, .95f), Glass = new Color(.015f, .040f, .060f, .42f), Hair = new Color(1, 1, 1, .11f);
        public static readonly Color White = new Color(.97f, .98f, .98f), Soft = new Color(.66f, .75f, .79f), Accent = new Color(1f, .52f, .28f), Mint = new Color(.45f, .88f, .74f), Alert = new Color(.98f, .34f, .28f), Gold = new Color(1f, .80f, .42f);
        static Font bold, medium;
        public static Font Bold => bold ? bold : bold = Resources.Load<Font>("Fonts/Poppins-SemiBold");
        public static Font Medium => medium ? medium : medium = Resources.Load<Font>("Fonts/Poppins-Medium");

        public static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(.5f, 1), TR = Vector2.one, ML = new Vector2(0, .5f), MC = Vector2.one / 2, MR = new Vector2(1, .5f), BL = Vector2.zero, BC = new Vector2(.5f, 0), BR = new Vector2(1, 0);

        public static RectTransform Node(string n, Transform p)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(p, false);
            r.gameObject.layer = 5;
            return r;
        }

        public static RectTransform Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }

        public static RectTransform At(RectTransform r, Vector2 anchor, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static Image Img(Transform p, Sprite s, Color c, Vector2 anchor, float x, float y, float w, float h, string name = "Image")
        {
            var i = Node(name, p).gameObject.AddComponent<Image>();
            i.sprite = s;
            i.color = c;
            i.type = s && s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            i.raycastTarget = false;
            At(i.rectTransform, anchor, x, y, w, h);
            return i;
        }

        public static Image Icon(Transform p, string icon, Color c, Vector2 anchor, float x, float y, float size) => Img(p, Effects.Icon(icon), c, anchor, x, y, size, size, "Icon " + icon);

        public static Text Label(Transform p, string s, int size, Color c, Vector2 anchor, float x, float y, float w, float h, TextAnchor a = TextAnchor.MiddleLeft, bool heavy = true, bool shadow = false)
        {
            var t = Node("Text", p).gameObject.AddComponent<Text>();
            t.font = heavy ? Bold : Medium;
            t.fontSize = size;
            t.color = c;
            t.text = s;
            t.alignment = a;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            At(t.rectTransform, anchor, x, y, w, h);
            if (shadow) Soften(t);
            return t;
        }

        /// <summary>Quiet drop shadow that keeps bare text readable over bright water.</summary>
        public static void Soften(Graphic g)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, .02f, .04f, .55f);
            s.effectDistance = new Vector2(0, -2.5f);
        }

        /// <summary>Invisible touch area with an action.</summary>
        public static Press Hit(Graphic g, Action act)
        {
            g.raycastTarget = true;
            var p = g.gameObject.AddComponent<Press>();
            if (act != null) p.tapped = () => { AudioHub.Instance.Play("tick"); act(); };
            return p;
        }

        /// <summary>Filled call-to-action, or a quiet outline when it is not the main choice.</summary>
        public static Press Button(Transform p, string s, string icon, bool main, Vector2 anchor, float x, float y, float w, float h, Action act, bool enabled = true)
        {
            int r = Mathf.RoundToInt(Mathf.Min(18, h / 2));
            var i = Img(p, Effects.Rounded(r), main ? enabled ? Accent : new Color(1, 1, 1, .08f) : new Color(1, 1, 1, .045f), anchor, x, y, w, h, "Button " + s);
            if (!main) Fill(Img(i.transform, Effects.Rounded(r, 1.5f), new Color(1, 1, 1, enabled ? .26f : .10f), MC, 0, 0, 0, 0).rectTransform);
            var c = !enabled ? new Color(1, 1, 1, .38f) : main ? new Color(.10f, .035f, .01f) : White;
            int size = Mathf.RoundToInt(Mathf.Clamp(h * .36f, 22, 34));
            float textW = s.Length * size * .60f, total = textW + (icon != null ? size * 1.7f : 0);
            if (icon != null) Icon(i.transform, icon, c, MC, -total / 2 + size * .6f, 0, size * 1.25f);
            Label(i.transform, s, size, c, MC, icon != null ? size * .8f : 0, 0, w - 24, h, TextAnchor.MiddleCenter);
            if (enabled) return Hit(i, act);
            return null;
        }

        public static void Rule(Transform p, float y, float inset = 0)
        {
            var r = Img(p, null, Hair, TL, 0, 0, 0, 1.5f, "Rule").rectTransform;
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, y - 1.5f);
            r.offsetMax = new Vector2(-inset, y);
        }

        /// <summary>Thin progress line. Returns the fill; size it with SetBar.</summary>
        public static Image Bar(Transform p, Vector2 anchor, float x, float y, float w, float h, Color c)
        {
            int r = Mathf.Max(2, Mathf.RoundToInt(h / 2));
            var b = Img(p, Effects.Rounded(r), new Color(1, 1, 1, .17f), anchor, x, y, w, h, "Bar");
            return Img(b.transform, Effects.Rounded(r), c, ML, 0, 0, w, h, "Fill");
        }

        public static void SetBar(Image i, float v)
        {
            var full = ((RectTransform)i.transform.parent).sizeDelta;
            i.rectTransform.sizeDelta = new Vector2(v <= .001f ? 0 : Mathf.Lerp(full.y, full.x, Mathf.Clamp01(v)), full.y);
        }

        public static RectTransform Scroll(Transform p, float left, float top, float right, float bottom)
        {
            var view = Fill(Node("Scroll", p));
            view.offsetMin = new Vector2(left, bottom);
            view.offsetMax = new Vector2(-right, -top);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            var c = Node("Content", view);
            c.anchorMin = new Vector2(0, 1);
            c.anchorMax = Vector2.one;
            c.pivot = new Vector2(.5f, 1);
            c.offsetMin = c.offsetMax = Vector2.zero;
            var s = view.gameObject.AddComponent<ScrollRect>();
            s.content = c;
            s.viewport = view;
            s.horizontal = false;
            s.scrollSensitivity = 40;
            return c;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var g = t.GetChild(i).gameObject;
                g.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(g); else UnityEngine.Object.DestroyImmediate(g);
            }
        }
    }
}
