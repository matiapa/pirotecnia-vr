using System.Collections.Generic;
using System.IO;
using Pirotecnia;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace Pirotecnia.EditorTools
{
    /// <summary>Arma Scenes/Nochebuena.unity desde cero y la deja como única escena del build.</summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Pirotecnia/Scenes/Nochebuena.unity";
        const string RigPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab";
        const string SkyPath = "Assets/Pirotecnia/Materials/Cielo.mat";

        const int MaxExtraCakes = 4;

        /// <summary>Lo que hay que correr después de tocar los datos (por ejemplo, al agregar una torta).</summary>
        [MenuItem("Pirotecnia/Regenerar prefabs y escena")]
        static void Regenerate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrefabBuilder.BuildAll();
            BuildAll();
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(int hex, float k = 1f)
        {
            var c = new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f).linear * k;
            c.a = 1f;
            return c;
        }

        public static void BuildAll()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Nochebuena").transform;
            var street = StreetBuilder.Build(root);
            var people = StreetBuilder.Material("Gente", .05f, new Color(.22f, .25f, .4f));
            PeopleBuilder.Build(root, people, street);
            Sky();
            BuildRig();
            BuildSystems(root, street);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneIds.Normalize(ScenePath);
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Escena en " + ScenePath);
        }

        static void Sky()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Pirotecnia/NightSky"));
                AssetDatabase.CreateAsset(material, SkyPath);
            }
            material.SetFloat("_StarBright", 1.5f);
            // Un poco de resplandor bajo, para que los álamos y los techos se recorten.
            material.SetColor("_Zenith", new Color(.035f, .058f, .125f));
            material.SetColor("_Horizon", new Color(.15f, .185f, .3f));
            material.SetColor("_Glow", new Color(.27f, .2f, .13f));
            EditorUtility.SetDirty(material);
            RenderSettings.skybox = material;
            // La luz ambiente y la luna sólo cuentan para los materiales del template (los controles).
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.28f, .3f, .42f);
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            var moon = new GameObject("luz para los controles").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(.75f, .8f, 1f);
            moon.intensity = .45f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(50f, 20f, 0f);
        }

        static void BuildRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.position = StreetBuilder.PlayerSpot;

            var origin = rig.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            PrefabUtility.RecordPrefabInstancePropertyModifications(origin);

            // Los carteles tutoriales y el salto del template no van.
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Affordance Callouts") && t.name != "Jump") continue;
                t.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }

            // El que muestra y esconde esos carteles según la mirada registra un error por cada uno si están apagados.
            foreach (var behaviour in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour.GetType().Name != "CalloutGazeController") continue;
                behaviour.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
            }

            Locomotion(rig);

            var camera = rig.GetComponentInChildren<Camera>(true);
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 800f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            if (camera.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                data.renderPostProcessing = false;
                data.renderShadows = false;
                data.requiresColorOption = CameraOverrideOption.Off;
                data.requiresDepthOption = CameraOverrideOption.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(data);
            }
        }

        /// <summary>
        /// Caminar y girar continuos, sin teletransporte y sin la viñeta que tapa los bordes al moverse.
        /// Todo como override de la instancia: el prefab del template no se toca.
        /// </summary>
        static void Locomotion(GameObject rig)
        {
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "TunnelingVignette") continue;
                t.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }

            foreach (var manager in rig.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                var so = new SerializedObject(manager);
                // Sin las acciones, el control nunca prende el rayo de teletransporte.
                so.FindProperty("m_TeleportMode").objectReferenceValue = null;
                so.FindProperty("m_TeleportModeCancel").objectReferenceValue = null;
                // La mano que no camina es la que gira.
                if (!manager.smoothMotionEnabled) so.FindProperty("m_SmoothTurnEnabled").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                if (so.FindProperty("m_TeleportInteractor").objectReferenceValue is Component ray)
                {
                    ray.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ray.gameObject);
                }
            }

            foreach (var turn in rig.GetComponentsInChildren<ContinuousTurnProvider>(true))
            {
                turn.turnSpeed = 90f;
                turn.enableTurnAround = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(turn);
            }
        }

        /// <summary>Lo que va en la mesa (y el mortero al lado): prefab, posición respecto de la mesa y giro.</summary>
        public static List<(string name, Vector3 at, Quaternion turn)> Layout()
        {
            var list = new List<(string, Vector3, Quaternion)>();
            const float H = StreetBuilder.TableHeight;
            var up = Quaternion.identity;
            // Acostado, con la punta hacia quien elige.
            var lying = Quaternion.Euler(-90f, 0f, 0f);
            void Put(string name, float x, float z, Quaternion turn, float lift = 0f) => list.Add((name, V(x, H + lift, z), turn));

            float left = -1.08f;
            foreach (var cake in CatalogBuilder.CakeNames)
            {
                float width = PrefabBuilder.Load(cake).GetComponent<BoxCollider>().size.x;
                Put(cake, left + width * .5f, .26f, up);
                left += width + .055f;
            }
            Put("Volcan", .72f, .26f, up);
            Put("Volcan", .93f, .26f, up);
            for (int i = 0; i < PrefabBuilder.BombNames.Length; i++) Put("Bomba_" + PrefabBuilder.BombNames[i], -1.04f + i * .135f, .03f, up);
            Put("Bateria", -.76f, -.15f, up);
            Put("Bateria", -.76f, -.29f, up);
            for (int i = 0; i < 8; i++) Put("Petardo", -.34f + i % 4 * .065f, -.17f - i / 4 * .1f, up);
            for (int i = 0; i < 3; i++) Put("Candela", .06f + i * .065f, .09f, lying, .022f);
            for (int i = 0; i < 3; i++) Put("Canita", .27f + i * .06f, .11f, lying, .018f);
            for (int i = 0; i < 3; i++) Put("Bengala", .47f + i * .05f, .06f, lying, .012f);
            for (int i = 0; i < 5; i++) Put("Estrellita", .69f + i * .04f, .06f, lying, .006f);
            for (int i = 0; i < 4; i++) Put("Petardo", .93f + i % 2 * .1f, -.19f - i / 2 * .1f, up);
            // El mortero, en el piso, al lado de la mesa.
            list.Add(("Mortero", V(-1.55f, 0f, .15f), up));
            // Las tortas agregadas a mano no entran en la mesa: van en fila en el piso, pasando el mortero.
            var extra = CatalogBuilder.ExtraCakes();
            if (extra.Length > MaxExtraCakes) Debug.LogWarning($"Entran {MaxExtraCakes} tortas propias; sobran {extra.Length - MaxExtraCakes}.");
            for (int i = 0; i < extra.Length && i < MaxExtraCakes; i++) list.Add((extra[i], V(-2.05f - i * .45f, 0f, .15f), up));
            return list;
        }

        static SupplyTable BuildTable(Transform root)
        {
            var table = new GameObject("mesa de pirotecnia").AddComponent<SupplyTable>();
            table.transform.SetParent(root, false);
            table.transform.position = StreetBuilder.TableSpot;
            var prefabs = new List<GameObject>();
            var slots = new List<Transform>();
            foreach (var (name, at, turn) in Layout())
            {
                var slot = new GameObject($"{slots.Count:00} {name}").transform;
                slot.SetParent(table.transform, false);
                slot.localPosition = at;
                slot.localRotation = turn;
                slots.Add(slot);
                prefabs.Add(PrefabBuilder.Load(name));
            }
            table.prefabs = prefabs.ToArray();
            table.slots = slots.ToArray();
            return table;
        }

        static GameObject Place(Transform root, string prefab, Vector3 at)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabBuilder.Load(prefab));
            go.transform.SetParent(root, false);
            go.transform.position = at;
            return go;
        }

        static Transform Spot(Transform root, string name, Vector3 at)
        {
            var go = new GameObject(name).transform;
            go.SetParent(root, false);
            go.position = at;
            return go;
        }

        static void BuildSystems(Transform root, StreetBuilder.Result street)
        {
            var systems = new GameObject("sistemas").transform;
            systems.SetParent(root, false);
            T Add<T>(string name) where T : Component => Spot(systems, name, Vector3.zero).gameObject.AddComponent<T>();

            Add<XRInteractionManager>("interacciones");
            var sky = Add<SkyFx>("cielo");
            sky.starMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Pirotecnia/Materials/Resources/Estrella.mat");
            sky.smokeMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Pirotecnia/Materials/Resources/Humo.mat");
            Add<SoundField>("sonido").bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/Pirotecnia/Audio/Resources/SoundBank.asset");
            Add<FlashLights>("destellos");
            Add<PlayerSenses>("sentidos");
            Add<QualityBoot>("calidad");
            Add<PerfGuard>("rendimiento");

            var table = BuildTable(root);
            Add<ResetGesture>("reinicio").table = table;

            // Fuera de la mesa: el encendedor (vuelve solo al cinturón) y las botellas.
            Place(root, "Encendedor", StreetBuilder.PlayerSpot + V(.25f, .9f, .1f));
            foreach (var at in new[] { V(1.4f, 0f, -5.38f), V(1.66f, 0f, -5.62f) })
                Place(root, "Botella", at).AddComponent<HomeSpot>().table = table;

            var walk = Add<Walkable>("vereda");
            walk.blocked = street.blocked.ToArray();
            walk.roadDrop = StreetBuilder.RoadDrop;
            walk.roadHalfWidth = StreetBuilder.RoadHalf;

            foreach (var at in StreetBuilder.HookSpots) Spot(root, "gancho", at).gameObject.AddComponent<Hook>();

            var twinkle = Add<Twinkle>("guirnaldas");
            twinkle.strings = street.twinkle;

            var face = Spot(root, "reloj", StreetBuilder.ClockSpot);
            face.gameObject.AddComponent<MeshFilter>();
            var renderer = face.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = street.glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var clock = face.gameObject.AddComponent<NochebuenaClock>();
            clock.digitHeight = .42f;

            var town = Add<TownFireworks>("pueblo");
            var effects = new List<EffectDef>();
            foreach (var bomb in PrefabBuilder.BombNames) effects.Add(CatalogBuilder.Load(bomb));
            town.effects = effects.ToArray();

            var ambience = Add<Ambience>("ambiente");
            ambience.crickets = new[]
            {
                Spot(systems, "grillos 1", V(-9f, .1f, -8f)), Spot(systems, "grillos 2", V(8f, .1f, 8f)),
                Spot(systems, "grillos 3", V(14f, .1f, -7f))
            };
            ambience.music = Spot(systems, "cumbia", V(10.5f, 1.6f, -9.5f));
            ambience.town = Spot(systems, "pueblo lejos", V(0f, 10f, 60f));
            ambience.townFireworks = town;

            Notice(root, street).clock = clock;
            Menu(root, street);
            MortarHelp(root, street);
        }

        static void MortarHelp(Transform root, StreetBuilder.Result street)
        {
            var help = new GameObject("ayuda del mortero").AddComponent<MortarSign>();
            help.transform.SetParent(root, false);
            var lines = new[] { "PONÉ UNA BOMBA|DE LA MESA", "SOLTALA EN|LA BOCA", "PRENDÉ LA MECHA|Y ALEJATE" };
            help.texts = new GameObject[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var text = lines[i];
                help.texts[i] = Sign(help.transform, "mortero paso " + i, street.glow, kit =>
                {
                    float width = .0065f * 6f * Mathf.Max(text.Split('|')[0].Length, text.Split('|')[1].Length) + .06f;
                    Plate(kit, 0f, 0f, width + .024f, .204f, .012f, C(0xe8b23a, .8f));
                    Plate(kit, 0f, 0f, width, .18f, .006f, C(0x12141f));
                    kit.Text(text, Vector3.zero, Vector3.right, Vector3.up, .0065f, C(0xf4f0e4, .9f));
                });
                help.texts[i].SetActive(false);
            }
            // El aro de la boca, acostado, y el brillo de la punta de la mecha, que mira al jugador.
            help.ring = Sign(help.transform, "mortero aro", street.glow, kit =>
                kit.Disc(Vector3.zero, Vector3.up, .095f, 24, C(0x7fe08a, .9f), .062f)).transform;
            help.spark = Sign(help.transform, "mortero brillo", street.glow, kit =>
                kit.Disc(Vector3.zero, Vector3.back, .022f, 16, C(0xffd76a, .9f), .012f)).transform;
            help.ring.gameObject.SetActive(false);
            help.spark.gameObject.SetActive(false);
        }

        /// <summary>Un cartel hecho de cuadros y letras de puntos, como el de inicio.</summary>
        static GameObject Sign(Transform parent, string name, Material material, System.Action<MeshKit> draw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var kit = new MeshKit();
            draw(kit);
            go.AddComponent<MeshFilter>().sharedMesh = kit.Save($"{StreetBuilder.MeshesFolder}/{name.Replace(' ', '_')}.asset");
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>Rectángulo de frente, centrado en (x, y).</summary>
        static void Plate(MeshKit kit, float x, float y, float width, float height, float z, Color color) => kit.Quad(
            V(x - width * .5f, y - height * .5f, z), V(x - width * .5f, y + height * .5f, z),
            V(x + width * .5f, y + height * .5f, z), V(x + width * .5f, y - height * .5f, z), color);

        static void Menu(Transform root, StreetBuilder.Result street)
        {
            var menu = new GameObject("menu de intensidad").AddComponent<ExplosiveMenu>();
            menu.transform.SetParent(root, false);
            var panel = new GameObject("panel").transform;
            panel.SetParent(menu.transform, false);
            panel.position = StreetBuilder.PlayerSpot + V(0f, 1.5f, 1.2f);
            menu.panel = panel.gameObject;

            var white = C(0xf4f0e4, .9f);
            var buttons = new[] { (name: "menos", at: new Vector2(-.34f, -.02f), size: new Vector2(.15f, .15f)),
                (name: "mas", at: new Vector2(.34f, -.02f), size: new Vector2(.15f, .15f)),
                (name: "cerrar", at: new Vector2(0f, -.21f), size: new Vector2(.32f, .09f)) };
            Sign(panel, "menu fondo", street.glow, kit =>
            {
                Plate(kit, 0f, 0f, .94f, .58f, .012f, C(0xe8b23a, .8f));
                Plate(kit, 0f, 0f, .91f, .55f, .006f, C(0x12141f));
                kit.Text("INTENSIDAD DE LOS EXPLOSIVOS", V(0f, .22f, 0f), Vector3.right, Vector3.up, .0048f, C(0xffc23a));
                foreach (var b in buttons) Plate(kit, b.at.x, b.at.y, b.size.x, b.size.y, .003f, C(0x3a4670, .9f));
                kit.Text("-", V(-.34f, -.02f, 0f), Vector3.right, Vector3.up, .018f, white);
                kit.Text("+", V(.34f, -.02f, 0f), Vector3.right, Vector3.up, .018f, white);
                kit.Text("CERRAR", V(0f, -.21f, 0f), Vector3.right, Vector3.up, .0065f, white);
            });

            menu.levels = new GameObject[Core.ExplosiveIntensity.Levels];
            for (int i = 0; i < menu.levels.Length; i++)
            {
                int level = i;
                menu.levels[i] = Sign(panel, "menu nivel " + i, street.glow, kit =>
                {
                    kit.Text(Core.ExplosiveIntensity.Name(level), V(0f, .12f, 0f), Vector3.right, Vector3.up, .0085f, white);
                    // La barra de cinco escalones.
                    for (int s = 0; s < Core.ExplosiveIntensity.Levels; s++)
                    {
                        float height = .045f + s * .022f;
                        Plate(kit, -.18f + s * .09f, -.09f + height * .5f, .07f, height, 0f,
                            s <= level ? C(s < 2 ? 0x7fe08a : s < 4 ? 0xffc23a : 0xff5a3a, .9f) : C(0x2a2d3c));
                    }
                });
                menu.levels[i].SetActive(i == Core.ExplosiveIntensity.Default);
            }

            var parts = new XRSimpleInteractable[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var go = new GameObject("boton " + buttons[i].name) { layer = LayerMask.NameToLayer("UI") };
                go.transform.SetParent(panel, false);
                go.transform.localPosition = V(buttons[i].at.x, buttons[i].at.y, 0f);
                var box = go.AddComponent<BoxCollider>();
                box.size = V(buttons[i].size.x, buttons[i].size.y, .02f);
                // Se apunta y se toca, pero nada físico choca contra el menú.
                box.excludeLayers = ~0;
                parts[i] = go.AddComponent<XRSimpleInteractable>();
                parts[i].colliders.Clear();
                parts[i].colliders.Add(box);
                var poke = go.AddComponent<XRPokeFilter>();
                poke.pokeInteractable = parts[i];
                poke.pokeCollider = box;
            }
            menu.less = parts[0];
            menu.more = parts[1];
            menu.close = parts[2];
            panel.gameObject.SetActive(false);
        }

        static StartNotice Notice(Transform root, StreetBuilder.Result street)
        {
            var go = new GameObject("cartel de inicio");
            go.transform.SetParent(root, false);
            go.transform.position = StreetBuilder.PlayerSpot + V(0f, 1.5f, 2f);
            var kit = new MeshKit();
            void Panel(float width, float height, float z, Color color) => kit.Quad(V(-width * .5f, -height * .5f, z),
                V(-width * .5f, height * .5f, z), V(width * .5f, height * .5f, z), V(width * .5f, -height * .5f, z), color);
            Panel(1.52f, .66f, .012f, C(0xe8b23a, .8f));
            Panel(1.48f, .62f, .006f, C(0x12141f));
            var white = C(0xf4f0e4, .9f);
            kit.Text("AVISO", V(0f, .22f, 0f), Vector3.right, Vector3.up, .0095f, C(0xffc23a));
            kit.Text("ESTE JUEGO TIENE DESTELLOS FUERTES|Y LUCES QUE PARPADEAN.|SI SOS FOTOSENSIBLE, NO LO USES.",
                V(0f, .02f, 0f), Vector3.right, Vector3.up, .0068f, white);
            kit.Text("APRETÁ EL GATILLO PARA ARRANCAR.", V(0f, -.21f, 0f), Vector3.right, Vector3.up, .0068f, C(0x7fe08a));
            var mesh = kit.Save($"{StreetBuilder.MeshesFolder}/cartel.asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = street.glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.AddComponent<StartNotice>();
        }
    }
}
