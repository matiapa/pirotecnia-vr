using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La batería: petardos trenzados que revientan de a uno desde la mecha, saltando y tirando papel rojo.
    /// La malla trae los petardos primero, todos con la misma cantidad de vértices; cada uno que revienta se borra.
    /// </summary>
    public sealed class FirecrackerString : Firework
    {
        const float FlashEvery = .07f, BlastRadius = .35f, BlastPower = .06f;

        public int count = 100;
        public float seconds = 8f;
        public int vertsPerCracker = 20;
        public MeshFilter crackers;
        public Color paper = new Color(.85f, .08f, .05f);

        public int Bangs { get; private set; }

        float[] times;
        Vector3[] vertices, centers;
        Mesh mesh;
        Rigidbody body;
        Hanger hanger;
        float elapsed, flashAt;

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out body);
            TryGetComponent(out hanger);
        }

        protected override void OnBurned()
        {
            times = new float[count];
            for (int i = 0; i < count; i++) times[i] = (i + Random.Range(0f, .9f)) * seconds / count;
            centers = new Vector3[count];
            if (crackers == null) return;
            mesh = crackers.mesh;
            vertices = mesh.vertices;
            for (int i = 0; i < count && (i + 1) * vertsPerCracker <= vertices.Length; i++)
            {
                var sum = Vector3.zero;
                for (int v = 0; v < vertsPerCracker; v++) sum += vertices[i * vertsPerCracker + v];
                centers[i] = sum / vertsPerCracker;
            }
        }

        protected override void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            base.OnDestroy();
        }

        void Update()
        {
            if (times == null || Bangs >= count) return;
            elapsed += Mathf.Min(Time.deltaTime, .1f);
            bool changed = false;
            while (Bangs < count && times[Bangs] <= elapsed)
            {
                Bang(Bangs++);
                changed = true;
            }
            if (changed && mesh != null) mesh.vertices = vertices;
            if (Bangs >= count) Finish();
        }

        void Bang(int i)
        {
            var from = crackers != null ? crackers.transform : transform;
            var at = from.TransformPoint(centers[i]);
            if (vertices != null && (i + 1) * vertsPerCracker <= vertices.Length)
                for (int v = 0; v < vertsPerCracker; v++) vertices[i * vertsPerCracker + v] = centers[i];

            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.Firecracker, at, .8f);
            if (FlashLights.Instance != null && Time.time >= flashAt)
            {
                flashAt = Time.time + FlashEvery;
                FlashLights.Instance.Flash(at, new Color(1f, .75f, .45f), Explosives.Light(1.1f), .09f);
            }
            Fx.Bang(at, .45f, paper, 4);
            if (hanger != null && hanger.Fixed) hanger.Jolt();
            else if (body != null && !body.isKinematic)
            {
                var impulse = new Vector3(Random.Range(-.25f, .25f), Random.Range(.2f, .9f), Random.Range(-.25f, .25f));
                body.AddForceAtPosition(impulse * (body.mass * .9f), at, ForceMode.Impulse);
            }
            IgnitionWorld.Blast(new BlastInfo { pos = at, radius = BlastRadius, power = BlastPower, owner = owner, explosive = true });
        }
    }
}
