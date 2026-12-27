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
    /// Importación de los 19 modelos FBX propios del Mundo 2 (<c>Modelos/Mundo2/</c>),
    /// materiales compartidos de <c>PortSemblant/Grisalla</c> con instanciado GPU y generación de prefabs.
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        public readonly struct CajaColisionM2
        {
            public readonly Vector3 Centro;
            public readonly Vector3 Tamano;
            public CajaColisionM2(Vector3 centro, Vector3 tamano) { Centro = centro; Tamano = tamano; }
        }

        public readonly struct FichaModeloM2
        {
            public readonly string Nombre;
            public readonly string ArchivoFbx;
            public readonly int MaxTriangulos;
            public readonly CajaColisionM2[] Colisiones;

            public string RutaFbx => CarpetaModelosM2 + ArchivoFbx;
            public string RutaPrefab => CarpetaPrefabsM2 + Nombre + ".prefab";

            public FichaModeloM2(string nombre, string archivoFbx, int maxTriangulos, params CajaColisionM2[] colisiones)
            {
                Nombre = nombre;
                ArchivoFbx = archivoFbx;
                MaxTriangulos = maxTriangulos;
                Colisiones = colisiones;
            }
        }

        public static readonly FichaModeloM2[] CatalogoModelosM2 =
        {
            // Prioridad 1: Signo clave (saco de café monumental y báscula con gancho de tarifa).
            new("Almacen_SacoCafe", "almacen_saco_cafe.fbx", 2400,
                new CajaColisionM2(new Vector3(0f, 1.18f, 0f), new Vector3(2.26f, 2.36f, 1.66f))),
            new("Almacen_Bascula", "almacen_bascula.fbx", 2200,
                new CajaColisionM2(new Vector3(0f, 1.15f, 0f), new Vector3(2.05f, 2.30f, 1.15f))),

            // Prioridad 2: Umbral (pisadas grandes de zapato y botas manchadas de pintura).
            new("Almacen_HuellaPintura", "almacen_huella_pintura.fbx", 1100),
            new("Almacen_ZapatosPintura", "almacen_zapatos_pintura.fbx", 1400,
                new CajaColisionM2(new Vector3(0f, 0.36f, 0f), new Vector3(1.18f, 0.72f, 0.78f))),

            // Prioridad 3 y 4: Desarrollo (cajas con sello) y Relectura (cámara frigorífica).
            new("Almacen_CajasSello", "almacen_cajas_sello.fbx", 2200,
                new CajaColisionM2(new Vector3(0f, 1.02f, 0f), new Vector3(2.55f, 2.04f, 1.35f))),
            new("Almacen_CamaraFrigorifica", "almacen_camara_frigorifica.fbx", 2200,
                new CajaColisionM2(new Vector3(0f, 1.90f, -0.15f), new Vector3(3.55f, 3.80f, 1.65f))),

            // Rastros reconocibles propios de cada signo (melaza, sal, tierra roja, café con mano, escarcha).
            new("Almacen_DerrameMelaza", "almacen_derrame_melaza.fbx", 1200),
            new("Almacen_RastroSal", "almacen_rastro_sal.fbx", 1100),
            new("Almacen_RastroTierra", "almacen_rastro_tierra.fbx", 1100),
            new("Almacen_RastroCafe", "almacen_rastro_cafe.fbx", 1200),
            new("Almacen_RastroEscarcha", "almacen_rastro_escarcha.fbx", 1000),

            // Prioridad 5: Arquitectura portuaria rica (pórticos, portones con carril, ventanas con polea, estibas, pasaje).
            new("Almacen_PorticoNave", "almacen_portico_nave.fbx", 2400,
                new CajaColisionM2(new Vector3(-6.0f, 4.2f, 0f), new Vector3(1.25f, 8.4f, 1.10f)),
                new CajaColisionM2(new Vector3(6.0f, 4.2f, 0f), new Vector3(1.25f, 8.4f, 1.10f))),
            new("Almacen_MuelleCarga", "almacen_muelle_carga.fbx", 1600,
                new CajaColisionM2(new Vector3(-2.45f, 2.1f, -1.25f), new Vector3(0.45f, 4.2f, 0.45f)),
                new CajaColisionM2(new Vector3(2.45f, 2.1f, -1.25f), new Vector3(0.45f, 4.2f, 0.45f))),
            new("Almacen_GruaPuerto", "almacen_grua_puerto.fbx", 2400),
            new("Almacen_MonticuloSal", "almacen_monticulo_sal.fbx", 1200,
                new CajaColisionM2(new Vector3(0f, 0.65f, 0f), new Vector3(2.35f, 1.30f, 1.65f))),
            new("Almacen_PortonCarril", "almacen_porton_carril.fbx", 1800),
            new("Almacen_VentanaAlta", "almacen_ventana_alta.fbx", 1400),
            new("Almacen_EstibaSacos", "almacen_estiba_sacos.fbx", 1600,
                new CajaColisionM2(new Vector3(0f, 0.85f, 0f), new Vector3(2.24f, 1.70f, 1.38f))),
            new("Almacen_PasajeSilueta", "almacen_pasaje_silueta.fbx", 2800),
        };

        static readonly Dictionary<string, Material> materialesM2 = new(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, GameObject> prefabsM2 = new(StringComparer.Ordinal);

        public static Material MaterialM2(string clave) =>
            materialesM2.TryGetValue(clave, out Material mat) && mat ? mat : null;

        public static void PrepararModelosMundo2()
        {
            AsegurarCarpetaAsset(CarpetaMaterialesM2);
            AsegurarCarpetaAsset(CarpetaPrefabsM2);

            materialesM2.Clear();
            prefabsM2.Clear();

            // Reutiliza materiales compartidos ya instanciados y crea los propios del Mundo 2 con _Pigmento intencional.
            RegistrarReutilizable("madera", "Modelo_Madera", 0.72f, 1);
            RegistrarReutilizable("madera_oscura", "Modelo_Madera_Oscura", 0.34f, 1);
            RegistrarReutilizable("hierro", "Modelo_Hierro", 0.16f, 3);
            RegistrarReutilizable("piedra", "Modelo_Piedra", 0.52f, 3);
            RegistrarReutilizable("piedra_clara", "Modelo_Piedra_Clara", 0.72f, 3);
            RegistrarReutilizable("cuerda", "Modelo_Cuerda", 0.56f, 1);
            RegistrarReutilizable("hielo", "Modelo_Hielo", 0.92f, 0);
            RegistrarReutilizable("vidrio", "Modelo_Vidrio", 0.82f, 3);
            RegistrarReutilizable("tela", "Modelo_Tela", 0.58f, 0);

            // Materiales propios del Mundo 2: mercancía y huellas llevan el acento (_Pigmento = 2); sal y lonas el tono 0.
            materialesM2["saco"] = CrearMaterialM2("Mundo2_Saco", 0.64f, 1);
            materialesM2["saco_acento"] = CrearMaterialM2("Mundo2_SacoAcento", 0.56f, 2);
            materialesM2["marca_mano"] = CrearMaterialM2("Mundo2_MarcaMano", 0.24f, 2);
            materialesM2["cafe"] = CrearMaterialM2("Mundo2_Cafe", 0.22f, 2);
            materialesM2["sal"] = CrearMaterialM2("Mundo2_Sal", 0.93f, 0);
            materialesM2["melaza"] = CrearMaterialM2("Mundo2_Melaza", 0.14f, 2);
            materialesM2["tierra_roja"] = CrearMaterialM2("Mundo2_TierraRoja", 0.38f, 2);
            materialesM2["pintura"] = CrearMaterialM2("Mundo2_Pintura", 0.30f, 2);
            materialesM2["cuero"] = CrearMaterialM2("Mundo2_Cuero", 0.28f, 1);
            materialesM2["laton"] = CrearMaterialM2("Mundo2_Laton", 0.66f, 2);

            // Materiales exclusivos de letreros rehechos (_SoloConColor = 1).
            materialesM2["rehecho_tierra"] = CrearMaterialM2("Mundo2_Rehecho_Tierra", 0.44f, 1, soloConColor: true);
            materialesM2["rehecho_hoja"] = CrearMaterialM2("Mundo2_Rehecho_Hoja", 0.52f, 0, soloConColor: true);
            materialesM2["rehecho_tinta"] = CrearMaterialM2("Mundo2_Rehecho_Tinta", 0.16f, 3, soloConColor: true);

            foreach (FichaModeloM2 ficha in CatalogoModelosM2)
                ConfigurarImportadorM2(ficha);

            foreach (FichaModeloM2 ficha in CatalogoModelosM2)
                prefabsM2[ficha.Nombre] = CrearPrefabM2(ficha);
        }

        public static Transform InstanciarM2(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true)
        {
            if (!prefabsM2.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
            {
                string ruta = CarpetaPrefabsM2 + nombrePrefab + ".prefab";
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (!prefab)
                    throw new InvalidOperationException("Falta el prefab del Mundo 2: " + ruta);
                prefabsM2[nombrePrefab] = prefab;
            }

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

        static void RegistrarReutilizable(string clave, string nombreCompartido, float valorRespaldo, int pigmentoRespaldo)
        {
            Material compartido = FabricaDeModelos.MaterialModelo(nombreCompartido);
            materialesM2[clave] = compartido
                ? compartido
                : CrearMaterialM2("Mundo2_" + clave, valorRespaldo, pigmentoRespaldo);
        }

        static Material CrearMaterialM2(string nombre, float valor, int pigmento, bool soloConColor = false)
        {
            string ruta = CarpetaMaterialesM2 + nombre + ".mat";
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
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", soloConColor ? 1f : 0f);
            if (soloConColor) m.EnableKeyword("_SOLOCONCOLOR_ON");
            else m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ConfigurarImportadorM2(FichaModeloM2 ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX del Mundo 2: " + ficha.RutaFbx);

            var imp = AssetImporter.GetAtPath(ficha.RutaFbx) as ModelImporter;
            if (!imp)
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
        }

        static GameObject CrearPrefabM2(FichaModeloM2 ficha)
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
                r.sharedMaterials = ResolverMaterialesM2(origenR.sharedMaterials, ficha.Nombre);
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
                    r.sharedMaterials = ResolverMaterialesM2(origenR.sharedMaterials, ficha.Nombre);
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (CajaColisionM2 c in ficha.Colisiones)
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

        static Material[] ResolverMaterialesM2(Material[] origen, string pieza)
        {
            if (origen == null || origen.Length == 0)
                return new[] { materialesM2["piedra"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = LimpiarRanuraM2(origen[i] ? origen[i].name : "");
                if (!materialesM2.TryGetValue(clave, out Material destino) || !destino)
                {
                    Debug.LogWarning($"[ConstruirMundo2] Ranura desconocida '{clave}' en {pieza}; se usa 'piedra'.");
                    destino = materialesM2["piedra"];
                }
                salida[i] = destino;
            }
            return salida;
        }

        static void AsegurarCarpetaAsset(string rutaCarpeta)
        {
            string limpia = rutaCarpeta.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(limpia)) return;
            string padre = Path.GetDirectoryName(limpia)?.Replace('\\', '/');
            string nombre = Path.GetFileName(limpia);
            if (!string.IsNullOrEmpty(padre) && !AssetDatabase.IsValidFolder(padre))
                AsegurarCarpetaAsset(padre);
            AssetDatabase.CreateFolder(padre, nombre);
        }

        static string LimpiarRanuraM2(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "piedra";
            int punto = nombre.IndexOf('.');
            if (punto > 0) nombre = nombre.Substring(0, punto);
            return nombre.Trim().ToLowerInvariant();
        }
    }
}
