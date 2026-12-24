using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La candela clavada: soltada con la base sobre la tierra y no muy acostada queda hundida con ese ángulo.
    /// Una explosión fuerte al lado la desclava.
    /// </summary>
    public sealed class Stake : Perch
    {
        const float Reach = .05f, Depth = .04f, MaxTilt = 50f, BlastReach = 1f, BlastPower = 1f;

        readonly RaycastHit[] hits = new RaycastHit[8];

        void OnEnable() => IgnitionWorld.Blasted += Blasted;
        void OnDisable() => IgnitionWorld.Blasted -= Blasted;

        protected override bool TryFix()
        {
            var up = transform.up;
            if (Vector3.Angle(up, Vector3.up) >= MaxTilt) return false;
            var from = transform.position;
            // Desde un poco arriba: la base puede haber quedado apenas metida.
            const float Above = .2f;
            int n = Physics.RaycastNonAlloc(from + Vector3.up * Above, Vector3.down, hits, Above + Reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            var ground = from;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best || hits[i].collider.GetComponentInParent<Soil>() == null) continue;
                best = hits[i].distance;
                ground = hits[i].point;
            }
            if (best == float.MaxValue) return false;
            Body.isKinematic = true;
            var at = ground - up * Depth;
            transform.position = at;
            Body.position = at;
            return true;
        }

        void Blasted(BlastInfo b)
        {
            if (!Fixed || b.power < BlastPower || Vector3.Distance(b.pos, Body.worldCenterOfMass) >= BlastReach) return;
            Drop();
            if (!Body.isKinematic)
                Body.AddExplosionForce(Body.mass * 3f, b.pos, 0f, .2f, ForceMode.Impulse);
        }
    }
}
