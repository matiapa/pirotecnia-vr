using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Luces de colores de los frentes: dos tandas que se turnan, despacio (sin parpadeo fuerte).</summary>
    public sealed class Twinkle : MonoBehaviour
    {
        public Renderer[] strings;
        public float seconds = 1.3f;

        static readonly int Emission = Shader.PropertyToID("_Emission");
        MaterialPropertyBlock block;

        void Update()
        {
            block ??= new MaterialPropertyBlock();
            for (int i = 0; i < strings.Length; i++)
            {
                float wave = Mathf.Sin((Time.time / seconds + i / (float)strings.Length) * Mathf.PI * 2f);
                block.SetFloat(Emission, Mathf.Lerp(.5f, 2.4f, Mathf.SmoothStep(-1f, 1f, wave) * .5f + .5f));
                strings[i].SetPropertyBlock(block);
            }
        }
    }
}
