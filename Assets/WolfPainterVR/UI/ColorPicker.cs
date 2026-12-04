using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace WolfPainterVR.UI
{
    /// <summary>A runtime HSV color wheel with brightness, alpha and RGBA hex input.</summary>
    [UxmlElement]
    public partial class ColorPicker : BaseField<Color>
    {
        private const float MarkerSize = 14f;
        private const float WheelPadding = 8f;
        private readonly VisualElement wheel;
        private readonly VisualElement marker;
        private readonly VisualElement swatch;
        private readonly Slider brightness;
        private readonly Slider alpha;
        private readonly TextField hex;
        private readonly VisualElement brightnessTrack;
        private readonly VisualElement alphaTrack;
        private float hue;
        private float saturation;
        private float brightnessValue = 1f;
        private float size = 224f;
        private int capturedPointer = -1;

        [CreateProperty]
        public override Color value
        {
            get => base.value;
            set => base.value = ClampColor(value);
        }

        // UXML's generator requires a non-virtual attribute accessor.
        [UxmlAttribute("value")]
        private Color uxmlValue
        {
            get => value;
            set => this.value = value;
        }

        /// <summary>Diameter in panel units. The rest of the control follows its container width.</summary>
        [UxmlAttribute, CreateProperty]
        public float wheelSize
        {
            get => size;
            set
            {
                size = Mathf.Clamp(float.IsNaN(value) ? 224f : value, 96f, 512f);
                if (wheel == null)
                    return;
                wheel.style.width = size;
                wheel.style.height = size;
            }
        }

        public ColorPicker() : this(new VisualElement()) { }

        private ColorPicker(VisualElement input) : base(null, input)
        {
            AddToClassList("color-picker");
            style.flexDirection = FlexDirection.Column;
            style.flexShrink = 0;
            style.minWidth = 240;
            labelElement.style.marginBottom = 6;
            input.style.flexDirection = FlexDirection.Column;
            input.style.flexGrow = 1;

            wheel = new VisualElement { name = "hue-saturation-wheel", focusable = true };
            wheel.AddToClassList("color-picker__wheel");
            wheel.tooltip = "Hue around the wheel, saturation from center to edge. Arrow keys adjust the selection; Shift makes larger steps.";
            wheel.style.width = size;
            wheel.style.height = size;
            wheel.style.alignSelf = Align.Center;
            wheel.style.flexShrink = 0;
            wheel.generateVisualContent += DrawWheel;
            wheel.RegisterCallback<GeometryChangedEvent>(_ => PositionMarker());
            wheel.RegisterCallback<PointerDownEvent>(OnPointerDown);
            wheel.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            wheel.RegisterCallback<PointerUpEvent>(OnPointerUp);
            wheel.RegisterCallback<PointerCancelEvent>(evt => ReleasePointer(evt.pointerId));
            wheel.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.pointerId == capturedPointer)
                    capturedPointer = -1;
            });
            wheel.RegisterCallback<DetachFromPanelEvent>(_ => ReleasePointer(capturedPointer));
            wheel.RegisterCallback<KeyDownEvent>(OnKeyDown);
            input.Add(wheel);

            marker = new VisualElement { name = "color-marker", pickingMode = PickingMode.Ignore };
            marker.style.position = Position.Absolute;
            marker.style.width = MarkerSize;
            marker.style.height = MarkerSize;
            marker.style.borderLeftWidth = marker.style.borderRightWidth = 2;
            marker.style.borderTopWidth = marker.style.borderBottomWidth = 2;
            marker.style.borderLeftColor = marker.style.borderRightColor = Color.white;
            marker.style.borderTopColor = marker.style.borderBottomColor = Color.white;
            marker.style.borderTopLeftRadius = marker.style.borderTopRightRadius = MarkerSize;
            marker.style.borderBottomLeftRadius = marker.style.borderBottomRightRadius = MarkerSize;
            marker.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            wheel.Add(marker);

            brightness = MakeSlider("Brightness", "brightness");
            brightnessTrack = PrepareTrack(brightness);
            brightnessTrack.generateVisualContent += ctx => DrawRamp(ctx, brightnessTrack,
                Color.black, Color.HSVToRGB(hue, saturation, 1f), false);
            brightness.RegisterValueChangedCallback(evt =>
            {
                brightnessValue = evt.newValue;
                CommitHsv();
                evt.StopPropagation();
            });
            input.Add(brightness);

            alpha = MakeSlider("Alpha", "alpha");
            alphaTrack = PrepareTrack(alpha);
            alphaTrack.generateVisualContent += ctx =>
            {
                var transparent = base.value;
                transparent.a = 0f;
                var opaque = transparent;
                opaque.a = 1f;
                DrawRamp(ctx, alphaTrack, transparent, opaque, true);
            };
            alpha.RegisterValueChangedCallback(evt =>
            {
                CommitHsv();
                evt.StopPropagation();
            });
            input.Add(alpha);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 8;
            row.style.alignItems = Align.Center;
            swatch = new VisualElement { name = "color-preview", pickingMode = PickingMode.Ignore };
            swatch.style.width = 48;
            swatch.style.height = 28;
            swatch.style.marginRight = 8;
            swatch.generateVisualContent += ctx => DrawRamp(ctx, swatch, base.value, base.value, true);
            row.Add(swatch);

            hex = new TextField("RGBA") { name = "hex", isDelayed = true, maxLength = 9 };
            hex.tooltip = "#RRGGBBAA, or #RRGGBB to keep the current alpha. Press Enter to apply.";
            hex.style.flexGrow = 1;
            hex.labelElement.style.minWidth = 52;
            hex.labelElement.style.width = 52;
            hex.RegisterValueChangedCallback(evt =>
            {
                var text = evt.newValue.Trim().TrimStart('#');
                if ((text.Length == 6 || text.Length == 8) &&
                    ColorUtility.TryParseHtmlString("#" + text, out var parsed))
                {
                    if (text.Length == 6)
                        parsed.a = base.value.a;
                    value = parsed;
                }
                Refresh(); // Normalize valid input and restore the current value on invalid input.
                evt.StopPropagation();
            });
            row.Add(hex);
            input.Add(row);
            SetValueWithoutNotify(Color.white);
        }

        public override void SetValueWithoutNotify(Color newValue)
        {
            newValue = ClampColor(newValue);
            base.SetValueWithoutNotify(newValue);
            Color.RGBToHSV(newValue, out var h, out var s, out brightnessValue);
            // Hue is undefined for gray; hue and saturation are undefined for black.
            // Keep them so changing brightness/alpha doesn't erase the wheel selection.
            if (brightnessValue > 0f)
                saturation = s;
            if (s > 0f && brightnessValue > 0f)
                hue = h;
            if (wheel != null && hex != null)
                Refresh();
        }

        private static Slider MakeSlider(string label, string name)
        {
            var slider = new Slider(label, 0f, 1f) { name = name, showInputField = true };
            slider.style.marginTop = 8;
            slider.style.minHeight = 24;
            slider.labelElement.style.minWidth = 76;
            slider.labelElement.style.width = 76;
            return slider;
        }

        private static VisualElement PrepareTrack(Slider slider)
        {
            var track = slider.Q<VisualElement>("unity-tracker");
            track.style.height = 14;
            track.style.backgroundColor = Color.clear;
            var thumb = slider.Q<VisualElement>("unity-dragger");
            thumb.style.height = 22;
            thumb.style.width = 10;
            thumb.style.marginTop = -11;
            return track;
        }

        private void CommitHsv()
        {
            var color = Color.HSVToRGB(hue, saturation, brightnessValue);
            color.a = alpha.value;
            value = color;
            // At zero brightness, moving around the wheel doesn't change RGB, but still moves the marker.
            Refresh();
        }

        private void Refresh()
        {
            brightness.SetValueWithoutNotify(brightnessValue);
            alpha.SetValueWithoutNotify(base.value.a);
            hex.SetValueWithoutNotify("#" + ColorUtility.ToHtmlStringRGBA(base.value));
            wheel.MarkDirtyRepaint();
            brightnessTrack.MarkDirtyRepaint();
            alphaTrack.MarkDirtyRepaint();
            swatch.MarkDirtyRepaint();
            PositionMarker();
        }

        private float WheelRadius => Mathf.Max(0f, Mathf.Min(wheel.contentRect.width,
            wheel.contentRect.height) * 0.5f - WheelPadding);

        private void PositionMarker()
        {
            if (marker == null)
                return;
            var angle = hue * Mathf.PI * 2f;
            var center = wheel.contentRect.center;
            marker.style.left = center.x + Mathf.Cos(angle) * saturation * WheelRadius - MarkerSize * 0.5f;
            marker.style.top = center.y - Mathf.Sin(angle) * saturation * WheelRadius - MarkerSize * 0.5f;
        }

        private void SelectPosition(Vector2 position)
        {
            var delta = position - wheel.contentRect.center;
            if (WheelRadius <= 0f)
                return;
            saturation = Mathf.Clamp01(delta.magnitude / WheelRadius);
            if (delta.sqrMagnitude > 0.001f)
                hue = Mathf.Repeat(Mathf.Atan2(-delta.y, delta.x) / (Mathf.PI * 2f), 1f);
            CommitHsv();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!enabledInHierarchy || evt.button != 0 || capturedPointer != -1 ||
                Vector2.Distance(evt.localPosition, wheel.contentRect.center) > WheelRadius + 2f)
                return;
            capturedPointer = evt.pointerId;
            wheel.CapturePointer(capturedPointer);
            wheel.Focus();
            SelectPosition(evt.localPosition);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != capturedPointer || !enabledInHierarchy)
                return;
            SelectPosition(evt.localPosition);
            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != capturedPointer)
                return;
            SelectPosition(evt.localPosition);
            ReleasePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void ReleasePointer(int pointerId)
        {
            if (capturedPointer < 0 || pointerId != capturedPointer)
                return;
            capturedPointer = -1;
            if (wheel.HasPointerCapture(pointerId))
                wheel.ReleasePointer(pointerId);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            var step = evt.shiftKey ? 0.1f : 0.01f;
            switch (evt.keyCode)
            {
                case KeyCode.LeftArrow: hue = Mathf.Repeat(hue - step, 1f); break;
                case KeyCode.RightArrow: hue = Mathf.Repeat(hue + step, 1f); break;
                case KeyCode.DownArrow: saturation = Mathf.Clamp01(saturation - step); break;
                case KeyCode.UpArrow: saturation = Mathf.Clamp01(saturation + step); break;
                default: return;
            }
            CommitHsv();
            evt.StopPropagation();
        }

        private void DrawWheel(MeshGenerationContext ctx)
        {
            const int segments = 120;
            var radius = WheelRadius;
            if (radius <= 1f)
                return;
            var center = wheel.contentRect.center;
            var mesh = ctx.Allocate(1 + segments * 2, segments * 9);
            mesh.SetNextVertex(VertexAt(center, new Color(brightnessValue, brightnessValue, brightnessValue, 1f)));
            for (int i = 0; i < segments; i++)
            {
                var h = (float)i / segments;
                var angle = h * Mathf.PI * 2f;
                var direction = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                var color = Color.HSVToRGB(h, 1f, brightnessValue);
                mesh.SetNextVertex(VertexAt(center + direction * radius, color));
                color.a = 0f;
                mesh.SetNextVertex(VertexAt(center + direction * (radius + 1f), color));
            }
            for (int i = 0; i < segments; i++)
            {
                var a = (ushort)(1 + i * 2);
                var b = (ushort)(1 + (i + 1) % segments * 2);
                // Clockwise winding in UI coordinates (Y grows downwards).
                mesh.SetNextIndex(0); mesh.SetNextIndex(b); mesh.SetNextIndex(a);
                mesh.SetNextIndex(a); mesh.SetNextIndex(b); mesh.SetNextIndex((ushort)(b + 1));
                mesh.SetNextIndex(a); mesh.SetNextIndex((ushort)(b + 1)); mesh.SetNextIndex((ushort)(a + 1));
            }
        }

        private static void DrawRamp(MeshGenerationContext ctx, VisualElement element,
            Color left, Color right, bool checkerboard)
        {
            var rect = element.contentRect;
            if (rect.width <= 0f || rect.height <= 0f)
                return;
            int columns = checkerboard ? Mathf.Clamp(Mathf.CeilToInt(rect.width / 8f), 1, 128) : 1;
            int rows = checkerboard ? Mathf.Clamp(Mathf.CeilToInt(rect.height / 8f), 1, 16) : 1;
            var mesh = ctx.Allocate(columns * rows * 4, columns * rows * 6);
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                float t0 = (float)x / columns, t1 = (float)(x + 1) / columns;
                var c0 = Color.Lerp(left, right, t0);
                var c1 = Color.Lerp(left, right, t1);
                if (checkerboard)
                {
                    var shade = (x + y) % 2 == 0 ? 0.72f : 0.4f;
                    var background = new Color(shade, shade, shade, 1f);
                    c0 = Color.Lerp(background, new Color(c0.r, c0.g, c0.b, 1f), c0.a);
                    c1 = Color.Lerp(background, new Color(c1.r, c1.g, c1.b, 1f), c1.a);
                }
                float x0 = rect.xMin + t0 * rect.width, x1 = rect.xMin + t1 * rect.width;
                float y0 = rect.yMin + (float)y / rows * rect.height;
                float y1 = rect.yMin + (float)(y + 1) / rows * rect.height;
                mesh.SetNextVertex(VertexAt(new Vector2(x0, y0), c0));
                mesh.SetNextVertex(VertexAt(new Vector2(x1, y0), c1));
                mesh.SetNextVertex(VertexAt(new Vector2(x1, y1), c1));
                mesh.SetNextVertex(VertexAt(new Vector2(x0, y1), c0));
                var index = (ushort)((y * columns + x) * 4);
                mesh.SetNextIndex(index); mesh.SetNextIndex((ushort)(index + 1)); mesh.SetNextIndex((ushort)(index + 2));
                mesh.SetNextIndex(index); mesh.SetNextIndex((ushort)(index + 2)); mesh.SetNextIndex((ushort)(index + 3));
            }
        }

        private static Vertex VertexAt(Vector2 position, Color color) => new Vertex
        {
            position = new Vector3(position.x, position.y, Vertex.nearZ),
            tint = color
        };

        private static Color ClampColor(Color color) => new Color(
            float.IsNaN(color.r) ? 0f : Mathf.Clamp01(color.r),
            float.IsNaN(color.g) ? 0f : Mathf.Clamp01(color.g),
            float.IsNaN(color.b) ? 0f : Mathf.Clamp01(color.b),
            float.IsNaN(color.a) ? 1f : Mathf.Clamp01(color.a));
    }
}
