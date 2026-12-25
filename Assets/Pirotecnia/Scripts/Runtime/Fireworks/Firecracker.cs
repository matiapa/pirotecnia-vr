using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>El petardo: mecha corta, estallido seco, humo y papelitos.</summary>
    public sealed class Firecracker : Firework
    {
        const float RemainSeconds = 8f, Radius = 2f;

        public float centerY = .033f;
        public Color paper = new Color(.85f, .08f, .05f);

        protected override void OnBurned()
        {
            var at = transform.TransformPoint(new Vector3(0f, centerY, 0f));
            if (TryGetComponent(out XRGrabInteractable grab)) grab.enabled = false;
            if (TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            var renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = false;

            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.Firecracker, at, 1.2f);
            if (FlashLights.Instance != null) FlashLights.Instance.Flash(at, new Color(1f, .8f, .5f), Explosives.Light(1.6f), .14f);
            Fx.Bang(at, 1f, paper, 45);
            IgnitionWorld.Blast(new BlastInfo { pos = at, radius = Radius, power = 1f, owner = owner, explosive = true });
            Finish();
            Destroy(gameObject, RemainSeconds);
        }
    }
}
