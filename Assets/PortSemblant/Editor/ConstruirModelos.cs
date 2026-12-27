using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Importa los FBX generados por Blender, asigna materiales de Grisalla por función,
    /// crea un prefab por pieza, arma la escena Muestrario y saca las láminas de revisión.
    /// </summary>
    public static class ConstruirModelos
    {
        public const string CarpetaModelos = "Assets/PortSemblant/Modelos/";
        public const string CarpetaMateriales = CarpetaModelos + "Materiales/";
        public const string CarpetaPrefabs = CarpetaModelos + "Prefabs/";
        public const string RutaMuestrario = "Assets/PortSemblant/Escenas/Muestrario.unity";
        public const string ShaderGrisalla = "PortSemblant/Grisalla";

        public readonly struct CajaColision
        {
            public readonly Vector3 Centro;
            public readonly Vector3 Tamano;
            public CajaColision(Vector3 centro, Vector3 tamano) { Centro = centro; Tamano = tamano; }
        }

        public readonly struct Ficha
        {
            public readonly string Nombre;
            public readonly string Grupo;
            public readonly string RutaFbx;
            public readonly int MaxTriangulos;
            public readonly bool ColisionDesdeMalla;
            public readonly CajaColision[] Colisiones;

            public string RutaPrefab => CarpetaPrefabs + Nombre + ".prefab";

            public Ficha(string nombre, string grupo, string rutaFbx, int maxTriangulos, bool colisionDesdeMalla = false, params CajaColision[] colisiones)
            {
                Nombre = nombre;
                Grupo = grupo;
                RutaFbx = CarpetaModelos + rutaFbx;
                MaxTriangulos = maxTriangulos;
                ColisionDesdeMalla = colisionDesdeMalla;
                Colisiones = colisiones;
            }
        }

        static readonly CajaColision[] ColisionPuesto =
        {
            new(new Vector3(0f, 0.5f, 0.7f), new Vector3(4.4f, 1.0f, 1.0f)),
            new(new Vector3(-2.2f, 1.6f, 1.1f), new Vector3(0.18f, 3.2f, 0.18f)),
            new(new Vector3(2.2f, 1.6f, 1.1f), new Vector3(0.18f, 3.2f, 0.18f)),
        };

        public static readonly Ficha[] Catalogo =
        {
            // 1. Puestos del mercado (presupuesto 4000 triángulos)
            new("Puesto_Secadero", "Puestos", "Puestos/puesto_secadero.fbx", 4000, false, ColisionPuesto),
            new("Puesto_Estanque", "Puestos", "Puestos/puesto_estanque.fbx", 4000, false, ColisionPuesto),
            new("Puesto_Fogon", "Puestos", "Puestos/puesto_fogon.fbx", 4000, false, ColisionPuesto),
            new("Puesto_Hielo", "Puestos", "Puestos/puesto_hielo.fbx", 4000, false, ColisionPuesto),

            // 2. Mercado de Hierro (presupuesto 1500 triángulos)
            new("Mercado_Columna_Alta", "Mercado", "Mercado/mercado_columna_alta.fbx", 1500, false, new CajaColision(new Vector3(0f, 4.2f, 0f), new Vector3(0.45f, 8.4f, 0.45f))),
            new("Mercado_Columna_Baja", "Mercado", "Mercado/mercado_columna_baja.fbx", 1500, false, new CajaColision(new Vector3(0f, 2.7f, 0f), new Vector3(0.45f, 5.4f, 0.45f))),
            new("Mercado_Arco", "Mercado", "Mercado/mercado_arco.fbx", 1500, false),
            new("Mercado_Cubierta", "Mercado", "Mercado/mercado_cubierta.fbx", 1500, false),
            new("Mercado_Viga", "Mercado", "Mercado/mercado_viga.fbx", 1500, true),

            // 3. Muelle (presupuesto 1500 triángulos)
            new("Muelle_Barco", "Muelle", "Muelle/muelle_barco.fbx", 1500, false, new CajaColision(new Vector3(0f, 1.1f, 0f), new Vector3(19.5f, 2.2f, 3.6f))),
            new("Muelle_Almacen", "Muelle", "Muelle/muelle_almacen.fbx", 1500, false, new CajaColision(new Vector3(0f, 3.2f, 0f), new Vector3(9f, 6.4f, 9.4f))),
            new("Muelle_Bolardo", "Muelle", "Muelle/muelle_bolardo.fbx", 1500, false, new CajaColision(new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.7f, 0.45f))),
            new("Muelle_Pilote", "Muelle", "Muelle/muelle_pilote.fbx", 1500, false, new CajaColision(new Vector3(0f, 1.5f, 0f), new Vector3(0.35f, 3f, 0.35f))),
            new("Muelle_Tablones", "Muelle", "Muelle/muelle_tablones.fbx", 1500, false, new CajaColision(new Vector3(0f, 0.3f, 0f), new Vector3(5f, 0.6f, 4f))),
            new("Muelle_Cajas", "Muelle", "Muelle/muelle_cajas.fbx", 1500, true),
            new("Muelle_Red", "Muelle", "Muelle/muelle_red.fbx", 1500, false),
            new("Muelle_Farol", "Muelle", "Muelle/muelle_farol.fbx", 1500, false, new CajaColision(new Vector3(0f, 1.6f, 0f), new Vector3(0.45f, 3.2f, 0.45f))),

            // 4. Colinas (presupuesto 1500 triángulos por tramo)
            new("Colina_Oeste", "Colinas", "Colinas/colina_oeste.fbx", 1500, false),
            new("Colina_Centro", "Colinas", "Colinas/colina_centro.fbx", 1500, false),
            new("Colina_Este", "Colinas", "Colinas/colina_este.fbx", 1500, false),

            // 5. Pescados (presupuesto 1500 triángulos)
            new("Pez_Colgado", "Pescados", "Pescados/pez_colgado.fbx", 1500, false),
            new("Pez_Vivo", "Pescados", "Pescados/pez_vivo.fbx", 1500, false),
            new("Pez_Frito", "Pescados", "Pescados/pez_frito.fbx", 1500, false),
            new("Pez_Sobre_Hielo", "Pescados", "Pescados/pez_sobre_hielo.fbx", 1500, false),
        };

        // Los tres tramos comparten origen (0, 0, 264) para que Grisalla.shader use el mismo azar y no dibuje costuras.
        public static readonly Vector3 PosColinaOeste = Vector3.zero;
        public static readonly Vector3 PosColinaCentro = Vector3.zero;
        public static readonly Vector3 PosColinaEste = Vector3.zero;

        static Dictionary<string, Material> materiales;

        [MenuItem("Port-Semblant/4. Reconstruir modelos y muestrario")]
        public static void Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaPrefabs);
            AssetDatabase.Refresh();

            materiales = PrepararMateriales();

            foreach (Ficha ficha in Catalogo)
                ConfigurarImportador(ficha);

            AssetDatabase.Refresh();

            var prefabs = new Dictionary<string, GameObject>();
            foreach (Ficha ficha in Catalogo)
                prefabs[ficha.Nombre] = CrearPrefab(ficha);

            AssetDatabase.SaveAssets();
            ConstruirMuestrario(prefabs);
            Debug.Log($"[Port-Semblant] {prefabs.Count} prefabs y escena Muestrario reconstruidos.");
        }

        [MenuItem("Port-Semblant/5. Capturar láminas de modelos")]
        public static void CapturarLaminas()
        {
            if (!File.Exists(RutaMuestrario))
                Ejecutar();

            EditorSceneManager.OpenScene(RutaMuestrario, OpenSceneMode.Single);
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla != null) grisalla.Actual = 0;

            Directory.CreateDirectory("Capturas");
            Camera cam = Camera.main;
            cam.Render();

            var prefabs = Catalogo.ToDictionary(f => f.Nombre, f => AssetDatabase.LoadAssetAtPath<GameObject>(f.RutaPrefab));

            CapturarGrupoPuestos(cam, prefabs);
            CapturarComparativaPuestos(cam, prefabs);
            CapturarGrupoMercado(cam, prefabs);
            CapturarGrupoMuelle(cam, prefabs);
            CapturarGrupoColinas(cam, prefabs);
            CapturarGrupoPescados(cam, prefabs);
            CapturarLaminaSiluetas(cam, prefabs);

            Debug.Log("[Port-Semblant] Láminas de modelos guardadas en Capturas/modelos-*.png.");
        }

        public static void EjecutarYCapturar()
        {
            Ejecutar();
            CapturarLaminas();
        }

        const string CarpetaAntes = "Capturas/segunda-pasada/";

        static readonly HashSet<string> PiezasSegundaPasada = new()
        {
            "Colina_Oeste", "Colina_Centro", "Colina_Este",
            "Muelle_Almacen", "Muelle_Barco", "Muelle_Farol",
        };

        public static void CapturarAntesSegundaPasada()
        {
            EditorSceneManager.OpenScene(RutaMuestrario, OpenSceneMode.Single);
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla != null) grisalla.Actual = 0;

            Directory.CreateDirectory(CarpetaAntes);
            Camera cam = Camera.main;
            cam.Render();

            var prefabs = Catalogo.ToDictionary(f => f.Nombre, f => AssetDatabase.LoadAssetAtPath<GameObject>(f.RutaPrefab));
            GuardarFoto(CarpetaAntes + "antes-colinas.png", FotoColinasComparativa(cam, prefabs));
            GuardarFoto(CarpetaAntes + "antes-almacen.png", FotoAlmacenComparativa(cam, prefabs));
            GuardarFoto(CarpetaAntes + "antes-barco.png", FotoBarcoComparativa(cam, prefabs));
            GuardarFoto(CarpetaAntes + "antes-farol.png", FotoFarolComparativa(cam, prefabs));
            Debug.Log("[Port-Semblant] Capturas ANTES de la segunda pasada guardadas.");
        }

        public static void EjecutarYCapturarSegundaPasada()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaPrefabs);
            AssetDatabase.Refresh();

            materiales = PrepararMateriales();

            // Solo se reimportan y rehacen las 6 piezas de la segunda pasada; las otras 18 quedan intactas.
            foreach (Ficha ficha in Catalogo.Where(f => PiezasSegundaPasada.Contains(f.Nombre)))
                ConfigurarImportador(ficha);

            AssetDatabase.Refresh();

            var prefabs = new Dictionary<string, GameObject>();
            foreach (Ficha ficha in Catalogo)
            {
                if (PiezasSegundaPasada.Contains(ficha.Nombre))
                    prefabs[ficha.Nombre] = CrearPrefab(ficha);
                else
                    prefabs[ficha.Nombre] = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            }

            AssetDatabase.SaveAssets();
            ConstruirMuestrario(prefabs);

            EditorSceneManager.OpenScene(RutaMuestrario, OpenSceneMode.Single);
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla != null) grisalla.Actual = 0;

            Directory.CreateDirectory("Capturas");
            Directory.CreateDirectory(CarpetaAntes);
            Camera cam = Camera.main;
            cam.Render();

            CapturarGrupoMuelle(cam, prefabs);
            CapturarGrupoColinas(cam, prefabs);
            CapturarLaminaSiluetas(cam, prefabs);
            CapturarLaminaSegundaPasada(cam, prefabs);
            Debug.Log("[Port-Semblant] Segunda pasada importada y láminas actualizadas.");
        }

        static void CapturarLaminaSegundaPasada(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            Texture2D[] filas =
            {
                CargarFoto(CarpetaAntes + "antes-colinas.png"), FotoColinasComparativa(cam, prefabs),
                CargarFoto(CarpetaAntes + "antes-almacen.png"), FotoAlmacenComparativa(cam, prefabs),
                CargarFoto(CarpetaAntes + "antes-barco.png"), FotoBarcoComparativa(cam, prefabs),
                CargarFoto(CarpetaAntes + "antes-farol.png"), FotoFarolComparativa(cam, prefabs),
            };

            Texture2D llegada = FotoColinasDesdeLlegada(cam, prefabs, 1606, 520);
            File.WriteAllBytes(CarpetaAntes + "colinas-ciego-llegada.png", llegada.EncodeToPNG());

            // También una vista limpia del contorno desde la altura de los ojos para el subagente ciego.
            Texture2D contornoCiego = FotografiarEstudio(
                cam, 1600, 460, true,
                estudio => MontarColinas(estudio, prefabs),
                new Vector3(0f, 0.02f, -1f), 1.06f, incluirSuelo: false);
            GuardarFoto(CarpetaAntes + "colinas-ciego-contorno.png", contornoCiego);

            // Mosaico: 4 filas de 2 columnas (800x450 cada cuadro) + franja inferior panorámica (1606x520).
            const int borde = 6;
            int w = 800, h = 450;
            int totalW = 2 * w + 3 * borde;
            int totalH = 4 * h + llegada.height + 6 * borde;
            var lienzo = new Texture2D(totalW, totalH, TextureFormat.RGB24, false);
            var relleno = new Color32[totalW * totalH];
            Array.Fill(relleno, new Color32(215, 213, 208, 255));
            lienzo.SetPixels32(relleno);

            for (int fila = 0; fila < 4; fila++)
            {
                int y = totalH - (fila + 1) * (h + borde);
                for (int col = 0; col < 2; col++)
                {
                    int x = borde + col * (w + borde);
                    Texture2D t = filas[fila * 2 + col];
                    if (t != null) lienzo.SetPixels(x, y, w, h, t.GetPixels());
                }
            }
            lienzo.SetPixels(borde, borde, llegada.width, llegada.height, llegada.GetPixels());
            lienzo.Apply();
            File.WriteAllBytes("Capturas/modelos-segunda-pasada.png", lienzo.EncodeToPNG());

            Object.DestroyImmediate(lienzo);
            Object.DestroyImmediate(llegada);
            Liberar(filas);
        }

        static Texture2D FotoColinasComparativa(Camera cam, Dictionary<string, GameObject> prefabs) =>
            FotografiarEstudio(cam, 800, 450, false, e => MontarColinas(e, prefabs), new Vector3(0.0f, 0.08f, -1.0f), 1.08f, incluirSuelo: true, sueloMar: true, nieblaSuave: true);

        static Texture2D FotoAlmacenComparativa(Camera cam, Dictionary<string, GameObject> prefabs) =>
            FotografiarEstudio(cam, 800, 450, false, e => Instanciar(prefabs["Muelle_Almacen"], e, Vector3.zero), new Vector3(0.68f, 0.20f, 0.85f), 1.18f);

        static Texture2D FotoBarcoComparativa(Camera cam, Dictionary<string, GameObject> prefabs) =>
            FotografiarEstudio(cam, 800, 450, false, e => Instanciar(prefabs["Muelle_Barco"], e, Vector3.zero), new Vector3(-0.22f, 0.16f, 1.0f), 1.14f);

        static Texture2D FotoFarolComparativa(Camera cam, Dictionary<string, GameObject> prefabs) =>
            FotografiarEstudio(cam, 800, 450, false, e => Instanciar(prefabs["Muelle_Farol"], e, Vector3.zero), new Vector3(1.0f, 0.12f, 0.28f), 1.16f);

        /// <summary>Colinas desde la llegada del muelle (0, 1.65, -56) a la altura de los ojos, con la niebla real del juego.</summary>
        static Texture2D FotoColinasDesdeLlegada(Camera cam, Dictionary<string, GameObject> prefabs, int ancho, int alto)
        {
            Scene escena = SceneManager.GetActiveScene();
            var ocultos = new List<GameObject>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (raiz == cam.gameObject || raiz.GetComponent<Light>() || raiz.GetComponent<Grisalla>()) continue;
                if (raiz.activeSelf) { raiz.SetActive(false); ocultos.Add(raiz); }
            }

            Light sol = Object.FindAnyObjectByType<Light>();
            Quaternion rotSolPrev = sol ? sol.transform.rotation : Quaternion.identity;
            if (sol) sol.transform.rotation = Quaternion.Euler(16f, 58f, 0f);

            var estudio = new GameObject("Estudio llegada muelle");
            Transform colinas = new GameObject("Colinas").transform;
            colinas.SetParent(estudio.transform, false);
            colinas.position = new Vector3(0f, 0f, 264f);
            MontarColinas(colinas, prefabs);

            // Mar y embarcadero fieles a ConstruirEscenas.cs para enmarcar el horizonte a altura de los ojos.
            Material marM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_Mar.mat");
            Material papelM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            var mar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mar.transform.SetParent(estudio.transform, false);
            mar.transform.position = new Vector3(0f, -2.6f, 120f);
            mar.transform.localScale = new Vector3(1200f, 1f, 900f);
            mar.GetComponent<Renderer>().sharedMaterial = marM;

            var muelle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muelle.transform.SetParent(estudio.transform, false);
            muelle.transform.position = new Vector3(0f, -0.3f, -43f);
            muelle.transform.localScale = new Vector3(5f, 0.6f, 36f);
            muelle.GetComponent<Renderer>().sharedMaterial = papelM;

            float fovPrev = cam.fieldOfView, nearPrev = cam.nearClipPlane, farPrev = cam.farClipPlane;
            CameraClearFlags clearPrev = cam.clearFlags;
            bool fogPrev = RenderSettings.fog;
            float fogStartPrev = RenderSettings.fogStartDistance, fogEndPrev = RenderSettings.fogEndDistance;
            Color fogColorPrev = RenderSettings.fogColor;

            // Niebla y cámara exactas de Base.unity (ConstruirEscenas.cs), a la altura de los ojos en Llegada.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;

            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(0f, 1.65f, -56f);
            cam.transform.LookAt(new Vector3(-16f, 24f, 264f));

            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(rt);

            cam.fieldOfView = fovPrev;
            cam.nearClipPlane = nearPrev;
            cam.farClipPlane = farPrev;
            cam.clearFlags = clearPrev;
            RenderSettings.fog = fogPrev;
            RenderSettings.fogStartDistance = fogStartPrev;
            RenderSettings.fogEndDistance = fogEndPrev;
            RenderSettings.fogColor = fogColorPrev;
            if (sol) sol.transform.rotation = rotSolPrev;

            Object.DestroyImmediate(estudio);
            foreach (GameObject g in ocultos) g.SetActive(true);
            return tex;
        }

        static void GuardarFoto(string ruta, Texture2D tex)
        {
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Texture2D CargarFoto(string ruta)
        {
            if (!File.Exists(ruta)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            tex.LoadImage(File.ReadAllBytes(ruta));
            return tex;
        }

        static Dictionary<string, Material> PrepararMateriales()
        {
            return new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase)
            {
                ["madera"] = Gris("Modelo_Madera", 0.72f, 1),
                ["madera_oscura"] = Gris("Modelo_Madera_Oscura", 0.34f, 1),
                ["hierro"] = Gris("Modelo_Hierro", 0.16f, 3),
                ["tela"] = Gris("Modelo_Tela", 0.58f, 0),
                // En escala 1 el toldo mide ~4.8 m de ancho: 1.45 produce ~7 franjas como en ConstruirEscenas.
                ["tela_toldo"] = Gris("Modelo_Tela_Toldo", 0.52f, 0, franjas: new Vector2(1.45f, 0f)),
                ["piedra"] = Gris("Modelo_Piedra", 0.52f, 3),
                ["piedra_clara"] = Gris("Modelo_Piedra_Clara", 0.72f, 3),
                // Mercancía con el canal de acento puro (_Pigmento = 2); la estructura va al tono de fondo (3).
                ["pescado"] = Gris("Modelo_Pescado", 0.50f, 2),
                ["hielo"] = Gris("Modelo_Hielo", 0.92f, 0),
                ["agua"] = Gris("Modelo_Agua", 0.85f, 0, deriva: 0.08f),
                ["red"] = Gris("Modelo_Red", 0.40f, 1),
                ["humo"] = Gris("Modelo_Humo", 0.94f, 3),
                // Cáñamo más claro que el hierro (0.16) para que cabos y lazos no se empasten sobre bolardos y pilotes.
                ["cuerda"] = Gris("Modelo_Cuerda", 0.56f, 1),
                ["vidrio"] = Gris("Modelo_Vidrio", 0.82f, 3),
                ["ojo"] = Gris("Modelo_Ojo", 0.95f, 3, propio: Color.white),
                ["pupila"] = Gris("Modelo_Pupila", 0.08f, 3, propio: new Color(0.05f, 0.05f, 0.06f, 1f)),
                ["madera_estructura"] = Gris("Modelo_Madera_Estructura", 0.72f, 3),
            };
        }

        static Material Gris(string nombre, float valor, int pigmento, Vector2 franjas = default, float deriva = 0f, Color? propio = null)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader shader = Shader.Find(ShaderGrisalla);
            if (!shader) throw new InvalidOperationException("Falta el shader " + ShaderGrisalla);
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Deriva", deriva);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", franjas);
            m.SetFloat("_SoloConColor", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ConfigurarImportador(Ficha ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX " + ficha.RutaFbx);

            var imp = AssetImporter.GetAtPath(ficha.RutaFbx) as ModelImporter;
            if (!imp) throw new InvalidOperationException("No es un ModelImporter: " + ficha.RutaFbx);

            bool cambio = false;
            void Fijar<T>(T actual, T deseado, Action aplicar)
            {
                if (!EqualityComparer<T>.Default.Equals(actual, deseado)) { aplicar(); cambio = true; }
            }

            Fijar(imp.globalScale, 1f, () => imp.globalScale = 1f);
            Fijar(imp.useFileScale, true, () => imp.useFileScale = true);
            Fijar(imp.importCameras, false, () => imp.importCameras = false);
            Fijar(imp.importLights, false, () => imp.importLights = false);
            Fijar(imp.importAnimation, false, () => imp.importAnimation = false);
            Fijar(imp.animationType, ModelImporterAnimationType.None, () => imp.animationType = ModelImporterAnimationType.None);
            Fijar(imp.importNormals, ModelImporterNormals.Import, () => imp.importNormals = ModelImporterNormals.Import);
            Fijar(imp.importTangents, ModelImporterTangents.None, () => imp.importTangents = ModelImporterTangents.None);
            Fijar(imp.addCollider, false, () => imp.addCollider = false);
            Fijar(imp.isReadable, true, () => imp.isReadable = true);
            Fijar(imp.materialImportMode, ModelImporterMaterialImportMode.ImportStandard, () => imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard);

            if (cambio) imp.SaveAndReimport();
        }

        static GameObject CrearPrefab(Ficha ficha)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar " + ficha.RutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX no contiene mallas: " + ficha.RutaFbx);

            var raiz = new GameObject(ficha.Nombre);
            Bounds limites = default;
            bool tieneLimites = false;
            int totalTris = 0;

            if (filtros.Length == 1)
            {
                MeshFilter origenF = filtros[0];
                MeshRenderer origenR = origenF.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = origenF.sharedMesh;
                MeshRenderer r = raiz.AddComponent<MeshRenderer>();
                r.sharedMaterials = ResolverMateriales(origenR.sharedMaterials, ficha.Nombre);
                limites = origenF.sharedMesh.bounds;
                tieneLimites = true;
                totalTris = origenF.sharedMesh.triangles.Length / 3;
            }
            else
            {
                foreach (MeshFilter origenF in filtros)
                {
                    MeshRenderer origenR = origenF.GetComponent<MeshRenderer>();
                    var parte = new GameObject(origenF.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.localPosition = origenF.transform.localPosition;
                    parte.transform.localRotation = origenF.transform.localRotation;
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = origenF.sharedMesh;
                    MeshRenderer r = parte.AddComponent<MeshRenderer>();
                    r.sharedMaterials = ResolverMateriales(origenR.sharedMaterials, ficha.Nombre);
                    Bounds b = r.bounds;
                    if (!tieneLimites) { limites = b; tieneLimites = true; }
                    else limites.Encapsulate(b);
                    totalTris += origenF.sharedMesh.triangles.Length / 3;
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (CajaColision c in ficha.Colisiones)
                {
                    var col = raiz.AddComponent<BoxCollider>();
                    col.center = c.Centro;
                    col.size = c.Tamano;
                }
            }
            else if (ficha.ColisionDesdeMalla && tieneLimites)
            {
                var col = raiz.AddComponent<BoxCollider>();
                col.center = limites.center;
                col.size = limites.size;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ficha.RutaPrefab);
            Object.DestroyImmediate(raiz);
            Debug.Log($"[Prefab] {ficha.Nombre} | tris: {totalTris}/{ficha.MaxTriangulos} | tam: ({limites.size.x:F2}, {limites.size.y:F2}, {limites.size.z:F2}) | minY: {limites.min.y:F3}");
            return prefab;
        }

        static Material[] ResolverMateriales(Material[] origen, string pieza)
        {
            if (origen == null || origen.Length == 0)
                return new[] { materiales["piedra"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = LimpiarNombreRanura(origen[i] ? origen[i].name : "");
                if (!materiales.TryGetValue(clave, out Material destino))
                {
                    Debug.LogWarning($"[ConstruirModelos] Ranura desconocida '{clave}' en {pieza}; se usa 'piedra'.");
                    destino = materiales["piedra"];
                }
                salida[i] = destino;
            }
            return salida;
        }

        static string LimpiarNombreRanura(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "piedra";
            int punto = nombre.IndexOf('.');
            if (punto > 0) nombre = nombre.Substring(0, punto);
            return nombre.Trim().ToLowerInvariant();
        }

        // ---- Escena Muestrario (fuera de EditorBuildSettings) ----

        static void ConstruirMuestrario(Dictionary<string, GameObject> prefabs)
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = new GameObject("Luz del amanecer").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.5f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(24f, 42f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.78f, 0.78f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 750f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 1200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.transform.position = new Vector3(0f, 3.6f, 11f);
            camGo.transform.LookAt(new Vector3(0f, 1.8f, 0f));

            var grisalla = new GameObject("Grisalla").AddComponent<Grisalla>();
            grisalla.Variantes = new[]
            {
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset"),
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset"),
            };
            grisalla.Actual = 0;

            Material sueloM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suelo.name = "Suelo del muestrario";
            suelo.transform.position = new Vector3(0f, -0.5f, 120f);
            suelo.transform.localScale = new Vector3(800f, 1f, 800f);
            suelo.GetComponent<Renderer>().sharedMaterial = sueloM;

            // 1. Puestos del mercado (z = 0)
            Transform gPuestos = Grupo("1. Puestos del mercado");
            Instanciar(prefabs["Puesto_Secadero"], gPuestos, new Vector3(-11.4f, 0f, 0f));
            Instanciar(prefabs["Puesto_Estanque"], gPuestos, new Vector3(-3.8f, 0f, 0f));
            Instanciar(prefabs["Puesto_Fogon"], gPuestos, new Vector3(3.8f, 0f, 0f));
            Instanciar(prefabs["Puesto_Hielo"], gPuestos, new Vector3(11.4f, 0f, 0f));

            // 2. Mercado de Hierro (z = 24): piezas sueltas y un tramo armado
            Transform gMercado = Grupo("2. Mercado de Hierro");
            Instanciar(prefabs["Mercado_Columna_Baja"], gMercado, new Vector3(-14f, 0f, 24f));
            Instanciar(prefabs["Mercado_Columna_Alta"], gMercado, new Vector3(-10f, 0f, 24f));
            Instanciar(prefabs["Mercado_Arco"], gMercado, new Vector3(0f, 0f, 24f));
            Instanciar(prefabs["Mercado_Viga"], gMercado, new Vector3(8.5f, 0f, 24f));
            Instanciar(prefabs["Mercado_Cubierta"], gMercado, new Vector3(16.5f, 0f, 24f));

            // Tramo armado de muestra (2 pórticos separados 6 m)
            Transform tramo = Grupo("2b. Tramo armado del Mercado");
            tramo.position = new Vector3(0f, 0f, 44f);
            foreach (float dz in new[] { -3f, 3f })
            {
                Instanciar(prefabs["Mercado_Columna_Baja"], tramo, new Vector3(-12f, 0f, dz));
                Instanciar(prefabs["Mercado_Columna_Alta"], tramo, new Vector3(-5f, 0f, dz));
                Instanciar(prefabs["Mercado_Columna_Alta"], tramo, new Vector3(5f, 0f, dz));
                Instanciar(prefabs["Mercado_Columna_Baja"], tramo, new Vector3(12f, 0f, dz));
                Instanciar(prefabs["Mercado_Arco"], tramo, new Vector3(0f, 8.4f, dz));
            }
            Instanciar(prefabs["Mercado_Viga"], tramo, new Vector3(-12f, 4.92f, 0f));
            Instanciar(prefabs["Mercado_Viga"], tramo, new Vector3(-5f, 7.92f, 0f));
            Instanciar(prefabs["Mercado_Viga"], tramo, new Vector3(5f, 7.92f, 0f));
            Instanciar(prefabs["Mercado_Viga"], tramo, new Vector3(12f, 4.92f, 0f));
            Instanciar(prefabs["Mercado_Viga"], tramo, new Vector3(0f, 10.55f, 0f));
            Instanciar(prefabs["Mercado_Cubierta"], tramo, new Vector3(-8.8f, 5.12f, 0f));
            Transform cubDer = Instanciar(prefabs["Mercado_Cubierta"], tramo, new Vector3(8.8f, 5.12f, 0f));
            cubDer.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // 3. Muelle (z = 74)
            Transform gMuelle = Grupo("3. Muelle");
            Instanciar(prefabs["Muelle_Barco"], gMuelle, new Vector3(-13f, 0f, 74f));
            Instanciar(prefabs["Muelle_Almacen"], gMuelle, new Vector3(10f, 0f, 74f));
            Instanciar(prefabs["Muelle_Tablones"], gMuelle, new Vector3(-11f, 0f, 61f));
            Instanciar(prefabs["Muelle_Farol"], gMuelle, new Vector3(-5.5f, 0f, 61f));
            Instanciar(prefabs["Muelle_Pilote"], gMuelle, new Vector3(-2.5f, 0f, 61f));
            Instanciar(prefabs["Muelle_Cajas"], gMuelle, new Vector3(1.0f, 0f, 61f));
            Instanciar(prefabs["Muelle_Red"], gMuelle, new Vector3(4.2f, 0f, 61f));
            Instanciar(prefabs["Muelle_Bolardo"], gMuelle, new Vector3(7.0f, 0f, 61f));

            // 4. Pescados (z = 94)
            Transform gPescados = Grupo("4. Pescados");
            Instanciar(prefabs["Pez_Colgado"], gPescados, new Vector3(-2.25f, 0f, 94f));
            Instanciar(prefabs["Pez_Vivo"], gPescados, new Vector3(-0.75f, 0f, 94f));
            Instanciar(prefabs["Pez_Frito"], gPescados, new Vector3(0.75f, 0f, 94f));
            Instanciar(prefabs["Pez_Sobre_Hielo"], gPescados, new Vector3(2.25f, 0f, 94f));

            // 5. Colinas compuestas al fondo (z = 320)
            Transform gColinas = Grupo("5. Colinas");
            gColinas.position = new Vector3(0f, 0f, 320f);
            Instanciar(prefabs["Colina_Oeste"], gColinas, PosColinaOeste);
            Instanciar(prefabs["Colina_Centro"], gColinas, PosColinaCentro);
            Instanciar(prefabs["Colina_Este"], gColinas, PosColinaEste);

            // Nota: NO se añade Muestrario.unity a EditorBuildSettings.scenes.
            if (!EditorSceneManager.SaveScene(escena, RutaMuestrario))
                throw new IOException("No se pudo guardar " + RutaMuestrario);
        }

        static Transform Grupo(string nombre) => new GameObject(nombre).transform;

        static Transform Instanciar(GameObject prefab, Transform padre, Vector3 posLocal)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        // ---- Capturas de láminas con estudio temporal aislado ----

        static void CapturarGrupoPuestos(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            string[] nombres = { "Puesto_Secadero", "Puesto_Estanque", "Puesto_Fogon", "Puesto_Hielo" };
            var cuadros = new Texture2D[4];
            for (int i = 0; i < 4; i++)
                cuadros[i] = FotografiarEstudio(cam, 960, 540, false, estudio =>
                {
                    Instanciar(prefabs[nombres[i]], estudio, Vector3.zero);
                }, new Vector3(0.36f, 0.24f, 1.0f), 1.15f);

            GuardarMosaico("Capturas/modelos-puestos.png", cuadros, 2, 2);
            Liberar(cuadros);
        }

        static void CapturarComparativaPuestos(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            var pares = new (string nombre, Action<Transform> volumen)[]
            {
                ("Puesto_Secadero", VolSecadero),
                ("Puesto_Estanque", VolEstanque),
                ("Puesto_Fogon", VolFogon),
                ("Puesto_Hielo", VolHielo),
            };
            var cuadros = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                cuadros[i] = FotografiarEstudio(cam, 960, 540, false, estudio =>
                {
                    // Desde cámara en +Z, +X aparece a la izquierda de la imagen y -X a la derecha.
                    // Izquierda: volumen actual de ConstruirEscenas. Derecha: modelo nuevo.
                    Transform vol = new GameObject("Volumen actual").transform;
                    vol.SetParent(estudio, false);
                    vol.localPosition = new Vector3(2.95f, 0f, 0f);
                    VolPuestoBase(vol, pares[idx].volumen);

                    Instanciar(prefabs[pares[idx].nombre], estudio, new Vector3(-2.95f, 0f, 0f));
                }, new Vector3(0.10f, 0.22f, 1.0f), 1.12f);
            }

            GuardarMosaico("Capturas/modelos-puestos-comparativa.png", cuadros, 2, 2);
            Liberar(cuadros);
        }

        static void CapturarGrupoMercado(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            string[] piezas = { "Mercado_Columna_Alta", "Mercado_Columna_Baja", "Mercado_Arco", "Mercado_Cubierta", "Mercado_Viga" };
            var cuadros = new Texture2D[6];
            for (int i = 0; i < 5; i++)
            {
                string n = piezas[i];
                Vector3 dir = n == "Mercado_Viga" ? new Vector3(1.0f, 0.36f, 0.55f)
                    : n == "Mercado_Arco" ? new Vector3(0.22f, 0.25f, 1.0f)
                    : new Vector3(0.55f, 0.36f, 0.85f);
                cuadros[i] = FotografiarEstudio(cam, 720, 540, false, estudio => Instanciar(prefabs[n], estudio, Vector3.zero), dir, 1.18f);
            }
            // Sexto panel: dos tramos armados modulares con cumbrera y cubiertas bien asentadas
            cuadros[5] = FotografiarEstudio(cam, 720, 540, false, estudio =>
            {
                foreach (float dz in new[] { -6f, 0f, 6f })
                {
                    Instanciar(prefabs["Mercado_Columna_Baja"], estudio, new Vector3(-12f, 0f, dz));
                    Instanciar(prefabs["Mercado_Columna_Alta"], estudio, new Vector3(-5f, 0f, dz));
                    Instanciar(prefabs["Mercado_Columna_Alta"], estudio, new Vector3(5f, 0f, dz));
                    Instanciar(prefabs["Mercado_Columna_Baja"], estudio, new Vector3(12f, 0f, dz));
                    Instanciar(prefabs["Mercado_Arco"], estudio, new Vector3(0f, 8.4f, dz));
                }
                foreach (float cz in new[] { -3f, 3f })
                {
                    Instanciar(prefabs["Mercado_Viga"], estudio, new Vector3(-12f, 4.92f, cz));
                    Instanciar(prefabs["Mercado_Viga"], estudio, new Vector3(-5f, 7.92f, cz));
                    Instanciar(prefabs["Mercado_Viga"], estudio, new Vector3(5f, 7.92f, cz));
                    Instanciar(prefabs["Mercado_Viga"], estudio, new Vector3(12f, 4.92f, cz));
                    Instanciar(prefabs["Mercado_Viga"], estudio, new Vector3(0f, 10.55f, cz));
                    Instanciar(prefabs["Mercado_Cubierta"], estudio, new Vector3(-8.8f, 5.12f, cz));
                    Transform d = Instanciar(prefabs["Mercado_Cubierta"], estudio, new Vector3(8.8f, 5.12f, cz));
                    d.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }, new Vector3(0.18f, 0.30f, 1.0f), 1.08f);

            GuardarMosaico("Capturas/modelos-mercado.png", cuadros, 3, 2);
            Liberar(cuadros);
        }

        static void CapturarGrupoMuelle(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            string[] piezas =
            {
                "Muelle_Barco", "Muelle_Almacen", "Muelle_Tablones", "Muelle_Farol",
                "Muelle_Pilote", "Muelle_Cajas", "Muelle_Red", "Muelle_Bolardo",
            };
            var cuadros = new Texture2D[8];
            for (int i = 0; i < 8; i++)
            {
                string n = piezas[i];
                Vector3 dir = n == "Muelle_Barco" ? new Vector3(-0.35f, 0.28f, 1.0f)
                    : n == "Muelle_Almacen" ? new Vector3(0.62f, 0.24f, 0.85f)
                    : n == "Muelle_Red" ? new Vector3(0.35f, 0.24f, 1.0f)
                    : n == "Muelle_Farol" ? new Vector3(0.95f, 0.22f, 0.45f)
                    : new Vector3(0.55f, 0.36f, 0.85f);
                cuadros[i] = FotografiarEstudio(cam, 640, 480, false, estudio => Instanciar(prefabs[n], estudio, Vector3.zero), dir, 1.22f);
            }
            GuardarMosaico("Capturas/modelos-muelle.png", cuadros, 4, 2);
            Liberar(cuadros);
        }

        static void CapturarGrupoColinas(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            var cuadros = new Texture2D[4];
            // 1. Vista baja desde el muelle (parecen colinas costeras)
            cuadros[0] = FotografiarEstudio(cam, 960, 540, false, estudio => MontarColinas(estudio, prefabs), new Vector3(-0.06f, 0.06f, -1.0f), 1.08f, incluirSuelo: true, sueloMar: true, nieblaSuave: true);
            // 2. Vista elevada desde la Ciudad Alta (se sugiere el cuerpo recostado)
            cuadros[1] = FotografiarEstudio(cam, 960, 540, false, estudio => MontarColinas(estudio, prefabs), new Vector3(0.04f, 0.48f, -1.0f), 1.06f, incluirSuelo: true, sueloMar: true, nieblaSuave: true);
            // 3. Vista casi cenital en escorzo
            cuadros[2] = FotografiarEstudio(cam, 960, 540, false, estudio => MontarColinas(estudio, prefabs), new Vector3(0.14f, 0.95f, -0.75f), 1.06f, incluirSuelo: true, sueloMar: true, nieblaSuave: true);
            // 4. Los tres módulos separados en fila
            cuadros[3] = FotografiarEstudio(cam, 960, 540, false, estudio =>
            {
                Instanciar(prefabs["Colina_Oeste"], estudio, new Vector3(-55f, 0f, 0f));
                Instanciar(prefabs["Colina_Centro"], estudio, Vector3.zero);
                Instanciar(prefabs["Colina_Este"], estudio, new Vector3(55f, 0f, 0f));
            }, new Vector3(0.0f, 0.30f, -1.0f), 1.06f, incluirSuelo: true, sueloMar: true, nieblaSuave: true);

            GuardarMosaico("Capturas/modelos-colinas.png", cuadros, 2, 2);
            Liberar(cuadros);
        }

        static void MontarColinas(Transform estudio, Dictionary<string, GameObject> prefabs)
        {
            Instanciar(prefabs["Colina_Oeste"], estudio, PosColinaOeste);
            Instanciar(prefabs["Colina_Centro"], estudio, PosColinaCentro);
            Instanciar(prefabs["Colina_Este"], estudio, PosColinaEste);
        }

        static void CapturarGrupoPescados(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            string[] piezas = { "Pez_Colgado", "Pez_Vivo", "Pez_Frito", "Pez_Sobre_Hielo" };
            var cuadros = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                string n = piezas[i];
                Vector3 dir = n == "Pez_Frito" ? new Vector3(0.25f, 0.85f, 0.65f)
                    : n == "Pez_Sobre_Hielo" ? new Vector3(0.35f, 0.58f, 0.80f)
                    : n == "Pez_Colgado" ? new Vector3(0.20f, 0.16f, 1.0f)
                    : new Vector3(0.30f, 0.32f, 1.0f);
                cuadros[i] = FotografiarEstudio(cam, 800, 600, false, estudio => Instanciar(prefabs[n], estudio, Vector3.zero), dir, 1.24f);
            }
            GuardarMosaico("Capturas/modelos-pescados.png", cuadros, 2, 2);
            Liberar(cuadros);
        }

        static void CapturarLaminaSiluetas(Camera cam, Dictionary<string, GameObject> prefabs)
        {
            // Todos los 24 prefabs más la cordillera compuesta en una cuadrícula 5x5 de siluetas negras puras.
            var lista = new List<(Action<Transform> construir, Vector3 dir, float margen)>
            {
                (e => Instanciar(prefabs["Puesto_Secadero"], e, Vector3.zero), new Vector3(0.28f, 0.16f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Puesto_Estanque"], e, Vector3.zero), new Vector3(0.28f, 0.16f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Puesto_Fogon"], e, Vector3.zero), new Vector3(0.28f, 0.16f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Puesto_Hielo"], e, Vector3.zero), new Vector3(0.28f, 0.16f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Mercado_Columna_Alta"], e, Vector3.zero), new Vector3(0.25f, 0.08f, 1.0f), 1.15f),

                (e => Instanciar(prefabs["Mercado_Columna_Baja"], e, Vector3.zero), new Vector3(0.25f, 0.08f, 1.0f), 1.15f),
                (e => Instanciar(prefabs["Mercado_Arco"], e, Vector3.zero), new Vector3(0.08f, 0.10f, 1.0f), 1.15f),
                (e => Instanciar(prefabs["Mercado_Cubierta"], e, Vector3.zero), new Vector3(0.35f, 0.30f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Mercado_Viga"], e, Vector3.zero), new Vector3(1.0f, 0.12f, 0.15f), 1.15f),
                (e => Instanciar(prefabs["Muelle_Barco"], e, Vector3.zero), new Vector3(-0.15f, 0.12f, 1.0f), 1.15f),

                (e => Instanciar(prefabs["Muelle_Almacen"], e, Vector3.zero), new Vector3(0.95f, 0.10f, 0.35f), 1.18f),
                (e => Instanciar(prefabs["Muelle_Bolardo"], e, Vector3.zero), new Vector3(0.45f, 0.14f, 0.90f), 1.22f),
                (e => Instanciar(prefabs["Muelle_Pilote"], e, Vector3.zero), new Vector3(0.45f, 0.08f, 0.90f), 1.15f),
                (e => Instanciar(prefabs["Muelle_Tablones"], e, Vector3.zero), new Vector3(0.45f, 0.52f, 0.78f), 1.18f),
                (e => Instanciar(prefabs["Muelle_Cajas"], e, Vector3.zero), new Vector3(0.65f, 0.22f, 0.80f), 1.20f),

                (e => Instanciar(prefabs["Muelle_Red"], e, Vector3.zero), new Vector3(0.18f, 0.14f, 1.0f), 1.18f),
                (e => Instanciar(prefabs["Muelle_Farol"], e, Vector3.zero), new Vector3(1.0f, 0.08f, 0.15f), 1.15f),
                (e => MontarColinas(e, prefabs), new Vector3(0.0f, 0.08f, -1.0f), 1.08f),
                (e => Instanciar(prefabs["Colina_Oeste"], e, Vector3.zero), new Vector3(0.0f, 0.14f, -1.0f), 1.12f),
                (e => Instanciar(prefabs["Colina_Centro"], e, Vector3.zero), new Vector3(0.0f, 0.14f, -1.0f), 1.12f),

                (e => Instanciar(prefabs["Colina_Este"], e, Vector3.zero), new Vector3(0.0f, 0.14f, -1.0f), 1.12f),
                (e => Instanciar(prefabs["Pez_Colgado"], e, Vector3.zero), new Vector3(0.10f, 0.05f, 1.0f), 1.22f),
                (e => Instanciar(prefabs["Pez_Vivo"], e, Vector3.zero), new Vector3(0.18f, 0.16f, 1.0f), 1.20f),
                (e => Instanciar(prefabs["Pez_Frito"], e, Vector3.zero), new Vector3(0.22f, 0.42f, 0.90f), 1.20f),
                (e => Instanciar(prefabs["Pez_Sobre_Hielo"], e, Vector3.zero), new Vector3(0.20f, 0.22f, 1.0f), 1.20f),
            };

            var cuadros = new Texture2D[lista.Count];
            for (int i = 0; i < lista.Count; i++)
                cuadros[i] = FotografiarEstudio(cam, 440, 340, true, lista[i].construir, lista[i].dir, lista[i].margen, incluirSuelo: false);

            GuardarMosaico("Capturas/modelos-siluetas.png", cuadros, 5, 5);
            Liberar(cuadros);
        }

        static Texture2D FotografiarEstudio(
            Camera cam,
            int ancho,
            int alto,
            bool siluetaNegra,
            Action<Transform> construir,
            Vector3 direccionCamara,
            float margen,
            bool incluirSuelo = true,
            bool sueloMar = false,
            bool nieblaSuave = false)
        {
            // Oculta temporalmente el resto del muestrario para fotografiar cada pieza aislada y encuadrada.
            Scene escena = SceneManager.GetActiveScene();
            var ocultos = new List<GameObject>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (raiz == cam.gameObject || raiz.GetComponent<Light>() || raiz.GetComponent<Grisalla>()) continue;
                if (raiz.activeSelf) { raiz.SetActive(false); ocultos.Add(raiz); }
            }

            var estudio = new GameObject("Estudio temporal");
            construir(estudio.transform);

            Bounds limites = CalcularLimites(estudio);
            GameObject suelo = null;
            if (incluirSuelo && !siluetaNegra)
            {
                suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                suelo.transform.SetParent(estudio.transform, false);
                float span = Mathf.Max(limites.size.x, limites.size.z, 4f) * 6f;
                suelo.transform.position = new Vector3(limites.center.x, limites.min.y - 0.5f, limites.center.z);
                suelo.transform.localScale = new Vector3(span, 1f, span);
                string rutaSuelo = sueloMar ? "Assets/PortSemblant/Materiales/Gris_2_Claro.mat" : "Assets/PortSemblant/Materiales/Gris_1_Papel.mat";
                suelo.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(rutaSuelo);
            }

            Material negro = null;
            if (siluetaNegra)
            {
                negro = new Material(Shader.Find("PortSemblant/Impreso"));
                negro.SetColor("_Color", Color.black);
                foreach (Renderer r in estudio.GetComponentsInChildren<Renderer>())
                {
                    var arr = new Material[r.sharedMaterials.Length];
                    Array.Fill(arr, negro);
                    r.sharedMaterials = arr;
                }
            }

            // Encuadre automático según radio real proyectado y relación de aspecto.
            Vector3 dir = direccionCamara.normalized;
            float fovV = cam.fieldOfView * Mathf.Deg2Rad;
            float aspecto = (float)ancho / alto;
            float fovH = 2f * Mathf.Atan(Mathf.Tan(fovV * 0.5f) * aspecto);
            Quaternion rotCam = Quaternion.LookRotation(-dir, Vector3.up);
            Vector3 der = rotCam * Vector3.right;
            Vector3 arrV = rotCam * Vector3.up;
            Vector3 ext = limites.extents;
            float mediaX = Mathf.Abs(der.x) * ext.x + Mathf.Abs(der.y) * ext.y + Mathf.Abs(der.z) * ext.z;
            float mediaY = Mathf.Abs(arrV.x) * ext.x + Mathf.Abs(arrV.y) * ext.y + Mathf.Abs(arrV.z) * ext.z;
            float mediaZ = Mathf.Abs(dir.x) * ext.x + Mathf.Abs(dir.y) * ext.y + Mathf.Abs(dir.z) * ext.z;
            float dist = Mathf.Max(mediaY / Mathf.Tan(fovV * 0.5f), mediaX / Mathf.Tan(fovH * 0.5f)) * margen + mediaZ;

            cam.transform.position = limites.center + dir * dist;
            cam.transform.LookAt(limites.center);
            float farPrev = cam.farClipPlane;
            float nearPrev = cam.nearClipPlane;
            CameraClearFlags clearPrev = cam.clearFlags;
            Color bgPrev = cam.backgroundColor;
            bool fogPrev = RenderSettings.fog;
            float fogStartPrev = RenderSettings.fogStartDistance;
            float fogEndPrev = RenderSettings.fogEndDistance;

            cam.nearClipPlane = Mathf.Max(0.05f, dist * 0.01f);
            cam.farClipPlane = Mathf.Max(400f, dist + mediaZ * 8f);

            // Grisalla.shader usa ComputeFogIntensity: con niebla desactivada todo cae al tono de niebla.
            // Se mantiene activa y alejada para conservar los valores plenos de grisalla y sombras.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            if (nieblaSuave)
            {
                RenderSettings.fogStartDistance = Mathf.Max(dist * 1.15f, 120f);
                RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + Mathf.Max(dist * 2.5f, 500f);
            }
            else
            {
                RenderSettings.fogStartDistance = Mathf.Max(dist * 3.0f, 80f);
                RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 600f;
            }

            if (siluetaNegra)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.white;
            }
            else
            {
                cam.clearFlags = CameraClearFlags.Skybox;
            }

            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(rt);

            cam.nearClipPlane = nearPrev;
            cam.farClipPlane = farPrev;
            cam.clearFlags = clearPrev;
            cam.backgroundColor = bgPrev;
            RenderSettings.fog = fogPrev;
            RenderSettings.fogStartDistance = fogStartPrev;
            RenderSettings.fogEndDistance = fogEndPrev;

            if (negro) Object.DestroyImmediate(negro);
            Object.DestroyImmediate(estudio);
            foreach (GameObject g in ocultos) g.SetActive(true);
            return tex;
        }

        static Bounds CalcularLimites(GameObject raiz)
        {
            Renderer[] rs = raiz.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void GuardarMosaico(string ruta, Texture2D[] cuadros, int columnas, int filas)
        {
            const int borde = 6;
            int w = cuadros[0].width, h = cuadros[0].height;
            int totalW = columnas * w + (columnas + 1) * borde;
            int totalH = filas * h + (filas + 1) * borde;
            var lienzo = new Texture2D(totalW, totalH, TextureFormat.RGB24, false);
            Color32 fondo = new(215, 213, 208, 255);
            var relleno = new Color32[totalW * totalH];
            Array.Fill(relleno, fondo);
            lienzo.SetPixels32(relleno);

            for (int idx = 0; idx < cuadros.Length; idx++)
            {
                int col = idx % columnas;
                int fila = idx / columnas;
                int x = borde + col * (w + borde);
                int y = totalH - (fila + 1) * (h + borde);
                lienzo.SetPixels(x, y, w, h, cuadros[idx].GetPixels());
            }
            lienzo.Apply();
            File.WriteAllBytes(ruta, lienzo.EncodeToPNG());
            Object.DestroyImmediate(lienzo);
        }

        static void Liberar(Texture2D[] cuadros)
        {
            foreach (Texture2D t in cuadros) if (t) Object.DestroyImmediate(t);
        }

        // ---- Réplicas fieles de los volúmenes actuales de ConstruirEscenas solo para la lámina comparativa ----

        static void VolPuestoBase(Transform p, Action<Transform> contenido)
        {
            Material mostradorM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Puesto_Mostrador.mat");
            Material tintaM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_5_Tinta.mat");
            Material toldoM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Puesto_Toldo.mat");

            VolPieza(PrimitiveType.Cube, p, new Vector3(0f, 0.5f, 0.7f), new Vector3(4.4f, 1f, 1f), mostradorM);
            VolPieza(PrimitiveType.Cube, p, new Vector3(-2.2f, 1.6f, 1.1f), new Vector3(0.12f, 3.2f, 0.12f), tintaM);
            VolPieza(PrimitiveType.Cube, p, new Vector3(2.2f, 1.6f, 1.1f), new Vector3(0.12f, 3.2f, 0.12f), tintaM);
            Transform toldo = VolPieza(PrimitiveType.Cube, p, new Vector3(0f, 3.1f, 0.5f), new Vector3(4.8f, 0.08f, 2.4f), toldoM);
            toldo.localRotation = Quaternion.Euler(14f, 0f, 0f);
            contenido(p);
        }

        static void VolSecadero(Transform p)
        {
            Material tintaM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_5_Tinta.mat");
            Material pezM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Puesto_Pescado.mat");
            VolPieza(PrimitiveType.Cube, p, new Vector3(-0.6f, 1.95f, 0.9f), new Vector3(2.6f, 0.05f, 0.05f), tintaM);
            for (int i = 0; i < 6; i++)
                VolPieza(PrimitiveType.Sphere, p, new Vector3(-1.7f + i * 0.42f, 1.62f, 0.9f), new Vector3(0.14f, 0.6f, 0.05f), pezM);
        }

        static void VolEstanque(Transform p)
        {
            Material osc = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_4_Oscuro.mat");
            Material pap = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            VolPieza(PrimitiveType.Cube, p, new Vector3(-0.8f, 1.25f, 0.7f), new Vector3(2f, 0.5f, 0.85f), osc);
            VolPieza(PrimitiveType.Cube, p, new Vector3(-0.8f, 1.48f, 0.7f), new Vector3(1.85f, 0.08f, 0.7f), pap);
        }

        static void VolFogon(Transform p)
        {
            Material tintaM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_5_Tinta.mat");
            Material pap = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            VolPieza(PrimitiveType.Cylinder, p, new Vector3(-0.9f, 1.25f, 0.7f), new Vector3(0.95f, 0.25f, 0.95f), tintaM);
            for (int i = 0; i < 4; i++)
                VolPieza(PrimitiveType.Sphere, p, new Vector3(-0.9f + i * 0.1f, 1.8f + i * 0.45f, 0.5f), Vector3.one * (0.3f + i * 0.13f), pap);
        }

        static void VolHielo(Transform p)
        {
            Material pap = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            for (int i = 0; i < 6; i++)
            {
                Transform b = VolPieza(PrimitiveType.Cube, p, new Vector3(-1.7f + i % 3 * 0.62f, 1.22f + i / 3 * 0.44f, 0.7f), new Vector3(0.56f, 0.42f, 0.56f), pap);
                b.localRotation = Quaternion.Euler(0f, i * 9f, 0f);
            }
        }

        static Transform VolPieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            return go.transform;
        }
    }
}
