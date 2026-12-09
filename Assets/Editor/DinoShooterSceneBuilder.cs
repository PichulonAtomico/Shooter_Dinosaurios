using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ShooterDinosaurios;

namespace ShooterDinosaurios.EditorTools
{
    /// <summary>
    /// Herramienta de Editor para construir automaticamente todo el nivel 3D,
    /// prefabs de los 3 dinosaurios, arma FPS, recolectables, sonidos WAV,
    /// AnimatorControllers, NavMesh y UI conectada.
    /// Uso en Unity: Menu superior -> DinoShooter -> Construir Nivel Completo
    /// </summary>
    public static class DinoShooterSceneBuilder
    {
        private const string CARPETA_MATS = "Assets/Materials";
        private const string CARPETA_PREFABS = "Assets/Prefabs";
        private const string CARPETA_AUDIO = "Assets/Audio";
        private const string CARPETA_ANIMS = "Assets/Animations";
        private const string CARPETA_UI = "Assets/UI";
        private const string RUTA_ESCENA = "Assets/Scenes/NivelDinosaurios.unity";

        [MenuItem("DinoShooter/Reparar Altar Central y Arma")]
        public static void RepararAltarCentralYArma()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Salir de Play Mode",
                    "Detene el modo Play antes de ejecutar 'Reparar Altar Central y Arma' para que los cambios se guarden en la escena.",
                    "Entendido"
                );
                return;
            }

            GameObject altar = GameObject.Find("AltarCentral");
            if (altar != null)
            {
                altar.transform.localPosition = new Vector3(0f, 0.02f, 12f);
                altar.transform.localScale = new Vector3(11f, 0.02f, 11f);

                // Quitamos cualquier collider del AltarCentral (el SueloIsla ya esta justo debajo)
                Collider[] collidersAltar = altar.GetComponents<Collider>();
                for (int i = 0; i < collidersAltar.Length; i++)
                {
                    UnityEngine.Object.DestroyImmediate(collidersAltar[i]);
                }

                EditorUtility.SetDirty(altar);
            }

            NavMeshSurface nav = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            if (nav != null)
            {
                nav.BuildNavMesh();
                EditorUtility.SetDirty(nav);
            }

            ArmaFPS arma = UnityEngine.Object.FindFirstObjectByType<ArmaFPS>();
            if (arma != null)
            {
                arma.cargadorMaximo = 5;
                arma.cadenciaDisparo = 3f;
                EditorUtility.SetDirty(arma);
            }

            Scene escenaActiva = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escenaActiva);
            EditorSceneManager.SaveScene(escenaActiva);
            EditorUtility.DisplayDialog(
                "Reparacion Lista",
                "Se quito por completo el collider del Altar Central, se rehizo el NavMesh y se guardo la escena con las 5 balas / 3s de cooldown.",
                "OK"
            );
        }

        [MenuItem("DinoShooter/Actualizar Solo Menu y UI")]
        public static void ActualizarSoloMenuYUI()
        {
            AsegurarCarpetas();
            Sprite spriteBlanco = CrearSpriteBlancoUI();

            GameObject canvasAnterior = GameObject.Find("CanvasUI");
            if (canvasAnterior != null)
                UnityEngine.Object.DestroyImmediate(canvasAnterior);

            EventSystem evAnterior = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (evAnterior != null)
                UnityEngine.Object.DestroyImmediate(evAnterior.gameObject);

            UIManager nuevaUI = ConstruirInterfazCompleta(spriteBlanco);

            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.uiManager = nuevaUI;
                EditorUtility.SetDirty(gm);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            EditorUtility.DisplayDialog("UI Actualizada", "Se actualizo el Menu Principal con el boton 'CONTROLES Y REGLAS' sin modificar el mapa.", "OK");
        }

        [MenuItem("DinoShooter/Construir Nivel Completo")]
        public static void ConstruirNivelCompleto()
        {
            AsegurarCarpetas();

            // 1. Sprite blanco base para que las barras Image.Type.Filled funcionen perfecto en Unity 6
            Sprite spriteBlanco = CrearSpriteBlancoUI();

            // 2. Sonidos WAV procedurales
            Dictionary<string, AudioClip> audios = GenerarAudiosProcedurales();

            // 3. Materiales URP
            Dictionary<string, Material> mats = GenerarMaterialesURP();

            // 4. Animaciones y AnimatorControllers reales
            RuntimeAnimatorController animArma = CrearAnimatorArma();
            RuntimeAnimatorController animDino = CrearAnimatorDinosaurio();

            // 5. Prefabs (proyectiles, recolectables y 3 dinosaurios)
            GameObject prefabBalaJugador = CrearPrefabProyectil("ProyectilJugador", mats["Bala"], 0.16f, true, audios["impacto"]);
            GameObject prefabVeneno = CrearPrefabProyectil("ProyectilVeneno", mats["Veneno"], 0.32f, false, audios["impacto"]);

            GameObject prefabAmbar = CrearPrefabAmbar(mats["Ambar"], audios["recoger_ambar"]);
            GameObject prefabBotiquin = CrearPrefabBotiquin(mats["BotiquinBlanco"], mats["BotiquinRojo"], audios["recoger_botiquin"]);
            GameObject prefabSobrecarga = CrearPrefabSobrecarga(mats["Sobrecarga"], audios["recoger_boost"]);

            GameObject[] tablaDropsComunes = { prefabAmbar, prefabBotiquin, prefabSobrecarga };

            GameObject prefabRaptor = CrearPrefabVelociraptor(mats, animDino, tablaDropsComunes, audios);
            GameObject prefabDilopho = CrearPrefabDilophosaurus(mats, animDino, prefabVeneno, tablaDropsComunes, audios);
            GameObject prefabTRex = CrearPrefabTyrannosaurus(mats, animDino, tablaDropsComunes, audios);

            // 6. Nueva escena 3D completa
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigurarIluminacionYAmbiente();

            // 7. Entorno 3D + NavMeshSurface
            GameObject entorno = ConstruirMapaPrehistorico(mats);
            NavMeshSurface navSurface = entorno.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.BuildNavMesh();

            // 8. Puntos de patrulla, spawn de enemigos, ambar esparcido y jefe
            Transform[] puntosPatrulla = CrearPuntosEnEscena("PuntosPatrulla", new[]
            {
                new Vector3(-22f, 0.2f, -14f),
                new Vector3(22f, 0.2f, -14f),
                new Vector3(-24f, 0.2f, 10f),
                new Vector3(24f, 0.2f, 10f),
                new Vector3(-16f, 0.2f, 26f),
                new Vector3(16f, 0.2f, 26f),
                new Vector3(0f, 0.2f, -4f),
                new Vector3(0f, 0.2f, 22f)
            });

            Transform[] puntosSpawn = CrearPuntosEnEscena("PuntosSpawnEnemigos", new[]
            {
                new Vector3(-28f, 0.2f, -4f),
                new Vector3(28f, 0.2f, -4f),
                new Vector3(-28f, 0.2f, 22f),
                new Vector3(28f, 0.2f, 22f),
                new Vector3(-12f, 0.2f, 30f),
                new Vector3(12f, 0.2f, 30f)
            });

            // 7 ambares esparcidos por el mapa (se requieren 5 por defecto para invocar al T-Rex)
            Transform[] puntosAmbar = CrearPuntosEnEscena("PuntosAmbarMapa", new[]
            {
                new Vector3(-16f, 1.0f, -14f),
                new Vector3(18f, 1.0f, -12f),
                new Vector3(-26f, 1.0f, 4f),
                new Vector3(26f, 1.0f, 6f),
                new Vector3(0f, 1.2f, 12f),
                new Vector3(-18f, 1.0f, 28f),
                new Vector3(20f, 1.0f, 26f)
            });

            GameObject puntoJefeObj = new GameObject("PuntoSpawn_Tyrannosaurus");
            puntoJefeObj.transform.position = new Vector3(0f, 0.2f, 14f);
            puntoJefeObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // 9. Jugador FPS + Arma 3D
            CrearJugadorFPS(mats, animArma, prefabBalaJugador, audios);

            // 10. UI Completa (Menu Inicio, HUD, Barra Jefe, Victoria, Derrota)
            UIManager uiManager = ConstruirInterfazCompleta(spriteBlanco);

            // 11. GestorSpawns y GameManager conectados
            GameObject sistemas = new GameObject("SistemasJuego");

            GestorSpawns gestorSpawns = sistemas.AddComponent<GestorSpawns>();
            gestorSpawns.puntosSpawnEnemigos = puntosSpawn;
            gestorSpawns.puntosPatrullaMapa = puntosPatrulla;
            gestorSpawns.puntosAmbarMapa = puntosAmbar;
            gestorSpawns.prefabsEnemigosComunes = new[] { prefabRaptor, prefabDilopho };
            gestorSpawns.prefabAmbar = prefabAmbar;
            gestorSpawns.prefabTyrannosaurus = prefabTRex;
            gestorSpawns.puntoSpawnJefe = puntoJefeObj.transform;
            gestorSpawns.enemigosIniciales = 4;
            gestorSpawns.maxEnemigosSimultaneos = 6;
            gestorSpawns.intervaloSpawn = 8f;

            AudioSource audioGlobal = sistemas.AddComponent<AudioSource>();
            audioGlobal.playOnAwake = false;

            GameManager gameManager = sistemas.AddComponent<GameManager>();
            gameManager.ambarParaJefe = 5;
            gameManager.uiManager = uiManager;
            gameManager.gestorSpawns = gestorSpawns;
            gameManager.audioGlobal = audioGlobal;
            gameManager.sonidoVictoria = audios["victoria"];
            gameManager.sonidoDerrota = audios["derrota"];
            gameManager.sonidoAparicionJefe = audios["trex_rugido"];

            // 12. Guardar escena y registrarla en Build Settings
            EditorSceneManager.SaveScene(escena, RUTA_ESCENA);
            RegistrarEscenaEnBuildSettings(RUTA_ESCENA);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "DinoShooter Listo!",
                "Se construyo el nivel completo en:\n" + RUTA_ESCENA +
                "\n\nPresiona PLAY en Unity para probarlo.\n\n" +
                "Controles:\n" +
                "- WASD: Moverse | Shift: Correr | Espacio: Saltar\n" +
                "- Mouse: Apuntar | Click Izq.: Disparar | R: Recargar\n\n" +
                "Objetivo: Junta 5 ambares esparcidos por el mapa para despertar al Tyrannosaurus y derrotalo!",
                "Genial"
            );
        }

        private static void AsegurarCarpetas()
        {
            string[] carpetas = { CARPETA_MATS, CARPETA_PREFABS, CARPETA_AUDIO, CARPETA_ANIMS, CARPETA_UI, "Assets/Scenes" };
            foreach (string carpeta in carpetas)
            {
                if (!Directory.Exists(carpeta))
                    Directory.CreateDirectory(carpeta);
            }
            AssetDatabase.Refresh();
        }

        private static Sprite CrearSpriteBlancoUI()
        {
            string ruta = CARPETA_UI + "/BlancoUI.png";
            if (!File.Exists(ruta))
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] pixeles = new Color[16];
                for (int i = 0; i < pixeles.Length; i++) pixeles[i] = Color.white;
                tex.SetPixels(pixeles);
                tex.Apply();
                File.WriteAllBytes(ruta, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        }

        // =========================================================================
        // GENERACION DE MATERIALES URP
        // =========================================================================

        private static Dictionary<string, Material> GenerarMaterialesURP()
        {
            var dict = new Dictionary<string, Material>
            {
                ["Suelo"] = CrearMaterial("Mat_Suelo", new Color(0.24f, 0.34f, 0.19f), 0.12f),
                ["Acantilado"] = CrearMaterial("Mat_Acantilado", new Color(0.32f, 0.27f, 0.22f), 0.15f),
                ["PiedraRuina"] = CrearMaterial("Mat_PiedraRuina", new Color(0.48f, 0.46f, 0.41f), 0.2f),
                ["Tronco"] = CrearMaterial("Mat_Tronco", new Color(0.34f, 0.22f, 0.13f), 0.1f),
                ["Follaje"] = CrearMaterial("Mat_Follaje", new Color(0.14f, 0.42f, 0.17f), 0.15f),
                ["Altar"] = CrearMaterial("Mat_Altar", new Color(0.36f, 0.32f, 0.29f), 0.35f),

                ["ArmaMetal"] = CrearMaterial("Mat_ArmaMetal", new Color(0.16f, 0.18f, 0.21f), 0.65f, 0.7f),
                ["ArmaDetalle"] = CrearMaterial("Mat_ArmaDetalle", new Color(0.75f, 0.55f, 0.18f), 0.5f, 0.5f),
                ["Bala"] = CrearMaterialEmisivo("Mat_Bala", new Color(1f, 0.85f, 0.25f), new Color(1f, 0.7f, 0.1f) * 2.2f),
                ["Veneno"] = CrearMaterialEmisivo("Mat_Veneno", new Color(0.35f, 0.98f, 0.15f), new Color(0.25f, 1f, 0.1f) * 2.2f),

                ["Ambar"] = CrearMaterialEmisivo("Mat_Ambar", new Color(1f, 0.62f, 0.08f), new Color(1f, 0.5f, 0.05f) * 1.6f),
                ["BotiquinBlanco"] = CrearMaterial("Mat_BotiquinBlanco", new Color(0.95f, 0.95f, 0.95f), 0.4f),
                ["BotiquinRojo"] = CrearMaterialEmisivo("Mat_BotiquinRojo", new Color(0.9f, 0.12f, 0.12f), new Color(0.6f, 0.05f, 0.05f)),
                ["Sobrecarga"] = CrearMaterialEmisivo("Mat_Sobrecarga", new Color(0.12f, 0.88f, 1f), new Color(0.1f, 0.8f, 1f) * 1.8f),

                ["RaptorPiel"] = CrearMaterial("Mat_RaptorPiel", new Color(0.22f, 0.52f, 0.26f), 0.3f),
                ["RaptorFranja"] = CrearMaterial("Mat_RaptorFranja", new Color(0.76f, 0.62f, 0.2f), 0.25f),
                ["DilophoPiel"] = CrearMaterial("Mat_DilophoPiel", new Color(0.15f, 0.44f, 0.48f), 0.35f),
                ["DilophoGola"] = CrearMaterialEmisivo("Mat_DilophoGola", new Color(0.85f, 0.88f, 0.12f), new Color(0.55f, 0.7f, 0.08f)),
                ["TRexPiel"] = CrearMaterial("Mat_TRexPiel", new Color(0.46f, 0.14f, 0.12f), 0.3f),
                ["TRexVientre"] = CrearMaterial("Mat_TRexVientre", new Color(0.64f, 0.46f, 0.32f), 0.2f),
                ["OjoBrillante"] = CrearMaterialEmisivo("Mat_OjoBrillante", new Color(1f, 0.92f, 0.15f), new Color(1f, 0.75f, 0.05f) * 2.0f),
                ["OjoTRex"] = CrearMaterialEmisivo("Mat_OjoTRex", new Color(1f, 0.22f, 0.08f), new Color(1f, 0.18f, 0.05f) * 2.5f),
                ["Dientes"] = CrearMaterial("Mat_Dientes", new Color(0.96f, 0.94f, 0.86f), 0.4f)
            };

            return dict;
        }

        private static Material CrearMaterial(string nombre, Color color, float smoothness, float metallic = 0f)
        {
            string ruta = $"{CARPETA_MATS}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }

            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CrearMaterialEmisivo(string nombre, Color color, Color emision)
        {
            Material mat = CrearMaterial(nombre, color, 0.55f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // GENERACION DE AUDIOS WAV PROCEDURALES
        // =========================================================================

        private static Dictionary<string, AudioClip> GenerarAudiosProcedurales()
        {
            var rutas = new Dictionary<string, string>();
            System.Random rnd = new System.Random(12345);

            rutas["disparo"] = EscribirWav("disparo", 0.18f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 24f);
                float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float golpe = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 55f, t / d) * t);
                return (ruido * 0.65f + golpe * 0.7f) * env * 0.8f;
            });

            rutas["recarga"] = EscribirWav("recarga", 0.45f, (t, d) =>
            {
                float c1 = Mathf.Exp(-Mathf.Abs(t - 0.08f) * 60f) * Mathf.Sin(2f * Mathf.PI * 950f * t);
                float c2 = Mathf.Exp(-Mathf.Abs(t - 0.28f) * 55f) * Mathf.Sin(2f * Mathf.PI * 1350f * t);
                return (c1 + c2) * 0.65f;
            });

            rutas["paso"] = EscribirWav("paso", 0.12f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 32f);
                float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0) * 0.35f;
                float tono = Mathf.Sin(2f * Mathf.PI * 85f * t) * 0.55f;
                return (ruido + tono) * env;
            });

            rutas["impacto"] = EscribirWav("impacto", 0.12f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 35f);
                return Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 140f, t / d) * t) * env * 0.7f;
            });

            rutas["raptor"] = EscribirWav("raptor", 0.38f, (t, d) =>
            {
                float env = Mathf.Sin(Mathf.PI * (t / d)) * Mathf.Exp(-t * 2.5f);
                float freq = 880f + Mathf.Sin(t * 55f) * 240f - t * 650f;
                return Mathf.Sin(2f * Mathf.PI * Mathf.Max(220f, freq) * t) * env * 0.7f;
            });

            rutas["dilophosaurus"] = EscribirWav("dilophosaurus", 0.35f, (t, d) =>
            {
                float env = Mathf.Sin(Mathf.PI * (t / d));
                float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float silbido = Mathf.Sin(2f * Mathf.PI * (620f + Mathf.Sin(t * 40f) * 180f) * t);
                return (ruido * 0.55f + silbido * 0.45f) * env * 0.65f;
            });

            rutas["trex_rugido"] = EscribirWav("trex_rugido", 1.15f, (t, d) =>
            {
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t / d, 0.7f));
                float freq = Mathf.Lerp(145f, 58f, t / d) + Mathf.Sin(t * 24f) * 16f;
                float rugido = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 2.02f * t);
                float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0) * 0.32f;
                return Mathf.Clamp((rugido * 0.55f + ruido) * env, -1f, 1f) * 0.85f;
            });

            rutas["dino_muerte"] = EscribirWav("dino_muerte", 0.55f, (t, d) =>
            {
                float env = 1f - (t / d);
                float freq = Mathf.Lerp(260f, 65f, t / d);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.65f;
            });

            rutas["recoger_ambar"] = EscribirWav("recoger_ambar", 0.42f, (t, d) =>
            {
                float freq = t < 0.14f ? 523.25f : (t < 0.28f ? 659.25f : 783.99f);
                float env = Mathf.Exp(-(t % 0.14f) * 9f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            });

            rutas["recoger_botiquin"] = EscribirWav("recoger_botiquin", 0.36f, (t, d) =>
            {
                float freq = t < 0.18f ? 440f : 587.33f;
                float env = Mathf.Exp(-(t % 0.18f) * 8f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            });

            rutas["recoger_boost"] = EscribirWav("recoger_boost", 0.5f, (t, d) =>
            {
                float env = Mathf.Sin(Mathf.PI * (t / d));
                float freq = Mathf.Lerp(320f, 1280f, t / d);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            });

            rutas["danio_jugador"] = EscribirWav("danio_jugador", 0.24f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 14f);
                float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0) * 0.4f;
                float golpe = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 60f, t / d) * t);
                return (golpe * 0.7f + ruido) * env * 0.8f;
            });

            rutas["victoria"] = EscribirWav("victoria", 1.1f, (t, d) =>
            {
                float freq = t < 0.25f ? 523.25f : (t < 0.5f ? 659.25f : (t < 0.75f ? 783.99f : 1046.5f));
                float env = 1f - (t / d) * 0.45f;
                return (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.25f) * env * 0.6f;
            });

            rutas["derrota"] = EscribirWav("derrota", 0.95f, (t, d) =>
            {
                float freq = t < 0.3f ? 329.63f : (t < 0.6f ? 293.66f : 220f);
                float env = 1f - (t / d) * 0.5f;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            });

            AssetDatabase.Refresh();

            var clips = new Dictionary<string, AudioClip>();
            foreach (var par in rutas)
            {
                clips[par.Key] = AssetDatabase.LoadAssetAtPath<AudioClip>(par.Value);
            }
            return clips;
        }

        private static string EscribirWav(string nombre, float duracionSegundos, Func<float, float, float> generador)
        {
            string ruta = $"{CARPETA_AUDIO}/{nombre}.wav";
            int sampleRate = 22050;
            int totalMuestras = Mathf.Max(1, Mathf.FloorToInt(sampleRate * duracionSegundos));
            int bytesDatos = totalMuestras * 2;

            using (FileStream fs = new FileStream(ruta, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + bytesDatos);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(bytesDatos);

                for (int i = 0; i < totalMuestras; i++)
                {
                    float t = (float)i / sampleRate;
                    float muestra = Mathf.Clamp(generador(t, duracionSegundos), -1f, 1f);
                    bw.Write((short)(muestra * short.MaxValue));
                }
            }

            return ruta;
        }

        // =========================================================================
        // GENERACION DE ANIMATIONS + ANIMATOR CONTROLLERS (PUNTITO EXTRA)
        // =========================================================================

        private static RuntimeAnimatorController CrearAnimatorArma()
        {
            string rutaController = CARPETA_ANIMS + "/ArmaController.controller";
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rutaController);
            controller.AddParameter("Disparar", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Recargar", AnimatorControllerParameterType.Trigger);

            AnimationClip clipIdle = CrearClip("Arma_Idle", true, clip =>
            {
                var curvaY = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.9f, 0.008f),
                    new Keyframe(1.8f, 0f)
                );
                clip.SetCurve("Modelo", typeof(Transform), "localPosition.y", curvaY);
            });

            AnimationClip clipDisparar = CrearClip("Arma_Disparar", false, clip =>
            {
                var curvaZ = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.04f, -0.14f),
                    new Keyframe(0.16f, 0f)
                );
                var curvaRotX = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.04f, -8f),
                    new Keyframe(0.16f, 0f)
                );
                clip.SetCurve("Modelo", typeof(Transform), "localPosition.z", curvaZ);
                clip.SetCurve("Modelo", typeof(Transform), "localEulerAnglesRaw.x", curvaRotX);
            });

            AnimationClip clipRecargar = CrearClip("Arma_Recargar", false, clip =>
            {
                var curvaY = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.25f, -0.22f),
                    new Keyframe(1.05f, -0.22f),
                    new Keyframe(1.35f, 0f)
                );
                var curvaRotZ = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.25f, 32f),
                    new Keyframe(1.05f, 32f),
                    new Keyframe(1.35f, 0f)
                );
                clip.SetCurve("Modelo", typeof(Transform), "localPosition.y", curvaY);
                clip.SetCurve("Modelo", typeof(Transform), "localEulerAnglesRaw.z", curvaRotZ);
            });

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle");
            stIdle.motion = clipIdle;
            sm.defaultState = stIdle;

            AnimatorState stDisparar = sm.AddState("Disparar");
            stDisparar.motion = clipDisparar;

            AnimatorState stRecargar = sm.AddState("Recargar");
            stRecargar.motion = clipRecargar;

            var tDisparo = sm.AddAnyStateTransition(stDisparar);
            tDisparo.AddCondition(AnimatorConditionMode.If, 0f, "Disparar");
            tDisparo.duration = 0.02f;
            tDisparo.hasExitTime = false;

            var tDisparoFin = stDisparar.AddTransition(stIdle);
            tDisparoFin.hasExitTime = true;
            tDisparoFin.exitTime = 0.95f;
            tDisparoFin.duration = 0.05f;

            var tRecarga = sm.AddAnyStateTransition(stRecargar);
            tRecarga.AddCondition(AnimatorConditionMode.If, 0f, "Recargar");
            tRecarga.duration = 0.05f;
            tRecarga.hasExitTime = false;

            var tRecargaFin = stRecargar.AddTransition(stIdle);
            tRecargaFin.hasExitTime = true;
            tRecargaFin.exitTime = 0.95f;
            tRecargaFin.duration = 0.08f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static RuntimeAnimatorController CrearAnimatorDinosaurio()
        {
            string rutaController = CARPETA_ANIMS + "/DinosaurioController.controller";
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rutaController);
            controller.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            controller.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Muerto", AnimatorControllerParameterType.Bool);

            AnimationClip clipIdle = CrearClip("Dino_Idle", true, clip =>
            {
                var curvaY = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.75f, 0.06f),
                    new Keyframe(1.5f, 0f)
                );
                clip.SetCurve("CuerpoRig", typeof(Transform), "localPosition.y", curvaY);
            });

            AnimationClip clipCaminar = CrearClip("Dino_Caminar", true, clip =>
            {
                var curvaY = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.15f, 0.14f),
                    new Keyframe(0.3f, 0f),
                    new Keyframe(0.45f, 0.14f),
                    new Keyframe(0.6f, 0f)
                );
                var curvaRotZ = new AnimationCurve(
                    new Keyframe(0f, -4f),
                    new Keyframe(0.3f, 4f),
                    new Keyframe(0.6f, -4f)
                );
                clip.SetCurve("CuerpoRig", typeof(Transform), "localPosition.y", curvaY);
                clip.SetCurve("CuerpoRig", typeof(Transform), "localEulerAnglesRaw.z", curvaRotZ);
            });

            AnimationClip clipAtacar = CrearClip("Dino_Atacar", false, clip =>
            {
                var curvaZ = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.15f, 0.45f),
                    new Keyframe(0.4f, 0f)
                );
                var curvaRotX = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.15f, 22f),
                    new Keyframe(0.4f, 0f)
                );
                clip.SetCurve("CuerpoRig", typeof(Transform), "localPosition.z", curvaZ);
                clip.SetCurve("CuerpoRig", typeof(Transform), "localEulerAnglesRaw.x", curvaRotX);
            });

            AnimationClip clipMuerto = CrearClip("Dino_Muerto", false, clip =>
            {
                var curvaRotZ = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.55f, 88f)
                );
                var curvaY = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.55f, -0.45f)
                );
                clip.SetCurve("CuerpoRig", typeof(Transform), "localEulerAnglesRaw.z", curvaRotZ);
                clip.SetCurve("CuerpoRig", typeof(Transform), "localPosition.y", curvaY);
            });

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle");
            stIdle.motion = clipIdle;
            sm.defaultState = stIdle;

            AnimatorState stCaminar = sm.AddState("Caminar");
            stCaminar.motion = clipCaminar;

            AnimatorState stAtacar = sm.AddState("Atacar");
            stAtacar.motion = clipAtacar;

            AnimatorState stMuerto = sm.AddState("Muerto");
            stMuerto.motion = clipMuerto;

            var tACaminar = stIdle.AddTransition(stCaminar);
            tACaminar.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Velocidad");
            tACaminar.hasExitTime = false;
            tACaminar.duration = 0.1f;

            var tAIdle = stCaminar.AddTransition(stIdle);
            tAIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Velocidad");
            tAIdle.hasExitTime = false;
            tAIdle.duration = 0.1f;

            var tAtacar = sm.AddAnyStateTransition(stAtacar);
            tAtacar.AddCondition(AnimatorConditionMode.If, 0f, "Atacar");
            tAtacar.AddCondition(AnimatorConditionMode.IfNot, 0f, "Muerto");
            tAtacar.hasExitTime = false;
            tAtacar.duration = 0.05f;

            var tAtacarFin = stAtacar.AddTransition(stIdle);
            tAtacarFin.hasExitTime = true;
            tAtacarFin.exitTime = 0.95f;
            tAtacarFin.duration = 0.1f;

            var tMuerto = sm.AddAnyStateTransition(stMuerto);
            tMuerto.AddCondition(AnimatorConditionMode.If, 0f, "Muerto");
            tMuerto.canTransitionToSelf = false;
            tMuerto.hasExitTime = false;
            tMuerto.duration = 0.08f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip CrearClip(string nombre, bool loop, Action<AnimationClip> configurar)
        {
            string ruta = $"{CARPETA_ANIMS}/{nombre}.anim";
            AnimationClip clip = new AnimationClip();
            configurar(clip);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (File.Exists(ruta))
                AssetDatabase.DeleteAsset(ruta);

            AssetDatabase.CreateAsset(clip, ruta);
            return clip;
        }

        // =========================================================================
        // PREFABS DE PROYECTILES, RECOLECTABLES Y DINOSAURIOS
        // =========================================================================

        private static GameObject CrearPrefabProyectil(string nombre, Material mat, float tamano, bool esJugador, AudioClip sonidoImpacto)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nombre;
            go.transform.localScale = esJugador ? new Vector3(tamano, tamano, tamano * 2.4f) : Vector3.one * tamano;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            SphereCollider col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.65f;

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Proyectil p = go.AddComponent<Proyectil>();
            p.esDelJugador = esJugador;
            p.sonidoImpacto = sonidoImpacto;

            Light luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = esJugador ? 3.5f : 5f;
            luz.intensity = 2.2f;
            luz.color = esJugador ? new Color(1f, 0.8f, 0.25f) : new Color(0.3f, 1f, 0.15f);

            return GuardarPrefab(go, nombre);
        }

        private static GameObject CrearPrefabAmbar(Material matAmbar, AudioClip sonido)
        {
            GameObject raiz = new GameObject("Recolectable_Ambar");

            GameObject cristal = CrearPieza(PrimitiveType.Cube, "CristalAmbar", raiz.transform, Vector3.zero, new Vector3(0.55f, 0.78f, 0.55f), matAmbar, false);
            cristal.transform.localRotation = Quaternion.Euler(25f, 45f, 20f);

            SphereCollider col = raiz.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.15f;

            Light luz = raiz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.68f, 0.15f);
            luz.range = 7.5f;
            luz.intensity = 3.2f;

            Recolectable rec = raiz.AddComponent<Recolectable>();
            rec.tipo = TipoRecolectable.Ambar;
            rec.puntosExtra = 50;
            rec.sonidoRecoleccion = sonido;

            return GuardarPrefab(raiz, "Recolectable_Ambar");
        }

        private static GameObject CrearPrefabBotiquin(Material matBlanco, Material matRojo, AudioClip sonido)
        {
            GameObject raiz = new GameObject("Recolectable_Botiquin");

            CrearPieza(PrimitiveType.Cube, "Caja", raiz.transform, Vector3.zero, new Vector3(0.75f, 0.45f, 0.55f), matBlanco, false);
            CrearPieza(PrimitiveType.Cube, "CruzH", raiz.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.06f, 0.12f), matRojo, false);
            CrearPieza(PrimitiveType.Cube, "CruzV", raiz.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.12f, 0.06f, 0.38f), matRojo, false);

            SphereCollider col = raiz.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.05f;

            Recolectable rec = raiz.AddComponent<Recolectable>();
            rec.tipo = TipoRecolectable.Botiquin;
            rec.puntosExtra = 15;
            rec.valorCuracion = 25f;
            rec.sonidoRecoleccion = sonido;

            return GuardarPrefab(raiz, "Recolectable_Botiquin");
        }

        private static GameObject CrearPrefabSobrecarga(Material matCian, AudioClip sonido)
        {
            GameObject raiz = new GameObject("Recolectable_Sobrecarga");

            GameObject nucleo = CrearPieza(PrimitiveType.Cylinder, "Nucleo", raiz.transform, Vector3.zero, new Vector3(0.35f, 0.45f, 0.35f), matCian, false);
            nucleo.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);

            SphereCollider col = raiz.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.05f;

            Light luz = raiz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(0.15f, 0.88f, 1f);
            luz.range = 6f;
            luz.intensity = 2.6f;

            Recolectable rec = raiz.AddComponent<Recolectable>();
            rec.tipo = TipoRecolectable.Sobrecarga;
            rec.puntosExtra = 25;
            rec.multiplicadorDanio = 2f;
            rec.duracionSobrecarga = 10f;
            rec.sonidoRecoleccion = sonido;

            return GuardarPrefab(raiz, "Recolectable_Sobrecarga");
        }

        private static GameObject CrearPrefabVelociraptor(
            Dictionary<string, Material> mats,
            RuntimeAnimatorController animDino,
            GameObject[] drops,
            Dictionary<string, AudioClip> audios)
        {
            GameObject raiz = new GameObject("Enemigo_Velociraptor");
            ConfigurarBaseDinosaurio(raiz, 0.55f, 1.5f, 8.0f, out Transform cuerpoRig, out Animator animator, out AudioSource audio, animDino);

            // Modelo estilizado de Velociraptor
            CrearPieza(PrimitiveType.Capsule, "Torso", cuerpoRig, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 0.65f, 1.15f), mats["RaptorPiel"], false)
                .transform.localRotation = Quaternion.Euler(82f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "FranjaLomo", cuerpoRig, new Vector3(0f, 1.24f, 0f), new Vector3(0.22f, 0.12f, 0.95f), mats["RaptorFranja"], false);
            CrearPieza(PrimitiveType.Cube, "Cuello", cuerpoRig, new Vector3(0f, 1.25f, 0.65f), new Vector3(0.26f, 0.45f, 0.32f), mats["RaptorPiel"], false)
                .transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "Hocico", cuerpoRig, new Vector3(0f, 1.45f, 1.02f), new Vector3(0.3f, 0.26f, 0.62f), mats["RaptorPiel"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoIzq", cuerpoRig, new Vector3(-0.14f, 1.52f, 0.96f), Vector3.one * 0.1f, mats["OjoBrillante"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoDer", cuerpoRig, new Vector3(0.14f, 1.52f, 0.96f), Vector3.one * 0.1f, mats["OjoBrillante"], false);
            CrearPieza(PrimitiveType.Cube, "Cola", cuerpoRig, new Vector3(0f, 1.0f, -1.15f), new Vector3(0.2f, 0.2f, 1.45f), mats["RaptorPiel"], false)
                .transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "PiernaIzq", cuerpoRig, new Vector3(-0.24f, 0.45f, -0.05f), new Vector3(0.18f, 0.85f, 0.24f), mats["RaptorPiel"], false);
            CrearPieza(PrimitiveType.Cube, "PiernaDer", cuerpoRig, new Vector3(0.24f, 0.45f, -0.05f), new Vector3(0.18f, 0.85f, 0.24f), mats["RaptorPiel"], false);

            Velociraptor script = raiz.AddComponent<Velociraptor>();
            script.nombreDinosaurio = "Velociraptor";
            script.vidaMaxima = 60f;
            script.velocidadPatrulla = 4.5f;
            script.velocidadPersecucion = 8.0f;
            script.rangoDeteccion = 28f;
            script.rangoAudicion = 9f;
            script.rangoAtaque = 3.5f;
            script.danioAtaque = 12f;
            script.tiempoEntreAtaques = 1.15f;
            script.puntosAlMorir = 100;
            script.prefabsDrop = drops;
            script.probabilidadDrop = 0.85f;
            script.animatorDinosaurio = animator;
            script.audioDinosaurio = audio;
            script.sonidosAtaque = new[] { audios["raptor"] };
            script.sonidoMuerte = audios["dino_muerte"];

            return GuardarPrefab(raiz, "Enemigo_Velociraptor");
        }

        private static GameObject CrearPrefabDilophosaurus(
            Dictionary<string, Material> mats,
            RuntimeAnimatorController animDino,
            GameObject prefabVeneno,
            GameObject[] drops,
            Dictionary<string, AudioClip> audios)
        {
            GameObject raiz = new GameObject("Enemigo_Dilophosaurus");
            ConfigurarBaseDinosaurio(raiz, 0.65f, 1.85f, 4.8f, out Transform cuerpoRig, out Animator animator, out AudioSource audio, animDino);

            // Modelo estilizado de Dilophosaurus con su gola/cresta caracteristica
            CrearPieza(PrimitiveType.Capsule, "Torso", cuerpoRig, new Vector3(0f, 1.05f, 0f), new Vector3(0.65f, 0.72f, 1.2f), mats["DilophoPiel"], false)
                .transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "Cuello", cuerpoRig, new Vector3(0f, 1.48f, 0.6f), new Vector3(0.28f, 0.58f, 0.32f), mats["DilophoPiel"], false)
                .transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "Cabeza", cuerpoRig, new Vector3(0f, 1.78f, 0.95f), new Vector3(0.36f, 0.3f, 0.68f), mats["DilophoPiel"], false);
            CrearPieza(PrimitiveType.Cylinder, "GolaCuello", cuerpoRig, new Vector3(0f, 1.72f, 0.72f), new Vector3(1.25f, 0.06f, 1.05f), mats["DilophoGola"], false)
                .transform.localRotation = Quaternion.Euler(85f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "CrestaIzq", cuerpoRig, new Vector3(-0.08f, 2.0f, 1.0f), new Vector3(0.05f, 0.24f, 0.42f), mats["DilophoGola"], false);
            CrearPieza(PrimitiveType.Cube, "CrestaDer", cuerpoRig, new Vector3(0.08f, 2.0f, 1.0f), new Vector3(0.05f, 0.24f, 0.42f), mats["DilophoGola"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoIzq", cuerpoRig, new Vector3(-0.18f, 1.85f, 1.02f), Vector3.one * 0.11f, mats["Veneno"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoDer", cuerpoRig, new Vector3(0.18f, 1.85f, 1.02f), Vector3.one * 0.11f, mats["Veneno"], false);
            CrearPieza(PrimitiveType.Cube, "Cola", cuerpoRig, new Vector3(0f, 1.05f, -1.25f), new Vector3(0.22f, 0.22f, 1.55f), mats["DilophoPiel"], false);
            CrearPieza(PrimitiveType.Cube, "PiernaIzq", cuerpoRig, new Vector3(-0.28f, 0.5f, -0.05f), new Vector3(0.22f, 0.95f, 0.28f), mats["DilophoPiel"], false);
            CrearPieza(PrimitiveType.Cube, "PiernaDer", cuerpoRig, new Vector3(0.28f, 0.5f, -0.05f), new Vector3(0.22f, 0.95f, 0.28f), mats["DilophoPiel"], false);

            GameObject puntoBoca = new GameObject("PuntoBoca");
            puntoBoca.transform.SetParent(cuerpoRig, false);
            puntoBoca.transform.localPosition = new Vector3(0f, 1.74f, 1.38f);

            Dilophosaurus script = raiz.AddComponent<Dilophosaurus>();
            script.nombreDinosaurio = "Dilophosaurus";
            script.vidaMaxima = 95f;
            script.velocidadPatrulla = 3.2f;
            script.velocidadPersecucion = 4.8f;
            script.rangoDeteccion = 48f;
            script.rangoAudicion = 8f;
            script.rangoAtaque = 34f;
            script.danioAtaque = 16f;
            script.tiempoEntreAtaques = 2.0f;
            script.puntosAlMorir = 150;
            script.prefabProyectilVeneno = prefabVeneno;
            script.puntoBoca = puntoBoca.transform;
            script.velocidadVeneno = 32f;
            script.prefabsDrop = drops;
            script.probabilidadDrop = 0.85f;
            script.animatorDinosaurio = animator;
            script.audioDinosaurio = audio;
            script.sonidosAtaque = new[] { audios["dilophosaurus"] };
            script.sonidoMuerte = audios["dino_muerte"];

            return GuardarPrefab(raiz, "Enemigo_Dilophosaurus");
        }

        private static GameObject CrearPrefabTyrannosaurus(
            Dictionary<string, Material> mats,
            RuntimeAnimatorController animDino,
            GameObject[] drops,
            Dictionary<string, AudioClip> audios)
        {
            GameObject raiz = new GameObject("Jefe_Tyrannosaurus");
            ConfigurarBaseDinosaurio(raiz, 1.45f, 4.4f, 5.6f, out Transform cuerpoRig, out Animator animator, out AudioSource audio, animDino);

            // Modelo imponente de Tyrannosaurus Rex Jefe Final
            CrearPieza(PrimitiveType.Capsule, "TorsoGigante", cuerpoRig, new Vector3(0f, 2.5f, 0f), new Vector3(1.85f, 2.0f, 2.9f), mats["TRexPiel"], false)
                .transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "Vientre", cuerpoRig, new Vector3(0f, 2.05f, 0.25f), new Vector3(1.25f, 0.85f, 2.1f), mats["TRexVientre"], false);
            CrearPieza(PrimitiveType.Cube, "Cuello", cuerpoRig, new Vector3(0f, 3.35f, 1.55f), new Vector3(1.05f, 1.35f, 1.15f), mats["TRexPiel"], false)
                .transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "MandibulaSuperior", cuerpoRig, new Vector3(0f, 3.95f, 2.55f), new Vector3(1.18f, 0.72f, 1.85f), mats["TRexPiel"], false);
            CrearPieza(PrimitiveType.Cube, "MandibulaInferior", cuerpoRig, new Vector3(0f, 3.38f, 2.45f), new Vector3(0.95f, 0.32f, 1.55f), mats["TRexVientre"], false)
                .transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "Dientes", cuerpoRig, new Vector3(0f, 3.58f, 2.85f), new Vector3(0.88f, 0.18f, 1.15f), mats["Dientes"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoIzq", cuerpoRig, new Vector3(-0.56f, 4.12f, 2.35f), Vector3.one * 0.24f, mats["OjoTRex"], false);
            CrearPieza(PrimitiveType.Sphere, "OjoDer", cuerpoRig, new Vector3(0.56f, 4.12f, 2.35f), Vector3.one * 0.24f, mats["OjoTRex"], false);
            CrearPieza(PrimitiveType.Cube, "BrazoIzq", cuerpoRig, new Vector3(-0.85f, 2.15f, 1.25f), new Vector3(0.24f, 0.55f, 0.35f), mats["TRexPiel"], false);
            CrearPieza(PrimitiveType.Cube, "BrazoDer", cuerpoRig, new Vector3(0.85f, 2.15f, 1.25f), new Vector3(0.24f, 0.55f, 0.35f), mats["TRexPiel"], false);
            CrearPieza(PrimitiveType.Cube, "ColaMasiva", cuerpoRig, new Vector3(0f, 2.35f, -3.1f), new Vector3(0.85f, 0.85f, 3.6f), mats["TRexPiel"], false)
                .transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "PiernaIzq", cuerpoRig, new Vector3(-0.78f, 1.15f, -0.15f), new Vector3(0.68f, 2.3f, 0.85f), mats["TRexPiel"], false);
            CrearPieza(PrimitiveType.Cube, "PiernaDer", cuerpoRig, new Vector3(0.78f, 1.15f, -0.15f), new Vector3(0.68f, 2.3f, 0.85f), mats["TRexPiel"], false);

            TyrannosaurusBoss boss = raiz.AddComponent<TyrannosaurusBoss>();
            boss.nombreDinosaurio = "TYRANNOSAURUS REX";
            boss.vidaMaxima = 500f;
            boss.velocidadPatrulla = 4.2f;
            boss.velocidadPersecucion = 5.6f;
            boss.rangoDeteccion = 120f;
            boss.rangoAudicion = 120f;
            boss.rangoAtaque = 5.0f;
            boss.danioAtaque = 25f;
            boss.tiempoEntreAtaques = 1.65f;
            boss.alturaOjos = 3.5f;
            boss.puntosAlMorir = 1000;
            boss.esJefeFinal = true;
            boss.prefabsDrop = drops;
            boss.probabilidadDrop = 1f;
            boss.cantidadDropsAlMorir = 3;
            boss.animatorDinosaurio = animator;
            boss.audioDinosaurio = audio;
            boss.sonidosAtaque = new[] { audios["trex_rugido"] };
            boss.sonidoRugidoFuria = audios["trex_rugido"];
            boss.sonidoMuerte = audios["dino_muerte"];

            return GuardarPrefab(raiz, "Jefe_Tyrannosaurus");
        }

        private static void ConfigurarBaseDinosaurio(
            GameObject raiz,
            float radio,
            float altura,
            float velocidad,
            out Transform cuerpoRig,
            out Animator animator,
            out AudioSource audio,
            RuntimeAnimatorController animController)
        {
            CapsuleCollider col = raiz.AddComponent<CapsuleCollider>();
            col.radius = radio;
            col.height = altura;
            col.center = new Vector3(0f, altura * 0.5f, 0f);

            NavMeshAgent agent = raiz.AddComponent<NavMeshAgent>();
            agent.radius = radio;
            agent.height = altura;
            agent.speed = velocidad;
            agent.angularSpeed = 240f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 1.5f;

            audio = raiz.AddComponent<AudioSource>();
            audio.spatialBlend = 0.85f;
            audio.minDistance = 4f;
            audio.maxDistance = 45f;
            audio.playOnAwake = false;

            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(raiz.transform, false);
            animator = visuals.AddComponent<Animator>();
            animator.runtimeAnimatorController = animController;

            GameObject rig = new GameObject("CuerpoRig");
            rig.transform.SetParent(visuals.transform, false);
            cuerpoRig = rig.transform;
        }

        private static GameObject GuardarPrefab(GameObject instanciaEscena, string nombre)
        {
            string ruta = $"{CARPETA_PREFABS}/{nombre}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instanciaEscena, ruta);
            UnityEngine.Object.DestroyImmediate(instanciaEscena);
            return prefab;
        }

        // =========================================================================
        // CONSTRUCCION DEL MAPA 3D Y JUGADOR
        // =========================================================================

        private static void ConfigurarIluminacionYAmbiente()
        {
            GameObject solObj = new GameObject("LuzSol");
            Light sol = solObj.AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.45f;
            sol.color = new Color(1f, 0.94f, 0.82f);
            sol.shadows = LightShadows.Soft;
            solObj.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            RenderSettings.ambientLight = new Color(0.28f, 0.34f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.56f, 0.68f, 0.58f);
            RenderSettings.fogDensity = 0.0085f;
        }

        private static GameObject ConstruirMapaPrehistorico(Dictionary<string, Material> mats)
        {
            GameObject entorno = new GameObject("EntornoNivel");

            // Suelo principal 84 x 84 metros
            CrearPieza(PrimitiveType.Cube, "SueloIsla", entorno.transform, new Vector3(0f, -0.5f, 0f), new Vector3(84f, 1f, 84f), mats["Suelo"], true);

            // Muros/acantilados perimetrales para cerrar el mapa
            CrearPieza(PrimitiveType.Cube, "MuroNorte", entorno.transform, new Vector3(0f, 5f, 42f), new Vector3(86f, 10f, 2f), mats["Acantilado"], true);
            CrearPieza(PrimitiveType.Cube, "MuroSur", entorno.transform, new Vector3(0f, 5f, -42f), new Vector3(86f, 10f, 2f), mats["Acantilado"], true);
            CrearPieza(PrimitiveType.Cube, "MuroEste", entorno.transform, new Vector3(42f, 5f, 0f), new Vector3(2f, 10f, 86f), mats["Acantilado"], true);
            CrearPieza(PrimitiveType.Cube, "MuroOeste", entorno.transform, new Vector3(-42f, 5f, 0f), new Vector3(2f, 10f, 86f), mats["Acantilado"], true);

            // Altar central donde aparece el T-Rex (sin collider propio: SueloIsla ya sirve de piso debajo)
            CrearPieza(PrimitiveType.Cylinder, "AltarCentral", entorno.transform, new Vector3(0f, 0.02f, 12f), new Vector3(11f, 0.02f, 11f), mats["Altar"], false);
            Vector3[] pilaresAltar =
            {
                new Vector3(-6.5f, 3f, 6f),
                new Vector3(6.5f, 3f, 6f),
                new Vector3(-6.5f, 3f, 18f),
                new Vector3(6.5f, 3f, 18f)
            };
            for (int i = 0; i < pilaresAltar.Length; i++)
            {
                CrearPieza(PrimitiveType.Cylinder, $"PilarAltar_{i + 1}", entorno.transform, pilaresAltar[i], new Vector3(1.5f, 3f, 1.5f), mats["PiedraRuina"], true);
            }

            // Muros de cobertura y ruinas antiguas para combate tactico
            (Vector3 pos, Vector3 esc, float rotY)[] ruinas =
            {
                (new Vector3(-14f, 1.8f, -10f), new Vector3(8f, 3.6f, 1.6f), 15f),
                (new Vector3(14f, 1.8f, -10f), new Vector3(8f, 3.6f, 1.6f), -15f),
                (new Vector3(-22f, 2.2f, 4f), new Vector3(2f, 4.4f, 10f), 0f),
                (new Vector3(22f, 2.2f, 4f), new Vector3(2f, 4.4f, 10f), 0f),
                (new Vector3(-15f, 1.6f, 24f), new Vector3(9f, 3.2f, 1.8f), -25f),
                (new Vector3(15f, 1.6f, 24f), new Vector3(9f, 3.2f, 1.8f), 25f),
                (new Vector3(0f, 1.4f, -15f), new Vector3(6f, 2.8f, 1.8f), 0f)
            };

            for (int i = 0; i < ruinas.Length; i++)
            {
                GameObject muro = CrearPieza(PrimitiveType.Cube, $"Ruina_{i + 1}", entorno.transform, ruinas[i].pos, ruinas[i].esc, mats["PiedraRuina"], true);
                muro.transform.rotation = Quaternion.Euler(0f, ruinas[i].rotY, 0f);
            }

            // Arboles prehistoricos distribuidos por el mapa
            Vector3[] posicionesArboles =
            {
                new Vector3(-32f, 0f, -26f), new Vector3(32f, 0f, -26f),
                new Vector3(-34f, 0f, -6f),  new Vector3(34f, 0f, -6f),
                new Vector3(-32f, 0f, 16f),  new Vector3(32f, 0f, 16f),
                new Vector3(-26f, 0f, 34f),  new Vector3(26f, 0f, 34f),
                new Vector3(-10f, 0f, -30f), new Vector3(10f, 0f, -30f),
                new Vector3(0f, 0f, 34f)
            };

            for (int i = 0; i < posicionesArboles.Length; i++)
            {
                GameObject arbol = new GameObject($"ArbolPrehistorico_{i + 1}");
                arbol.transform.SetParent(entorno.transform, false);
                arbol.transform.position = posicionesArboles[i];
                CrearPieza(PrimitiveType.Cylinder, "Tronco", arbol.transform, new Vector3(0f, 2.8f, 0f), new Vector3(0.9f, 2.8f, 0.9f), mats["Tronco"], true);
                CrearPieza(PrimitiveType.Sphere, "Copa", arbol.transform, new Vector3(0f, 6.2f, 0f), new Vector3(4.6f, 2.4f, 4.6f), mats["Follaje"], false);
            }

            return entorno;
        }

        private static void CrearJugadorFPS(
            Dictionary<string, Material> mats,
            RuntimeAnimatorController animArma,
            GameObject prefabBala,
            Dictionary<string, AudioClip> audios)
        {
            GameObject jugador = new GameObject("Jugador");
            jugador.tag = "Player";
            jugador.transform.position = new Vector3(0f, 1.15f, -28f);

            CharacterController cc = jugador.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0f, 0f);

            AudioSource audioJugador = jugador.AddComponent<AudioSource>();
            audioJugador.playOnAwake = false;

            JugadorFPS controlador = jugador.AddComponent<JugadorFPS>();
            controlador.audioPasos = audioJugador;
            controlador.sonidoPaso = audios["paso"];

            SaludJugador salud = jugador.AddComponent<SaludJugador>();
            salud.vidaMaxima = 100f;
            salud.audioJugador = audioJugador;
            salud.sonidoRecibirDanio = audios["danio_jugador"];

            // Camara en primera persona
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(jugador.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.1f;
            camObj.AddComponent<AudioListener>();
            controlador.camaraJugador = camObj.transform;

            // Rifle FPS acoplado a la camara
            GameObject armaRaiz = new GameObject("ArmaFPS");
            armaRaiz.transform.SetParent(camObj.transform, false);
            armaRaiz.transform.localPosition = new Vector3(0.32f, -0.26f, 0.56f);

            Animator animatorArma = armaRaiz.AddComponent<Animator>();
            animatorArma.runtimeAnimatorController = animArma;

            GameObject modeloArma = new GameObject("Modelo");
            modeloArma.transform.SetParent(armaRaiz.transform, false);
            CrearPieza(PrimitiveType.Cube, "CuerpoRifle", modeloArma.transform, new Vector3(0f, 0f, 0f), new Vector3(0.11f, 0.14f, 0.56f), mats["ArmaMetal"], false);
            CrearPieza(PrimitiveType.Cylinder, "Canon", modeloArma.transform, new Vector3(0f, 0.03f, 0.42f), new Vector3(0.055f, 0.28f, 0.055f), mats["ArmaMetal"], false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CrearPieza(PrimitiveType.Cube, "MiraSuperior", modeloArma.transform, new Vector3(0f, 0.1f, 0.04f), new Vector3(0.05f, 0.06f, 0.2f), mats["ArmaDetalle"], false);
            CrearPieza(PrimitiveType.Cube, "Cargador", modeloArma.transform, new Vector3(0f, -0.13f, 0.05f), new Vector3(0.06f, 0.18f, 0.11f), mats["ArmaDetalle"], false);

            GameObject puntoDisparo = new GameObject("PuntoDisparo");
            puntoDisparo.transform.SetParent(modeloArma.transform, false);
            puntoDisparo.transform.localPosition = new Vector3(0f, 0.03f, 0.72f);

            Light luzDisparo = puntoDisparo.AddComponent<Light>();
            luzDisparo.type = LightType.Point;
            luzDisparo.color = new Color(1f, 0.82f, 0.35f);
            luzDisparo.range = 6f;
            luzDisparo.intensity = 4f;
            luzDisparo.enabled = false;

            AudioSource audioArma = armaRaiz.AddComponent<AudioSource>();
            audioArma.playOnAwake = false;

            ArmaFPS scriptArma = armaRaiz.AddComponent<ArmaFPS>();
            scriptArma.camaraJugador = cam;
            scriptArma.puntoDisparo = puntoDisparo.transform;
            scriptArma.prefabProyectil = prefabBala;
            scriptArma.luzDestelloDisparo = luzDisparo;
            scriptArma.animatorArma = animatorArma;
            scriptArma.audioArma = audioArma;
            scriptArma.cadenciaDisparo = 3f;
            scriptArma.cargadorMaximo = 5;
            scriptArma.sonidoDisparo = audios["disparo"];
            scriptArma.sonidoRecarga = audios["recarga"];
        }

        private static Transform[] CrearPuntosEnEscena(string nombrePadre, Vector3[] posiciones)
        {
            GameObject padre = new GameObject(nombrePadre);
            Transform[] resultado = new Transform[posiciones.Length];

            for (int i = 0; i < posiciones.Length; i++)
            {
                GameObject punto = new GameObject($"{nombrePadre}_{i + 1}");
                punto.transform.SetParent(padre.transform, false);
                punto.transform.position = posiciones[i];
                resultado[i] = punto.transform;
            }

            return resultado;
        }

        private static GameObject CrearPieza(
            PrimitiveType tipo,
            string nombre,
            Transform padre,
            Vector3 posicionLocal,
            Vector3 escalaLocal,
            Material material,
            bool conCollider)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posicionLocal;
            go.transform.localScale = escalaLocal;
            go.GetComponent<Renderer>().sharedMaterial = material;

            if (!conCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    UnityEngine.Object.DestroyImmediate(col);
            }

            return go;
        }

        // =========================================================================
        // INTERFAZ DE USUARIO (UI COMPLETA + INPUT SYSTEM UI MODULE)
        // =========================================================================

        private static UIManager ConstruirInterfazCompleta(Sprite spriteBlanco)
        {
            Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // EventSystem compatible con el Nuevo Input System (activeInputHandler = 1)
            GameObject evObj = new GameObject("EventSystem");
            evObj.AddComponent<EventSystem>();
            evObj.AddComponent<InputSystemUIInputModule>();

            // Canvas principal escalable
            GameObject canvasObj = new GameObject("CanvasUI");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            UIManager ui = canvasObj.AddComponent<UIManager>();

            // ---------- PANEL HUD ----------
            GameObject panelHUD = CrearPanelCompleto("PanelHUD", canvasObj.transform, spriteBlanco, new Color(0f, 0f, 0f, 0f));
            ui.panelHUD = panelHUD;

            // Overlay rojo de danio
            GameObject overlayObj = CrearPanelCompleto("OverlayDanio", panelHUD.transform, spriteBlanco, new Color(0.85f, 0.08f, 0.08f, 0f));
            ui.overlayDanio = overlayObj.GetComponent<Image>();
            ui.overlayDanio.raycastTarget = false;

            // Mira central
            GameObject miraObj = CrearCajaUI("MiraCentral", panelHUD.transform, spriteBlanco, new Color(1f, 1f, 1f, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            ui.miraCentral = miraObj.GetComponent<Image>();
            ui.miraCentral.raycastTarget = false;

            // Panel superior izquierdo (Puntaje, Kills, Ambar, Tiempo)
            GameObject boxStats = CrearCajaUI("PanelEstadisticas", panelHUD.transform, spriteBlanco, new Color(0.06f, 0.08f, 0.07f, 0.72f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -110f), new Vector2(380f, 185f));
            ui.textoPuntaje = CrearTexto("TextoPuntaje", boxStats.transform, fuente, "PUNTOS: 0", 28, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 58f), new Vector2(340f, 40f));
            ui.textoKills = CrearTexto("TextoKills", boxStats.transform, fuente, "KILLS: 0", 24, TextAnchor.MiddleLeft, new Color(0.88f, 0.92f, 0.88f), new Vector2(0f, 18f), new Vector2(340f, 36f));
            ui.textoAmbar = CrearTexto("TextoAmbar", boxStats.transform, fuente, "AMBAR: 0 / 5", 26, TextAnchor.MiddleLeft, new Color(1f, 0.82f, 0.25f), new Vector2(0f, -22f), new Vector2(340f, 38f));
            ui.textoTiempo = CrearTexto("TextoTiempo", boxStats.transform, fuente, "TIEMPO: 00:00", 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 0.9f), new Vector2(0f, -60f), new Vector2(340f, 34f));

            // Objetivo superior central
            GameObject boxObj = CrearCajaUI("BannerObjetivo", panelHUD.transform, spriteBlanco, new Color(0.06f, 0.08f, 0.07f, 0.72f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(720f, 52f));
            ui.textoObjetivo = CrearTexto("TextoObjetivo", boxObj.transform, fuente, "Recolecta 5 ambares para despertar al T-Rex", 26, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.55f), Vector2.zero, new Vector2(700f, 46f));

            // Barra de Vida del Jefe Final (oculta hasta que aparezca el T-Rex)
            GameObject panelJefe = CrearCajaUI("PanelVidaJefe", panelHUD.transform, spriteBlanco, new Color(0.14f, 0.03f, 0.03f, 0.85f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(680f, 70f));
            GameObject fondoJefe = CrearCajaUI("FondoBarraJefe", panelJefe.transform, spriteBlanco, new Color(0.25f, 0.08f, 0.08f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(640f, 24f));
            GameObject rellenoJefe = CrearCajaUI("RellenoBarraJefe", fondoJefe.transform, spriteBlanco, new Color(0.92f, 0.16f, 0.12f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 24f));
            Image imgJefe = rellenoJefe.GetComponent<Image>();
            imgJefe.type = Image.Type.Filled;
            imgJefe.fillMethod = Image.FillMethod.Horizontal;
            imgJefe.fillAmount = 1f;
            ui.panelVidaJefe = panelJefe;
            ui.barraVidaJefeRelleno = imgJefe;
            ui.textoVidaJefe = CrearTexto("TextoVidaJefe", panelJefe.transform, fuente, "TYRANNOSAURUS REX", 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.7f), new Vector2(0f, 16f), new Vector2(640f, 34f));
            panelJefe.SetActive(false);

            // Alerta temporal central
            ui.textoAlerta = CrearTexto("TextoAlerta", panelHUD.transform, fuente, "", 38, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.2f), new Vector2(0f, 175f), new Vector2(960f, 70f));
            ui.textoAlerta.gameObject.SetActive(false);

            // Indicador de Sobrecarga
            ui.textoBoost = CrearTexto("TextoBoost", panelHUD.transform, fuente, "", 26, TextAnchor.MiddleCenter, new Color(0.2f, 0.92f, 1f), new Vector2(0f, -210f), new Vector2(600f, 44f));
            ui.textoBoost.gameObject.SetActive(false);

            // Panel inferior izquierdo: Barra de Vida del Jugador
            GameObject boxVida = CrearCajaUI("PanelVidaJugador", panelHUD.transform, spriteBlanco, new Color(0.06f, 0.08f, 0.07f, 0.78f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(225f, 70f), new Vector2(410f, 92f));
            ui.textoVida = CrearTexto("TextoVida", boxVida.transform, fuente, "VIDA: 100 / 100", 26, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 22f), new Vector2(370f, 36f));
            GameObject fondoVida = CrearCajaUI("FondoBarraVida", boxVida.transform, spriteBlanco, new Color(0.2f, 0.2f, 0.2f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(370f, 26f));
            GameObject rellenoVida = CrearCajaUI("RellenoBarraVida", fondoVida.transform, spriteBlanco, new Color(0.18f, 0.8f, 0.32f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(370f, 26f));
            Image imgVida = rellenoVida.GetComponent<Image>();
            imgVida.type = Image.Type.Filled;
            imgVida.fillMethod = Image.FillMethod.Horizontal;
            imgVida.fillAmount = 1f;
            ui.barraVidaRelleno = imgVida;

            // Panel inferior derecho: Municion
            GameObject boxAmmo = CrearCajaUI("PanelMunicion", panelHUD.transform, spriteBlanco, new Color(0.06f, 0.08f, 0.07f, 0.78f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-190f, 65f), new Vector2(340f, 80f));
            ui.textoMunicion = CrearTexto("TextoMunicion", boxAmmo.transform, fuente, "MUNICION: 5 / 5", 26, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.65f), Vector2.zero, new Vector2(320f, 50f));

            // ---------- PANEL MENU DE INICIO ----------
            GameObject panelMenu = CrearPanelCompleto("PanelMenuInicio", canvasObj.transform, spriteBlanco, new Color(0.05f, 0.09f, 0.06f, 0.92f));
            ui.panelMenuInicio = panelMenu;

            CrearTexto("TituloJuego", panelMenu.transform, fuente, "SHOOTER DINOSAURIOS 3D", 72, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.22f), new Vector2(0f, 250f), new Vector2(1200f, 100f));

            GameObject cajaRecords = CrearCajaUI("CajaRecordsMenu", panelMenu.transform, spriteBlanco, new Color(0.08f, 0.14f, 0.1f, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(960f, 92f));
            ui.textoRecordsMenu = CrearTexto("TextoRecordsMenu", cajaRecords.transform, fuente, "RECORDS GUARDADOS", 25, TextAnchor.MiddleCenter, new Color(0.55f, 0.92f, 1f), Vector2.zero, new Vector2(920f, 80f));

            Button btnJugar = CrearBoton("BtnJugar", panelMenu.transform, spriteBlanco, fuente, "COMENZAR PARTIDA", new Color(0.18f, 0.65f, 0.26f), new Vector2(0f, -20f), new Vector2(400f, 76f));
            UnityEventTools.AddPersistentListener(btnJugar.onClick, ui.OnClickJugar);

            Button btnControles = CrearBoton("BtnControlesYReglas", panelMenu.transform, spriteBlanco, fuente, "CONTROLES Y REGLAS", new Color(0.18f, 0.44f, 0.62f), new Vector2(0f, -120f), new Vector2(400f, 70f));
            UnityEventTools.AddPersistentListener(btnControles.onClick, ui.OnClickControlesYReglas);

            Button btnBorrar = CrearBoton("BtnBorrarRecords", panelMenu.transform, spriteBlanco, fuente, "REINICIAR RECORDS", new Color(0.45f, 0.22f, 0.22f), new Vector2(0f, -215f), new Vector2(320f, 56f));
            UnityEventTools.AddPersistentListener(btnBorrar.onClick, ui.OnClickBorrarRecords);

            // ---------- PANEL CONTROLES Y REGLAS ----------
            GameObject panelControles = CrearPanelCompleto("PanelControlesYReglas", canvasObj.transform, spriteBlanco, new Color(0.05f, 0.08f, 0.09f, 0.95f));
            ui.panelControlesYReglas = panelControles;

            CrearTexto("TituloControles", panelControles.transform, fuente, "CONTROLES Y REGLAS", 60, TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.25f), new Vector2(0f, 340f), new Vector2(1000f, 85f));

            // Tarjeta izquierda: Reglas, Objetivo, Enemigos y Objetos
            GameObject cardReglas = CrearCajaUI("TarjetaReglas", panelControles.transform, spriteBlanco, new Color(0.09f, 0.14f, 0.13f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, 15f), new Vector2(660f, 470f));
            CrearTexto("TituloCardReglas", cardReglas.transform, fuente, "REGLAS DEL JUEGO", 32, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f), new Vector2(0f, 195f), new Vector2(600f, 46f));
            CrearTexto("TextoReglas", cardReglas.transform, fuente,
                "OBJETIVO:\n" +
                "- Explora el mapa y recolecta 5 AMBARES.\n" +
                "- Al juntarlos, aparecera el TYRANNOSAURUS (Jefe Final).\n" +
                "- Derrota al Tyrannosaurus para GANAR.\n" +
                "- Si tu vida llega a 0, PERDES.\n\n" +
                "DINOSAURIOS:\n" +
                "- Velociraptor: Rapido, embestida cuerpo a cuerpo.\n" +
                "- Dilophosaurus: Escupe veneno a distancia.\n" +
                "- Tyrannosaurus: Jefe final con Fase Furia (<50% vida).\n\n" +
                "OBJETOS RECOLECTABLES:\n" +
                "- Ambar: +50 pts e invoca al Jefe Final.\n" +
                "- Botiquin: Restaura +25 de vida.\n" +
                "- Sobrecarga: Recarga y x2 danio temporal.",
                21, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 0.94f), new Vector2(0f, -25f), new Vector2(600f, 380f));

            // Tarjeta derecha: Controles
            GameObject cardControles = CrearCajaUI("TarjetaControles", panelControles.transform, spriteBlanco, new Color(0.09f, 0.14f, 0.13f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 15f), new Vector2(660f, 470f));
            CrearTexto("TituloCardControles", cardControles.transform, fuente, "CONTROLES (FPS)", 32, TextAnchor.MiddleCenter, new Color(0.45f, 0.9f, 1f), new Vector2(0f, 195f), new Vector2(600f, 46f));
            CrearTexto("TextoControles", cardControles.transform, fuente,
                "MOVIMIENTO:\n" +
                "- W / A / S / D (o Flechas): Caminar\n" +
                "- Shift Izquierdo: Correr\n" +
                "- Espacio: Saltar\n\n" +
                "COMBATE Y CAMARA:\n" +
                "- Mouse: Apuntar y girar camara\n" +
                "- Click Izquierdo: Disparar proyectiles\n" +
                "- R: Recargar cargador\n\n" +
                "CONSEJO:\n" +
                "- La mira central se pone ROJA cuando\n" +
                "  apuntas directamente a un dinosaurio.\n" +
                "- Usa las ruinas como cobertura contra\n" +
                "  el veneno del Dilophosaurus.",
                22, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 0.94f), new Vector2(0f, -25f), new Vector2(600f, 380f));

            Button btnVolverMenu = CrearBoton("BtnVolverDesdeControles", panelControles.transform, spriteBlanco, fuente, "VOLVER AL MENU", new Color(0.24f, 0.36f, 0.48f), new Vector2(0f, -310f), new Vector2(360f, 70f));
            UnityEventTools.AddPersistentListener(btnVolverMenu.onClick, ui.OnClickCerrarControles);
            panelControles.SetActive(false);

            // ---------- PANEL VICTORIA ----------
            GameObject panelVictoria = CrearPanelCompleto("PanelVictoria", canvasObj.transform, spriteBlanco, new Color(0.06f, 0.16f, 0.09f, 0.92f));
            ui.panelVictoria = panelVictoria;

            CrearTexto("TituloVictoria", panelVictoria.transform, fuente, "VICTORIA!", 76, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f), new Vector2(0f, 250f), new Vector2(900f, 100f));
            ui.textoResumenVictoria = CrearTexto("ResumenVictoria", panelVictoria.transform, fuente, "", 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 35f), new Vector2(960f, 290f));

            Button btnRejugarVic = CrearBoton("BtnRejugarVictoria", panelVictoria.transform, spriteBlanco, fuente, "JUGAR DE NUEVO", new Color(0.18f, 0.65f, 0.26f), new Vector2(-190f, -195f), new Vector2(320f, 70f));
            UnityEventTools.AddPersistentListener(btnRejugarVic.onClick, ui.OnClickReiniciar);

            Button btnMenuVic = CrearBoton("BtnMenuVictoria", panelVictoria.transform, spriteBlanco, fuente, "MENU INICIO", new Color(0.24f, 0.34f, 0.45f), new Vector2(190f, -195f), new Vector2(320f, 70f));
            UnityEventTools.AddPersistentListener(btnMenuVic.onClick, ui.OnClickVolverMenu);
            panelVictoria.SetActive(false);

            // ---------- PANEL DERROTA ----------
            GameObject panelDerrota = CrearPanelCompleto("PanelDerrota", canvasObj.transform, spriteBlanco, new Color(0.18f, 0.04f, 0.04f, 0.92f));
            ui.panelDerrota = panelDerrota;

            CrearTexto("TituloDerrota", panelDerrota.transform, fuente, "HAS MUERTO", 76, TextAnchor.MiddleCenter, new Color(1f, 0.28f, 0.22f), new Vector2(0f, 250f), new Vector2(900f, 100f));
            ui.textoResumenDerrota = CrearTexto("ResumenDerrota", panelDerrota.transform, fuente, "", 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 35f), new Vector2(960f, 290f));

            Button btnReintentar = CrearBoton("BtnReintentarDerrota", panelDerrota.transform, spriteBlanco, fuente, "REINTENTAR", new Color(0.76f, 0.25f, 0.18f), new Vector2(-190f, -195f), new Vector2(320f, 70f));
            UnityEventTools.AddPersistentListener(btnReintentar.onClick, ui.OnClickReiniciar);

            Button btnMenuDer = CrearBoton("BtnMenuDerrota", panelDerrota.transform, spriteBlanco, fuente, "MENU INICIO", new Color(0.24f, 0.34f, 0.45f), new Vector2(190f, -195f), new Vector2(320f, 70f));
            UnityEventTools.AddPersistentListener(btnMenuDer.onClick, ui.OnClickVolverMenu);
            panelDerrota.SetActive(false);

            panelHUD.SetActive(false);
            return ui;
        }

        private static GameObject CrearPanelCompleto(string nombre, Transform padre, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static GameObject CrearCajaUI(string nombre, Transform padre, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 tamano)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tamano;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static Text CrearTexto(string nombre, Transform padre, Font fuente, string contenido, int tamanoFuente, TextAnchor alineacion, Color color, Vector2 pos, Vector2 tamano)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = tamano;

            Text txt = go.AddComponent<Text>();
            txt.font = fuente;
            txt.text = contenido;
            txt.fontSize = tamanoFuente;
            txt.alignment = alineacion;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CrearBoton(string nombre, Transform padre, Sprite sprite, Font fuente, string etiqueta, Color colorFondo, Vector2 pos, Vector2 tamano)
        {
            GameObject go = CrearCajaUI(nombre, padre, sprite, colorFondo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tamano);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            CrearTexto("TextoBoton", go.transform, fuente, etiqueta, 28, TextAnchor.MiddleCenter, Color.white, Vector2.zero, tamano);
            return btn;
        }

        private static void RegistrarEscenaEnBuildSettings(string rutaEscena)
        {
            var escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            escenas.RemoveAll(s => s.path == rutaEscena);
            escenas.Insert(0, new EditorBuildSettingsScene(rutaEscena, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }
    }
}
