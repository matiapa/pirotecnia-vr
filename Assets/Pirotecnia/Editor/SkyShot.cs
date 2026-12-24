using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Pirotecnia.EditorTools
{
    /// <summary>Foto de un efecto en edit mode, sobre negro, desde 80 m y con 60° de campo visual.</summary>
    public sealed class SkyShot : IDisposable
    {
        public const float Distance = 80f;

        readonly RenderTexture target;
        readonly Texture2D pixels;
        Vector3 eye = new Vector3(0f, 0f, -Distance);
        Camera camera;

        public SkyShot(int size)
        {
            target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            pixels = new Texture2D(size, size, TextureFormat.RGBA32, false);
        }

        /// <summary>
        /// Cada foto usa una cámara nueva: en edit mode no avanza el frame y la anterior
        /// volvería a dibujar lo que ya tenía encolado.
        /// </summary>
        public Camera Camera
        {
            get
            {
                if (camera != null) return camera;
                var go = new GameObject("Cámara de capturas") { hideFlags = HideFlags.HideAndDontSave };
                camera = go.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.fieldOfView = 60f;
                camera.farClipPlane = 1000f;
                camera.targetTexture = target;
                go.transform.position = eye;
                return camera;
            }
        }

        /// <summary>Encuadra el efecto y devuelve dónde ponerlo.</summary>
        public Vector3 Frame(EffectDef def)
        {
            float y = 0f;
            if (def.IsCarrier) y = 20f;
            else if (def.pattern == StarPattern.Willow) y = -13f;
            else if (def.pattern == StarPattern.Horsetail) y = 2f;
            eye = new Vector3(0f, y, -Distance);
            Camera.transform.position = eye;
            return Vector3.zero;
        }

        public Color32[] Render()
        {
            Camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            RenderTexture.active = previous;
            Object.DestroyImmediate(camera.gameObject);
            camera = null;
            var result = pixels.GetPixels32();
            for (int i = 0; i < result.Length; i++) result[i].a = 255;
            return result;
        }

        public void Dispose()
        {
            if (camera != null) Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
        }
    }
}
