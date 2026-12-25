using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia.Tests
{
    /// <summary>Artefacto mínimo: al quemarse la mecha queda activo un ratito y se gasta.</summary>
    public sealed class TestFirework : Firework
    {
        public float activeSeconds = .2f;
        public int burned;
        float left = -1f;

        protected override void OnBurned()
        {
            burned++;
            left = activeSeconds;
        }

        void Update()
        {
            if (left < 0f) return;
            left -= Time.deltaTime;
            if (left < 0f) Finish();
        }

        public void ForceActivate() => Activate();
        public void ForceFinish() => Finish();
    }

    /// <summary>Mano sin visor: agarra y suelta sólo cuando se lo piden.</summary>
    public sealed class TestHand : XRBaseInteractor
    {
        public override bool isSelectActive => true;
        public override void GetValidTargets(List<IXRInteractable> targets) => targets.Clear();
    }

    public class HandsTests
    {
        const float Dt = .05f;
        readonly List<GameObject> made = new List<GameObject>();
        XRInteractionManager manager;

        [SetUp]
        public void SetUp()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(1234);
            Time.captureDeltaTime = Dt;
            manager = Make("manager", Vector3.zero).AddComponent<XRInteractionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var f in Object.FindObjectsByType<Firework>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(f.gameObject);
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
            IgnitionWorld.Reset();
            Time.captureDeltaTime = 0f;
        }

        GameObject Make(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            made.Add(go);
            return go;
        }

        static void Prepare(GameObject go, bool grab, float fuseSeconds)
        {
            go.AddComponent<SphereCollider>().radius = .02f;
            var body = go.AddComponent<Rigidbody>();
            body.useGravity = false;
            if (grab) go.AddComponent<XRGrabInteractable>();
            var fuseGo = new GameObject("mecha");
            fuseGo.transform.SetParent(go.transform, false);
            var tip = new GameObject("punta").transform;
            tip.SetParent(fuseGo.transform, false);
            tip.localPosition = new Vector3(0f, .04f, 0f);
            var fuse = fuseGo.AddComponent<Fuse>();
            fuse.tip = tip;
            fuse.seconds = fuseSeconds;
            fuse.holdToLight = .2f;
            go.AddComponent<TestFirework>();
        }

        TestFirework MakeFirework(Vector3 pos, float fuseSeconds = 1f)
        {
            var go = Make("cohete", pos);
            Prepare(go, true, fuseSeconds);
            return go.GetComponent<TestFirework>();
        }

        /// <summary>Mesa con un lugar; la plantilla cuelga de un padre apagado, como un prefab.</summary>
        SupplyTable MakeTable(int places = 1)
        {
            var shelf = Make("estante", Vector3.zero);
            shelf.SetActive(false);
            var template = new GameObject("plantilla");
            template.transform.SetParent(shelf.transform, false);
            Prepare(template, true, .3f);
            var table = Make("mesa", Vector3.zero).AddComponent<SupplyTable>();
            table.prefabs = new GameObject[places];
            table.slots = new Transform[places];
            for (int i = 0; i < places; i++)
            {
                table.prefabs[i] = template;
                table.slots[i] = Make("lugar", new Vector3(i * .1f, 1f, 0f)).transform;
            }
            return table;
        }

        /// <summary>Teletransporta un cuerpo: con interpolación, mover sólo el transform no alcanza.</summary>
        static void Move(Component thing, Vector3 pos)
        {
            thing.transform.position = pos;
            thing.GetComponent<Rigidbody>().position = pos;
        }

        static TestFirework[] All() => Object.FindObjectsByType<TestFirework>(FindObjectsSortMode.None);

        TestHand MakeHand(Vector3 pos)
        {
            var go = Make("mano", pos);
            var hand = go.AddComponent<TestHand>();
            hand.interactionManager = manager;
            return hand;
        }

        void Grab(TestHand hand, Component thing)
        {
            var grab = thing.GetComponent<XRGrabInteractable>();
            manager.SelectEnter((IXRSelectInteractor)hand, grab);
        }

        void Release(TestHand hand, Component thing) =>
            manager.SelectExit((IXRSelectInteractor)hand, thing.GetComponent<XRGrabInteractable>());

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        [UnityTest]
        public IEnumerator PrendidoEnLaManoYSoltadoSigueYTerminaSinVolverALaMesa()
        {
            var table = MakeTable();
            table.restockSeconds = 10f;
            yield return Wait(.1f);
            var item = All()[0];
            var hand = MakeHand(new Vector3(0f, 1.3f, 0f));
            yield return null;
            Grab(hand, item);
            yield return Wait(.2f);
            Assert.IsTrue(item.Held);
            var fuse = item.GetComponentInChildren<Fuse>();
            fuse.seconds = .5f;
            fuse.Light();
            Assert.AreEqual(Firework.State.Fusing, item.Current);
            Release(hand, item);
            Move(item, new Vector3(2f, 1f, 0f));
            yield return Wait(.2f);
            Assert.IsFalse(item.Held);
            Assert.AreEqual(Firework.State.Fusing, item.Current);
            yield return Wait(.8f);
            Assert.AreEqual(Firework.State.Spent, item.Current);
            Assert.AreEqual(1, item.burned);
            Assert.Greater(Vector3.Distance(item.transform.position, table.slots[0].position), 1f);
        }

        [UnityTest]
        public IEnumerator ElLugarSeReponeALosCuatroSegundos()
        {
            var table = MakeTable();
            yield return Wait(.1f);
            Assert.AreEqual(1, All().Length);
            Move(All()[0], new Vector3(2f, 1f, 0f));
            yield return Wait(3.5f);
            Assert.AreEqual(1, All().Length, "repuso antes de tiempo");
            yield return Wait(1f);
            Assert.AreEqual(2, All().Length);
        }

        [UnityTest]
        public IEnumerator AlgoMovidoVeinteCentimetrosNoDuplica()
        {
            var table = MakeTable();
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            Move(All()[0], All()[0].transform.position + new Vector3(.2f, 0f, 0f));
            yield return Wait(1.5f);
            Assert.AreEqual(1, All().Length);
        }

        [UnityTest]
        public IEnumerator NoReponeMientrasElLugarEsteOcupadoYLosVecinosNoBloquean()
        {
            var table = MakeTable(2);
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            Assert.AreEqual(2, All().Length, "dos lugares a 10 cm");
            var first = At(table.slots[0].position);
            Move(first, new Vector3(2f, 1f, 0f));
            var intruder = MakeFirework(table.slots[0].position + new Vector3(-.1f, 0f, 0f));
            yield return Wait(1f);
            Assert.AreEqual(3, All().Length, "repuso encima de algo");
            Move(intruder, new Vector3(3f, 1f, 0f));
            yield return Wait(.3f);
            Assert.AreEqual(4, All().Length, "el vecino quieto en su lugar no tiene que bloquear");
        }

        [UnityTest]
        public IEnumerator AlgoOlvidadoSobreUnLugarNoLoDejaVacioParaSiempre()
        {
            var table = MakeTable();
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            Move(All()[0], new Vector3(2f, 1f, 0f));
            // Lo que queda así: algo sin usar, quieto, caído a 10 cm del lugar (un vecino corrido por un estallido).
            var forgotten = MakeFirework(table.slots[0].position + new Vector3(-.1f, 0f, 0f));
            yield return Wait(1f);
            Assert.IsTrue(forgotten != null, "le da tiempo antes de ordenar");
            yield return Wait(1f);
            Assert.IsTrue(forgotten == null, "el lugar quedó trabado");
            Assert.IsNotNull(At(table.slots[0].position), "no repuso");
        }

        [UnityTest]
        public IEnumerator LoQueEstaEnLaManoOPrendidoSobreElLugarNoSeOrdena()
        {
            var table = MakeTable();
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            Move(All()[0], new Vector3(2f, 1f, 0f));
            var held = MakeFirework(table.slots[0].position);
            var lit = MakeFirework(table.slots[0].position + new Vector3(-.1f, 0f, 0f), 30f);
            var hand = MakeHand(held.transform.position);
            yield return null;
            Grab(hand, held);
            lit.GetComponentInChildren<Fuse>().Light();
            yield return Wait(3f);
            Assert.IsTrue(held != null && lit != null);
            Assert.AreEqual(3, All().Length);
        }

        static TestFirework At(Vector3 pos)
        {
            foreach (var f in All()) if (Vector3.Distance(f.transform.position, pos) < .02f) return f;
            return null;
        }

        [UnityTest]
        public IEnumerator LoQueSeQuemaQuietoEnSuLugarSeReemplazaALosCuatroSegundosDeGastado()
        {
            var table = MakeTable();
            yield return Wait(.1f);
            var old = All()[0];
            old.activeSeconds = 2f;
            old.GetComponentInChildren<Fuse>().Light();
            yield return Wait(2.6f);
            Assert.AreEqual(Firework.State.Spent, old.Current);
            yield return Wait(3.3f);
            Assert.IsTrue(old != null, "el resto se tiene que ver un rato: 4 s desde que se gastó, no desde que se prendió");
            Assert.AreEqual(1, All().Length);
            yield return Wait(1f);
            Assert.IsTrue(old == null);
            Assert.AreEqual(1, All().Length);
            Assert.AreEqual(Firework.State.Idle, All()[0].Current);
        }

        [UnityTest]
        public IEnumerator MientrasEstaActivoEnSuLugarNoSeBorraNiSeRepone()
        {
            var table = MakeTable();
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            var item = All()[0];
            item.activeSeconds = 20f;
            item.GetComponentInChildren<Fuse>().Light();
            yield return Wait(2f);
            Assert.AreEqual(Firework.State.Active, item.Current);
            Assert.AreEqual(1, All().Length);
        }

        [UnityTest]
        public IEnumerator UnGastadoEnLaManoSobreElLugarNoSeBorra()
        {
            var table = MakeTable();
            table.restockSeconds = .5f;
            yield return Wait(.1f);
            var item = All()[0];
            var hand = MakeHand(table.slots[0].position);
            yield return null;
            Grab(hand, item);
            item.ForceActivate();
            item.ForceFinish();
            yield return Wait(2f);
            Assert.IsTrue(item != null && item.Held);
            Assert.AreEqual(1, All().Length);
        }

        [UnityTest]
        public IEnumerator ConSesentaRestosQuedanCuarentaYSeVanLosMasViejos()
        {
            var items = new List<TestFirework>();
            for (int i = 0; i < 60; i++) items.Add(MakeFirework(new Vector3(i * .2f, 0f, 3f)));
            yield return null;
            var hand = MakeHand(Vector3.zero);
            yield return null;
            Grab(hand, items[0]);
            foreach (var item in items)
            {
                item.ForceActivate();
                item.ForceFinish();
            }
            yield return Wait(.1f);
            Assert.AreEqual(40, All().Length);
            Assert.IsTrue(items[0] != null, "borró el agarrado");
            Assert.IsTrue(items[1] == null);
            Assert.IsTrue(items[59] != null);
        }

        [UnityTest]
        public IEnumerator ReponerTodoBorraLoSueltoPeroNoLoAgarradoNiElEncendedor()
        {
            var table = MakeTable(2);
            yield return Wait(.1f);
            var held = At(table.slots[0].position);
            var hand = MakeHand(new Vector3(0f, 1.3f, 0f));
            var lighter = Make("encendedor", new Vector3(1f, 1f, 0f)).AddComponent<Lighter>();
            var lit = MakeFirework(new Vector3(3f, 0f, 0f), 20f);
            var spent = MakeFirework(new Vector3(4f, 0f, 0f));
            yield return null;
            Grab(hand, held);
            lit.GetComponentInChildren<Fuse>().Light();
            spent.ForceActivate();
            spent.ForceFinish();
            yield return Wait(.2f);
            table.RestockAll();
            yield return Wait(.2f);
            Assert.IsTrue(held != null && held.Held);
            Assert.IsTrue(lighter != null);
            Assert.IsTrue(lit == null);
            Assert.IsTrue(spent == null);
            Assert.AreEqual(3, All().Length, "el agarrado más los dos lugares llenos");
        }

        [UnityTest]
        public IEnumerator ElGestoDeReinicioPideDosSegundosSeguidosYDisparaUnaVez()
        {
            var table = MakeTable();
            var reset = Make("reinicio", Vector3.zero).AddComponent<ResetGesture>();
            reset.table = table;
            yield return Wait(.1f);
            var loose = MakeFirework(new Vector3(3f, 0f, 0f));
            yield return null;
            reset.enabled = false; // los Tick los maneja el test, sin el Update con el botón suelto
            reset.Tick(true, 1.5f);
            reset.Tick(false, .1f);
            reset.Tick(true, 1.5f);
            yield return null;
            Assert.IsTrue(loose != null);
            reset.Tick(true, .6f);
            yield return null;
            Assert.IsTrue(loose == null);
            var other = MakeFirework(new Vector3(3f, 0f, 0f));
            reset.Tick(true, 5f);
            yield return null;
            Assert.IsTrue(other != null, "sin soltar el botón no repite");
        }

        PlayerSenses MakeSenses()
        {
            var head = Make("cabeza", new Vector3(0f, 1.6f, 0f));
            var senses = Make("sentidos", Vector3.zero).AddComponent<PlayerSenses>();
            senses.head = head.transform;
            return senses;
        }

        static void Explode(float distance) =>
            IgnitionWorld.Blast(new BlastInfo { pos = new Vector3(distance, 1.6f, 0f), radius = .5f, power = 1f });

        [UnityTest]
        public IEnumerator ExplosionCercaAturdeYLejosNo()
        {
            var senses = MakeSenses();
            yield return null;
            Explode(20f);
            Assert.AreEqual(0, senses.Flashes);
            Assert.AreEqual(0f, senses.LastRumble);
            Explode(6f);
            Assert.AreEqual(0, senses.Flashes);
            Assert.That(senses.LastRumble, Is.GreaterThan(0f).And.LessThan(1f));
            Explode(1f);
            Assert.AreEqual(1, senses.Flashes);
            Assert.AreEqual(1f, senses.LastRumble);
            Assert.Greater(senses.VeilAlpha, 0f);
            yield return Wait(.3f);
            Assert.AreEqual(0f, senses.VeilAlpha);
        }

        [UnityTest]
        public IEnumerator UnaBateriaAlLadoNoDestellaMasDeUnaVezCadaMedioSegundo()
        {
            var senses = MakeSenses();
            yield return null;
            for (int i = 0; i < 20; i++)
            {
                Explode(1f);
                yield return null; // 1 s de explosiones seguidas
            }
            Assert.That(senses.Flashes, Is.InRange(1, 2));
        }

        [UnityTest]
        public IEnumerator ElEncendedorPrendeSeApagaAlSoltarloYVuelveAlCinturonEnUnSegundo()
        {
            var head = Make("cabeza", new Vector3(0f, 1.6f, 0f));
            var lighter = Make("encendedor", Vector3.zero).AddComponent<Lighter>();
            lighter.head = head.transform;
            var grab = lighter.GetComponent<XRGrabInteractable>();
            var heat = lighter.GetComponentInChildren<HeatSource>();
            yield return Wait(.2f);
            Assert.IsFalse(heat.hot);
            var belt = lighter.transform.position;
            Assert.AreEqual(.9f, belt.y, .02f);
            Assert.Greater(belt.x, .1f, "a la derecha");

            head.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
            yield return Wait(.5f);
            Assert.Less(Vector3.Distance(lighter.transform.position, belt), .01f, "una mirada chica no lo mueve");
            head.transform.rotation = Quaternion.identity;

            var hand = MakeHand(new Vector3(0f, 1.3f, .4f));
            var other = MakeHand(new Vector3(-.3f, 1.3f, .4f));
            yield return null;
            Grab(hand, lighter);
            yield return Wait(.2f);
            grab.activated.Invoke(new ActivateEventArgs());
            Assert.IsTrue(heat.hot);
            grab.deactivated.Invoke(new DeactivateEventArgs());
            Assert.IsFalse(heat.hot);

            var rocket = MakeFirework(new Vector3(-.3f, 1.3f, .4f), 20f);
            yield return null;
            Grab(other, rocket);
            yield return Wait(.2f);
            Assert.IsTrue(grab.isSelected && rocket.Held);
            var third = MakeHand(new Vector3(0f, 1.3f, .4f));
            yield return null;
            lighter.SetFlame(true);
            Grab(third, lighter);
            Assert.IsFalse(heat.hot, "al pasarlo de mano se apaga");
            Grab(hand, lighter);
            yield return Wait(.1f);
            lighter.SetFlame(true);
            // Se acerca la mano, no el cohete: agarrado lo manda la mano.
            var tip = rocket.GetComponentInChildren<Fuse>().tip;
            other.transform.position += heat.transform.position - tip.position;
            yield return Wait(.6f);
            Assert.AreNotEqual(Firework.State.Idle, rocket.Current);

            Release(hand, lighter);
            yield return Wait(.1f);
            Assert.IsFalse(heat.hot);
            yield return Wait(1.2f);
            Assert.Less(Vector3.Distance(lighter.transform.position, belt), .03f);
            Assert.IsTrue(lighter.GetComponent<Rigidbody>().isKinematic);
        }

        [UnityTest]
        public IEnumerator AlgoAgarradoSePasaDeManoYSeConfiguraParaTirar()
        {
            var item = MakeFirework(new Vector3(0f, 1f, 0f));
            var a = MakeHand(new Vector3(0f, 1f, 0f));
            var b = MakeHand(new Vector3(.2f, 1f, 0f));
            yield return null;
            var grab = item.GetComponent<XRGrabInteractable>();
            Assert.AreEqual(XRBaseInteractable.MovementType.VelocityTracking, grab.movementType);
            Assert.IsTrue(grab.useDynamicAttach && grab.throwOnDetach);
            Grab(a, item);
            yield return null;
            Grab(b, item);
            yield return null;
            Assert.AreEqual(1, grab.interactorsSelecting.Count);
            Assert.AreSame(b, grab.interactorsSelecting[0]);
            Assert.IsTrue(item.Held);
        }
    }
}
