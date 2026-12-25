using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>
    /// El encendedor. Gatillo: llama (es un HeatSource). Si se suelta se apaga y vuelve en un segundo al
    /// cinturón, a la derecha del jugador. No es un Firework: ninguna limpieza se lo lleva.
    /// En la mano no choca con nada: la llama tiene que llegar a mechas casi al ras de la mesa o del piso sin que la
    /// base haga tope ni voltee lo que hay alrededor (la mano de verdad tampoco encuentra nada ahí).
    /// El cuerpo (malla y colliders) lo pone el prefab; la llama se arma sola.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class Lighter : MonoBehaviour
    {
        const float ReturnSeconds = 1f, BeltHeight = .9f, BeltRight = .25f, BeltForward = .1f,
            TurnStart = 40f, TurnStop = 5f, LightPower = .3f, HeatRadius = .04f;

        static readonly Color Glow = new Color(1f, .6f, .22f);

        /// <summary>La cabeza del jugador; si queda vacía es la cámara principal.</summary>
        public Transform head;
        /// <summary>De dónde sale la llama, en coordenadas del encendedor.</summary>
        public Vector3 flamePoint = new Vector3(0f, .045f, 0f);

        XRGrabInteractable grab;
        Rigidbody body;
        Collider[] colliders;
        CharacterController character;
        XROrigin origin;
        Transform seenHead;
        Transform flameRoot;
        HeatSource heat;
        ParticleSystem flame, flint;
        FlashLights lights;
        int light = -1;

        bool held, turning, placed;
        float yaw, returned = 1f;
        Vector3 beltXZ, fromPos;
        Quaternion fromRot;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            Firework.SetUpGrab(grab);
            // No se tira: es cinemático fuera de la mano y vuelve solo.
            grab.throwOnDetach = false;
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.useGravity = false;
            body.isKinematic = true;
            BuildFlame();
            grab.activated.AddListener(_ => SetFlame(true));
            grab.deactivated.AddListener(_ => SetFlame(false));
            grab.selectEntered.AddListener(_ => body.excludeLayers = ~0);
            // Al pasarlo de mano también se apaga: el gatillo de la nueva no está apretado.
            grab.selectExited.AddListener(_ =>
            {
                body.excludeLayers = 0;
                SetFlame(false);
            });
        }

        void Start() => colliders = GetComponentsInChildren<Collider>();

        void OnDisable() => SetFlame(false);

        public void SetFlame(bool on)
        {
            if (heat == null || heat.hot == on) return;
            heat.hot = on;
            if (on)
            {
                Follow();
                flame.Play();
                flint.Play();
                flint.Emit(8);
                var field = SoundField.Instance;
                if (field != null) field.Play(SoundId.LighterClick, flameRoot.position);
                lights = FlashLights.Instance;
                if (lights != null) light = lights.Hold(flameRoot.position, Glow, LightPower);
            }
            else
            {
                flame.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (light >= 0 && lights != null) lights.Release(light);
                light = -1;
            }
        }

        void LateUpdate()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head != null) MoveBelt();

            if (grab.isSelected)
            {
                held = true;
                placed = true;
            }
            else
            {
                if (held)
                {
                    held = false;
                    SetFlame(false);
                    body.isKinematic = true;
                    returned = 0f;
                    fromPos = transform.position;
                    fromRot = transform.rotation;
                }
                if (head != null) Return();
            }
            if (heat.hot) Follow();
        }

        /// <summary>Sigue la posición horizontal con retraso y gira sólo cuando la mirada se fue lejos.</summary>
        void MoveBelt()
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            var target = new Vector3(head.position.x, 0f, head.position.z);
            float headYaw = forward.sqrMagnitude > .1f ? Quaternion.LookRotation(forward).eulerAngles.y : yaw;
            if (!placed)
            {
                placed = true;
                yaw = headYaw;
                beltXZ = target;
                return;
            }
            float off = Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw));
            if (off > TurnStart) turning = true;
            else if (off < TurnStop) turning = false;
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            if (turning) yaw = Mathf.LerpAngle(yaw, headYaw, k);
            // Un teletransporte no se persigue: se salta.
            beltXZ = (target - beltXZ).sqrMagnitude > 1f ? target : Vector3.Lerp(beltXZ, target, k);
        }

        void Return()
        {
            if (head != seenHead)
            {
                seenHead = head;
                origin = head.GetComponentInParent<XROrigin>();
                character = head.GetComponentInParent<CharacterController>();
            }
            // El agarre vuelve a habilitar el choque al soltar; en el cinturón no tiene que trabar al jugador.
            if (character != null && character.enabled && colliders != null)
                for (int i = 0; i < colliders.Length; i++)
                    if (colliders[i] != null && colliders[i].enabled) Physics.IgnoreCollision(colliders[i], character, true);

            float floor = origin != null ? origin.transform.position.y : 0f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var belt = beltXZ + rotation * new Vector3(BeltRight, 0f, BeltForward);
            belt.y = floor + BeltHeight;
            if (returned < 1f)
            {
                returned = Mathf.Min(1f, returned + Time.deltaTime / ReturnSeconds);
                float s = Mathf.SmoothStep(0f, 1f, returned);
                transform.SetPositionAndRotation(Vector3.Lerp(fromPos, belt, s), Quaternion.Slerp(fromRot, rotation, s));
            }
            else transform.SetPositionAndRotation(belt, rotation);
        }

        /// <summary>La llama sube derecho aunque el encendedor esté inclinado.</summary>
        void Follow()
        {
            var from = transform.TransformPoint(flamePoint);
            flameRoot.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.up));
            heat.transform.position = from + Vector3.up * .015f;
            if (light >= 0 && lights != null) lights.Move(light, from, LightPower * Random.Range(.85f, 1.15f));
        }

        void BuildFlame()
        {
            flameRoot = new GameObject("llama").transform;
            flameRoot.SetParent(transform, false);
            flameRoot.localPosition = flamePoint;
            var point = new GameObject("calor");
            point.transform.SetParent(transform, false);
            point.transform.localPosition = flamePoint + Vector3.up * .015f;
            heat = point.AddComponent<HeatSource>();
            // Más generoso que el resto: con la llama en la mano alcanza con arrimarla.
            heat.radius = HeatRadius;

            var material = Resources.Load<Material>("Chispa");
            flame = BuildSystem(flameRoot.gameObject, material, 32, 220f, ParticleSystemSimulationSpace.Local);
            var main = flame.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.11f, .16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.22f, .3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.015f, .022f);
            main.startColor = Color.white;
            // Azul en la boquilla, amarilla en el cuerpo y anaranjada en la punta.
            var tint = flame.colorOverLifetime;
            tint.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(.15f, .35f, 1f), 0f), new GradientColorKey(new Color(.25f, .45f, 1f), .18f),
                    new GradientColorKey(new Color(1f, .82f, .38f), .4f), new GradientColorKey(new Color(1f, .45f, .1f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .7f), new GradientAlphaKey(0f, 1f) });
            tint.color = gradient;
            var size = flame.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, .2f));

            var stone = new GameObject("chispa");
            stone.transform.SetParent(flameRoot, false);
            flint = BuildSystem(stone, material, 16, 0f, ParticleSystemSimulationSpace.World);
            main = flint.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.05f, .16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, .8f);
            main.startSize = new ParticleSystem.MinMaxCurve(.0015f, .003f);
            main.startColor = new Color(1f, .85f, .5f);
            main.gravityModifier = .5f;
            var shape = flint.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 60f;
            shape.radius = .001f;
        }

        static ParticleSystem BuildSystem(GameObject go, Material material, int max, float rate, ParticleSystemSimulationSpace space)
        {
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.simulationSpace = space;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = material != null;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }
    }
}
