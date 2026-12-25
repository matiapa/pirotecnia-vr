using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La estrellita de los chicos: sólo se ve. Sin calor (no prende nada) ni luz sostenida (las cuatro son del
    /// jugador). Cuando se acaba le dan otra.
    /// </summary>
    public sealed class DecorSparkler : MonoBehaviour
    {
        const float Burn = 32f, Pause = 4f;

        public float offset;
        ParticleSystem core, spray;
        bool on;

        void Start()
        {
            core = Fx.Build(transform, "nucleo", Fx.Spark, 8, ParticleSystemSimulationSpace.Local);
            var main = core.main;
            main.startLifetime = .07f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.03f, .05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .9f, .65f), new Color(1f, .5f, .12f));
            var emission = core.emission;
            emission.rateOverTime = 45f;

            spray = Fx.Build(transform, "chispas", Fx.Spark, 45);
            main = spray.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.08f, .24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(.005f, .009f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .97f, .85f), new Color(1f, .72f, .3f));
            main.gravityModifier = .3f;
            var shape = spray.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .002f;
            emission = spray.emission;
            emission.rateOverTime = 150f;
            Fx.FadeOut(spray, new Color(1f, .6f, .25f), .6f);
            Fx.Stretch(spray, 2f, .045f);
        }

        void Update()
        {
            bool want = Mathf.Repeat(Time.time + offset, Burn + Pause) < Burn;
            if (want == on) return;
            on = want;
            if (on)
            {
                core.Play();
                spray.Play();
            }
            else
            {
                core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
