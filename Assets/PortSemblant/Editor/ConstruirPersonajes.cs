using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Configura los FBX de personajes, genera sus materiales en PortSemblant/Grisalla,
    /// crea un prefab por personaje, construye la escena Escenas/Elenco.unity (fuera de compilación)
    /// y ofrece MontarPersonajes para sustituir a la gente provisional en escenas abiertas sin guardarlas.
    /// </summary>
    public static class ConstruirPersonajes
    {
        public const string Carpeta = "Assets/PortSemblant/Personajes/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const string RutaElenco = ConstruirEscenas.Carpeta + "Elenco.unity";
        public const int LimiteTriangulos = 5000;

        struct DefinicionPersonaje
        {
            public RolPersonaje Rol;
            public string Nombre;
            public float Semilla;
            // Posición en espacio raíz de la frente, ligeramente delante del rostro, para el ancla ApoyoMascara.
            public Vector3 PosicionMascara;
            // (valor, pigmento) para las seis ranuras: Prenda, Secundaria, Cuerpo, Oscuro, Tinta, Objeto.
            // Ningún *_Cuerpo usa el pigmento 3 (papel); los valores medios se reparten entre los seis.
            public (float valor, int pigmento)[] Materiales;
        }

        static readonly DefinicionPersonaje[] Elenco =
        {
            new()
            {
                Rol = RolPersonaje.SecaPescado, Nombre = "QuienSeca", Semilla = 1.7f,
                PosicionMascara = new Vector3(0f, 1.945f, 0.170f),
                Materiales = new[] { (0.48f, 2), (0.72f, 3), (0.44f, 0), (0.16f, 2), (0.04f, 3), (0.62f, 1) },
            },
            new()
            {
                Rol = RolPersonaje.TraeVivo, Nombre = "QuienTraeVivo", Semilla = 4.3f,
                PosicionMascara = new Vector3(0f, 1.495f, 0.170f),
                Materiales = new[] { (0.46f, 0), (0.34f, 2), (0.36f, 1), (0.14f, 0), (0.04f, 3), (0.68f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.FriePescado, Nombre = "QuienFrie", Semilla = 7.9f,
                PosicionMascara = new Vector3(0f, 1.670f, 0.180f),
                Materiales = new[] { (0.58f, 1), (0.34f, 0), (0.52f, 2), (0.14f, 0), (0.04f, 3), (0.72f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.VendeHielo, Nombre = "QuienVendeHielo", Semilla = 11.1f,
                PosicionMascara = new Vector3(0f, 1.818f, 0.180f),
                Materiales = new[] { (0.38f, 0), (0.68f, 3), (0.62f, 1), (0.16f, 0), (0.04f, 3), (0.90f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.TranseunteParaguas, Nombre = "TranseunteParaguas", Semilla = 15.6f,
                PosicionMascara = new Vector3(0f, 1.770f, 0.170f),
                Materiales = new[] { (0.26f, 0), (0.64f, 3), (0.48f, 2), (0.14f, 0), (0.04f, 3), (0.32f, 1) },
            },
            new()
            {
                Rol = RolPersonaje.TranseunteMochila, Nombre = "TranseunteMochila", Semilla = 19.4f,
                PosicionMascara = new Vector3(0f, 1.408f, 0.158f),
                Materiales = new[] { (0.50f, 2), (0.70f, 3), (0.40f, 0), (0.14f, 2), (0.04f, 3), (0.58f, 1) },
            },
        };

        static readonly string[] SufijosMaterial = { "Prenda", "Secundaria", "Cuerpo", "Oscuro", "Tinta", "Objeto" };

        public static string RutaPrefab(RolPersonaje rol) => Carpeta + DatosRolPersonaje.NombreArchivo(rol) + ".prefab";

        [MenuItem("Port-Semblant/Reconstruir personajes y elenco")]
        public static void Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            var prefabs = new Dictionary<RolPersonaje, GameObject>();
            foreach (DefinicionPersonaje def in Elenco)
                prefabs[def.Rol] = ConstruirPrefab(def);

            // Asegura también que la figura esté actualizada antes de montar el elenco.
            GameObject prefabFigura = ConstruirFigura.Ejecutar();
            ConstruirEscenaElenco(prefabs, prefabFigura);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Personajes, prefabs y escena Elenco reconstruidos.");
        }

        /// <summary>
        /// Sustituye a la gente provisional sobre las escenas abiertas sin guardar ninguna escena.
        /// </summary>
        [MenuItem("Port-Semblant/Montar personajes en escenas abiertas")]
        public static List<ComportamientoPersonaje> MontarPersonajes()
        {
            MontadorDePersonajes.Catalogo cat = CargarCatalogo();
            return MontadorDePersonajes.MontarEnEscenasAbiertas(cat, (prefab, escena) =>
            {
                if (Application.isPlaying)
                {
                    GameObject go = UnityEngine.Object.Instantiate(prefab);
                    if (escena.IsValid()) SceneManager.MoveGameObjectToScene(go, escena);
                    return go;
                }
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            });
        }

        public static MontadorDePersonajes.Catalogo CargarCatalogo() => new()
        {
            SecaPescado = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.SecaPescado)),
            TraeVivo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TraeVivo)),
            FriePescado = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.FriePescado)),
            VendeHielo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.VendeHielo)),
            TranseunteParaguas = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TranseunteParaguas)),
            TranseunteMochila = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TranseunteMochila)),
        };

        static GameObject ConstruirPrefab(DefinicionPersonaje def)
        {
            string rutaFbx = Carpeta + def.Nombre + ".fbx";
            var importador = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!importador)
                throw new InvalidOperationException("Falta el modelo FBX: " + rutaFbx);

            bool reimportar = false;
            if (!importador.isReadable) { importador.isReadable = true; reimportar = true; }
            if (importador.importAnimation) { importador.importAnimation = false; reimportar = true; }
            if (importador.animationType != ModelImporterAnimationType.Generic)
            {
                importador.animationType = ModelImporterAnimationType.Generic;
                reimportar = true;
            }
            // Conserva las seis sub-mallas de material exportadas por Blender para mapear _Valor y _Pigmento por parte.
            if (importador.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                importador.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                reimportar = true;
            }
            if (reimportar) importador.SaveAndReimport();

            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
            if (!modelo) throw new InvalidOperationException("No se pudo cargar el FBX: " + rutaFbx);

            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(instancia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instancia.name = def.Nombre;

            // Quita cualquier Animator automático para que ComportamientoPersonaje mande sobre los huesos.
            foreach (Animator anim in instancia.GetComponentsInChildren<Animator>(true))
                UnityEngine.Object.DestroyImmediate(anim);

            Material[] mats = new Material[6];
            for (int i = 0; i < 6; i++)
                mats[i] = MaterialGrisalla($"{def.Nombre}_{SufijosMaterial[i]}", def.Materiales[i].valor, def.Materiales[i].pigmento);

            int triangulos = 0;
            int totalHuesos = 0;
            foreach (SkinnedMeshRenderer smr in instancia.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = MapearMateriales(smr.sharedMaterials, mats);
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
                totalHuesos += smr.bones != null ? smr.bones.Length : 0;
                if (smr.sharedMesh) triangulos += smr.sharedMesh.triangles.Length / 3;
            }
            foreach (MeshRenderer mr in instancia.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterials = MapearMateriales(mr.sharedMaterials, mats);
                var mf = mr.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) triangulos += mf.sharedMesh.triangles.Length / 3;
            }

            if (totalHuesos < 19)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} importó solo {totalHuesos} huesos (se esperaban >= 19).");
            }

            if (triangulos <= 0 || triangulos > LimiteTriangulos)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} tiene {triangulos} triángulos (límite {LimiteTriangulos}).");
            }

            var comp = instancia.AddComponent<ComportamientoPersonaje>();
            comp.Configurar(def.Rol, def.Semilla);

            // Ancla vacía de máscara sobre la frente, hija del hueso Cabeza, mirando hacia +Z del personaje.
            Transform huesoCabeza = BuscarHijo(instancia.transform, "Cabeza");
            if (!huesoCabeza)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} no tiene hueso Cabeza para ApoyoMascara.");
            }
            var apoyoMascara = new GameObject("ApoyoMascara").transform;
            apoyoMascara.SetParent(huesoCabeza, false);
            apoyoMascara.SetPositionAndRotation(def.PosicionMascara, instancia.transform.rotation);

            string rutaOut = Carpeta + def.Nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instancia, rutaOut);
            UnityEngine.Object.DestroyImmediate(instancia);
            Debug.Log($"[Port-Semblant] Prefab {rutaOut} listo ({triangulos} triángulos, {totalHuesos} huesos).");
            return prefab;
        }

        static Transform BuscarHijo(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static Material[] MapearMateriales(Material[] originales, Material[] paleta)
        {
            if (originales == null || originales.Length == 0) return paleta;
            var salida = new Material[originales.Length];
            for (int i = 0; i < originales.Length; i++)
            {
                string n = originales[i] ? originales[i].name : "";
                if (n.Contains("PrendaPrincipal")) salida[i] = paleta[0];
                else if (n.Contains("PrendaSecundaria")) salida[i] = paleta[1];
                else if (n.Contains("Cuerpo")) salida[i] = paleta[2];
                else if (n.Contains("Oscuro")) salida[i] = paleta[3];
                else if (n.Contains("Tinta")) salida[i] = paleta[4];
                else if (n.Contains("Objeto")) salida[i] = paleta[5];
                else salida[i] = paleta[Mathf.Clamp(i, 0, paleta.Length - 1)];
            }
            return salida;
        }

        static Material MaterialGrisalla(string nombre, float valor, int pigmento)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find("PortSemblant/Grisalla");
            if (!s) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = s;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            // Alfa 0: nunca ignora la paleta de la zona (no hay color de piel).
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Escena propia de taller (fuera de EditorBuildSettings) con los seis personajes y la figura,
        /// luz de amanecer, grisalla de aguada y dos zonas de color listas para revisar ambos estados.
        /// </summary>
        static void ConstruirEscenaElenco(Dictionary<RolPersonaje, GameObject> prefabs, GameObject prefabFigura)
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = new GameObject("Luz del amanecer").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.5f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(20f, 38f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;
            Material cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
            if (cielo) RenderSettings.skybox = cielo;

            var estilo = new GameObject("Grisalla").AddComponent<Grisalla>();
            estilo.Variantes = new[]
            {
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset"),
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset"),
            };

            Material papel = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            Material claro = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_2_Claro.mat");

            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suelo.name = "Suelo del elenco";
            suelo.transform.position = new Vector3(0f, -0.5f, 0f);
            suelo.transform.localScale = new Vector3(40f, 1f, 30f);
            if (papel) suelo.GetComponent<Renderer>().sharedMaterial = papel;

            GameObject muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "Fondo de papel";
            muro.transform.position = new Vector3(0f, 3.5f, 4.2f);
            muro.transform.localScale = new Vector3(28f, 8f, 0.4f);
            if (claro) muro.GetComponent<Renderer>().sharedMaterial = claro;

            // Los seis personajes en fila, con aire suficiente para que ningún utensilio cruce al vecino.
            Transform fila = new GameObject("Elenco").transform;
            float paso = 2.30f;
            float x0 = -paso * 3f;
            for (int i = 0; i < Elenco.Length; i++)
            {
                DefinicionPersonaje def = Elenco[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[def.Rol], escena);
                go.transform.SetParent(fila, false);
                go.transform.SetPositionAndRotation(new Vector3(x0 + i * paso, 0f, 0f), Quaternion.Euler(0f, 162f, 0f));
            }

            // La figura junto al elenco para comparar estatura, presencia y ligereza.
            if (prefabFigura)
            {
                var fig = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
                fig.transform.SetParent(fila, false);
                fig.transform.SetPositionAndRotation(new Vector3(x0 + Elenco.Length * paso, 0f, 0f), Quaternion.Euler(0f, 166f, 0f));
                var mov = fig.GetComponent<MovimientoFigura>();
                if (mov) mov.enabled = false;
            }

            // Dos zonas de color (mismas paletas del puesto del mercado) para revisar la acuarela en Elenco.
            CrearZona("Zona · Paleta quien seca", new Vector3(-1f, 1.2f, 0f), 14f,
                new Color(0.87f, 0.25f, 0.17f), new Color(0.95f, 0.68f, 0.20f), new Color(0.05f, 0.50f, 0.54f), new Color(0.90f, 0.72f, 0.50f));
            CrearZona("Zona · Paleta quien pesca", new Vector3(1f, 1.2f, 0f), 14f,
                new Color(0.12f, 0.31f, 0.70f), new Color(0.20f, 0.62f, 0.52f), new Color(0.94f, 0.50f, 0.14f), new Color(0.50f, 0.68f, 0.80f));

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.55f, -12.6f);
            camGo.transform.LookAt(new Vector3(0f, 1.05f, 0f));

            if (!EditorSceneManager.SaveScene(escena, RutaElenco))
                throw new IOException("No se pudo guardar " + RutaElenco);
        }

        static ZonaDeColor CrearZona(string nombre, Vector3 pos, float alcance, params Color[] paleta)
        {
            var go = new GameObject(nombre);
            go.transform.position = pos;
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(null, Array.Empty<Renderer>(), paleta, alcance);
            return z;
        }
    }
}
