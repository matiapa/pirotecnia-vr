using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La batería colgada: soltada con su punta de arriba cerca de un Hook queda vertical, con la mecha abajo, y se
    /// sacude al reventar. Gastada, se descuelga sola.
    /// </summary>
    public sealed class Hanger : Perch
    {
        const float Reach = .12f, Spring = 90f, Damping = 5f, Kick = 55f;

        /// <summary>La punta de arriba, la opuesta a la mecha. El objeto es largo sobre su eje X.</summary>
        public Vector3 top;

        public Hook Hook { get; private set; }

        Firework firework;
        Quaternion rest;
        Vector2 swing, speed;

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out firework);
        }

        protected override bool TryFix()
        {
            if (firework != null && firework.Current == Firework.State.Spent) return false;
            var hook = Hook.Near(transform.TransformPoint(top), Reach);
            if (hook == null) return false;
            Hook = hook;
            hook.Occupant = this;
            var facing = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (facing.sqrMagnitude < .01f) facing = Vector3.forward;
            // El eje X (la mecha está en −X) queda para arriba.
            rest = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, 0f, 90f);
            swing = speed = Vector2.zero;
            Body.isKinematic = true;
            Pose();
            return true;
        }

        protected override void Leave()
        {
            if (Hook != null) Hook.Occupant = null;
            Hook = null;
        }

        /// <summary>El sacudón de un petardo.</summary>
        public void Jolt() => speed += Random.insideUnitCircle * Kick;

        void Update()
        {
            if (!Fixed) return;
            if (Hook == null || !Hook.isActiveAndEnabled || (firework != null && firework.Current == Firework.State.Spent))
            {
                Drop();
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, .05f);
            speed += (-Spring * swing - Damping * speed) * dt;
            swing = Vector2.ClampMagnitude(swing + speed * dt, 12f);
            Pose();
        }

        /// <summary>Se balancea alrededor del gancho.</summary>
        void Pose()
        {
            var turn = Quaternion.Euler(swing.x, 0f, swing.y) * rest;
            var at = Hook.transform.position - turn * top;
            transform.SetPositionAndRotation(at, turn);
            Body.position = at;
            Body.rotation = turn;
        }
    }
}
