using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        public readonly struct CajaColisionM5
        {
            public readonly Vector3 Centro;
            public readonly Vector3 Tamano;
            public CajaColisionM5(Vector3 centro, Vector3 tamano) { Centro = centro; Tamano = tamano; }
        }

        public readonly struct FichaModeloM5
        {
            public readonly string Nombre;
            public readonly string ArchivoFbx;
            public readonly int MaxTriangulos;
            public readonly CajaColisionM5[] Colisiones;

            public string RutaFbx => CarpetaModelosM5 + ArchivoFbx;
            public string RutaPrefab => CarpetaPrefabsM5 + Nombre + ".prefab";

            public FichaModeloM5(string nombre, string archivoFbx, int maxTriangulos, params CajaColisionM5[] colisiones)
            {
                Nombre = nombre;
                ArchivoFbx = archivoFbx;
                MaxTriangulos = maxTriangulos;
                Colisiones = colisiones;
            }
        }

        public static readonly FichaModeloM5[] CatalogoModelosM5 =
        {
            // Signo clave: casa de la postal con interior hueco transitable (vano libre de x en [-1.24, +1.24]).
            new("M5_CasaPostalExterior", "casa_postal_exterior.fbx", 3800,
                new CajaColisionM5(new Vector3(-2.82f, 2.95f, 0.0f), new Vector3(3.14f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(2.82f, 2.95f, 0.0f), new Vector3(3.14f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(0.0f, 2.95f, -5.60f), new Vector3(8.80f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(-4.24f, 2.95f, -2.80f), new Vector3(0.42f, 5.90f, 5.60f)),
                new CajaColisionM5(new Vector3(4.24f, 2.95f, -2.80f), new Vector3(0.42f, 5.90f, 5.60f))),

            // Mobiliario interior: mesa baja (y <= 0.78 para no tapar visual de cámara) y alacena trasera.
            new("M5_CasaPostalInterior", "casa_postal_interior.fbx", 2400,
                new CajaColisionM5(new Vector3(0.15f, 0.39f, -3.05f), new Vector3(1.92f, 0.78f, 1.08f)),
                new CajaColisionM5(new Vector3(-1.65f, 1.04f, -5.02f), new Vector3(1.85f, 2.08f, 0.66f))),

            // Fachadas copiadas de tramoya, esquinas curvas, arcos y pórtico del mirador.
            new("M5_FachadaCopiada", "fachada_copiada.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.70f, -0.35f), new Vector3(5.40f, 5.40f, 1.10f))),
            new("M5_FachadaEsquinaCurva", "fachada_esquina_curva.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 3.00f, 0.20f), new Vector3(7.40f, 6.00f, 3.10f))),
            new("M5_ArcoCallejon", "arco_callejon.fbx", 1500,
                new CajaColisionM5(new Vector3(-2.85f, 2.65f, 0.0f), new Vector3(1.15f, 5.30f, 1.20f)),
                new CajaColisionM5(new Vector3(2.85f, 2.65f, 0.0f), new Vector3(1.15f, 5.30f, 1.20f))),
            new("M5_PuertaMiradorMar", "puerta_mirador_mar.fbx", 1500,
                new CajaColisionM5(new Vector3(-5.25f, 1.80f, 0.0f), new Vector3(4.30f, 3.60f, 0.90f)),
                new CajaColisionM5(new Vector3(5.25f, 1.80f, 0.0f), new Vector3(4.30f, 3.60f, 0.90f))),

            // Luces de fiesta, ropa tendida y piezas de signos.
            new("M5_GuirnaldaFiesta", "guirnalda_fiesta.fbx", 1500),
            new("M5_TendederoRopa", "tendedero_ropa.fbx", 1400),
            new("M5_TarimaCarnaval", "tarima_carnaval.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.55f, -2.35f), new Vector3(7.20f, 5.10f, 0.42f)),
                new CajaColisionM5(new Vector3(0.0f, 0.20f, -1.05f), new Vector3(6.80f, 0.40f, 2.80f))),
            new("M5_PuestoPostales", "puesto_postales.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.55f, -1.15f), new Vector3(6.20f, 5.10f, 0.42f)),
                new CajaColisionM5(new Vector3(1.48f, 0.46f, 0.62f), new Vector3(1.68f, 0.92f, 0.82f))),
            new("M5_FarolNoche", "farol_noche.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.70f, 0.0f), new Vector3(0.42f, 3.40f, 0.42f))),
            new("M5_CaballetePostal", "caballete_postal.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.00f, -0.10f), new Vector3(1.15f, 2.00f, 0.72f))),
            new("M5_TamborCarnaval", "tambor_carnaval.fbx", 1400,
                new CajaColisionM5(new Vector3(0.08f, 0.48f, 0.08f), new Vector3(1.10f, 0.96f, 0.85f))),
            new("M5_PercheroMascaras", "perchero_mascaras.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.00f, 0.0f), new Vector3(0.95f, 2.00f, 0.70f))),
            new("M5_MaceteroNoche", "macetero_noche.fbx", 1000,
                new CajaColisionM5(new Vector3(0.0f, 0.42f, 0.0f), new Vector3(0.70f, 0.84f, 0.70f))),
        };

        static readonly Dictionary<string, Material> materialesM5 = new(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, GameObject> prefabsM5 = new(StringComparer.Ordinal);

        public static Material MaterialM5(string clave)
        {
            if (materialesM5.TryGetValue(clave, out Material mat) && mat) return mat;
            PrepararMaterialesM5();
            return materialesM5.TryGetValue(clave, out mat) ? mat : null;
        }

        static void PrepararPrefabsMundo5()
        {
            Directory.CreateDirectory(CarpetaMaterialesM5);
            Directory.CreateDirectory(CarpetaPrefabsM5);
            prefabsM5.Clear();
            PrepararMaterialesM5();

            bool reimporto = false;
            foreach (FichaModeloM5 ficha in CatalogoModelosM5)
                reimporto |= ConfigurarImportadorM5(ficha);

            if (reimporto) AssetDatabase.Refresh();

            foreach (FichaModeloM5 ficha in CatalogoModelosM5)
                prefabsM5[ficha.Nombre] = CrearPrefabM5(ficha);
        }

        static void PrepararMaterialesM5()
        {
            materialesM5.Clear();
            // Valores pensados para brillar en óleo contra la noche y conservar contraste en Grisalla_Empaste.
            materialesM5["estuco_fachada"] = GrisM5("M5_Estuco_Fachada", 0.78f, 0);
            materialesM5["estuco_noche"] = GrisM5("M5_Estuco_Noche", 0.42f, 3);
            materialesM5["piedra_calle"] = GrisM5("M5_Piedra_Calle", 0.34f, 3);
            materialesM5["piedra_clara"] = GrisM5("M5_Piedra_Clara", 0.76f, 3);
            materialesM5["teja"] = GrisM5("M5_Teja", 0.32f, 1);
            materialesM5["ladrillo_fresco"] = GrisM5("M5_Ladrillo_Fresco", 0.68f, 2);
            materialesM5["madera"] = GrisM5("M5_Madera", 0.70f, 1);
            materialesM5["madera_oscura"] = GrisM5("M5_Madera_Oscura", 0.34f, 1);
            materialesM5["hierro"] = GrisM5("M5_Hierro", 0.14f, 3);
            materialesM5["tela"] = GrisM5("M5_Tela", 0.84f, 0);
            materialesM5["tela_fiesta"] = GrisM5("M5_Tela_Fiesta", 0.78f, 2);
            materialesM5["cuerda"] = GrisM5("M5_Cuerda", 0.56f, 1);
            // Ventanas encendidas y faroles: máximo valor en grisalla y dorado cálido intenso al llegar el óleo.
            materialesM5["luz_fiesta"] = GrisM5("M5_Luz_Fiesta", 0.99f, 2, propio: new Color(1.0f, 0.90f, 0.56f, 0.78f));
            // Charcos de luz cálida en adoquines y zócalos bajo farolas y ventanas.
            materialesM5["luz_suelo"] = GrisM5("M5_Luz_Suelo", 0.88f, 2, propio: new Color(1.0f, 0.86f, 0.54f, 0.60f));
            materialesM5["follaje"] = GrisM5("M5_Follaje", 0.40f, 1);
            materialesM5["ceramica"] = GrisM5("M5_Ceramica", 0.86f, 2);
        }

        static Material GrisM5(string nombre, float valor, int pigmento, Color? propio = null, bool soloConColor = false)
        {
            string ruta = CarpetaMaterialesM5 + nombre + ".mat";
            Shader shader = Shader.Find(ConstruirModelos.ShaderGrisalla);
            if (!shader) throw new InvalidOperationException("Falta el shader " + ConstruirModelos.ShaderGrisalla);

            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Deriva", 0f);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", soloConColor ? 1f : 0f);
            if (soloConColor) m.EnableKeyword("_SOLOCONCOLOR_ON");
            else m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static bool ConfigurarImportadorM5(FichaModeloM5 ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX de Mundo 5: " + ficha.RutaFbx);

            if (AssetImporter.GetAtPath(ficha.RutaFbx) is not ModelImporter imp)
            {
                AssetDatabase.ImportAsset(ficha.RutaFbx, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(ficha.RutaFbx) as ModelImporter;
            }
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
            return cambio;
        }

        static GameObject CrearPrefabM5(FichaModeloM5 ficha)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar " + ficha.RutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX no contiene mallas: " + ficha.RutaFbx);

            var raiz = new GameObject(ficha.Nombre);
            if (filtros.Length == 1)
            {
                MeshFilter origenF = filtros[0];
                MeshRenderer origenR = origenF.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = origenF.sharedMesh;
                MeshRenderer r = raiz.AddComponent<MeshRenderer>();
                r.sharedMaterials = ResolverMaterialesM5(origenR.sharedMaterials, ficha.Nombre);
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
                    r.sharedMaterials = ResolverMaterialesM5(origenR.sharedMaterials, ficha.Nombre);
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (CajaColisionM5 c in ficha.Colisiones)
                {
                    var col = raiz.AddComponent<BoxCollider>();
                    col.center = c.Centro;
                    col.size = c.Tamano;
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ficha.RutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Material[] ResolverMaterialesM5(Material[] origen, string pieza)
        {
            if (origen == null || origen.Length == 0)
                return new[] { materialesM5["estuco_noche"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string nombre = origen[i] ? origen[i].name : "";
                int punto = nombre.IndexOf('.');
                if (punto > 0) nombre = nombre.Substring(0, punto);
                string clave = nombre.Trim().ToLowerInvariant();

                if (!materialesM5.TryGetValue(clave, out Material destino))
                {
                    Debug.LogWarning($"[ConstruirMundo5] Ranura desconocida '{clave}' en {pieza}; se usa 'estuco_noche'.");
                    destino = materialesM5["estuco_noche"];
                }
                salida[i] = destino;
            }
            return salida;
        }

        static Transform InstanciarM5(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true)
        {
            if (!prefabsM5.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabsM5 + nombrePrefab + ".prefab");
            if (!prefab)
                throw new InvalidOperationException("Falta el prefab de Mundo 5: " + nombrePrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
            go.transform.localScale = Vector3.one;
            if (!string.IsNullOrEmpty(nombreObjeto))
                go.name = nombreObjeto;

            if (!conColision)
            {
                foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
            }

            if (!proyectarSombra)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            return go.transform;
        }

        /// <summary>Añade un farol puntual cálido (nunca direccional) y opcionalmente un charco de luz pintada en el suelo.</summary>
        static void AnadirLuzPuntualYCharco(Transform padre, string nombre, Vector3 posLuz, float rango, float intensidad, Color color, bool conCharcoSuelo = true, float radioCharco = 2.4f)
        {
            var go = new GameObject("Luz: " + nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLuz;
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = rango;
            luz.intensity = intensidad;
            luz.color = color;
            luz.shadows = LightShadows.None;

            if (conCharcoSuelo)
            {
                Transform charco = MaterialesBase.Pieza(
                    PrimitiveType.Cylinder,
                    "CharcoLuz_" + nombre,
                    padre,
                    new Vector3(posLuz.x, 0.022f, posLuz.z),
                    new Vector3(radioCharco, 0.012f, radioCharco),
                    MaterialM5("luz_suelo"),
                    colision: false);
                charco.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
