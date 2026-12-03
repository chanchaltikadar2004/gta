using UnityEngine;
using UnityEngine.UI;

namespace GtaCity
{
    /// <summary>
    /// Shared helpers for URP materials, runtime fonts, and procedural geometry creation.
    /// </summary>
    public static class GameUtils
    {
        private static Shader _cachedLitShader;
        private static Shader _cachedUnlitShader;
        private static Font _cachedFont;

        public static Shader LitShader
        {
            get
            {
                if (_cachedLitShader == null)
                {
                    _cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
                    if (_cachedLitShader == null)
                        _cachedLitShader = Shader.Find("Standard");
                }
                return _cachedLitShader;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (_cachedUnlitShader == null)
                {
                    _cachedUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (_cachedUnlitShader == null)
                        _cachedUnlitShader = Shader.Find("Unlit/Color");
                    if (_cachedUnlitShader == null)
                        _cachedUnlitShader = LitShader;
                }
                return _cachedUnlitShader;
            }
        }

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_cachedFont == null)
                        _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
                return _cachedFont;
            }
        }

        public static Material CreateLitMaterial(Color color, float smoothness = 0.35f, float metallic = 0.0f)
        {
            var mat = new Material(LitShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material CreateEmissiveMaterial(Color baseColor, Color emissionColor, float intensity = 2f)
        {
            var mat = CreateLitMaterial(baseColor, 0.5f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            Color hdr = emissionColor * intensity;
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", hdr);
            return mat;
        }

        public static GameObject CreatePart(
            string name,
            PrimitiveType primitive,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
                renderer.sharedMaterial = material;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying)
                        Object.Destroy(col);
                    else
                        Object.DestroyImmediate(col);
                }
            }
            return go;
        }

        public static Text CreateUIText(
            Transform parent,
            string name,
            string text,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            FontStyle fontStyle = FontStyle.Bold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var t = go.GetComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = alignment;
            t.color = color;
            t.fontStyle = fontStyle;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Image CreateUIImage(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }
    }
}
