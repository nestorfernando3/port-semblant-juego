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
    /// Configura los diez FBX del Mundo 5 (Barrio Viejo), crea sus materiales en
    /// <c>PortSemblant/Grisalla</c> (sin color de piel), verifica el hueso <c>Cabeza/ApoyoMascara</c>
    /// para las máscaras de carnaval y ofrece <see cref="MontarMundo5"/> para sustituir los volúmenes
    /// provisionales por <c>idPersona</c>, transfiriendo las máscaras existentes de <c>SoporteMascara</c>
    /// al hueso <c>Cabeza/ApoyoMascara</c> y conservando puntos, colisionadores, folletos y encuadres.
    /// </summary>
    public static class ConstruirPersonajesMundo5
    {
        public const string Carpeta = "Assets/PortSemblant/Personajes/Mundo5/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const int LimiteTriangulos = 5000;
        const string PrefijoMontado = "PersonajeM5 · ";
        const float EscalaMascaraEnEscena = 1.15f;

        struct DefinicionHabitante
        {
            public RolMundo5 Rol;
            public string Nombre;
            public float Semilla;
            // (valor, pigmento) para: PrendaPrincipal, PrendaSecundaria, Cuerpo, Oscuro, Tinta, Objeto.
            public (float valor, int pigmento)[] Materiales;
        }

        // Valores y pigmentos sincronizados 1:1 con Tools/blender/personajes/mundo5/lamina.py.
        // Cuerpo (ranura 2) usa valores medios variados en grisalla (0,38 a 0,62) y pigmento pleno
        // de la paleta distinto de la ropa contigua (nunca blanco papel).
        static readonly DefinicionHabitante[] Elenco =
        {
            new()
            {
                Rol = RolMundo5.QuienesHabitan, Nombre = "QuienesHabitan", Semilla = 1.9f,
                Materiales = new[] { (0.64f, 0), (0.44f, 3), (0.44f, 1), (0.18f, 1), (0.04f, 1), (0.88f, 2) },
            },
            new()
            {
                Rol = RolMundo5.FiestaCalle, Nombre = "FiestaCalle", Semilla = 3.6f,
                Materiales = new[] { (0.56f, 0), (0.48f, 1), (0.42f, 3), (0.18f, 0), (0.04f, 1), (0.90f, 2) },
            },
            new()
            {
                Rol = RolMundo5.HabitanteVecino, Nombre = "HabitanteVecino", Semilla = 5.4f,
                Materiales = new[] { (0.50f, 1), (0.44f, 3), (0.62f, 0), (0.20f, 1), (0.04f, 1), (0.86f, 0) },
            },
            new()
            {
                Rol = RolMundo5.FiestaVecino, Nombre = "FiestaVecino", Semilla = 7.8f,
                Materiales = new[] { (0.58f, 1), (0.44f, 2), (0.38f, 0), (0.16f, 0), (0.04f, 1), (0.84f, 3) },
            },
            new()
            {
                Rol = RolMundo5.ComparsaImprovisa, Nombre = "ComparsaImprovisa", Semilla = 10.3f,
                Materiales = new[] { (0.58f, 0), (0.48f, 1), (0.54f, 3), (0.18f, 1), (0.04f, 1), (0.86f, 3) },
            },
            new()
            {
                Rol = RolMundo5.ComparsaVecinoB, Nombre = "ComparsaVecinoB", Semilla = 12.7f,
                Materiales = new[] { (0.46f, 1), (0.66f, 2), (0.40f, 0), (0.18f, 0), (0.04f, 1), (0.82f, 3) },
            },
            new()
            {
                Rol = RolMundo5.ComparsaVecinoC, Nombre = "ComparsaVecinoC", Semilla = 15.2f,
                Materiales = new[] { (0.64f, 2), (0.46f, 0), (0.48f, 1), (0.18f, 1), (0.04f, 1), (0.86f, 3) },
            },
            new()
            {
                Rol = RolMundo5.VecinaFachada, Nombre = "VecinaFachada", Semilla = 17.5f,
                Materiales = new[] { (0.50f, 1), (0.66f, 0), (0.58f, 2), (0.18f, 1), (0.04f, 1), (0.82f, 3) },
            },
            new()
            {
                Rol = RolMundo5.VendedoraBarrio, Nombre = "VendedoraBarrio", Semilla = 19.8f,
                Materiales = new[] { (0.54f, 0), (0.72f, 2), (0.42f, 1), (0.18f, 1), (0.04f, 1), (0.82f, 3) },
            },
            new()
            {
                Rol = RolMundo5.VecinaYaViviaAqui, Nombre = "VecinaYaViviaAqui", Semilla = 22.1f,
                Materiales = new[] { (0.62f, 2), (0.44f, 1), (0.52f, 0), (0.18f, 1), (0.04f, 1), (0.86f, 3) },
            },
        };

        static readonly string[] SufijosMaterial = { "Prenda", "Secundaria", "Cuerpo", "Oscuro", "Tinta", "Objeto" };

        public static string RutaPrefab(RolMundo5 rol) => Carpeta + DatosRolMundo5.NombreArchivo(rol) + ".prefab";

        [MenuItem("Port-Semblant/Reconstruir personajes del Mundo 5")]
        public static Dictionary<RolMundo5, GameObject> Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            var prefabs = new Dictionary<RolMundo5, GameObject>(Elenco.Length);
            foreach (DefinicionHabitante def in Elenco)
                prefabs[def.Rol] = ConstruirPrefab(def);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Diez prefabs de habitantes del Mundo 5 construidos.");
            return prefabs;
        }

        /// <summary>
        /// Sustituye los volúmenes provisionales de los habitantes del Mundo 5 en todas las escenas abiertas,
        /// emparejando por <c>idPersona</c>, moviendo las máscaras de <c>SoporteMascara</c> al hueso
        /// <c>Cabeza/ApoyoMascara</c> y respetando puntos, colisionadores, folletos y encuadres existentes.
        /// No guarda ninguna escena.
        /// </summary>
        [MenuItem("Port-Semblant/Montar personajes del Mundo 5 en escenas abiertas")]
        public static List<ComportamientoMundo5> MontarMundo5()
        {
            var montados = new List<ComportamientoMundo5>();
            var prefabs = CargarOCrearPrefabs();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;

                foreach (GameObject raiz in escena.GetRootGameObjects())
                {
                    foreach (HabitanteEnEscena hab in raiz.GetComponentsInChildren<HabitanteEnEscena>(true))
                    {
                        if (!DatosRolMundo5.IntentarDesdeIdPersona(hab.IdPersona, out RolMundo5 rol))
                            continue;
                        if (!prefabs.TryGetValue(rol, out GameObject prefab) || !prefab)
                            continue;

                        ComportamientoMundo5 comp = MontarEnHabitante(hab, rol, prefab, escena);
                        if (comp) montados.Add(comp);
                    }
                }
            }

            Debug.Log($"[Port-Semblant] Montados {montados.Count} habitantes del Mundo 5 en escenas abiertas.");
            return montados;
        }

        public static ComportamientoMundo5 MontarEnHabitante(HabitanteEnEscena hab, RolMundo5 rol, GameObject prefab, Scene escena)
        {
            if (!hab || !prefab) return null;

            Transform soportePrevio = hab.transform.Find("SoporteMascara");

            // Si ya había un montaje previo (de MontarMundo5 o de MontarPersonajes.CrearHabitante), rescata
            // cualquier máscara en ApoyoMascara o folleto en Mano.I antes de destruir la instancia anterior.
            for (int i = hab.transform.childCount - 1; i >= 0; i--)
            {
                Transform hijo = hab.transform.GetChild(i);
                if (!hijo.name.StartsWith(PrefijoMontado, StringComparison.Ordinal)
                    && hijo.GetComponent<IComportamientoHabitante>() == null) continue;
                Transform apoyoAnterior = BuscarTransform(hijo, "ApoyoMascara");
                if (apoyoAnterior && apoyoAnterior.childCount > 0)
                {
                    if (!soportePrevio)
                    {
                        soportePrevio = new GameObject("SoporteMascara").transform;
                        soportePrevio.SetParent(hab.transform, false);
                    }
                    TransferirHijos(apoyoAnterior, soportePrevio, Vector3.one);
                }
                foreach (Transform desc in hijo.GetComponentsInChildren<Transform>(true))
                {
                    if (desc && desc.name.StartsWith("FolletoMano", StringComparison.Ordinal))
                        desc.SetParent(hab.transform, false);
                }
                Object.DestroyImmediate(hijo.gameObject);
            }

            // Oculta únicamente primitivas provisionales (Cuerpo, Cabeza, BandaMedioVestir, CaboSuelto);
            // conserva FolletoManoB, FolletoManoC, PuntoDeElemento, Collider y SignoEncuadrable.
            OcultarProvisionales(hab.transform);

            GameObject go = Instanciar(prefab, escena);
            go.name = PrefijoMontado + DatosRolMundo5.NombreArchivo(rol);
            go.transform.SetParent(hab.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = EscalaInversa(hab.transform.localScale);

            var comp = go.GetComponent<ComportamientoMundo5>() ?? go.AddComponent<ComportamientoMundo5>();
            DefinicionHabitante def = BuscarDefinicion(rol);
            comp.Configurar(rol, def.Semilla);

            // Transfiere la máscara del carnaval (ConstruirMascaras) desde SoporteMascara a Cabeza/ApoyoMascara.
            if (soportePrevio && soportePrevio.childCount > 0)
            {
                Transform apoyo = BuscarTransform(go.transform, "ApoyoMascara");
                if (apoyo)
                {
                    TransferirHijos(soportePrevio, apoyo, Vector3.one * EscalaMascaraEnEscena);
                    soportePrevio.gameObject.SetActive(false);
                }
            }

            // Sujeta cualquier FolletoMano* (ConstruirMundo5.Signos) directamente a la palma izquierda (Mano.I)
            // para que acompañe la mano y no flote separado, preservando su Renderer en SignoEnEscena.
            Transform manoIzq = BuscarTransform(go.transform, "Mano.I");
            if (manoIzq)
            {
                for (int i = hab.transform.childCount - 1; i >= 0; i--)
                {
                    Transform hijo = hab.transform.GetChild(i);
                    if (!hijo.name.StartsWith("FolletoMano", StringComparison.Ordinal)) continue;
                    hijo.SetParent(manoIzq, false);
                    hijo.localPosition = new Vector3(0.02f, 0.08f, 0.03f);
                    hijo.localRotation = Quaternion.Euler(12f, 0f, -8f);
                    hijo.localScale = new Vector3(0.34f, 0.44f, 0.03f);
                }
            }

            hab.RefrescarComportamiento();
            return comp;
        }

        static Dictionary<RolMundo5, GameObject> CargarOCrearPrefabs()
        {
            var mapa = new Dictionary<RolMundo5, GameObject>(Elenco.Length);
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
                throw new InvalidOperationException("Falta el modelo FBX del Mundo 5: " + rutaFbx);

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

            var comp = instancia.AddComponent<ComportamientoMundo5>();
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
                if (h.name == "Cuerpo" || h.name == "Cabeza" || h.name == "BandaMedioVestir" || h.name == "CaboSuelto")
                    h.gameObject.SetActive(false);
            }
        }

        static void TransferirHijos(Transform origen, Transform destino, Vector3 escalaLocal)
        {
            for (int i = origen.childCount - 1; i >= 0; i--)
            {
                Transform hijo = origen.GetChild(i);
                hijo.SetParent(destino, false);
                hijo.localPosition = Vector3.zero;
                hijo.localRotation = Quaternion.identity;
                hijo.localScale = escalaLocal;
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

        static DefinicionHabitante BuscarDefinicion(RolMundo5 rol)
        {
            foreach (DefinicionHabitante d in Elenco)
                if (d.Rol == rol) return d;
            return Elenco[0];
        }
    }
}
