using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Configura los diecisiete FBX del Mundo 4 (Ciudad Alta), crea sus materiales en
    /// <c>PortSemblant/Grisalla</c> (sin color de piel), genera un prefab por habitante y ofrece
    /// <see cref="MontarMundo4"/> para sustituir las cápsulas provisionales por <c>idPersona</c>
    /// conservando <see cref="HabitanteEnEscena"/>, <see cref="PuntoDeElemento"/>, colisionadores
    /// y <see cref="SignoEncuadrable"/>.
    /// </summary>
    public static class ConstruirPersonajesMundo4
    {
        public const string Carpeta = "Assets/PortSemblant/Personajes/Mundo4/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const int LimiteTriangulos = 5000;
        const string PrefijoMontado = "PersonajeM4 · ";

        struct DefinicionHabitante
        {
            public RolMundo4 Rol;
            public string Nombre;
            public float Semilla;
            // (valor, pigmento) para: PrendaPrincipal, PrendaSecundaria, Cuerpo, Oscuro, Tinta, Objeto.
            public (float valor, int pigmento)[] Materiales;
        }

        // Valores y pigmentos sincronizados 1:1 con Tools/blender/personajes/mundo4/lamina.py.
        // Cuerpo (ranura 2) usa valores medios variados en grisalla (0,38 a 0,66) y pigmento pleno
        // de la paleta distinto de la ropa contigua (nunca blanco papel).
        static readonly DefinicionHabitante[] Elenco =
        {
            new()
            {
                Rol = RolMundo4.QuienCuidaBiblioteca, Nombre = "QuienCuidaBiblioteca", Semilla = 1.3f,
                Materiales = new[] { (0.44f, 0), (0.66f, 3), (0.54f, 1), (0.18f, 2), (0.04f, 2), (0.76f, 2) },
            },
            new()
            {
                Rol = RolMundo4.QuienCantaPlaza, Nombre = "QuienCantaPlaza", Semilla = 2.7f,
                Materiales = new[] { (0.64f, 0), (0.44f, 3), (0.38f, 2), (0.16f, 1), (0.04f, 1), (0.78f, 1) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoPortSemblant, Nombre = "RespaldoPortSemblant", Semilla = 4.1f,
                Materiales = new[] { (0.42f, 2), (0.74f, 3), (0.62f, 0), (0.18f, 2), (0.04f, 2), (0.80f, 1) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoLaOtraOrilla, Nombre = "RespaldoLaOtraOrilla", Semilla = 5.9f,
                Materiales = new[] { (0.58f, 1), (0.46f, 2), (0.46f, 0), (0.18f, 2), (0.04f, 2), (0.82f, 3) },
            },
            new()
            {
                Rol = RolMundo4.QuienMantieneGrua, Nombre = "QuienMantieneGrua", Semilla = 7.4f,
                Materiales = new[] { (0.42f, 1), (0.72f, 3), (0.40f, 0), (0.16f, 1), (0.04f, 1), (0.82f, 2) },
            },
            new()
            {
                Rol = RolMundo4.TrabajadorGruaA, Nombre = "TrabajadorGruaA", Semilla = 9.2f,
                Materiales = new[] { (0.56f, 0), (0.44f, 3), (0.52f, 1), (0.18f, 1), (0.04f, 1), (0.84f, 2) },
            },
            new()
            {
                Rol = RolMundo4.TrabajadorGruaB, Nombre = "TrabajadorGruaB", Semilla = 11.6f,
                Materiales = new[] { (0.64f, 2), (0.42f, 1), (0.48f, 0), (0.18f, 1), (0.04f, 1), (0.78f, 3) },
            },
            new()
            {
                Rol = RolMundo4.QuienUsaBanco, Nombre = "QuienUsaBanco", Semilla = 13.5f,
                Materiales = new[] { (0.58f, 0), (0.46f, 2), (0.56f, 1), (0.20f, 2), (0.04f, 2), (0.78f, 3) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoPlacaBanco, Nombre = "RespaldoPlacaBanco", Semilla = 15.1f,
                Materiales = new[] { (0.44f, 2), (0.72f, 3), (0.44f, 0), (0.18f, 2), (0.04f, 2), (0.82f, 1) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoNombreBanco, Nombre = "RespaldoNombreBanco", Semilla = 16.8f,
                Materiales = new[] { (0.66f, 1), (0.44f, 3), (0.40f, 2), (0.18f, 0), (0.04f, 2), (0.78f, 0) },
            },
            new()
            {
                Rol = RolMundo4.QuienAnotaCaja, Nombre = "QuienAnotaCaja", Semilla = 18.4f,
                Materiales = new[] { (0.54f, 1), (0.72f, 3), (0.50f, 2), (0.18f, 0), (0.04f, 1), (0.82f, 0) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoSelloAduana, Nombre = "RespaldoSelloAduana", Semilla = 20.2f,
                Materiales = new[] { (0.46f, 0), (0.40f, 3), (0.60f, 1), (0.18f, 0), (0.04f, 0), (0.82f, 2) },
            },
            new()
            {
                Rol = RolMundo4.RespaldoSelloCarga, Nombre = "RespaldoSelloCarga", Semilla = 22.7f,
                Materiales = new[] { (0.64f, 2), (0.42f, 1), (0.38f, 0), (0.16f, 0), (0.04f, 0), (0.78f, 3) },
            },
            new()
            {
                Rol = RolMundo4.AmbienteMandaA, Nombre = "AmbienteMandaA", Semilla = 24.3f,
                Materiales = new[] { (0.56f, 1), (0.42f, 0), (0.52f, 2), (0.18f, 1), (0.04f, 2), (0.84f, 3) },
            },
            new()
            {
                Rol = RolMundo4.AmbienteMandaB, Nombre = "AmbienteMandaB", Semilla = 26.1f,
                Materiales = new[] { (0.48f, 2), (0.40f, 0), (0.66f, 1), (0.18f, 2), (0.04f, 2), (0.80f, 3) },
            },
            new()
            {
                Rol = RolMundo4.AmbienteLectorBib, Nombre = "AmbienteLectorBib", Semilla = 28.5f,
                Materiales = new[] { (0.64f, 1), (0.44f, 3), (0.42f, 2), (0.18f, 0), (0.04f, 2), (0.80f, 0) },
            },
            new()
            {
                Rol = RolMundo4.AmbienteVecinoQuiosco, Nombre = "AmbienteVecinoQuiosco", Semilla = 30.9f,
                Materiales = new[] { (0.52f, 2), (0.44f, 0), (0.62f, 1), (0.18f, 1), (0.04f, 2), (0.82f, 3) },
            },
        };

        static readonly string[] SufijosMaterial = { "Prenda", "Secundaria", "Cuerpo", "Oscuro", "Tinta", "Objeto" };

        public static string RutaPrefab(RolMundo4 rol) => Carpeta + DatosRolMundo4.NombreArchivo(rol) + ".prefab";

        [MenuItem("Port-Semblant/Reconstruir personajes del Mundo 4")]
        public static Dictionary<RolMundo4, GameObject> Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            var prefabs = new Dictionary<RolMundo4, GameObject>(Elenco.Length);
            foreach (DefinicionHabitante def in Elenco)
                prefabs[def.Rol] = ConstruirPrefab(def);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Diecisiete prefabs de habitantes del Mundo 4 construidos.");
            return prefabs;
        }

        /// <summary>
        /// Sustituye los volúmenes provisionales de los habitantes del Mundo 4 en todas las escenas abiertas,
        /// emparejando por <c>idPersona</c> y respetando puntos, colisionadores y encuadres existentes.
        /// No guarda ninguna escena.
        /// </summary>
        [MenuItem("Port-Semblant/Montar personajes del Mundo 4 en escenas abiertas")]
        public static List<ComportamientoMundo4> MontarMundo4()
        {
            var montados = new List<ComportamientoMundo4>();
            var prefabs = CargarOCrearPrefabs();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;

                foreach (GameObject raiz in escena.GetRootGameObjects())
                {
                    foreach (HabitanteEnEscena hab in raiz.GetComponentsInChildren<HabitanteEnEscena>(true))
                    {
                        if (!DatosRolMundo4.IntentarDesdeIdPersona(hab.IdPersona, out RolMundo4 rol))
                            continue;
                        if (!prefabs.TryGetValue(rol, out GameObject prefab) || !prefab)
                            continue;

                        ComportamientoMundo4 comp = MontarEnHabitante(hab, rol, prefab, escena);
                        if (comp) montados.Add(comp);
                    }
                }
            }

            Debug.Log($"[Port-Semblant] Montados {montados.Count} habitantes del Mundo 4 en escenas abiertas.");
            return montados;
        }

        public static ComportamientoMundo4 MontarEnHabitante(HabitanteEnEscena hab, RolMundo4 rol, GameObject prefab, Scene escena)
        {
            if (!hab || !prefab) return null;

            // Elimina montajes anteriores (incluidos los instanciados por MontarPersonajes.CrearHabitante) para no montar dos cuerpos.
            for (int i = hab.transform.childCount - 1; i >= 0; i--)
            {
                Transform hijo = hab.transform.GetChild(i);
                if (hijo.name.StartsWith(PrefijoMontado, StringComparison.Ordinal)
                    || hijo.GetComponent<IComportamientoHabitante>() != null)
                    Object.DestroyImmediate(hijo.gameObject);
            }

            // Oculta únicamente las primitivas provisionales; conserva PuntoDeElemento, Collider y SignoEncuadrable.
            OcultarProvisionales(hab.transform);

            GameObject go = Instanciar(prefab, escena);
            go.name = PrefijoMontado + DatosRolMundo4.NombreArchivo(rol);
            go.transform.SetParent(hab.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = EscalaInversa(hab.transform.localScale);

            var comp = go.GetComponent<ComportamientoMundo4>() ?? go.AddComponent<ComportamientoMundo4>();
            DefinicionHabitante def = BuscarDefinicion(rol);
            comp.Configurar(rol, def.Semilla);
            hab.RefrescarComportamiento();
            return comp;
        }

        static Dictionary<RolMundo4, GameObject> CargarOCrearPrefabs()
        {
            var mapa = new Dictionary<RolMundo4, GameObject>(Elenco.Length);
            bool faltaAlguno = false;
            foreach (DefinicionHabitante def in Elenco)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(def.Rol));
                if (!p) faltaAlguno = true;
                else mapa[def.Rol] = p;
            }
            return faltaAlguno ? Ejecutar() : mapa;
        }

        static GameObject ConstruirPrefab(DefinicionHabitante def)
        {
            string rutaFbx = Carpeta + def.Nombre + ".fbx";
            var importador = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!importador)
                throw new InvalidOperationException("Falta el modelo FBX del Mundo 4: " + rutaFbx);

            bool reimportar = false;
            if (!importador.isReadable) { importador.isReadable = true; reimportar = true; }
            if (importador.importAnimation) { importador.importAnimation = false; reimportar = true; }
            if (importador.animationType != ModelImporterAnimationType.Generic)
            {
                importador.animationType = ModelImporterAnimationType.Generic;
                reimportar = true;
            }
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

            foreach (Animator anim in instancia.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(anim);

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

            Transform cabeza = BuscarTransform(instancia.transform, "Cabeza");
            Transform apoyo = cabeza ? cabeza.Find("ApoyoMascara") : null;
            if (!cabeza || !apoyo)
            {
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} debe tener hueso Cabeza con hijo ApoyoMascara.");
            }
            if (totalHuesos < 20)
            {
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} importó solo {totalHuesos} huesos (se esperaban al menos 20).");
            }
            if (triangulos <= 0 || triangulos > LimiteTriangulos)
            {
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} tiene {triangulos} triángulos (límite {LimiteTriangulos}).");
            }

            var comp = instancia.AddComponent<ComportamientoMundo4>();
            comp.Configurar(def.Rol, def.Semilla);

            string rutaOut = RutaPrefab(def.Rol);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instancia, rutaOut);
            Object.DestroyImmediate(instancia);
            Debug.Log($"[Port-Semblant] Prefab {rutaOut} listo ({triangulos} triángulos, {totalHuesos} huesos).");
            return prefab;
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
            // Alfa 0: todo cuerpo se tiñe solo por la paleta de la zona (nunca color de piel).
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void OcultarProvisionales(Transform raizHabitante)
        {
            for (int i = 0; i < raizHabitante.childCount; i++)
            {
                Transform h = raizHabitante.GetChild(i);
                if (h.name == "Cuerpo" || h.name == "Cabeza")
                    h.gameObject.SetActive(false);
            }
        }

        static GameObject Instanciar(GameObject prefab, Scene escena)
        {
            if (Application.isPlaying)
            {
                GameObject go = Object.Instantiate(prefab);
                if (escena.IsValid()) SceneManager.MoveGameObjectToScene(go, escena);
                return go;
            }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
        }

        static Vector3 EscalaInversa(Vector3 escala)
        {
            float ix = Mathf.Abs(escala.x) > 0.001f ? 1f / escala.x : 1f;
            float iy = Mathf.Abs(escala.y) > 0.001f ? 1f / escala.y : 1f;
            float iz = Mathf.Abs(escala.z) > 0.001f ? 1f / escala.z : 1f;
            return new Vector3(ix, iy, iz);
        }

        static Transform BuscarTransform(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static DefinicionHabitante BuscarDefinicion(RolMundo4 rol)
        {
            foreach (DefinicionHabitante d in Elenco)
                if (d.Rol == rol) return d;
            return Elenco[0];
        }
    }
}
