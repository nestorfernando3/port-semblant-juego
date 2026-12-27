using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        public readonly struct FichaModeloMundo4
        {
            public readonly string NombrePrefab;
            public readonly string ArchivoFbx;
            public readonly int MaxTriangulos;
            public readonly ConstruirModelos.CajaColision[] Colisiones;

            public string RutaFbx => CarpetaModelos + ArchivoFbx;
            public string RutaPrefab => CarpetaPrefabs + NombrePrefab + ".prefab";

            public FichaModeloMundo4(string nombrePrefab, string archivoFbx, int maxTriangulos, params ConstruirModelos.CajaColision[] colisiones)
            {
                NombrePrefab = nombrePrefab;
                ArchivoFbx = archivoFbx;
                MaxTriangulos = maxTriangulos;
                Colisiones = colisiones;
            }
        }

        public static readonly FichaModeloMundo4[] CatalogoModelosMundo4 =
        {
            new("Estela_Nombre", "estela_nombre.fbx", 2500,
                new ConstruirModelos.CajaColision(new Vector3(0f, 1.3f, -0.18f), new Vector3(3.4f, 2.6f, 0.88f))),
            new("Biblioteca_Hierro", "biblioteca_hierro.fbx", 4000,
                new ConstruirModelos.CajaColision(new Vector3(0f, 3.6f, 0f), new Vector3(11.0f, 7.2f, 9.8f))),
            new("Atril_Biblioteca", "atril_biblioteca.fbx", 1200,
                new ConstruirModelos.CajaColision(new Vector3(0f, 0.65f, 0f), new Vector3(0.95f, 1.3f, 0.72f))),
            new("Banco_Terraza", "banco_terraza.fbx", 1800,
                new ConstruirModelos.CajaColision(new Vector3(0f, 0.55f, 0f), new Vector3(3.35f, 1.1f, 0.85f))),
            new("Poste_Placa", "poste_placa.fbx", 1000,
                new ConstruirModelos.CajaColision(new Vector3(0f, 1.1f, -0.04f), new Vector3(0.42f, 2.2f, 0.36f))),
            new("Escalinata_Tramo", "escalinata_tramo.fbx", 1800),
            new("Grua_Puerto", "grua_puerto.fbx", 3200,
                new ConstruirModelos.CajaColision(new Vector3(0f, 1.4f, 0f), new Vector3(2.7f, 2.8f, 2.7f))),
            new("Caja_Relectura", "caja_relectura.fbx", 1400,
                new ConstruirModelos.CajaColision(new Vector3(0.2f, 0.8f, -0.06f), new Vector3(2.4f, 1.6f, 1.12f))),
            new("Oficina_Pabellon", "oficina_pabellon.fbx", 3500,
                // Solo colisionadores en el muro oeste y el muro norte acristalado; el sur y el este quedan libres al paso y a la cámara.
                new ConstruirModelos.CajaColision(new Vector3(-5.5f, 2.4f, 0f), new Vector3(0.6f, 4.8f, 7.4f)),
                new ConstruirModelos.CajaColision(new Vector3(0f, 2.4f, 3.6f), new Vector3(11.2f, 4.8f, 0.4f))),
            new("Escritorio_Catalogo", "escritorio_catalogo.fbx", 2200,
                new ConstruirModelos.CajaColision(new Vector3(0f, 0.45f, 0f), new Vector3(2.8f, 0.9f, 1.35f)),
                new ConstruirModelos.CajaColision(new Vector3(2.38f, 1.0f, 0.05f), new Vector3(1.5f, 2.0f, 0.8f))),
            new("Prensa_Catalogo", "prensa_catalogo.fbx", 2600,
                new ConstruirModelos.CajaColision(new Vector3(0f, 1.0f, -0.25f), new Vector3(2.0f, 2.0f, 2.2f)),
                new ConstruirModelos.CajaColision(new Vector3(1.62f, 0.65f, -0.25f), new Vector3(1.25f, 1.3f, 0.95f))),
            new("Balcon_Barandilla", "balcon_barandilla.fbx", 1600,
                new ConstruirModelos.CajaColision(new Vector3(0f, 0.6f, 0f), new Vector3(6.0f, 1.2f, 0.45f))),
            new("Fachada_Ciudad_Alta", "fachada_ciudad_alta.fbx", 2800,
                new ConstruirModelos.CajaColision(new Vector3(0f, 3.5f, 0f), new Vector3(7.4f, 7.0f, 3.6f))),
            new("Quiosco_Musica", "quiosco_musica.fbx", 3200,
                new ConstruirModelos.CajaColision(new Vector3(0f, 0.55f, 0f), new Vector3(5.8f, 1.1f, 5.8f))),
            new("Zepelin_Ciudad", "zepelin_ciudad.fbx", 2400),
            new("Ciudad_Cuerpo_Tendido", "ciudad_cuerpo_tendido.fbx", 4000),
            new("Mini_Casa_Ciudad", "mini_casa_ciudad.fbx", 120),
            new("Mini_Mercado_Muelle", "mini_mercado_muelle.fbx", 1800),
            new("Mini_Almacenes_Puerto", "mini_almacenes_puerto.fbx", 1800),
            new("Mini_Galeria_Pasaje", "mini_galeria_pasaje.fbx", 1800),
            new("Mini_Barrio_Viejo", "mini_barrio_viejo.fbx", 1800),
        };

        static readonly Dictionary<string, GameObject> prefabsMundo4 = new(StringComparer.Ordinal);
        static Material matRehechoFondo;
        static Material matRehechoPrincipal;
        static Material matRehechoSecundario;
        static Material matRehechoAcento;
        static Material matRehechoTinta;
        static Material matMiniCasaMuro;
        static Material matMiniCasaTecho;
        static Material matMiniCasaPiedra;
        static Material matPolvoOficina;

        static void PrepararModelosYMaterialesMundo4(MaterialesBase m)
        {
            Directory.CreateDirectory(CarpetaPrefabs);
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();
            prefabsMundo4.Clear();

            // Materiales propios del Mundo 4 (_SoloConColor = 1 con valor alto para acrílico denso saturado y limpio).
            matRehechoFondo = MaterialGrisallaMundo4("M4_Rehecho_Fondo", 0.94f, 3, solo: true);
            matRehechoPrincipal = MaterialGrisallaMundo4("M4_Rehecho_Principal", 0.84f, 0, solo: true);
            matRehechoSecundario = MaterialGrisallaMundo4("M4_Rehecho_Secundario", 0.88f, 1, solo: true);
            matRehechoAcento = MaterialGrisallaMundo4("M4_Rehecho_Acento", 0.82f, 2, solo: true);
            matRehechoTinta = MaterialGrisallaMundo4("M4_Rehecho_Tinta", 0.22f, 3, solo: true);

            // Materiales instanciados en GPU para las cientos de casas del balcón sobre la ciudad tendida.
            matMiniCasaMuro = MaterialGrisallaMundo4("M4_MiniCasa_Muro", 0.78f, 3, solo: false);
            matMiniCasaTecho = MaterialGrisallaMundo4("M4_MiniCasa_Techo", 0.28f, 0, solo: false);
            matMiniCasaPiedra = MaterialGrisallaMundo4("M4_MiniCasa_Piedra", 0.56f, 1, solo: false);
            matPolvoOficina = MaterialGrisallaMundo4("M4_Polvo_Oficina", 0.84f, 3, solo: false);

            // Texturas y materiales de placas impresas y nombres pintados a pincel.
            PrepararTexturasYMaterialesGraficosMundo4();

            var ranuras = PrepararMapaRanuras(m);
            foreach (FichaModeloMundo4 ficha in CatalogoModelosMundo4)
                ConfigurarImportadorMundo4(ficha);

            AssetDatabase.Refresh();

            foreach (FichaModeloMundo4 ficha in CatalogoModelosMundo4)
                prefabsMundo4[ficha.NombrePrefab] = CrearPrefabMundo4(ficha, ranuras);
        }

        static Dictionary<string, Material> PrepararMapaRanuras(MaterialesBase m)
        {
            Material O(string nombre, Material respaldo) => FabricaDeModelos.MaterialModelo(nombre) ?? respaldo;
            return new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase)
            {
                ["hierro"] = O("Modelo_Hierro", m.Tinta),
                ["piedra"] = O("Modelo_Piedra", m.Medio),
                ["piedra_clara"] = O("Modelo_Piedra_Clara", m.Claro),
                ["madera"] = O("Modelo_Madera", m.Mostrador),
                ["madera_oscura"] = O("Modelo_Madera_Oscura", m.Oscuro),
                ["vidrio"] = O("Modelo_Vidrio", m.Papel),
                ["cuerda"] = O("Modelo_Cuerda", m.Tinta),
                ["tela"] = O("Modelo_Tela", m.Toldo),
                ["tela_toldo"] = m.Toldo,
                ["agua"] = O("Modelo_Agua", m.Mar),
            };
        }

        static void ConfigurarImportadorMundo4(FichaModeloMundo4 ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX del Mundo 4: " + ficha.RutaFbx);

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

        static GameObject CrearPrefabMundo4(FichaModeloMundo4 ficha, Dictionary<string, Material> ranuras)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar FBX del Mundo 4: " + ficha.RutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX del Mundo 4 no tiene mallas: " + ficha.RutaFbx);

            var raiz = new GameObject(ficha.NombrePrefab);
            if (filtros.Length == 1)
            {
                MeshFilter mf = filtros[0];
                MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                raiz.AddComponent<MeshRenderer>().sharedMaterials = ResolverRanuras(mrOrigen.sharedMaterials, ranuras);
            }
            else
            {
                foreach (MeshFilter mf in filtros)
                {
                    MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                    var parte = new GameObject(mf.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.localPosition = mf.transform.localPosition;
                    parte.transform.localRotation = mf.transform.localRotation;
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    parte.AddComponent<MeshRenderer>().sharedMaterials = ResolverRanuras(mrOrigen.sharedMaterials, ranuras);
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (ConstruirModelos.CajaColision c in ficha.Colisiones)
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

        static Material[] ResolverRanuras(Material[] origen, Dictionary<string, Material> ranuras)
        {
            if (origen == null || origen.Length == 0)
                return new[] { ranuras["piedra"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string nombre = origen[i] ? origen[i].name : "";
                int punto = nombre.IndexOf('.');
                if (punto > 0) nombre = nombre.Substring(0, punto);
                nombre = nombre.Trim().ToLowerInvariant();
                salida[i] = ranuras.TryGetValue(nombre, out Material mat) ? mat : ranuras["piedra"];
            }
            return salida;
        }

        static Transform InstanciarPrefabMundo4(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true)
        {
            if (!prefabsMundo4.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + nombrePrefab + ".prefab");
                if (!prefab) throw new InvalidOperationException("Falta el prefab del Mundo 4: " + nombrePrefab);
                prefabsMundo4[nombrePrefab] = prefab;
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

        static Mesh ObtenerMallaPrefabMundo4(string nombrePrefab)
        {
            if (!prefabsMundo4.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + nombrePrefab + ".prefab");
            return prefab ? prefab.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;
        }

        static Material MaterialGrisallaMundo4(string nombre, float valor, int pigmento, bool solo = false)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find(ConstruirModelos.ShaderGrisalla);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetFloat("_Valor", valor);
            mat.SetFloat("_Pigmento", pigmento);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetVector("_Franjas", Vector4.zero);
            mat.SetFloat("_SoloConColor", solo ? 1f : 0f);
            if (solo) mat.EnableKeyword("_SOLOCONCOLOR_ON");
            else mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
