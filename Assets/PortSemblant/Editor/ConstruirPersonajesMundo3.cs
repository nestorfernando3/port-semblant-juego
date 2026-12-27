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
    /// Importa los nueve FBX del Mundo 3 (El Pasaje), genera sus materiales en
    /// <c>PortSemblant/Grisalla</c>, construye un prefab por habitante con <see cref="ComportamientoMundo3"/>
    /// y ofrece <see cref="MontarMundo3"/> para sustituir los habitantes provisionales por su <c>idPersona</c>
    /// conservando intactos <see cref="PuntoDeElemento"/>, colisiones y encuadres.
    /// </summary>
    public static class ConstruirPersonajesMundo3
    {
        public const string Carpeta = "Assets/PortSemblant/Personajes/Mundo3/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const int LimiteTriangulos = 5000;
        const string PrefijoMontado = "PersonajeM3 · ";

        struct DefinicionHabitante
        {
            public RolMundo3 Rol;
            public string Nombre;
            public float Semilla;
            // (valor, pigmento) para: PrendaPrincipal, PrendaSecundaria, Cuerpo, Oscuro, Tinta, Objeto.
            public (float valor, int pigmento)[] Materiales;
        }

        static readonly DefinicionHabitante[] Elenco =
        {
            new()
            {
                Rol = RolMundo3.LaVendedora, Nombre = "LaVendedora", Semilla = 3.1f,
                Materiales = new[] { (0.48f, 0), (0.74f, 2), (0.44f, 1), (0.15f, 0), (0.04f, 3), (0.66f, 3) },
            },
            new()
            {
                Rol = RolMundo3.TallerTelon, Nombre = "TallerTelon", Semilla = 6.4f,
                Materiales = new[] { (0.42f, 0), (0.72f, 3), (0.54f, 1), (0.16f, 0), (0.04f, 3), (0.76f, 1) },
            },
            new()
            {
                Rol = RolMundo3.QuienFotografia, Nombre = "QuienFotografia", Semilla = 9.7f,
                Materiales = new[] { (0.38f, 2), (0.72f, 3), (0.46f, 0), (0.14f, 0), (0.04f, 3), (0.76f, 1) },
            },
            new()
            {
                Rol = RolMundo3.QuienLimpiaCristal, Nombre = "QuienLimpiaCristal", Semilla = 13.2f,
                Materiales = new[] { (0.44f, 0), (0.72f, 3), (0.58f, 1), (0.15f, 0), (0.04f, 3), (0.52f, 2) },
            },
            new()
            {
                Rol = RolMundo3.QuienLavaTazas, Nombre = "QuienLavaTazas", Semilla = 16.5f,
                Materiales = new[] { (0.46f, 0), (0.66f, 2), (0.50f, 1), (0.15f, 0), (0.04f, 3), (0.76f, 3) },
            },
            new()
            {
                Rol = RolMundo3.QuienPusoNombre, Nombre = "QuienPusoNombre", Semilla = 19.8f,
                Materiales = new[] { (0.38f, 1), (0.72f, 3), (0.45f, 0), (0.15f, 1), (0.04f, 3), (0.74f, 2) },
            },
            new()
            {
                Rol = RolMundo3.QuienCoseToldo, Nombre = "QuienCoseToldo", Semilla = 22.9f,
                Materiales = new[] { (0.52f, 0), (0.74f, 3), (0.42f, 1), (0.15f, 1), (0.04f, 3), (0.72f, 2) },
            },
            new()
            {
                Rol = RolMundo3.QuienEncuadraPasaje, Nombre = "QuienEncuadraPasaje", Semilla = 26.3f,
                Materiales = new[] { (0.56f, 1), (0.74f, 3), (0.48f, 2), (0.15f, 0), (0.04f, 3), (0.46f, 0) },
            },
            new()
            {
                Rol = RolMundo3.QuienMiraPasaje, Nombre = "QuienMiraPasaje", Semilla = 29.6f,
                Materiales = new[] { (0.42f, 1), (0.72f, 2), (0.50f, 0), (0.15f, 1), (0.04f, 3), (0.66f, 3) },
            },
        };

        static readonly string[] SufijosMaterial = { "Prenda", "Secundaria", "Cuerpo", "Oscuro", "Tinta", "Objeto" };

        public static string RutaPrefab(RolMundo3 rol) => Carpeta + DatosRolMundo3.NombreArchivo(rol) + ".prefab";

        [MenuItem("Port-Semblant/Reconstruir personajes del Mundo 3")]
        public static void Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            foreach (DefinicionHabitante def in Elenco)
                ConstruirPrefab(def);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Los 9 prefabs de habitantes del Mundo 3 están construidos.");
        }

        public static Dictionary<RolMundo3, GameObject> CargarCatalogo()
        {
            var cat = new Dictionary<RolMundo3, GameObject>();
            bool faltaAlguno = false;
            foreach (DefinicionHabitante def in Elenco)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(def.Rol));
                if (!p) faltaAlguno = true;
                cat[def.Rol] = p;
            }
            if (faltaAlguno)
            {
                Ejecutar();
                foreach (DefinicionHabitante def in Elenco)
                    cat[def.Rol] = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(def.Rol));
            }
            return cat;
        }

        /// <summary>
        /// Sustituye los habitantes provisionales de las escenas abiertas que coincidan por <c>idPersona</c>
        /// con los nueve roles del Mundo 3. Conserva el objeto <see cref="HabitanteEnEscena"/> padre, su
        /// <see cref="PuntoDeElemento"/>, colisiones y encuadres sin cambiar ningún <c>idPersona</c>.
        /// </summary>
        [MenuItem("Port-Semblant/Montar personajes del Mundo 3 en escenas abiertas")]
        public static List<ComportamientoMundo3> MontarMundo3()
        {
            Dictionary<RolMundo3, GameObject> catalogo = CargarCatalogo();
            var montados = new List<ComportamientoMundo3>();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;

                foreach (GameObject root in escena.GetRootGameObjects())
                {
                    foreach (HabitanteEnEscena hab in root.GetComponentsInChildren<HabitanteEnEscena>(true))
                    {
                        ComportamientoMundo3 comp = MontarEnHabitante(hab, catalogo, escena);
                        if (comp) montados.Add(comp);
                    }
                }
            }

            Debug.Log($"[Port-Semblant] Montados {montados.Count} habitantes del Mundo 3.");
            return montados;
        }

        public static ComportamientoMundo3 MontarEnHabitante(
            HabitanteEnEscena habitante,
            Dictionary<RolMundo3, GameObject> catalogo,
            Scene escenaDestino)
        {
            if (!habitante || !DatosRolMundo3.TryDesdeIdPersona(habitante.IdPersona, out RolMundo3 rol))
                return null;
            if (catalogo == null || !catalogo.TryGetValue(rol, out GameObject prefab) || !prefab)
                return null;

            Transform raiz = habitante.transform;

            // Conserva los límites exactos de encuadre del volumen provisional antes de ocultarlo.
            if (!raiz.GetComponent<VolumenDeEncuadre>())
            {
                var vol = raiz.gameObject.AddComponent<VolumenDeEncuadre>();
                vol.Preparar(new Vector3(0.68f, 2.16f, 0.64f), new Vector3(0f, 1.08f, 0f));
            }

            // Limpia montajes previos (incluidos los instanciados por MontarPersonajes.CrearHabitante) para no montar dos cuerpos.
            for (int i = raiz.childCount - 1; i >= 0; i--)
            {
                Transform hijo = raiz.GetChild(i);
                if (hijo.name.StartsWith(PrefijoMontado, StringComparison.Ordinal)
                    || hijo.GetComponent<IComportamientoHabitante>() != null)
                    Object.DestroyImmediate(hijo.gameObject);
            }

            // Oculta la geometría provisional (y el visor temporal de «quien-encuadra-pasaje», ya modelado en su FBX).
            OcultarHijoProvisional(raiz, "Cuerpo");
            OcultarHijoProvisional(raiz, "Cabeza");
            if (rol == RolMundo3.QuienEncuadraPasaje)
                OcultarHijoProvisional(raiz, "GestoVisorEncuadre");

            GameObject inst = Application.isPlaying
                ? Object.Instantiate(prefab)
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab, escenaDestino);
            if (Application.isPlaying && escenaDestino.IsValid())
                SceneManager.MoveGameObjectToScene(inst, escenaDestino);

            inst.name = PrefijoMontado + DatosRolMundo3.NombreArchivo(rol);
            inst.transform.SetParent(raiz, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            // Compensa escalaY aplicada por AplicarPosturaHabitante para conservar las estaturas esculpidas.
            Vector3 s = raiz.localScale;
            inst.transform.localScale = new Vector3(
                Mathf.Abs(s.x) > 0.001f ? 1f / s.x : 1f,
                Mathf.Abs(s.y) > 0.001f ? 1f / s.y : 1f,
                Mathf.Abs(s.z) > 0.001f ? 1f / s.z : 1f);

            var comp = inst.GetComponent<ComportamientoMundo3>() ?? inst.AddComponent<ComportamientoMundo3>();
            comp.Configurar(rol, SemillaDe(rol));
            habitante.RefrescarComportamiento();
            return comp;
        }

        static GameObject ConstruirPrefab(DefinicionHabitante def)
        {
            string rutaFbx = Carpeta + def.Nombre + ".fbx";
            var importador = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!importador)
                throw new InvalidOperationException("Falta el modelo FBX del Mundo 3: " + rutaFbx);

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

            var mats = new Material[6];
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
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} importó solo {totalHuesos} huesos (se esperaban >= 19).");
            }
            if (triangulos <= 0 || triangulos > LimiteTriangulos)
            {
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} tiene {triangulos} triángulos (límite {LimiteTriangulos}).");
            }

            Transform cabeza = BuscarTransform(instancia.transform, "Cabeza");
            Transform apoyo = cabeza ? BuscarTransform(cabeza, "ApoyoMascara") : null;
            if (!cabeza || !apoyo)
            {
                Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} no contiene el hueso Cabeza con hijo ApoyoMascara.");
            }

            var comp = instancia.AddComponent<ComportamientoMundo3>();
            comp.Configurar(def.Rol, def.Semilla);

            string rutaOut = Carpeta + def.Nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instancia, rutaOut);
            Object.DestroyImmediate(instancia);
            Debug.Log($"[Port-Semblant] Prefab Mundo 3 listo: {rutaOut} ({triangulos} triángulos, {totalHuesos} huesos).");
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
            // Alfa 0: siempre se tiñe con la paleta de la zona (nunca color de piel).
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void OcultarHijoProvisional(Transform padre, string nombre)
        {
            Transform h = padre.Find(nombre);
            if (h) h.gameObject.SetActive(false);
        }

        static Transform BuscarTransform(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static float SemillaDe(RolMundo3 rol)
        {
            foreach (DefinicionHabitante def in Elenco)
                if (def.Rol == rol) return def.Semilla;
            return 1f;
        }
    }
}
