using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Importación de los 21 FBX propios del Mundo 3, materiales compartidos de <c>PortSemblant/Grisalla</c>
    /// con instanciado GPU y creación de prefabs en <c>Assets/PortSemblant/Modelos/Mundo3/Prefabs/</c>.
    /// </summary>
    public sealed partial class ConstruirMundo3
    {
        public const string CarpetaModelos3 = "Assets/PortSemblant/Modelos/Mundo3/";
        public const string CarpetaMateriales3 = CarpetaModelos3 + "Materiales/";
        public const string CarpetaPrefabs3 = CarpetaModelos3 + "Prefabs/";

        public readonly struct CajaColision3
        {
            public readonly Vector3 Centro;
            public readonly Vector3 Tamano;
            public CajaColision3(Vector3 centro, Vector3 tamano) { Centro = centro; Tamano = tamano; }
        }

        public readonly struct FichaModelo3
        {
            public readonly string Nombre;
            public readonly string ArchivoFbx;
            public readonly int MaxTriangulos;
            public readonly bool ProyectarSombra;
            public readonly CajaColision3[] Colisiones;

            public string RutaFbx => CarpetaModelos3 + ArchivoFbx;
            public string RutaPrefab => CarpetaPrefabs3 + Nombre + ".prefab";

            public FichaModelo3(string nombre, string archivoFbx, int maxTriangulos, bool proyectarSombra = true, params CajaColision3[] colisiones)
            {
                Nombre = nombre;
                ArchivoFbx = archivoFbx;
                MaxTriangulos = maxTriangulos;
                ProyectarSombra = proyectarSombra;
                Colisiones = colisiones;
            }
        }

        public static readonly FichaModelo3[] CatalogoModelos3 =
        {
            // Signo clave: la postal de la vendedora
            new("Pasaje_Camara_Estudio", "pasaje_camara_estudio.fbx", 2200, true, new CajaColision3(new Vector3(0f, 0.9f, 0f), new Vector3(0.95f, 1.8f, 0.95f))),
            new("Pasaje_Telon_Estudio", "pasaje_telon_estudio.fbx", 2200, true, new CajaColision3(new Vector3(0f, 1.65f, -0.1f), new Vector3(3.6f, 3.3f, 0.45f))),
            new("Pasaje_Carga_Vendedora", "pasaje_carga_vendedora.fbx", 1800, true, new CajaColision3(new Vector3(0f, 0.65f, 0f), new Vector3(1.5f, 1.3f, 0.95f))),
            new("Pasaje_Expositor_Postales", "pasaje_expositor_postales.fbx", 2200, true, new CajaColision3(new Vector3(0.04f, 0.65f, 0f), new Vector3(1.85f, 1.3f, 0.76f))),
            new("Pasaje_Postal_Marco", "pasaje_postal_marco.fbx", 1500, true, new CajaColision3(new Vector3(0f, 0.85f, -0.12f), new Vector3(1.8f, 1.7f, 0.65f))),

            // Umbral: escaparate con reflejo
            new("Pasaje_Escaparate_Reflejo", "pasaje_escaparate_reflejo.fbx", 2600, true, new CajaColision3(new Vector3(0f, 1.9f, 0f), new Vector3(4.3f, 3.8f, 0.95f))),
            new("Pasaje_Trastienda_Bastidor", "pasaje_trastienda_bastidor.fbx", 1400, true, new CajaColision3(new Vector3(0f, 0.95f, 0.15f), new Vector3(1.25f, 1.9f, 0.72f))),

            // Desarrollo: taza «Exotique»
            new("Pasaje_Mostrador_Cafe", "pasaje_mostrador_cafe.fbx", 2400, true, new CajaColision3(new Vector3(0f, 0.5f, 0f), new Vector3(3.95f, 1.0f, 0.92f))),
            new("Pasaje_Taza_Cafe", "pasaje_taza_cafe.fbx", 1200, false),
            new("Pasaje_Molino_Cafe", "pasaje_molino_cafe.fbx", 1400, false),
            new("Pasaje_Saco_Cafe", "pasaje_saco_cafe.fbx", 1200, true, new CajaColision3(new Vector3(0f, 0.52f, 0f), new Vector3(0.85f, 1.04f, 0.80f))),

            // Arquitectura, escaparatismo, terrazas y remate de Ciudad Alta
            new("Pasaje_Arco_Galeria", "pasaje_arco_galeria.fbx", 2400, true,
                new CajaColision3(new Vector3(-5.20f, 3.6f, 0f), new Vector3(0.58f, 7.2f, 0.58f)),
                new CajaColision3(new Vector3(5.20f, 3.6f, 0f), new Vector3(0.58f, 7.2f, 0.58f))),
            // El lucernario de vidrio no proyecta sombra para que el sol cenital del mediodía cruce la celosía de hierro.
            new("Pasaje_Lucernario_Vidrio", "pasaje_lucernario_vidrio.fbx", 600, false),
            new("Pasaje_Rotonda_Cupula", "pasaje_rotonda_cupula.fbx", 2800, true),
            new("Pasaje_Farol_Colgante", "pasaje_farol_colgante.fbx", 1200, false),
            new("Pasaje_Toldo_Balcon", "pasaje_toldo_balcon.fbx", 1800, true, new CajaColision3(new Vector3(0f, 0.55f, 0f), new Vector3(4.4f, 1.1f, 0.85f))),
            new("Pasaje_Escaparate_Modas", "pasaje_escaparate_modas.fbx", 1800, false),
            new("Pasaje_Escaparate_Relojes", "pasaje_escaparate_relojes.fbx", 1800, false),
            new("Pasaje_Reflejo_Transeunte", "pasaje_reflejo_transeunte.fbx", 700, false),
            new("Pasaje_Banco_Maceta", "pasaje_banco_maceta.fbx", 1500, true, new CajaColision3(new Vector3(0.05f, 0.55f, 0f), new Vector3(3.1f, 1.1f, 0.85f))),
            new("Pasaje_Biblioteca_Remate", "pasaje_biblioteca_remate.fbx", 2200, true),
        };

        static readonly Dictionary<string, Material> materialesM3 = new(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, GameObject> prefabsM3 = new(StringComparer.Ordinal);

        // Materiales pictóricos adicionales para reflejos, trozos desmontados y obra rehecha en acrílico vivo.
        static Material matReflejoClaro;
        static Material matReflejoOscuro;
        static Material matPisoPiedra;
        static Material matTrozoLienzo;
        static Material matTrozoAcento;
        static Material matTrozoPrimario;
        static Material matMarcoAcrilico;
        static Material matAcrilico0;
        static Material matAcrilico1;
        static Material matAcrilico2;
        static Material matAcrilico3;
        static Material matAcrilicoTinta;

        public static void PrepararModelosMundo3()
        {
            Directory.CreateDirectory(CarpetaMateriales3);
            Directory.CreateDirectory(CarpetaPrefabs3);
            materialesM3.Clear();
            prefabsM3.Clear();

            PrepararMaterialesM3();
            AssetDatabase.Refresh();

            foreach (FichaModelo3 ficha in CatalogoModelos3)
                ConfigurarImportador3(ficha);

            AssetDatabase.Refresh();

            foreach (FichaModelo3 ficha in CatalogoModelos3)
                prefabsM3[ficha.Nombre] = CrearPrefab3(ficha);

            AssetDatabase.SaveAssets();
        }

        static void PrepararMaterialesM3()
        {
            // Reutiliza los materiales compartidos de FabricaDeModelos donde existen y añade los propios del Mundo 3.
            void RegistrarBase(string clave, string nombreBase, float valorRespaldo, int pigRespaldo, Vector2 franjas = default)
            {
                Material existente = FabricaDeModelos.MaterialModelo(nombreBase);
                materialesM3[clave] = existente ? existente : GrisM3("Mundo3_" + clave, valorRespaldo, pigRespaldo, franjas: franjas);
            }

            RegistrarBase("hierro", "Modelo_Hierro", 0.16f, 3);
            RegistrarBase("piedra", "Modelo_Piedra", 0.54f, 3);
            RegistrarBase("piedra_clara", "Modelo_Piedra_Clara", 0.78f, 3);
            RegistrarBase("vidrio", "Modelo_Vidrio", 0.88f, 3);
            RegistrarBase("humo", "Modelo_Humo", 0.94f, 3);
            RegistrarBase("madera", "Modelo_Madera", 0.70f, 1);
            RegistrarBase("madera_oscura", "Modelo_Madera_Oscura", 0.32f, 1);
            RegistrarBase("cuerda", "Modelo_Cuerda", 0.56f, 1);
            RegistrarBase("tela", "Modelo_Tela", 0.60f, 0);
            RegistrarBase("tela_toldo", "Modelo_Tela_Toldo", 0.52f, 0, new Vector2(1.45f, 0f));

            // Materiales exclusivos de El Pasaje (todos PortSemblant/Grisalla con instanciado GPU y _Valor alto para acrílico vivo).
            materialesM3["laton"] = GrisM3("Mundo3_Laton", 0.78f, 1);
            materialesM3["loza"] = GrisM3("Mundo3_Loza", 0.94f, 2);
            materialesM3["lienzo"] = GrisM3("Mundo3_Lienzo", 0.88f, 0);
            materialesM3["acento_m3"] = GrisM3("Mundo3_Acento", 0.80f, 1);
            materialesM3["papel_m3"] = GrisM3("Mundo3_PapelM3", 0.92f, 2);

            // Materiales de suelo reflejante, reflejos de transeúntes y trozos pintados propios de El Pasaje.
            matPisoPiedra = GrisM3("Mundo3_SueloPiedra", 0.80f, 3);
            matReflejoClaro = GrisM3("Mundo3_ReflejoClaro", 0.95f, 3);
            matReflejoOscuro = GrisM3("Mundo3_ReflejoOscuro", 0.44f, 3);
            materialesM3["reflejo_claro"] = matReflejoClaro;
            materialesM3["reflejo_oscuro"] = matReflejoOscuro;

            matTrozoLienzo = GrisM3("Mundo3_TrozoLienzo", 0.92f, 2);
            matTrozoAcento = GrisM3("Mundo3_TrozoAcento", 0.86f, 1);
            matTrozoPrimario = GrisM3("Mundo3_TrozoPrimario", 0.88f, 0);
            matMarcoAcrilico = GrisM3("Mundo3_MarcoAcrilico", 0.42f, 1);

            // Materiales planos, opacos y saturados (_SoloConColor = 1) para el dibujo pintado que domina tras desmontar.
            matAcrilico0 = GrisM3("Mundo3_Acrilico0", 0.92f, 0, solo: true);
            matAcrilico1 = GrisM3("Mundo3_Acrilico1", 0.92f, 1, solo: true);
            matAcrilico2 = GrisM3("Mundo3_Acrilico2", 0.95f, 2, solo: true);
            matAcrilico3 = GrisM3("Mundo3_Acrilico3", 0.95f, 3, solo: true);
            matAcrilicoTinta = GrisM3("Mundo3_AcrilicoTinta", 0.14f, 0, solo: true);
        }

        static Material GrisM3(string nombre, float valor, int pigmento, Vector2 franjas = default, bool solo = false, Color? propio = null)
        {
            string ruta = CarpetaMateriales3 + nombre + ".mat";
            Shader shader = Shader.Find(ConstruirModelos.ShaderGrisalla);
            if (!shader) throw new InvalidOperationException("Falta el shader " + ConstruirModelos.ShaderGrisalla);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;
            mat.SetFloat("_Valor", valor);
            mat.SetFloat("_Deriva", 0f);
            mat.SetFloat("_Pigmento", pigmento);
            mat.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            mat.SetVector("_Franjas", franjas);
            mat.SetFloat("_SoloConColor", solo ? 1f : 0f);
            if (solo) mat.EnableKeyword("_SOLOCONCOLOR_ON");
            else mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ConfigurarImportador3(FichaModelo3 ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX del Mundo 3: " + ficha.RutaFbx);

            var imp = AssetImporter.GetAtPath(ficha.RutaFbx) as ModelImporter;
            if (!imp) throw new InvalidOperationException("No es ModelImporter: " + ficha.RutaFbx);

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

        static GameObject CrearPrefab3(FichaModelo3 ficha)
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
                r.sharedMaterials = ResolverMateriales3(origenR.sharedMaterials, ficha.Nombre);
                if (!ficha.ProyectarSombra) r.shadowCastingMode = ShadowCastingMode.Off;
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
                    r.sharedMaterials = ResolverMateriales3(origenR.sharedMaterials, ficha.Nombre);
                    if (!ficha.ProyectarSombra) r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (CajaColision3 c in ficha.Colisiones)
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

        static Material[] ResolverMateriales3(Material[] origen, string pieza)
        {
            if (origen == null || origen.Length == 0)
                return new[] { materialesM3["piedra"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = LimpiarRanura3(origen[i] ? origen[i].name : "");
                if (!materialesM3.TryGetValue(clave, out Material destino))
                {
                    Debug.LogWarning($"[ConstruirMundo3] Ranura desconocida '{clave}' en {pieza}; se usa 'piedra'.");
                    destino = materialesM3["piedra"];
                }
                salida[i] = destino;
            }
            return salida;
        }

        static string LimpiarRanura3(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "piedra";
            int punto = nombre.IndexOf('.');
            if (punto > 0) nombre = nombre.Substring(0, punto);
            return nombre.Trim().ToLowerInvariant();
        }

        static Transform InstanciarModelo3(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true)
        {
            if (!prefabsM3.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs3 + nombrePrefab + ".prefab");
            if (!prefab)
                throw new InvalidOperationException("Falta prefab del Mundo 3: " + nombrePrefab);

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
    }
}
