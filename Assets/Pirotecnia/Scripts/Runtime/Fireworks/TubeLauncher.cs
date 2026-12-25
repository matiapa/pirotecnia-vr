using System;
using System.Collections.Generic;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Candela y tortas: una secuencia de tiros por el up real del objeto. Volcado, dispara de costado.
    /// </summary>
    public sealed class TubeLauncher : Firework
    {
        const float G = 9.81f, HeightJitter = .08f, AngleJitter = 2f, NodDegrees = 4f;

        public CakeDef def;
        /// <summary>Cola de subida de los tiros que estallan.</summary>
        public EffectDef tail;
        /// <summary>Alto de la boca y superficie donde están los tubos.</summary>
        public float mouthHeight = .15f;
        public Vector2 mouthArea;
        /// <summary>La candela: en la mano se siente el retroceso.</summary>
        public bool handheld;
        /// <summary>Lo que cabecea en cada tiro.</summary>
        public Transform model;

        /// <summary>Tiros que ya salieron.</summary>
        public int Shots { get; private set; }
        /// <summary>Velocidad de salida de cada tiro.</summary>
        public event Action<Vector3> Fired;

        readonly List<Shot> due = new List<Shot>(8);
        ShotSequencer sequence;
        Rigidbody body;
        float nod;

        public Vector3 Mouth => transform.TransformPoint(new Vector3(0f, mouthHeight, 0f));

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out body);
        }

        protected override void Start()
        {
            base.Start();
            // Bajo el centro de la caja: no se vuelca sola.
            if (body != null) body.centerOfMass = new Vector3(0f, mouthHeight * (handheld ? .5f : .3f), 0f);
        }

        protected override void OnBurned() => sequence = new ShotSequencer(def.Plan(UnityEngine.Random.Range(0, int.MaxValue)));

        protected override void OnDestroy()
        {
            Projectile.Cancel(this);
            base.OnDestroy();
        }

        void Update()
        {
            if (nod > 0f && model != null)
            {
                nod = Mathf.Max(0f, nod - Time.deltaTime * 14f);
                model.localRotation = Quaternion.Euler(-nod, 0f, 0f);
            }
            if (sequence == null) return;
            sequence.Tick(Time.deltaTime, due);
            for (int i = 0; i < due.Count; i++) Fire(due[i]);
            if (!sequence.Done || Projectile.InFlightFrom(this) > 0) return;
            sequence = null;
            Finish();
        }

        void Fire(Shot shot)
        {
            var effect = def.effects[shot.effect];
            float lean = shot.lean + UnityEngine.Random.Range(-AngleJitter, AngleJitter) * .7f;
            float tilt = shot.tilt + UnityEngine.Random.Range(-AngleJitter, AngleJitter) * .7f;
            var dir = transform.rotation * (Quaternion.Euler(lean, 0f, -tilt) * Vector3.up);

            // Cada tiro sale de un tubo distinto, del lado hacia el que apunta.
            float half = def.spreadDeg * .5f;
            float across = half > .1f ? Mathf.Clamp(shot.tilt / half, -1f, 1f) : 0f;
            var from = transform.TransformPoint(new Vector3(across * mouthArea.x * .4f, mouthHeight,
                UnityEngine.Random.Range(-.4f, .4f) * mouthArea.y));

            float height = UnityEngine.Random.Range(def.apexMin, def.apexMax) * UnityEngine.Random.Range(1f - HeightJitter, 1f + HeightJitter);
            height = Mathf.Clamp(height, def.apexMin * (1f - HeightJitter), def.apexMax * (1f + HeightJitter));
            float drag = effect.IsCarrier ? effect.drag : tail != null ? tail.drag : .2f;
            float speed = Ballistics.SpeedForApex(height, drag, G);
            // La espoleta es por tiempo: volcada, estalla igual de tarde pero cerca del piso.
            float seconds = effect.IsCarrier ? effect.life : Ballistics.ApexTime(speed, drag, G) * .95f;
            var velocity = dir * speed;
            // Silbidos: la candela uno de cada tres y bajito; la torta, el primero y los que entren hasta cuatro a la vez.
            float whistle = handheld ? (Shots % 3 == 0 ? .5f : 0f)
                : Shots == 0 || Projectile.Whistling(owner) < 4 ? 1f : 0f;
            Projectile.Launch(effect, from, velocity, seconds, owner, this, tail, whistle);
            // La nube de la torta: arriba de quien la mira, para no taparle la vista.
            if (!handheld && Shots % 10 == 0 && SkyFx.Instance != null)
                SkyFx.Instance.Puff(Mouth + Vector3.up * 4f, 4.5f, .4f, 14f, owner);
            Shots++;
            Fired?.Invoke(velocity);

            Fx.Muzzle(from, dir, handheld ? .7f : 1f);
            if (!effect.IsCarrier)
            {
                if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.TubePop, from, .8f);
                if (FlashLights.Instance != null) FlashLights.Instance.Flash(from, new Color(1f, .65f, .3f), 1.2f, .2f);
            }
            if (!Held) return;
            if (PlayerSenses.Instance != null) PlayerSenses.Instance.Rumble(from, handheld ? .3f : .5f, .08f);
            if (handheld) nod = NodDegrees;
        }
    }
}
