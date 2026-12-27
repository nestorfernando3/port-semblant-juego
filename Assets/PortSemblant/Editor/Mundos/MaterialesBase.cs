using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Materiales pictóricos, mallas de silueta y constructores compartidos por todos los mundos.
    /// </summary>
    public sealed class MaterialesBase
    {
        public const string CarpetaEscenas = "Assets/PortSemblant/Escenas/";
        public const string CarpetaMateriales = "Assets/PortSemblant/Materiales/";
        public const string CarpetaMallas = "Assets/PortSemblant/Mallas/";

        public Material Papel { get; private set; }
        public Material Claro { get; private set; }
        public Material Medio { get; private set; }
        public Material Oscuro { get; private set; }
        public Material Tinta { get; private set; }
        public Material Mar { get; private set; }
        public Material Impreso { get; private set; }
        public Material ImpresoClaro { get; private set; }
        public Material ImpresoBlanco { get; private set; }
        public Material ImpresoNegro { get; private set; }

        public Material Toldo { get; private set; }
        public Material Mostrador { get; private set; }
        public Material Ropa { get; private set; }
        public Material Piel { get; private set; }
        public Material Pescado { get; private set; }
        public Material Red { get; private set; }

        public Material TablaS { get; private set; }
        public Material PezS { get; private set; }
        public Material OlaS { get; private set; }
        public Material CuerdaS { get; private set; }
        public Material OjoS { get; private set; }
        public Material PupilaS { get; private set; }
        public Material AcentoS { get; private set; }

        public Mesh MallaPez { get; private set; }
        public Mesh MallaOla { get; private set; }

        public MaterialesBase()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            Papel = Gris("Gris_1_Papel", 0.95f);
            Claro = Gris("Gris_2_Claro", 0.74f);
            Medio = Gris("Gris_3_Medio", 0.52f);
            Oscuro = Gris("Gris_4_Oscuro", 0.30f);
            Tinta = Gris("Gris_5_Tinta", 0.14f);
            Mar = Gris("Gris_Mar", 0.42f);
            Mar.SetFloat("_Deriva", 0.12f);

            Impreso = CrearImpreso("Impreso_Carmin", PaletaImpresa.Carmin);
            ImpresoClaro = CrearImpreso("Impreso_Mostaza", PaletaImpresa.Mostaza);
            ImpresoBlanco = CrearImpreso("Impreso_Crema", PaletaImpresa.Crema);
            ImpresoNegro = CrearImpreso("Impreso_Negro", PaletaImpresa.Negro);

            Toldo = Gris("Puesto_Toldo", 0.52f, 0, franjas: new Vector2(7f, 0f));
            Mostrador = Gris("Puesto_Mostrador", 0.74f, 1);
            Ropa = Gris("Puesto_Ropa", 0.42f, 2);
            // La gente se tiñe con la paleta, como los cuerpos de «Baile».
            Piel = Gris("Puesto_Cabeza", 0.72f, 2);
            // Mercancía y acento de letreros rehechos llevan el acento puro (_Pigmento = 2).
            Pescado = Gris("Puesto_Pescado", 0.50f, 2);
            Red = Gris("Puesto_Red", 0.40f, 1);

            TablaS = Gris("Rehecho_Tabla", 0.90f, 3, solo: true);
            PezS = Gris("Rehecho_Pez", 0.55f, 2, solo: true);
            OlaS = Gris("Rehecho_Ola", 0.60f, 0, solo: true);
            CuerdaS = Gris("Rehecho_Cuerda", 0.12f, 3, solo: true);
            OjoS = Gris("Rehecho_Ojo", 1f, 3, propio: Color.white, solo: true);
            PupilaS = Gris("Rehecho_Pupila", 0.05f, 3, propio: new Color(0.05f, 0.05f, 0.06f), solo: true);
            AcentoS = Gris("Rehecho_Acento", 0.62f, 2, solo: true);

            MallaPez = Silueta("Pez", u =>
            {
                float cuerpo = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u / 0.80f) * Mathf.PI), 0.75f) * 0.40f;
                float cola = Mathf.SmoothStep(0f, 1f, (u - 0.74f) / 0.26f) * 0.38f + 0.05f;
                float medio = u < 0.77f ? Mathf.Max(cuerpo, u > 0.4f ? 0.05f : 0f) : cola;
                float pulso = Mathf.Sin(u * 17f) * 0.012f;
                return (medio + pulso, -medio * 0.92f + pulso);
            });
            MallaOla = Silueta("Ola", u =>
            {
                float y = Mathf.Sin(u * Mathf.PI * 5f) * 0.32f, g = 0.05f + Mathf.Sin(u * Mathf.PI) * 0.22f;
                return (y + g, y - g);
            });
        }

        public static Scene NuevaEscena() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        public static void GuardarEscena(Scene escena, string nombre)
        {
            if (!EditorSceneManager.SaveScene(escena, CarpetaEscenas + nombre + ".unity"))
                throw new IOException("No se pudo guardar la escena " + nombre);
        }

        public static T GuardarDatos<T>(string ruta, Action<T> rellenar) where T : ScriptableObject
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (!existente)
            {
                existente = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(existente, ruta);
            }
            rellenar(existente);
            EditorUtility.SetDirty(existente);
            return existente;
        }

        public static Transform Contenedor(string nombre, Transform padre)
        {
            Transform t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            return t;
        }

        public static Transform Caja(string nombre, Transform padre, float x, float y, float z, float ancho, float alto, float fondo, Material m, bool colision = true) =>
            Pieza(PrimitiveType.Cube, nombre, padre, new Vector3(x, y, z), new Vector3(ancho, alto, fondo), m, colision);

        public static Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material m, bool colision)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posicion;
            go.transform.localScale = escala;
            return go.transform;
        }

        public static void Limite(string nombre, Transform padre, float x, float z, float ancho, float fondo)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre);
            go.transform.position = new Vector3(x, 1.5f, z);
            go.AddComponent<BoxCollider>().size = new Vector3(ancho, 4f, fondo);
        }

        public static void CrearEncuadre(
            string nombre, Transform padre,
            Vector3 centroVolumen, Vector3 tamanoVolumen, Vector3 ancla,
            Vector3 posicionCamara, Vector3 mirada, float fov, Vector2 margen, int orden)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<Encuadre>().Preparar(centroVolumen, tamanoVolumen, ancla, posicionCamara, mirada, fov, margen, orden);
        }

        public static ZonaDeColor Zona(Transform padre, string nombre, Vector3 origen, float alcance, GameObject signo, Renderer[] impresos, params Color[] paleta)
        {
            var go = new GameObject("Zona de color · " + nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = origen;
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(signo, impresos, paleta, alcance);
            return z;
        }

        public static Renderer[] ImpresosDe(Transform raiz) =>
            raiz.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.sharedMaterial && r.sharedMaterial.shader.name == "PortSemblant/Impreso")
                .ToArray();

        public void Pez(Transform padre, Vector3 pos, float giro, float escala)
        {
            Malla("Pez", padre, MallaPez, pos, giro, Vector3.one * escala, PezS);
            Vector3 ojo = pos + Quaternion.Euler(0f, 0f, giro) * new Vector3(-0.62f, 0.07f, 0f) * escala;
            Pieza(PrimitiveType.Sphere, "Ojo", padre, ojo + Vector3.forward * 0.012f, new Vector3(0.24f, 0.26f, 0.03f) * Mathf.Max(escala, 0.42f), OjoS, false);
            Pieza(PrimitiveType.Sphere, "Pupila", padre, ojo + Vector3.forward * 0.024f, new Vector3(0.09f, 0.11f, 0.02f) * Mathf.Max(escala, 0.42f), PupilaS, false);
        }

        public static Transform Malla(string nombre, Transform padre, Mesh malla, Vector3 pos, float giro, Vector3 escala, Material m)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, 0f, giro));
            go.transform.localScale = escala;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go.transform;
        }

        public static Mesh Silueta(string nombre, Func<float, (float arriba, float abajo)> forma)
        {
            const int n = 60;
            var v = new Vector3[(n + 1) * 2];
            var tri = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n;
                (float arriba, float abajo) = forma(u);
                v[i * 2] = new Vector3(u * 2f - 1f, arriba, 0f);
                v[i * 2 + 1] = new Vector3(u * 2f - 1f, abajo, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, q = i * 6;
                tri[q] = a; tri[q + 1] = a + 1; tri[q + 2] = a + 2;
                tri[q + 3] = a + 1; tri[q + 4] = a + 3; tri[q + 5] = a + 2;
            }
            var normales = new Vector3[v.Length];
            Array.Fill(normales, Vector3.forward);
            var m = new Mesh { name = nombre, vertices = v, triangles = tri, normals = normales };
            m.RecalculateBounds();
            Directory.CreateDirectory(CarpetaMallas);
            string ruta = CarpetaMallas + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa) { AssetDatabase.CreateAsset(m, ruta); return m; }
            EditorUtility.CopySerialized(m, previa);
            return previa;
        }

        public static Material Gris(string nombre, float valor, int pigmento = 3, Color? propio = null, Vector2 franjas = default, bool solo = false)
        {
            Material m = Cargar(nombre, "PortSemblant/Grisalla");
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", franjas);
            m.SetFloat("_SoloConColor", solo ? 1f : 0f);
            if (solo) m.EnableKeyword("_SOLOCONCOLOR_ON");
            else m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material CrearImpreso(string nombre, Color color)
        {
            Material m = Cargar(nombre, "PortSemblant/Impreso");
            m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        public const string CarpetaLaminas = "Assets/PortSemblant/Texturas/Laminas/";

        /// <summary>Lámina dibujada por <c>Tools/laminas/laminas.py</c>, con importación nítida a distancia.</summary>
        public static Texture2D TexturaLamina(string lamina)
        {
            string ruta = CarpetaLaminas + lamina + ".png";
            if (AssetImporter.GetAtPath(ruta) is not TextureImporter imp)
                throw new FileNotFoundException("Falta la lámina impresa", ruta);
            if (imp.anisoLevel != 8 || imp.filterMode != FilterMode.Trilinear || imp.wrapMode != TextureWrapMode.Clamp
                || imp.npotScale != TextureImporterNPOTScale.None || imp.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                imp.sRGBTexture = true;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 8;
                imp.filterMode = FilterMode.Trilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        public static Material MaterialLamina(string lamina)
        {
            Directory.CreateDirectory(CarpetaMateriales + "Laminas");
            Material m = Cargar("Laminas/Lamina_" + lamina, "PortSemblant/Impreso");
            m.SetColor("_Color", Color.white);
            m.SetTexture("_MainTex", TexturaLamina(lamina));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Pega una lámina impresa sobre la cara de una placa. <paramref name="haciaAtras"/> la pone en la cara -Z local.
        /// </summary>
        public static Transform Lamina(Transform placa, string lamina, bool haciaAtras = false)
        {
            const float separacion = 0.004f;
            float z = 0.5f + separacion / Mathf.Max(0.001f, placa.localScale.z);
            Transform cara = Pieza(PrimitiveType.Quad, "Lamina_" + lamina, placa,
                new Vector3(0f, 0f, haciaAtras ? -z : z), Vector3.one, MaterialLamina(lamina), false);
            cara.localRotation = Quaternion.Euler(0f, haciaAtras ? 0f : 180f, 0f);
            return placa;
        }

        public static Material Cargar(string nombre, string shader)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = Shader.Find(shader);
            return m;
        }
    }
}
