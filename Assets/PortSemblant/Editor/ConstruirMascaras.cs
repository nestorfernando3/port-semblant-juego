using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Construye los seis prefabs de máscaras del carnaval inventado con materiales de grisalla,
    /// ofrece su colocación sobre una cabeza y captura la lámina comparativa dentro de Unity.
    /// </summary>
    public static class ConstruirMascaras
    {
        public const string Carpeta = "Assets/PortSemblant/Mascaras/";
        public const int Cantidad = 6;
        public const int LimiteTriangulos = 1500;
        public const float AlturaMinima = 0.30f, AlturaMaxima = 0.60f;

        const string CarpetaMateriales = Carpeta + "Materiales/";
        const string ShaderGrisalla = "PortSemblant/Grisalla";

        public static readonly string[] Nombres =
        {
            "Mascara_01_Dirigible",
            "Mascara_02_Paraguas",
            "Mascara_03_FlorLaton",
            "Mascara_04_ArcoMano",
            "Mascara_05_VelaCoral",
            "Mascara_06_Gancho",
        };

        readonly struct Acabado
        {
            public readonly string Prefijo;
            public readonly float Valor;
            public readonly int Pigmento;
            public Acabado(string prefijo, float valor, int pigmento) { Prefijo = prefijo; Valor = valor; Pigmento = pigmento; }
        }

        static readonly Acabado[][] Acabados =
        {
            // 01 Dirigible (City Lights)
            new[]
            {
                new Acabado("CascoSuperior", 0.74f, 0),
                new Acabado("CascoInferior", 0.44f, 3),
                new Acabado("CosturaCresta", 0.88f, 1),
                new Acabado("AletaSuperior", 0.62f, 1),
                new Acabado("AletaInferior", 0.36f, 0),
                new Acabado("Ventana_", 0.82f, 2),
                new Acabado("FondoVentana_", 0.10f, 3),
            },
            // 02 Paraguas volcado (Luna y paraguas)
            new[]
            {
                new Acabado("CupulaParaguas", 0.56f, 0),
                new Acabado("BordeCupula", 0.30f, 3),
                new Acabado("PlacaCharco", 0.78f, 1),
                new Acabado("AroLunar", 0.90f, 2),
                new Acabado("CorreasLaterales", 0.14f, 3),
            },
            // 03 Flor de latón (Girasol)
            new[]
            {
                new Acabado("Petalo_1", 0.84f, 0),
                new Acabado("Petalo_3", 0.84f, 0),
                new Acabado("Petalo_5", 0.82f, 0),
                new Acabado("Petalo_7", 0.82f, 0),
                new Acabado("Petalo_9", 0.80f, 0),
                new Acabado("Petalo_", 0.68f, 1),
                new Acabado("BandaCentro_2", 0.76f, 1),
                new Acabado("BandaCentro_", 0.56f, 3),
                new Acabado("HuecoCaliz", 0.12f, 3),
                new Acabado("TalloBase", 0.42f, 2),
            },
            // 04 Arco y mano (Cuerpo y noche)
            new[]
            {
                new Acabado("ViseraCosta", 0.72f, 1),
                new Acabado("MarcoRanuras", 0.12f, 3),
                new Acabado("PuenteBrazo", 0.52f, 0),
                new Acabado("ManoAbierta", 0.84f, 2),
            },
            // 05 Vela y coral (Paisaje cuerpo)
            new[]
            {
                new Acabado("FranjaSuperior", 0.86f, 3),
                new Acabado("FranjaMedia", 0.58f, 1),
                new Acabado("FranjaInferior", 0.30f, 0),
                new Acabado("Ranura", 0.10f, 0),
                new Acabado("VelaOscura", 0.48f, 2),
                new Acabado("VelaClara", 0.90f, 3),
                new Acabado("ContrafuerteVela", 0.68f, 1),
                new Acabado("BroteCoral", 0.22f, 2),
            },
            // 06 Gancho de rama (Staring at the woods y Muerte y mano)
            new[]
            {
                new Acabado("CintaOvalo", 0.60f, 1),
                new Acabado("GanchoCresta", 0.76f, 2),
                new Acabado("PanelPuerta", 0.70f, 3),
                new Acabado("MarcoPuerta", 0.24f, 0),
            },
        };

        // Paletas tomadas de los dibujos de origen para probar el color pintado en la captura.
        static readonly Color[][] Paletas =
        {
            new[] { new Color(0.24f, 0.38f, 0.62f), new Color(0.84f, 0.64f, 0.70f), new Color(0.95f, 0.82f, 0.28f), new Color(0.18f, 0.26f, 0.46f) },
            new[] { new Color(0.22f, 0.34f, 0.48f), new Color(0.56f, 0.82f, 0.80f), new Color(0.95f, 0.94f, 0.78f), new Color(0.20f, 0.24f, 0.30f) },
            new[] { new Color(0.96f, 0.82f, 0.16f), new Color(0.90f, 0.64f, 0.18f), new Color(0.16f, 0.52f, 0.28f), new Color(0.58f, 0.46f, 0.32f) },
            new[] { new Color(0.18f, 0.62f, 0.86f), new Color(0.86f, 0.58f, 0.20f), new Color(0.94f, 0.74f, 0.24f), new Color(0.16f, 0.20f, 0.42f) },
            new[] { new Color(0.66f, 0.36f, 0.24f), new Color(0.84f, 0.48f, 0.40f), new Color(0.28f, 0.54f, 0.84f), new Color(0.92f, 0.84f, 0.76f) },
            new[] { new Color(0.32f, 0.18f, 0.34f), new Color(0.54f, 0.34f, 0.62f), new Color(0.76f, 0.20f, 0.26f), new Color(0.86f, 0.78f, 0.54f) },
        };

        public static string RutaPrefab(int cual)
        {
            if (cual < 0 || cual >= Cantidad) throw new ArgumentOutOfRangeException(nameof(cual), "El índice de máscara debe estar entre 0 y 5.");
            return Carpeta + Nombres[cual] + ".prefab";
        }

        [MenuItem("Port-Semblant/Reconstruir máscaras")]
        public static GameObject[] Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            Shader shader = Shader.Find(ShaderGrisalla);
            if (!shader) throw new InvalidOperationException("Falta el shader " + ShaderGrisalla);

            var prefabs = new GameObject[Cantidad];
            for (int i = 0; i < Cantidad; i++)
            {
                string rutaFbx = Carpeta + Nombres[i] + ".fbx";
                ConfigurarImportador(rutaFbx);
                GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
                if (!modelo) throw new FileNotFoundException("Falta el FBX de la máscara.", rutaFbx);

                prefabs[i] = ConstruirPrefab(i, modelo, shader);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Port-Semblant] Seis prefabs de máscaras construidos.");
            return prefabs;
        }

        /// <summary>Coloca una de las seis máscaras (0 a 5) sobre el punto de apoyo de una cabeza.</summary>
        public static GameObject Poner(Transform cabeza, int cual)
        {
            if (!cabeza) throw new ArgumentNullException(nameof(cabeza));
            string ruta = RutaPrefab(cual);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!prefab)
            {
                Ejecutar();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            }
            if (!prefab) throw new FileNotFoundException("No se pudo cargar el prefab de máscara.", ruta);

            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instancia.transform.SetParent(cabeza, false);
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.identity;
            instancia.transform.localScale = Vector3.one;
            return instancia;
        }

        /// <summary>
        /// Genera Capturas/mascaras.png dentro de Unity sin modificar ninguna escena del proyecto:
        /// fila superior en grisalla de aguada, fila inferior en color pintado con la paleta de su dibujo.
        /// </summary>
        public static void Capturar()
        {
            Ejecutar();
            Directory.CreateDirectory("Capturas");

            // Escena vacía en memoria para no alterar Base, Muelle ni Mercado.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var estilo = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            if (!estilo) throw new InvalidOperationException("Falta Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            estilo.Aplicar();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            // Grisalla.shader usa la niebla lineal para mezclar papel lejano; sin ella cercania vale 0.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;

            var sol = new GameObject("Luz de estudio").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.55f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(30f, 215f, 0f);

            var camGo = new GameObject("Cámara estudio") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.94f, 0.92f, 0.88f);

            var soporte = new GameObject("Soporte");
            const int celdaAncho = 400, celdaAlto = 440;
            var lamina = new Texture2D(celdaAncho * Cantidad, celdaAlto * 2, TextureFormat.RGB24, false);
            var rt = new RenderTexture(celdaAncho, celdaAlto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var lectura = new Texture2D(celdaAncho, celdaAlto, TextureFormat.RGB24, false);

            cam.targetTexture = rt;
            // Primer dibujado de calentamiento para que URP y PasadaDeTinta inicialicen sus recursos.
            cam.Render();

            for (int i = 0; i < Cantidad; i++)
            {
                GameObject mascara = Poner(soporte.transform, i);
                Bounds b = Limites(mascara);
                Vector3 centro = b.center;
                float radio = Mathf.Max(b.extents.x, b.extents.y, b.extents.z);
                float dist = (radio * 1.48f) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

                // Vista tres cuartos frontal (+Z es el frente de la máscara; -X gira ligeramente hacia su lado derecho).
                Vector3 dir = new Vector3(-0.34f, 0.16f, 0.92f).normalized;
                cam.transform.position = centro + dir * dist;
                cam.transform.LookAt(centro);

                // Fila superior: grisalla pura (sin zonas de color activas).
                Shader.SetGlobalFloat("_PSZonas", 0f);
                // El primer dibujado con geometría inicializa mapas de sombra y globales de URP: se descarta.
                if (i == 0) cam.Render();
                TomarCelda(cam, rt, lectura, lamina, i * celdaAncho, celdaAlto);

                // Fila inferior: color pintado mediante ZonaDeColor ya seca con la paleta del dibujo de origen.
                var zonaGo = new GameObject("Zona_" + i);
                zonaGo.transform.position = centro + Vector3.forward * 0.15f;
                var zona = zonaGo.AddComponent<ZonaDeColor>();
                zona.Preparar(null, Array.Empty<Renderer>(), Paletas[i], 4.5f);
                zona.Fijar(zona.Total);

                TomarCelda(cam, rt, lectura, lamina, i * celdaAncho, 0);

                zona.Retirar();
                Object.DestroyImmediate(zonaGo);
                Object.DestroyImmediate(mascara);
            }

            // Líneas finas de separación entre la fila de grisalla, la de color y las seis columnas.
            Color separador = new(0.75f, 0.73f, 0.69f);
            for (int x = 0; x < lamina.width; x++)
            {
                lamina.SetPixel(x, celdaAlto, separador);
                lamina.SetPixel(x, celdaAlto - 1, separador);
            }
            for (int c = 1; c < Cantidad; c++)
                for (int y = 0; y < lamina.height; y++)
                    lamina.SetPixel(c * celdaAncho, y, separador);

            lamina.Apply();
            File.WriteAllBytes("Capturas/mascaras.png", lamina.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(lectura);
            Object.DestroyImmediate(lamina);
            Debug.Log("[Port-Semblant] Capturas/mascaras.png guardada.");
        }

        static void TomarCelda(Camera cam, RenderTexture rt, Texture2D lectura, Texture2D lamina, int xDestino, int yDestino)
        {
            cam.Render();
            RenderTexture.active = rt;
            lectura.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            lamina.SetPixels(xDestino, yDestino, rt.width, rt.height, lectura.GetPixels());
        }

        static void ConfigurarImportador(string rutaFbx)
        {
            if (AssetImporter.GetAtPath(rutaFbx) is not ModelImporter imp) return;
            bool cambio = false;
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                cambio = true;
            }
            if (imp.importNormals != ModelImporterNormals.Import)
            {
                imp.importNormals = ModelImporterNormals.Import;
                cambio = true;
            }
            if (imp.importAnimation)
            {
                imp.importAnimation = false;
                cambio = true;
            }
            if (cambio) imp.SaveAndReimport();
        }

        static GameObject ConstruirPrefab(int indice, GameObject modelo, Shader shader)
        {
            string nombre = Nombres[indice];
            var raiz = new GameObject(nombre);
            var materiales = new Dictionary<string, Material>();

            foreach (MeshFilter origen in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh malla = origen.sharedMesh;
                if (!malla) continue;

                var parte = new GameObject(origen.name);
                parte.transform.SetParent(raiz.transform, false);
                parte.transform.localPosition = origen.transform.localPosition;
                parte.transform.localRotation = origen.transform.localRotation;
                parte.transform.localScale = origen.transform.localScale;

                parte.AddComponent<MeshFilter>().sharedMesh = malla;
                var renderer = parte.AddComponent<MeshRenderer>();
                Acabado acabado = BuscarAcabado(indice, origen.name);
                string sufijo = acabado.Prefijo.TrimEnd('_');
                string clave = $"{nombre}_{sufijo}_{Mathf.RoundToInt(acabado.Valor * 100f):000}_{acabado.Pigmento}";
                if (!materiales.TryGetValue(clave, out Material mat))
                {
                    mat = MaterialGrisalla($"{nombre}_{sufijo}", shader, acabado.Valor, acabado.Pigmento);
                    materiales[clave] = mat;
                }
                renderer.sharedMaterial = mat;
            }

            string rutaPrefab = RutaPrefab(indice);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, rutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Acabado BuscarAcabado(int indice, string nombreParte)
        {
            foreach (Acabado a in Acabados[indice])
                if (nombreParte.StartsWith(a.Prefijo, StringComparison.OrdinalIgnoreCase))
                    return a;
            return new Acabado("Base", 0.62f, 0);
        }

        static Material MaterialGrisalla(string nombre, Shader shader, float valor, int pigmento)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, ruta); }
            m.shader = shader;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Bounds Limites(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
