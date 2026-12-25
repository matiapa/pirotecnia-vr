using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// El tubo. No tiene mecha y nunca se gasta: se le mete una bomba soltándola en la boca y la mecha de la
    /// bomba queda colgando afuera. La bomba sale hacia donde apunte la boca en ese momento.
    /// </summary>
    public sealed class Mortar : Firework
    {
        const float G = 9.81f, CatchRadius = .09f, CatchBelow = .1f, CatchAbove = .2f, SlideSeconds = .35f,
            MinApex = 61f, MaxApex = 70f, RecoilImpulse = 2.5f, TopplingSpin = 5f, Hop = .5f;

        /// <summary>Alto de la boca y del fondo, y radio exterior del tubo.</summary>
        public float mouthY = .4f, bottomY = .03f, rimRadius = .038f;

        /// <summary>Más rápido que esto de costado o para arriba va de paso: no se lo atrapa.</summary>
        const float PassingSpeed = 1.2f;

        /// <summary>Bombas que el jugador tiró con un mortero desde que arrancó el juego.</summary>
        public static int PlayerShots { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShots() => PlayerShots = 0;

        MortarShell shell;
        Rigidbody body;
        float slide, fromY;

        public Vector3 Mouth => transform.TransformPoint(new Vector3(0f, mouthY, 0f));
        public MortarShell Loaded => shell;

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out body);
        }

        protected override void Start()
        {
            base.Start();
            if (body != null) body.centerOfMass = new Vector3(0f, .09f, 0f);
        }

        protected override void OnBurned() { }

        protected override void OnDestroy()
        {
            Projectile.Cancel(this);
            if (shell != null && !shell.Launched) shell.Unload();
            base.OnDestroy();
        }

        void Update()
        {
            if (shell == null)
            {
                Catch();
                return;
            }
            if (shell.Launched)
            {
                shell = null;
                return;
            }
            // Dado vuelta se cae, salvo que ya esté prendida.
            if (transform.up.y < -.3f && !(shell.fuse != null && shell.fuse.Lit))
            {
                var loose = shell;
                shell = null;
                loose.Unload();
                loose.transform.position = Mouth + transform.up * .05f;
                return;
            }
            Place();
        }

        void Catch()
        {
            if (transform.up.y < .3f) return;
            var live = Live;
            for (int i = 0; i < live.Count; i++)
            {
                var candidate = live[i] as MortarShell;
                if (candidate == null || candidate.Launched || candidate.Tube != null || candidate.Held) continue;
                var local = transform.InverseTransformPoint(candidate.Center);
                if (local.x * local.x + local.z * local.z > CatchRadius * CatchRadius) continue;
                if (local.y < mouthY - CatchBelow || local.y > mouthY + CatchAbove) continue;
                if (candidate.TryGetComponent(out Rigidbody flying) && !flying.isKinematic)
                {
                    var v = flying.linearVelocity;
                    if (v.x * v.x + v.z * v.z > PassingSpeed * PassingSpeed || v.y > PassingSpeed) continue;
                }
                shell = candidate;
                slide = 0f;
                fromY = local.y;
                shell.Load(this);
                Place();
                return;
            }
        }

        /// <summary>Desliza la bomba al fondo y le deja la mecha afuera.</summary>
        void Place()
        {
            slide = Mathf.Min(1f, slide + Time.deltaTime / SlideSeconds);
            float y = Mathf.Lerp(fromY, bottomY + MortarShell.CenterY, slide * slide);
            var center = transform.TransformPoint(new Vector3(0f, y, 0f));
            var t = shell.transform;
            t.position += center - shell.Center;
            var rim = transform.TransformPoint(new Vector3(rimRadius, mouthY, 0f));
            shell.HangFuse(rim, transform.TransformDirection(new Vector3(.9f, -.45f, 0f).normalized));
        }

        internal void Fire(MortarShell fired)
        {
            var effect = fired.effect;
            var tail = effect.rising;
            float drag = tail != null ? tail.drag : .2f;
            float speed = Ballistics.SpeedForApex(Random.Range(MinApex, MaxApex), drag, G);
            var axis = transform.up;
            var mouth = Mouth;
            Projectile.Launch(effect, mouth + axis * .05f, axis * speed, Ballistics.ApexTime(speed, drag, G) * .97f, fired.owner,
                this, tail, 1f);
            shell = null;
            if (fired.owner == FireOwner.Player) PlayerShots++;

            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.MortarThump, mouth, 1.2f);
            if (FlashLights.Instance != null) FlashLights.Instance.Flash(mouth + axis * .1f, new Color(1f, .7f, .35f), Explosives.Light(2.2f), .25f);
            Fx.Muzzle(mouth, axis, 2.5f);
            if (PlayerSenses.Instance != null) PlayerSenses.Instance.Rumble(mouth, .8f * Explosives.Factor, .2f);
            IgnitionWorld.Blast(new BlastInfo { pos = mouth, radius = .25f, power = .1f, owner = fired.owner, explosive = true });
            Recoil(axis);
        }

        /// <summary>Derecho y apoyado, el golpe va al piso; inclinado, lo voltea.</summary>
        void Recoil(Vector3 axis)
        {
            if (body == null || body.isKinematic) return;
            var tip = Vector3.Cross(Vector3.up, axis);
            if (tip.magnitude <= .12f)
            {
                body.AddForce(-axis * RecoilImpulse, ForceMode.Impulse);
                return;
            }
            // Mal apoyado: empujar contra el piso sobre un borde lo enderezaría. Patea, salta y se va para su lado.
            body.AddTorque(tip.normalized * TopplingSpin, ForceMode.VelocityChange);
            body.AddForce(Vector3.up * Hop, ForceMode.VelocityChange);
        }
    }
}
