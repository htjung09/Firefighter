using System;
using UnityEngine;

namespace Firefighter
{
    internal sealed class WorldWidgets
    {
        public static readonly Color Ink = Color32(13, 24, 38);
        public static readonly Color Card = Color32(28, 46, 65);
        public static readonly Color Border = Color32(62, 84, 103);
        public static readonly Color White = Color32(241, 245, 249);
        public static readonly Color Muted = Color32(175, 193, 207);
        public static readonly Color Orange = Color32(255, 163, 85);
        public static readonly Color Mint = Color32(111, 231, 194);
        public static readonly Color Sky = Color32(120, 190, 255);
        public static readonly Color Danger = Color32(255, 128, 126);

        public const int ButtonLayer = 8;
        private readonly Font font;
        private readonly Material surface;
        private readonly MaterialPropertyBlock tint = new();
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public WorldWidgets()
        {
            font = Resources.Load<Font>("Firefighter/Korean");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            surface = new Material(Resources.Load<Shader>("Firefighter/Surface"));
        }

        public void Release() => UnityEngine.Object.Destroy(surface);

        public static Color Color32(byte r, byte g, byte b) => new UnityEngine.Color32(r, g, b, 255);

        public static Transform Group(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        public GameObject Shape(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 size, Color color,
            Vector3 rotation = default)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = pos;
            item.transform.localRotation = Quaternion.Euler(rotation);
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = surface;
            SetColor(item, color);
            var collider = item.GetComponent<Collider>();
            collider.enabled = false;
            UnityEngine.Object.Destroy(collider);
            return item;
        }

        public void SetColor(GameObject item, Color color)
        {
            tint.SetColor(ColorId, color);
            item.GetComponent<Renderer>().SetPropertyBlock(tint);
        }

        public GameObject Box(Transform parent, string name, float x, float y, float w, float h, Color color, float z = 0f)
            => Shape(parent, name, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, .008f), color);

        public Transform Panel(Transform parent, string name, Vector3 pos, float width, float height, Color accent)
        {
            var root = Group(parent, name, pos);
            Box(root, "Panel edge", 0, 0, width + .012f, height + .012f, Border, .006f);
            Box(root, "Panel", 0, 0, width, height, Ink);
            Box(root, "Accent bar", -width / 2f + .01f, 0, .02f, height, accent, -.006f);
            return root;
        }

        public WorldText Label(Transform parent, string text, float x, float y, float width, float height, float size,
            Color color, bool center = false)
        {
            Transform wrapper = Group(parent, "Label", new Vector3(x, y, -.024f));
            var mesh = wrapper.gameObject.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.fontSize = 82;
            mesh.characterSize = 1f;
            mesh.anchor = center ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            mesh.alignment = center ? TextAlignment.Center : TextAlignment.Left;
            mesh.color = color;
            mesh.lineSpacing = 1.07f;
            var renderer = wrapper.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var label = new WorldText(mesh, renderer, width, height, size);
            label.Set(text);
            return label;
        }

        public WorldButton Button(Transform parent, string text, float x, float y, float width, float height, Color accent,
            Action action)
        {
            var control = Group(parent, text, new Vector3(x, y, -.014f));
            var hit = control.gameObject.AddComponent<BoxCollider>();
            hit.size = new Vector3(width, height, .045f);
            control.gameObject.layer = ButtonLayer;
            var plate = Box(control, "Button", 0, 0, width, height, Card);
            Box(control, "Button marker", -width / 2f + .011f, 0, .018f, height, accent, -.006f);
            var label = Label(control, text, -width / 2f + .036f, height / 2f - .016f, width - .063f, height - .026f,
                .039f, accent);
            var button = control.gameObject.AddComponent<WorldButton>();
            button.Initialize(this, plate, label, action);
            return button;
        }
    }

    internal sealed class WorldText
    {
        private readonly TextMesh mesh;
        private readonly MeshRenderer renderer;
        private readonly float width;
        private readonly float height;
        private readonly float size;
        private string current;

        public WorldText(TextMesh mesh, MeshRenderer renderer, float width, float height, float size)
        {
            this.mesh = mesh;
            this.renderer = renderer;
            this.width = width;
            this.height = height;
            this.size = size;
        }

        public void Set(string value)
        {
            if (current == value)
                return;

            current = value;
            mesh.transform.localScale = Vector3.one;
            mesh.text = "가";
            float sample = Mathf.Max(renderer.localBounds.size.y, .01f);
            float scale = size / sample;
            int maxColumns = Mathf.Max(5, Mathf.FloorToInt(width / (size * 1.05f)));
            mesh.text = Wrap(value, maxColumns);
            Vector3 bounds = renderer.localBounds.size;
            if (bounds.x > .001f)
                scale = Mathf.Min(scale, width / bounds.x);
            if (bounds.y > .001f)
                scale = Mathf.Min(scale, height / bounds.y);
            mesh.transform.localScale = Vector3.one * scale;
        }

        private static string Wrap(string value, int columns)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            var result = new System.Text.StringBuilder(value.Length + 16);
            foreach (string paragraph in value.Split('\n'))
            {
                if (result.Length > 0)
                    result.Append('\n');
                float cursor = 0f;
                foreach (string word in paragraph.Split(' '))
                {
                    float length = 0f;
                    foreach (char c in word)
                        length += c < 128 ? .56f : 1f;
                    if (cursor > 0f && cursor + .42f + length > columns)
                    {
                        result.Append('\n');
                        cursor = 0f;
                    }
                    if (cursor > 0f)
                    {
                        result.Append(' ');
                        cursor += .42f;
                    }
                    result.Append(word);
                    cursor += length;
                }
            }
            return result.ToString();
        }
    }
}
