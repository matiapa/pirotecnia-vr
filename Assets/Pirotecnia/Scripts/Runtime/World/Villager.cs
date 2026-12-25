using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Una persona: una sola malla con huesos, movida por código. Respira, apoya el peso en una pierna, conversa,
    /// mira los estallidos, se tapa los oídos, corre si algo le explota cerca y vuelve. Nunca sale herida.
    /// </summary>
    public sealed class Villager : MonoBehaviour
    {
        public enum Mood { Idle, Talk, LookUp, CoverEars, Flee, Laugh }

        /// <summary>El orden de los huesos; lo comparte con quien arma las mallas.</summary>
        public enum Bone
        {
            Hips, Spine, Chest, Neck, Head, ShoulderL, ElbowL, HandL, ShoulderR, ElbowR, HandR,
            HipL, KneeL, FootL, HipR, KneeR, FootR, Count
        }

        /// <summary>Qué hace con las manos cuando no pasa nada.</summary>
        public enum Habit { Relaxed, HandsOnHips, CrossedArms, Glass, Sparkler }

        const float FleeRadius = 6f, LoudRadius = 14f, RunSpeed = 2.7f, WalkSpeed = 1.1f, Margin = .3f, SeatHip = .5f;
        const int MaxSteps = 8;

        public Transform[] bones;
        public bool seated;
        /// <summary>Estatura en metros; todas las medidas se escalan desde 1,7.</summary>
        public float height = 1.7f;
        public Habit habit;
        /// <summary>Desfase propio: que nadie se mueva a la vez que otro.</summary>
        public float phase;
        /// <summary>Con quién conversa o hacia dónde mira cuando no hay nada en el cielo.</summary>
        public Vector3 attention;

        public Mood State { get; private set; }
        public Vector3 Home { get; private set; }

        float homeYaw, stateUntil, sit, walk, moving, lastSmall = -10f, cheerUntil, yaw;
        Vector3 threat, goal;
        readonly Vector3[] trail = new Vector3[MaxSteps];
        int steps;
        bool returning, subscribed;
        Vector3 handL, handR;
        float headYaw, headPitch;
        readonly Vector3[] bind = new Vector3[(int)Bone.Count];
        bool ready;
        NochebuenaClock clock;

        static float lastScream = -10f;

        void Setup()
        {
            if (ready) return;
            ready = true;
            for (int i = 0; i < (int)Bone.Count; i++) bind[i] = bones[i].localPosition;
            Home = transform.position;
            homeYaw = yaw = transform.eulerAngles.y;
            sit = seated ? 1f : 0f;
            handL = new Vector3(-.24f, .86f, 0f);
            handR = new Vector3(.24f, .86f, 0f);
        }

        void Awake() => Setup();

        void OnEnable() => IgnitionWorld.Blasted += Blasted;

        void Start()
        {
            // IgnitionWorld.Reset borra los suscriptores: se renueva por las dudas.
            IgnitionWorld.Blasted -= Blasted;
            IgnitionWorld.Blasted += Blasted;
            clock = NochebuenaClock.Instance;
            if (clock != null) clock.Midnight += Cheer;
            subscribed = true;
        }

        void OnDisable() => IgnitionWorld.Blasted -= Blasted;

        void OnDestroy()
        {
            if (subscribed && clock != null) clock.Midnight -= Cheer;
        }

        public void Cheer() => cheerUntil = Time.time + 25f + phase * 3f;

        void Blasted(BlastInfo b)
        {
            var away = transform.position - b.pos;
            float above = away.y;
            away.y = 0f;
            float d = away.magnitude;
            // Un estallido alto no asusta como uno en el piso.
            if (d > LoudRadius || Mathf.Abs(above) > 10f) return;
            float now = Time.time;
            bool volley = now - lastSmall < 1.5f;
            if (b.power < .2f) lastSmall = now;
            threat = b.pos;
            if (d < FleeRadius && (b.power >= .2f || volley))
            {
                Flee(away, d);
                return;
            }
            if (State == Mood.Flee) return;
            if (d < FleeRadius || b.power >= .5f) Set(Mood.CoverEars, 1.6f + phase * .2f);
        }

        void Set(Mood mood, float seconds)
        {
            State = mood;
            stateUntil = Time.time + seconds;
        }

        void Flee(Vector3 away, float distance)
        {
            var area = Walkable.Instance;
            var from = new Vector2(transform.position.x, transform.position.z);
            if (distance < .05f) away = -transform.forward;
            away.Normalize();
            var cam = Camera.main;
            for (float length = 5f; length > 1.2f; length -= 1.2f)
                for (int i = 0; i < 9; i++)
                {
                    float turn = (i + 1) / 2 * 30f * (i % 2 == 0 ? 1f : -1f);
                    var dir = Quaternion.Euler(0f, turn, 0f) * away;
                    var to = from + new Vector2(dir.x, dir.z) * length;
                    if (area != null && !area.Clear(from, to, Margin)) continue;
                    // Que no le pase por encima al jugador.
                    if (cam != null && DistanceToSegment(new Vector2(cam.transform.position.x, cam.transform.position.z), from, to) < .5f)
                        continue;
                    // Cada tramo se guarda para volver por donde vino; si ya estaba volviendo, también el punto
                    // al que iba.
                    if (steps + (returning ? 2 : 1) > MaxSteps)
                    {
                        Set(Mood.CoverEars, 2f);
                        return;
                    }
                    if (returning) trail[steps++] = goal;
                    trail[steps++] = transform.position;
                    goal = new Vector3(to.x, 0f, to.y);
                    returning = false;
                    Set(Mood.Flee, 5f + Mathf.Repeat(phase * 1.7f, 3f));
                    Scream();
                    return;
                }
            Set(Mood.CoverEars, 2f);
        }

        void Scream()
        {
            if (Time.time - lastScream < 4f || SoundField.Instance == null) return;
            lastScream = Time.time;
            SoundField.Instance.Play(SoundId.CrowdScare, transform.position + Vector3.up * 1.5f, .8f);
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + d * t);
        }

        void Update() => Step(Time.time, Time.deltaTime);

        /// <summary>Pone la pose de un momento dado; las capturas del editor la piden a mano.</summary>
        public void Pose(float time, Mood mood, Vector3 lookAt, float cheer = 0f)
        {
            Setup();
            State = mood;
            cheerUntil = cheer;
            // Varios pasos grandes para que los suavizados lleguen.
            for (int i = 0; i < 40; i++) Animate(time, .2f, lookAt, true, -1f);
        }

        void Step(float now, float dt)
        {
            if (dt <= 0f) return;
            Think(now);
            Move(now, dt);
            var sky = SkyFx.Instance;
            bool watching = sky != null && now - sky.LastBurstTime < 4f + phase * .3f;
            var look = State == Mood.Flee || State == Mood.Laugh || State == Mood.CoverEars ? threat
                : watching ? sky.LastBurst : attention;
            float count = -1f;
            if (clock != null && clock.Running && clock.Remaining <= 10f && clock.Remaining > 0f) count = clock.Remaining;
            Animate(now, dt, look, false, count);
        }

        void Think(float now)
        {
            var sky = SkyFx.Instance;
            bool watching = sky != null && now - sky.LastBurstTime < 3.5f + phase * .4f;
            switch (State)
            {
                case Mood.Flee:
                    if (now >= stateUntil && moving < .05f && !returning)
                    {
                        returning = true;
                        if (steps > 0) goal = trail[--steps];
                        else goal = Home;
                    }
                    if (returning && steps == 0 && Flat(transform.position, Home) < .03f)
                    {
                        returning = false;
                        Set(Mood.Laugh, 3f);
                    }
                    break;
                case Mood.CoverEars:
                case Mood.Laugh:
                    if (now >= stateUntil) State = Mood.Idle;
                    break;
                default:
                    if (watching) State = Mood.LookUp;
                    else
                    {
                        // Turnos para hablar, distintos en cada uno.
                        bool talking = Mathf.Repeat(now * .11f + phase * .37f, 1f) < .4f && habit != Habit.Sparkler;
                        State = talking ? Mood.Talk : Mood.Idle;
                    }
                    break;
            }
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void Move(float now, float dt)
        {
            var area = Walkable.Instance;
            var pos = transform.position;
            bool away = State == Mood.Flee;
            float target = homeYaw;
            float speed = 0f;
            if (away)
            {
                if (seated) sit = Mathf.MoveTowards(sit, 0f, dt / .35f);
                var to = goal - pos;
                to.y = 0f;
                float left = to.magnitude;
                if (left > .02f && sit < .2f)
                {
                    speed = returning ? WalkSpeed : RunSpeed;
                    speed = Mathf.Min(speed, left / dt);
                    pos += to / left * (speed * dt);
                    target = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    // Llegó a un tramo intermedio de la vuelta: sigue con el anterior.
                    if (returning && Flat(pos, goal) < .03f)
                    {
                        pos.x = goal.x;
                        pos.z = goal.z;
                        if (steps > 0) goal = trail[--steps];
                    }
                }
                else
                {
                    var d = threat - pos;
                    target = returning ? homeYaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                }
                pos.y = area != null ? area.GroundY(pos.z) : 0f;
                transform.position = pos;
            }
            else
            {
                if (seated) sit = Mathf.MoveTowards(sit, 1f, dt / .6f);
                // Parado se gira un poco hacia lo que mira; sentado, no.
                var sky = SkyFx.Instance;
                if (!seated && sky != null && now - sky.LastBurstTime < 4f)
                {
                    var d = sky.LastBurst - pos;
                    target = homeYaw + Mathf.Clamp(Mathf.DeltaAngle(homeYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -60f, 60f);
                }
            }
            moving = speed;
            // La pierna avanza con la distancia recorrida: así no patina.
            float stride = (speed > 2f ? 1.05f : .65f) * height / 1.7f;
            walk = speed > 0f ? walk + speed * dt / stride * Mathf.PI : 0f;
            yaw = Mathf.MoveTowardsAngle(yaw, target, (away ? 540f : 90f) * dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Animate(float now, float dt, Vector3 lookAt, bool snap, float count)
        {
            float k = snap ? 1f : 1f - Mathf.Exp(-7f * dt);
            float s = height / 1.7f;
            float t = now + phase * 3.1f;
            float breath = Mathf.Sin(t * 1.7f);
            bool cheering = now < cheerUntil;
            bool running = moving > 2f, walking = moving > 0f && !running;

            // Piernas y cadera.
            float lean = Mathf.Sin(t * .23f) >= 0f ? 1f : -1f;
            float shift = .03f * lean * (1f - sit) * (moving > 0f ? 0f : 1f);
            float bob = moving > 0f ? Mathf.Abs(Mathf.Sin(walk)) * (running ? .05f : .022f) : 0f;
            float hop = cheering && !seated && Mathf.Repeat(phase, 1f) < .6f ? Mathf.Abs(Mathf.Sin(t * 6f)) * .05f : 0f;
            var hips = bind[(int)Bone.Hips];
            var stand = hips + new Vector3(shift * s, (bob - .006f + hop) * s, 0f);
            var seatedHips = new Vector3(0f, SeatHip, -.02f);
            bones[(int)Bone.Hips].localPosition = Vector3.Lerp(stand, seatedHips, sit);
            bones[(int)Bone.Hips].localRotation = Quaternion.Euler(0f, 0f, -shift * 90f);

            float swing = running ? 42f : walking ? 27f : 0f;
            float a = Mathf.Sin(walk);
            for (int side = 0; side < 2; side++)
            {
                int hip = side == 0 ? (int)Bone.HipL : (int)Bone.HipR;
                float sign = side == 0 ? 1f : -1f;
                float thigh = -a * sign * swing;
                float knee = moving > 0f ? Mathf.Max(0f, -Mathf.Cos(walk) * sign) * swing * (running ? 1.9f : 1.5f) + 4f : 0f;
                // La pierna libre: apenas doblada.
                float free = moving > 0f ? 0f : (sign == lean ? 9f : 0f);
                var thighStand = Quaternion.Euler(thigh - free * .6f, 0f, shift * 90f + (side == 0 ? -1.5f : 1.5f));
                var thighSit = Quaternion.Euler(-88f, (side == 0 ? -7f : 7f) * (1f + Mathf.Repeat(phase, 1f)), 0f);
                bones[hip].localRotation = Quaternion.Slerp(thighStand, thighSit, sit);
                float kneeSit = 82f + (side == 0 ? 6f : -4f) * Mathf.Sin(phase * 5f);
                bones[hip + 1].localRotation = Quaternion.Euler(Mathf.Lerp(knee + free, kneeSit, sit), 0f, 0f);
                // El pie queda plano.
                float flat = -(Mathf.Lerp(thigh - free * .6f + knee + free, -88f + kneeSit, sit));
                bones[hip + 2].localRotation = Quaternion.Euler(Mathf.Clamp(flat, -40f, 40f), 0f, 0f);
            }

            float torso = running ? 12f : walking ? 3f : State == Mood.CoverEars ? 14f : 0f;
            float laugh = State == Mood.Laugh ? Mathf.Sin(t * 11f) * 3f + 4f : 0f;
            float back = Mathf.Lerp(0f, -12f, sit);
            bones[(int)Bone.Spine].localRotation = Quaternion.Euler(torso * .6f + back + laugh, 0f, shift * 50f);
            bones[(int)Bone.Chest].localRotation = Quaternion.Euler(torso * .4f - breath * 1.4f - laugh * .5f,
                State == Mood.Talk ? Mathf.Sin(t * .8f) * 6f : 0f, 0f);

            // Manos: se piden en el espacio del personaje (medidas para 1,7) y el brazo se acomoda solo.
            Vector3 left, right;
            var poleL = new Vector3(-.6f, -.2f, -1f);
            var poleR = new Vector3(.6f, -.2f, -1f);
            Hands(t, count, cheering, running || walking, a, out left, out right, ref poleL, ref poleR);
            if (sit > .5f && State != Mood.CoverEars && !cheering && count < 0f)
            {
                // Sentado, las manos descansan en los muslos.
                if (habit == Habit.Relaxed || State == Mood.LookUp)
                {
                    left = new Vector3(-.17f, .66f, .22f);
                    right = new Vector3(.17f, .66f, .24f);
                }
                else
                {
                    left.y -= .42f;
                    right.y -= .42f;
                }
            }
            else if (sit > .5f)
            {
                left.y -= .42f;
                right.y -= .42f;
            }
            float quick = snap ? 1f : 1f - Mathf.Exp(-(running || walking ? 16f : 7f) * dt);
            handL = Vector3.Lerp(handL, left, quick);
            handR = Vector3.Lerp(handR, right, quick);
            var chestAt = transform.InverseTransformPoint(bones[(int)Bone.Chest].position);
            var chestBind = bind[0].y + bind[1].y + bind[2].y;
            var slide = new Vector3(chestAt.x, chestAt.y - chestBind, chestAt.z);
            Arm((int)Bone.ShoulderL, handL * s + slide * (sit > .5f ? 0f : 1f), poleL);
            Arm((int)Bone.ShoulderR, handR * s + slide * (sit > .5f ? 0f : 1f), poleR);

            // Cabeza.
            var local = transform.InverseTransformPoint(lookAt) - new Vector3(0f, Mathf.Lerp(1.55f, 1.15f, sit) * s, 0f);
            float wantYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float flat2 = new Vector2(local.x, local.z).magnitude;
            float wantPitch = -Mathf.Atan2(local.y, flat2) * Mathf.Rad2Deg;
            wantYaw = Mathf.Clamp(wantYaw, -75f, 75f);
            wantPitch = Mathf.Clamp(wantPitch, -55f, 30f);
            if (running || walking) { wantYaw = 0f; wantPitch = 0f; }
            if (State == Mood.CoverEars) wantPitch = 12f;
            headYaw = Mathf.Lerp(headYaw, wantYaw, k);
            headPitch = Mathf.Lerp(headPitch, wantPitch, k);
            float nod = State == Mood.Talk ? Mathf.Sin(t * 3.4f) * 4f : Mathf.Sin(t * .41f) * 2f;
            bones[(int)Bone.Neck].localRotation = Quaternion.Euler((headPitch - back) * .4f, headYaw * .4f, 0f);
            bones[(int)Bone.Head].localRotation = Quaternion.Euler((headPitch - back) * .6f + nod - laugh, headYaw * .6f,
                Mathf.Sin(t * .31f) * 3f);
        }

        void Hands(float t, float count, bool cheering, bool going, float a, out Vector3 left, out Vector3 right,
            ref Vector3 poleL, ref Vector3 poleR)
        {
            left = new Vector3(-.25f, .84f, .02f);
            right = new Vector3(.25f, .84f, .02f);
            if (State == Mood.CoverEars)
            {
                left = new Vector3(-.12f, 1.62f, .03f);
                right = new Vector3(.12f, 1.62f, .03f);
                poleL = new Vector3(-1f, -.3f, .4f);
                poleR = new Vector3(1f, -.3f, .4f);
                return;
            }
            if (going)
            {
                // Los brazos van al revés que las piernas, doblados si corre.
                float up = moving > 2f ? 1.1f : .88f;
                left = new Vector3(-.26f, up, .02f - a * .24f);
                right = new Vector3(.26f, up, .02f + a * .24f);
                return;
            }
            if (cheering)
            {
                float wave = Mathf.Sin(t * 6f);
                int style = Mathf.FloorToInt(Mathf.Repeat(phase * 2.3f, 3f));
                if (habit == Habit.Glass || style == 1)
                {
                    // Brindis.
                    right = new Vector3(.2f, 1.82f + wave * .05f, .25f);
                    left = new Vector3(-.3f, 1.1f, .2f);
                }
                else if (style == 2)
                {
                    float clap = Mathf.Abs(Mathf.Sin(t * 8f)) * .13f;
                    left = new Vector3(-.03f - clap, 1.28f, .34f);
                    right = new Vector3(.03f + clap, 1.28f, .34f);
                }
                else
                {
                    left = new Vector3(-.34f + wave * .08f, 1.92f, .1f);
                    right = new Vector3(.34f + wave * .08f, 1.92f, .1f);
                }
                poleL = new Vector3(-1f, -.4f, 0f);
                poleR = new Vector3(1f, -.4f, 0f);
                return;
            }
            if (count >= 0f)
            {
                // La cuenta regresiva: el puño marca cada segundo.
                float beat = Mathf.Pow(1f - (count - Mathf.Floor(count)), 3f);
                right = new Vector3(.24f, 1.55f + (1f - beat) * .25f, .3f);
                return;
            }
            switch (habit)
            {
                case Habit.HandsOnHips:
                    left = new Vector3(-.17f, 1f, .04f);
                    right = new Vector3(.17f, 1f, .04f);
                    poleL = new Vector3(-1f, 0f, -.3f);
                    poleR = new Vector3(1f, 0f, -.3f);
                    break;
                case Habit.CrossedArms:
                    left = new Vector3(.09f, 1.18f, .15f);
                    right = new Vector3(-.09f, 1.14f, .17f);
                    poleL = new Vector3(-.5f, -1f, 0f);
                    poleR = new Vector3(.5f, -1f, 0f);
                    break;
                case Habit.Glass:
                    float sip = Mathf.Repeat(t * .09f, 1f) < .12f ? 1f : 0f;
                    right = Vector3.Lerp(new Vector3(.2f, 1.12f, .28f), new Vector3(.06f, 1.5f, .17f), sip);
                    break;
                case Habit.Sparkler:
                    // Dibuja en el aire con la estrellita.
                    right = new Vector3(.24f + Mathf.Sin(t * 2.6f) * .14f, 1.2f + Mathf.Sin(t * 5.2f) * .08f, .36f);
                    left = new Vector3(-.25f, .9f, .06f);
                    return;
            }
            if (State == Mood.Talk)
            {
                right = new Vector3(.24f + Mathf.Sin(t * 2.1f) * .08f, 1.14f + Mathf.Sin(t * 3.3f) * .09f, .3f);
                if (habit == Habit.Relaxed) left = new Vector3(-.26f, .98f + Mathf.Sin(t * 1.9f) * .08f, .18f);
            }
            else if (State == Mood.LookUp && Mathf.Repeat(t * .13f, 1f) < .22f)
            {
                // Señala lo que está mirando.
                var d = Quaternion.Euler(headPitch, headYaw, 0f) * Vector3.forward;
                right = new Vector3(.19f, 1.42f, 0f) + d * .56f;
                poleR = new Vector3(1f, -1f, 0f);
            }
            else if (State == Mood.Laugh)
            {
                right = new Vector3(.1f, 1.08f + Mathf.Sin(t * 11f) * .02f, .2f);
            }
        }

        /// <summary>Brazo de dos huesos: lleva la mano al punto, con el codo tirando hacia pole.</summary>
        void Arm(int shoulder, Vector3 hand, Vector3 pole)
        {
            var upper = bones[shoulder];
            var fore = bones[shoulder + 1];
            var parent = Quaternion.Inverse(transform.rotation) * upper.parent.rotation;
            var origin = transform.InverseTransformPoint(upper.position);
            float a = bind[shoulder + 1].magnitude, b = bind[shoulder + 2].magnitude;
            var to = hand - origin;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + .02f, a + b - .005f);
            var dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.down;
            var side = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            var first = dir * cos + side * Mathf.Sqrt(1f - cos * cos);
            var second = (dir * d - first * a).normalized;
            var r1 = Quaternion.FromToRotation(bind[shoulder + 1], first);
            var r2 = Quaternion.FromToRotation(r1 * bind[shoulder + 2], second) * r1;
            upper.localRotation = Quaternion.Inverse(parent) * r1;
            fore.localRotation = Quaternion.Inverse(r1) * r2;
        }
    }
}
