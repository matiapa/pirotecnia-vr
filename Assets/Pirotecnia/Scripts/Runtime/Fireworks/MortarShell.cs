using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>
    /// La bomba de mortero. Metida en el tubo, al consumirse la mecha sale por la boca. Prendida afuera,
    /// explota donde esté con todo su efecto.
    /// </summary>
    public sealed class MortarShell : Firework
    {
        /// <summary>Alto del centro de la bola sobre el origen.</summary>
        public const float CenterY = .048f;
        const float RemainSeconds = 10f;

        public EffectDef effect;

        /// <summary>Ya salió del tubo o explotó.</summary>
        public bool Launched { get; private set; }
        internal Mortar Tube { get; private set; }

        Vector3 fuseHome, fuseAxis;
        Quaternion fuseTurn;
        Collider[] colliders;
        Rigidbody body;

        public Vector3 Center => transform.TransformPoint(new Vector3(0f, CenterY, 0f));

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out body);
            colliders = GetComponentsInChildren<Collider>();
            if (fuse == null) fuse = GetComponentInChildren<Fuse>(true);
            if (fuse == null) return;
            fuseHome = fuse.transform.localPosition;
            fuseTurn = fuse.transform.localRotation;
            fuseAxis = fuse.tip != null ? fuse.tip.localPosition.normalized : Vector3.up;
        }

        internal void Load(Mortar tube)
        {
            Tube = tube;
            SetSolid(false);
        }

        internal void Unload()
        {
            Tube = null;
            SetSolid(true);
            if (fuse == null) return;
            fuse.transform.localPosition = fuseHome;
            fuse.transform.localRotation = fuseTurn;
        }

        /// <summary>La mecha queda colgando del borde de la boca, hacia afuera.</summary>
        internal void HangFuse(Vector3 rim, Vector3 outward)
        {
            if (fuse == null) return;
            fuse.transform.position = rim;
            fuse.transform.rotation = Quaternion.FromToRotation(fuseAxis, outward);
        }

        void SetSolid(bool solid)
        {
            if (body != null)
            {
                body.isKinematic = !solid;
                if (solid) body.linearVelocity = Vector3.zero;
            }
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = solid;
        }

        protected override void OnBurned()
        {
            if (Launched) return;
            Launched = true;
            var at = Center;
            var tube = Tube;
            Vanish();
            if (tube != null) tube.Fire(this);
            else Explode(at);
            Finish();
            Destroy(gameObject, RemainSeconds);
        }

        void Vanish()
        {
            if (TryGetComponent(out XRGrabInteractable grab)) grab.enabled = false;
            SetSolid(false);
            var renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = false;
        }

        void Explode(Vector3 at)
        {
            if (SkyFx.Instance != null) SkyFx.Instance.Burst(effect, at, Vector3.zero, Random.Range(0, int.MaxValue), owner);
            if (SoundField.Instance != null)
            {
                SoundField.Instance.Play(effect.burstSound, at, 1.5f);
                SoundField.Instance.Play(SoundId.Salute, at, 1f);
            }
            if (FlashLights.Instance != null) FlashLights.Instance.Flash(at, effect.flashColor, Explosives.Light(3f), .5f);
            Fx.Bang(at, 4f, new Color(.55f, .4f, .25f), 40);
            IgnitionWorld.Blast(new BlastInfo { pos = at, radius = 5f, power = 3f, owner = owner, explosive = true });
        }
    }
}
