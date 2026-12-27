using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Fábrica compartida que conecta los prefabs de <c>Modelos/Prefabs/</c> con las escenas de los mundos,
    /// aplica materiales compartidos con instanciado GPU y construye piezas auxiliares de ambientación.
    /// </summary>
    public static class FabricaDeModelos
    {
        public const string CarpetaPrefabs = ConstruirModelos.CarpetaPrefabs;
        public const string CarpetaMateriales = ConstruirModelos.CarpetaMateriales;

        static readonly Dictionary<string, GameObject> cachePrefabs = new(StringComparer.Ordinal);
        static readonly Dictionary<string, Material> cacheMateriales = new(StringComparer.Ordinal);

        public static Func<Transform, string, MaterialesBase, Transform> FabricaPuesto { get; set; }
        public static Func<Transform, string, Vector3, bool, MaterialesBase, Transform> FabricaCesta { get; set; }
        public static Func<Transform, Vector3, float, MaterialesBase, Transform> FabricaCartelPrologo { get; set; }

        /// <summary>
        /// Garantiza que todos los materiales compartidos de los modelos usan instanciado GPU
        /// y el canal <c>_Pigmento</c> adecuado: acento puro en mercancía, carpintería en tono cálido y estructura en fondo.
        /// </summary>
        public static void PrepararMaterialesCompartidos()
        {
            cachePrefabs.Clear();
            cacheMateriales.Clear();

            // Estructura (fondo, _Pigmento = 3)
            ActualizarMaterialModelo("Modelo_Hierro", 0.16f, 3);
            ActualizarMaterialModelo("Modelo_Piedra", 0.52f, 3);
            ActualizarMaterialModelo("Modelo_Piedra_Clara", 0.72f, 3);
            ActualizarMaterialModelo("Modelo_Humo", 0.94f, 3);
            ActualizarMaterialModelo("Modelo_Vidrio", 0.82f, 3);
            ActualizarMaterialModelo("Modelo_Madera_Estructura", 0.72f, 3);

            // Carpintería de puestos, cajas, cuerdas y redes (_Pigmento = 1)
            ActualizarMaterialModelo("Modelo_Madera", 0.72f, 1);
            ActualizarMaterialModelo("Modelo_Madera_Oscura", 0.34f, 1);
            ActualizarMaterialModelo("Modelo_Cuerda", 0.56f, 1);
            ActualizarMaterialModelo("Modelo_Red", 0.40f, 1);

            // Toldos, lonas, agua y hielo (_Pigmento = 0)
            ActualizarMaterialModelo("Modelo_Tela", 0.58f, 0);
            ActualizarMaterialModelo("Modelo_Tela_Toldo", 0.52f, 0, franjas: new Vector2(1.45f, 0f));
            ActualizarMaterialModelo("Modelo_Hielo", 0.92f, 0);
            ActualizarMaterialModelo("Modelo_Agua", 0.85f, 0, deriva: 0.08f);

            // Mercancía protagonista con acento puro (_Pigmento = 2)
            ActualizarMaterialModelo("Modelo_Pescado", 0.50f, 2);

            // Ojos de pez en blanco papel y tinta (solo en peces)
            ActualizarMaterialModelo("Modelo_Ojo", 0.95f, 3, propio: Color.white);
            ActualizarMaterialModelo("Modelo_Pupila", 0.08f, 3, propio: new Color(0.05f, 0.05f, 0.06f, 1f));
        }

        public static Material MaterialModelo(string nombre)
        {
            if (cacheMateriales.TryGetValue(nombre, out Material existente) && existente)
                return existente;

            Material cargado = AssetDatabase.LoadAssetAtPath<Material>(CarpetaMateriales + nombre + ".mat");
            if (cargado) cacheMateriales[nombre] = cargado;
            return cargado;
        }

        public static string NombrePrefabDePuesto(string nombrePuesto) => nombrePuesto switch
        {
            "Seca el pescado" => "Puesto_Secadero",
            "Lo trae vivo" => "Puesto_Estanque",
            "Lo fríe" => "Puesto_Fogon",
            "Solo vende hielo" => "Puesto_Hielo",
            _ => null,
        };

        public static GameObject CargarPrefab(string nombrePrefab)
        {
            if (string.IsNullOrEmpty(nombrePrefab)) return null;
            if (cachePrefabs.TryGetValue(nombrePrefab, out GameObject enCache) && enCache)
                return enCache;

            string ruta = CarpetaPrefabs + nombrePrefab + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!prefab)
                throw new InvalidOperationException("Falta el prefab de modelo: " + ruta);
            cachePrefabs[nombrePrefab] = prefab;
            return prefab;
        }

        public static Transform InstanciarPrefab(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true,
            bool maderaComoEstructura = false)
        {
            GameObject prefab = CargarPrefab(nombrePrefab);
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

            if (!proyectarSombra || maderaComoEstructura)
            {
                Material maderaEst = maderaComoEstructura ? MaterialModelo("Modelo_Madera_Estructura") : null;
                Material maderaPuesto = maderaComoEstructura ? MaterialModelo("Modelo_Madera") : null;

                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!proyectarSombra)
                        r.shadowCastingMode = ShadowCastingMode.Off;

                    if (maderaComoEstructura && maderaEst && maderaPuesto)
                    {
                        Material[] mats = r.sharedMaterials;
                        bool cambio = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == maderaPuesto)
                            {
                                mats[i] = maderaEst;
                                cambio = true;
                            }
                        }
                        if (cambio) r.sharedMaterials = mats;
                    }
                }
            }

            return go.transform;
        }

        // ---- Puestos del mercado ----

        public static Transform PuestoBase(Transform padre, string nombre, MaterialesBase m)
        {
            if (FabricaPuesto != null) return FabricaPuesto(padre, nombre, m);

            Transform p = MaterialesBase.Contenedor("Puesto: " + nombre, padre);
            string nombrePrefab = NombrePrefabDePuesto(nombre);
            if (!string.IsNullOrEmpty(nombrePrefab))
            {
                InstanciarPrefab(nombrePrefab, p, Vector3.zero);
                return p;
            }

            // Puesto sin prefab de pescado (como «Desarrollo: Los toldos»): carpintería limpia con materiales compartidos.
            Material madera = MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material maderaOsc = MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;
            Material hierro = MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material toldoMat = MaterialModelo("Modelo_Tela_Toldo") ?? m.Toldo;

            MaterialesBase.Caja("Mostrador", p, 0f, 0.5f, 0.7f, 4.4f, 1f, 1f, madera);
            MaterialesBase.Caja("ZocaloMostrador", p, 0f, 0.08f, 0.7f, 4.48f, 0.16f, 1.06f, maderaOsc, false);
            MaterialesBase.Caja("TapaMostrador", p, 0f, 0.99f, 0.7f, 4.54f, 0.07f, 1.08f, madera, false);
            MaterialesBase.Caja("Poste", p, -2.2f, 1.5f, 1.1f, 0.12f, 3.0f, 0.12f, hierro);
            MaterialesBase.Caja("Poste", p, 2.2f, 1.5f, 1.1f, 0.12f, 3.0f, 0.12f, hierro);
            MaterialesBase.Caja("PosteTraseroIzq", p, -2.15f, 1.68f, -0.72f, 0.10f, 3.36f, 0.10f, hierro, false);
            MaterialesBase.Caja("PosteTraseroDer", p, 2.15f, 1.68f, -0.72f, 0.10f, 3.36f, 0.10f, hierro, false);
            MaterialesBase.Caja("VigaToldoFrente", p, 0f, 2.86f, 1.1f, 4.56f, 0.08f, 0.09f, hierro, false);
            // Termina en z <= 1.62 para no invadir jamás el plano de la cenefa (z = 1.75).
            Transform toldo = MaterialesBase.Caja("Toldo", p, 0f, 3.12f, 0.45f, 4.8f, 0.08f, 2.34f, toldoMat, false);
            toldo.localRotation = Quaternion.Euler(14f, 0f, 0f);
            return p;
        }

        // ---- Estructura del Mercado de Hierro ----

        public static Transform ColumnaAlta(Transform padre, Vector3 posLocal) =>
            InstanciarPrefab("Mercado_Columna_Alta", padre, posLocal);

        public static Transform ColumnaBaja(Transform padre, Vector3 posLocal) =>
            InstanciarPrefab("Mercado_Columna_Baja", padre, posLocal);

        public static Transform ArcoMercado(Transform padre, Vector3 posLocal) =>
            InstanciarPrefab("Mercado_Arco", padre, posLocal);

        public static Transform CubiertaMercado(Transform padre, Vector3 posLocal, float giroY) =>
            InstanciarPrefab("Mercado_Cubierta", padre, posLocal, giroY, maderaComoEstructura: true);

        public static Transform VigaMercado(Transform padre, Vector3 posLocal) =>
            InstanciarPrefab("Mercado_Viga", padre, posLocal);

        // ---- Piezas del Muelle ----

        public static Transform Barco(Transform padre, Vector3 posLocal, float giroY, bool proyectarSombra = true) =>
            InstanciarPrefab("Muelle_Barco", padre, posLocal, giroY, proyectarSombra: proyectarSombra);

        public static Transform Almacen(Transform padre, Vector3 posLocal, float giroY) =>
            InstanciarPrefab("Muelle_Almacen", padre, posLocal, giroY);

        public static Transform Bolardo(Transform padre, Vector3 posLocal, float giroY = 0f) =>
            InstanciarPrefab("Muelle_Bolardo", padre, posLocal, giroY);

        public static Transform Pilote(Transform padre, Vector3 posLocal, float giroY = 0f, bool conColision = true) =>
            InstanciarPrefab("Muelle_Pilote", padre, posLocal, giroY, conColision: conColision);

        public static Transform TablonesEmbarcadero(Transform padre, Vector3 posLocal, string nombreObjeto) =>
            InstanciarPrefab("Muelle_Tablones", padre, posLocal, 0f, nombreObjeto);

        public static Transform Cajas(Transform padre, Vector3 posLocal, float giroY = 0f, bool conColision = true) =>
            InstanciarPrefab("Muelle_Cajas", padre, posLocal, giroY, conColision: conColision);

        public static Transform Red(Transform padre, Vector3 posLocal, float giroY = 0f, string nombreObjeto = null) =>
            InstanciarPrefab("Muelle_Red", padre, posLocal, giroY, nombreObjeto, conColision: false);

        public static Transform Farol(Transform padre, Vector3 posLocal, float giroY = 0f, bool conColision = true) =>
            InstanciarPrefab("Muelle_Farol", padre, posLocal, giroY, conColision: conColision);

        // ---- Colinas del fondo (cuerpo acostado) ----

        public static Transform ColinasDeFondo(Transform padre, Vector3 centroCordillera)
        {
            Transform colinas = MaterialesBase.Contenedor("Colinas", padre);
            colinas.localPosition = centroCordillera;
            InstanciarPrefab("Colina_Oeste", colinas, ConstruirModelos.PosColinaOeste, 0f, conColision: false, proyectarSombra: false);
            InstanciarPrefab("Colina_Centro", colinas, ConstruirModelos.PosColinaCentro, 0f, conColision: false, proyectarSombra: false);
            InstanciarPrefab("Colina_Este", colinas, ConstruirModelos.PosColinaEste, 0f, conColision: false, proyectarSombra: false);
            return colinas;
        }

        // ---- Pescados ----

        public static Transform Pescado(Transform padre, string nombrePrefab, Vector3 posLocal, float giroY = 0f) =>
            InstanciarPrefab(nombrePrefab, padre, posLocal, giroY, conColision: false, proyectarSombra: false);

        // ---- Cestas, hielo, sogas y prólogo ----

        public static Transform Cesta(Transform padre, string nombre, Vector3 pos, bool conMarYGaviotas, MaterialesBase m)
        {
            if (FabricaCesta != null) return FabricaCesta(padre, nombre, pos, conMarYGaviotas, m);

            Material madera = MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material maderaOsc = MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;
            Material cuerda = MaterialModelo("Modelo_Cuerda") ?? m.Tinta;

            Transform c = MaterialesBase.Contenedor(nombre, padre);
            c.localPosition = pos;
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "CuerpoCesta", c, new Vector3(0f, 0.42f, 0f), new Vector3(1.12f, 0.42f, 1.12f), madera, true);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "AroMedioCesta", c, new Vector3(0f, 0.42f, 0f), new Vector3(1.18f, 0.05f, 1.18f), maderaOsc, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "BordeCesta", c, new Vector3(0f, 0.84f, 0f), new Vector3(1.24f, 0.06f, 1.24f), cuerda, false);
            MaterialesBase.Caja("AsaIzq", c, -0.60f, 0.86f, 0f, 0.14f, 0.14f, 0.07f, cuerda, false);
            MaterialesBase.Caja("AsaDer", c, 0.60f, 0.86f, 0f, 0.14f, 0.14f, 0.07f, cuerda, false);

            if (conMarYGaviotas)
            {
                // Pescado esculpido sobre hielo y pescado vivo + tres gaviotas encima: la diferencia se lee sin texto.
                Pescado(c, "Pez_Sobre_Hielo", new Vector3(-0.08f, 0.80f, -0.05f), 22f);
                Pescado(c, "Pez_Vivo", new Vector3(0.14f, 0.82f, 0.12f), -28f);

                Gaviota(c, new Vector3(-0.35f, 1.48f, -0.05f), 14f, 1.0f, m);
                Gaviota(c, new Vector3(0.28f, 1.72f, 0.12f), -18f, 1.15f, m);
                Gaviota(c, new Vector3(-0.02f, 1.98f, -0.18f), 6f, 0.92f, m);
            }
            return c;
        }

        /// <summary>Cesta de oficio para agrupar junto a puestos y almacenes.</summary>
        public static Transform CestaDeOficio(
            Transform padre, Vector3 posLocal, float giroY, MaterialesBase m,
            string prefabPescado = null, bool conColision = false)
        {
            Material madera = MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material maderaOsc = MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;
            Material cuerda = MaterialModelo("Modelo_Cuerda") ?? m.Tinta;

            Transform c = MaterialesBase.Contenedor("Cesta de oficio", padre);
            c.localPosition = posLocal;
            c.localRotation = Quaternion.Euler(0f, giroY, 0f);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Cuerpo", c, new Vector3(0f, 0.27f, 0f), new Vector3(0.68f, 0.27f, 0.68f), madera, conColision);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Zuncho", c, new Vector3(0f, 0.27f, 0f), new Vector3(0.72f, 0.04f, 0.72f), maderaOsc, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Borde", c, new Vector3(0f, 0.54f, 0f), new Vector3(0.76f, 0.045f, 0.76f), cuerda, false);

            if (!string.IsNullOrEmpty(prefabPescado))
                Pescado(c, prefabPescado, new Vector3(0f, 0.52f, 0f), 18f);

            return c;
        }

        /// <summary>Bloques de hielo agrupados junto al puesto de hielo o de pescado fresco.</summary>
        public static Transform PilaDeHielo(Transform padre, Vector3 posLocal, float giroY, MaterialesBase m)
        {
            Material hielo = MaterialModelo("Modelo_Hielo") ?? m.Papel;
            Material maderaOsc = MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            Transform g = MaterialesBase.Contenedor("Pila de hielo", padre);
            g.localPosition = posLocal;
            g.localRotation = Quaternion.Euler(0f, giroY, 0f);
            MaterialesBase.Caja("TarimaHielo", g, 0f, 0.06f, 0f, 1.05f, 0.12f, 0.85f, maderaOsc, false);
            MaterialesBase.Caja("BloqueA", g, -0.22f, 0.30f, -0.05f, 0.46f, 0.36f, 0.44f, hielo, false).localRotation = Quaternion.Euler(4f, 12f, -6f);
            MaterialesBase.Caja("BloqueB", g, 0.24f, 0.27f, 0.08f, 0.42f, 0.30f, 0.40f, hielo, false).localRotation = Quaternion.Euler(-5f, -18f, 8f);
            MaterialesBase.Caja("BloqueC", g, 0.02f, 0.58f, -0.02f, 0.38f, 0.32f, 0.36f, hielo, false).localRotation = Quaternion.Euler(8f, 26f, -12f);
            return g;
        }

        /// <summary>Rollo de soga de cáñamo apoyado en el suelo junto a cajas o puestos.</summary>
        public static Transform RolloDeSoga(Transform padre, Vector3 posLocal, float giroY, MaterialesBase m)
        {
            Material cuerda = MaterialModelo("Modelo_Cuerda") ?? m.Tinta;

            Transform s = MaterialesBase.Contenedor("Rollo de soga", padre);
            s.localPosition = posLocal;
            s.localRotation = Quaternion.Euler(0f, giroY, 0f);
            for (int i = 0; i < 3; i++)
            {
                float r = 0.54f - i * 0.08f;
                Transform aro = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Vuelta_" + i, s,
                    new Vector3(i * 0.02f, 0.045f + i * 0.07f, -i * 0.015f),
                    new Vector3(r, 0.038f, r), cuerda, false);
                aro.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return s;
        }

        public static void Gaviota(Transform padre, Vector3 pos, float giroY, float escala, MaterialesBase m)
        {
            Transform g = MaterialesBase.Contenedor("Gaviota", padre);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, giroY, 0f);
            g.localScale = Vector3.one * escala;
            MaterialesBase.Pieza(PrimitiveType.Sphere, "CuerpoGaviota", g, Vector3.zero, new Vector3(0.26f, 0.14f, 0.42f), m.Papel, false);
            Transform alaI = MaterialesBase.Caja("AlaIzq", g, -0.26f, 0.08f, 0f, 0.44f, 0.035f, 0.16f, m.Papel, false);
            alaI.localRotation = Quaternion.Euler(0f, 0f, 24f);
            Transform alaD = MaterialesBase.Caja("AlaDer", g, 0.26f, 0.08f, 0f, 0.44f, 0.035f, 0.16f, m.Papel, false);
            alaD.localRotation = Quaternion.Euler(0f, 0f, -24f);
            MaterialesBase.Caja("PuntaIzq", g, -0.45f, 0.15f, 0f, 0.12f, 0.03f, 0.12f, m.Tinta, false).localRotation = Quaternion.Euler(0f, 0f, 14f);
            MaterialesBase.Caja("PuntaDer", g, 0.45f, 0.15f, 0f, 0.12f, 0.03f, 0.12f, m.Tinta, false).localRotation = Quaternion.Euler(0f, 0f, -14f);
        }

        /// <summary>Pared iluminada del prólogo con el cartel impreso de la figura de círculo cerrado.</summary>
        public static Transform CartelPrologo(Transform padre, Vector3 posicion, float giroY, MaterialesBase m)
        {
            if (FabricaCartelPrologo != null) return FabricaCartelPrologo(padre, posicion, giroY, m);

            Material piedra = MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Material hierro = MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            Transform raiz = MaterialesBase.Contenedor("Prólogo: Cartel de círculo cerrado", padre);
            raiz.localPosition = posicion;
            raiz.localRotation = Quaternion.Euler(0f, giroY, 0f);

            // Plataforma sobre pilotes junto al embarcadero (fuera del paso central) y única pared iluminada.
            MaterialesBase.Caja("BasePared", raiz, 0f, -0.55f, 0f, 3.6f, 1.1f, 1.4f, piedra, false);
            Pilote(raiz, new Vector3(-1.55f, -2.55f, 0.25f), 14f, conColision: false);
            Pilote(raiz, new Vector3(1.55f, -2.55f, 0.25f), -22f, conColision: false);
            MaterialesBase.Caja("ParedIluminada", raiz, 0f, 2.0f, 0.25f, 3.4f, 4.0f, 0.35f, m.Papel, false);
            MaterialesBase.Caja("MarcoIzq", raiz, -1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            MaterialesBase.Caja("MarcoDer", raiz, 1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            MaterialesBase.Caja("AleroFarol", raiz, 0f, 4.08f, -0.15f, 3.7f, 0.18f, 1.15f, hierro, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "FarolPrologo", raiz, new Vector3(0f, 3.82f, -0.45f), new Vector3(0.32f, 0.36f, 0.32f), m.Papel, false);
            Farol(raiz, new Vector3(-2.18f, 0f, -0.35f), 58f, conColision: false);

            // Cartel impreso de Le Catalogue mirando hacia -Z (hacia la figura que llega por el embarcadero).
            Transform cartel = MaterialesBase.Contenedor("CartelImpresoFigura", raiz);
            cartel.localPosition = new Vector3(0f, 2.05f, 0.02f);

            MaterialesBase.Lamina(MaterialesBase.Caja("BordeCartel", cartel, 0f, 0f, 0f, 1.95f, 2.75f, 0.04f, m.Impreso, false), "cartel_figure", haciaAtras: true);
            return raiz;
        }

        static void ActualizarMaterialModelo(
            string nombre, float valor, int pigmento,
            Vector2 franjas = default, float deriva = 0f, Color? propio = null)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader shader = Shader.Find(ConstruirModelos.ShaderGrisalla);
            if (!shader) return;

            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Deriva", deriva);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", franjas);
            m.SetFloat("_SoloConColor", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cacheMateriales[nombre] = m;
        }
    }

    /// <summary>
    /// Punto de enganche para los personajes de todos los mundos y del regreso.
    /// Usa el prefab del personaje cuando existe para su <c>idPersona</c>; si falta, mantiene el volumen
    /// provisional y registra un aviso cuando corresponde.
    /// </summary>
    public static class MontarPersonajes
    {
        public const string CarpetaPersonajes = "Assets/PortSemblant/Personajes";

        static readonly Dictionary<string, string> prefabsRegistrados = new(StringComparer.Ordinal);

        public static Func<Transform, string, Vector3, float, Vector3, float, MaterialesBase, HabitanteEnEscena> FabricaHabitante { get; set; }

        /// <summary>Cuando es cierto (por ejemplo al construir Regreso), avisa por consola si falta el prefab de un idPersona.</summary>
        public static bool AvisarSiFaltaPrefab { get; set; }

        public static void RegistrarPrefab(string idPersona, string rutaPrefab)
        {
            if (string.IsNullOrWhiteSpace(idPersona)) return;
            if (string.IsNullOrWhiteSpace(rutaPrefab)) prefabsRegistrados.Remove(idPersona);
            else prefabsRegistrados[idPersona] = rutaPrefab;
        }

        public static string ResolverRutaPrefab(string idPersona, out RolPersonaje? rolOverride, out float semillaOverride, out bool esperadoEnProyecto)
        {
            rolOverride = null;
            semillaOverride = 1f;
            esperadoEnProyecto = false;
            if (string.IsNullOrWhiteSpace(idPersona)) return null;

            if (prefabsRegistrados.TryGetValue(idPersona, out string rutaReg))
            {
                esperadoEnProyecto = true;
                return rutaReg;
            }

            switch (idPersona)
            {
                case "quien-seca":
                    rolOverride = RolPersonaje.SecaPescado; semillaOverride = 1.7f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/QuienSeca.prefab";
                case "quien-pesca":
                    rolOverride = RolPersonaje.TraeVivo; semillaOverride = 9.7f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/QuienTraeVivo.prefab";
                case "quien-lo-trae-vivo":
                    rolOverride = RolPersonaje.TraeVivo; semillaOverride = 4.3f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/QuienTraeVivo.prefab";
                case "quien-frie":
                    rolOverride = RolPersonaje.FriePescado; semillaOverride = 7.9f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/QuienFrie.prefab";
                case "quien-vende-hielo":
                    rolOverride = RolPersonaje.VendeHielo; semillaOverride = 11.1f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/QuienVendeHielo.prefab";
                case "quien-recoge-cestas":
                    rolOverride = RolPersonaje.TranseunteMochila; semillaOverride = 19.4f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/TranseunteMochila.prefab";
                case "quien-tiende-toldo":
                    rolOverride = RolPersonaje.TranseunteParaguas; semillaOverride = 15.6f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/TranseunteParaguas.prefab";
                case "vecina-la-que-vende":
                    rolOverride = RolPersonaje.TranseunteParaguas; semillaOverride = 31.4f; esperadoEnProyecto = true;
                    return CarpetaPersonajes + "/TranseunteParaguas.prefab";
            }

            if (idPersona.StartsWith("vecino-toldo-", StringComparison.Ordinal))
            {
                esperadoEnProyecto = true;
                bool primero = idPersona.Contains("40");
                rolOverride = primero ? RolPersonaje.TranseunteMochila : RolPersonaje.TranseunteParaguas;
                semillaOverride = primero ? 23.1f : 27.3f;
                return CarpetaPersonajes + (primero ? "/TranseunteMochila.prefab" : "/TranseunteParaguas.prefab");
            }

            if (DatosRolMundo2.TryDesdeIdPersona(idPersona, out RolMundo2 rol2))
            {
                esperadoEnProyecto = true;
                return ConstruirPersonajesMundo2.RutaPrefab(rol2);
            }
            if (DatosRolMundo3.TryDesdeIdPersona(idPersona, out RolMundo3 rol3))
            {
                esperadoEnProyecto = true;
                return ConstruirPersonajesMundo3.RutaPrefab(rol3);
            }
            if (DatosRolMundo4.IntentarDesdeIdPersona(idPersona, out RolMundo4 rol4))
            {
                esperadoEnProyecto = true;
                return ConstruirPersonajesMundo4.RutaPrefab(rol4);
            }
            if (DatosRolMundo5.IntentarDesdeIdPersona(idPersona, out RolMundo5 rol5))
            {
                esperadoEnProyecto = true;
                return ConstruirPersonajesMundo5.RutaPrefab(rol5);
            }

            return BuscarPrefabPorConvencion(idPersona);
        }

        public static HabitanteEnEscena CrearHabitante(
            Transform padre, string nombre, string idPersona,
            Vector3 posPose, float giroPose,
            Vector3 posPropia, float giroPropio,
            MaterialesBase m)
        {
            if (FabricaHabitante != null)
                return FabricaHabitante(padre, idPersona, posPose, giroPose, posPropia, giroPropio, m);

            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.localPosition = posPose;
            raiz.localRotation = Quaternion.Euler(0f, giroPose, 0f);

            string rutaPrefab = ResolverRutaPrefab(idPersona, out RolPersonaje? rolOverride, out float semillaOverride, out bool esperado);
            GameObject prefab = !string.IsNullOrEmpty(rutaPrefab) ? AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab) : null;

            if (prefab)
            {
                var instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instancia.transform.SetParent(raiz, false);
                instancia.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                instancia.transform.localScale = Vector3.one;

                if (rolOverride.HasValue)
                {
                    var comp = instancia.GetComponent<ComportamientoPersonaje>();
                    if (comp) comp.Configurar(rolOverride.Value, semillaOverride);
                }
            }
            else
            {
                if (esperado || AvisarSiFaltaPrefab)
                {
                    string detalle = string.IsNullOrEmpty(rutaPrefab) ? "sin prefab asignado" : rutaPrefab;
                    Debug.LogWarning($"[Port-Semblant] Falta el prefab de personaje para '{idPersona}' ({detalle}); se mantiene el provisional.");
                }
                MaterialesBase.Pieza(PrimitiveType.Capsule, "Cuerpo", raiz, new Vector3(0f, 0.92f, 0f), new Vector3(0.55f, 0.85f, 0.50f), m.Ropa, false);
                MaterialesBase.Pieza(PrimitiveType.Sphere, "Cabeza", raiz, new Vector3(0f, 1.92f, 0f), new Vector3(0.42f, 0.48f, 0.42f), m.Piel, false);
            }

            var hab = raiz.gameObject.AddComponent<HabitanteEnEscena>();
            hab.Preparar(idPersona, posPose, giroPose, posPropia, giroPropio);
            return hab;
        }

        static string BuscarPrefabPorConvencion(string idPersona)
        {
            string pascal = KebabAPascal(idPersona);
            if (string.IsNullOrEmpty(pascal) || !AssetDatabase.IsValidFolder(CarpetaPersonajes))
                return null;

            string[] guids = AssetDatabase.FindAssets($"{pascal} t:Prefab", new[] { CarpetaPersonajes });
            for (int i = 0; i < guids.Length; i++)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guids[i]);
                string archivo = Path.GetFileNameWithoutExtension(ruta);
                if (string.Equals(archivo, pascal, StringComparison.OrdinalIgnoreCase))
                    return ruta;
            }
            return null;
        }

        static string KebabAPascal(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return string.Empty;
            var sb = new StringBuilder(id.Length);
            bool mayus = true;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (c == '-' || c == '_' || c == ' ')
                {
                    mayus = true;
                    continue;
                }
                sb.Append(mayus ? char.ToUpperInvariant(c) : c);
                mayus = false;
            }
            return sb.ToString();
        }
    }
}
