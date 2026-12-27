using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Lugar donde un signo rehecho devuelve el color con la técnica de su mundo.
    /// Mientras avanza o seca ocupa una de las ocho plazas activas; al secar se funde en el banco de pintura seca
    /// para no limitar cuántos signos pueden convivir rehechos en una escena.
    /// </summary>
    public sealed class ZonaDeColor : MonoBehaviour
    {
        public const int Maximo = 8;
        public const int MaximoFundidas = 255;

        const int LadoMapa = 64;
        const float MargenMapa = 3.8f;

        [SerializeField] GameObject signoRehecho;
        [SerializeField] Renderer[] impresos;
        [SerializeField] Color[] paleta = new Color[4];
        [SerializeField] float alcance = 6f;
        [SerializeField] float duracion = 9f;
        [SerializeField] float secado = 5f;
        [SerializeField] TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;

        static readonly List<ZonaDeColor> activas = new();
        static readonly List<ZonaDeColor> fundidas = new();
        static readonly List<ZonaDeColor> visiblesSecas = new();
        static readonly Vector4[] zona = new Vector4[Maximo], estado = new Vector4[Maximo], colores = new Vector4[Maximo * 4];

        static Texture2D mapaSeco;
        static Texture2D datosSecos;
        static Color32[] celdasMapa;
        static Color[] pixelesDatos;
        static int capacidadDatos;
        static bool secasSucias = true;

        float tiempo;

        public Renderer[] Impresos => impresos;
        public static int Activas => activas.Count;
        public static int Fundidas => fundidas.Count;
        public static int FundidasEnGpu => visiblesSecas.Count;
        public float Total => duracion + secado;
        /// <summary>El signo tiene color, tanto si aún avanza como si ya secó y se fundió.</summary>
        public bool Activa => activas.Contains(this) || fundidas.Contains(this);
        public float Tiempo => tiempo;
        public float Duracion => duracion;
        public float Secado => secado;
        public bool Completada => Activa && Seca;
        public bool Seca => tiempo >= Total;
        public Color[] Paleta => paleta;
        public float Alcance => alcance;

        /// <summary>Comprueba si alguna zona activa o ya fundida (seca) alcanza una posición del mundo.</summary>
        public static bool Alcanza(Vector3 posicionMundo, out float margenDentro, float holgura = 0.25f)
        {
            margenDentro = -100f;
            for (int i = 0; i < activas.Count; i++)
            {
                ZonaDeColor z = activas[i];
                if (!z) continue;
                float t = Mathf.Clamp01(z.tiempo / Mathf.Max(z.duracion, 0.01f));
                float avance = 1f - Mathf.Pow(1f - t, 2.2f) + Mathf.Sin(t * Mathf.PI * 4f) * 0.018f * (1f - t);
                float rActual = z.alcance * avance;
                if (rActual <= 0.001f) continue;
                float dentro = rActual - Vector3.Distance(posicionMundo, z.transform.position) + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            for (int i = 0; i < fundidas.Count; i++)
            {
                ZonaDeColor z = fundidas[i];
                if (!z || z.alcance <= 0.001f) continue;
                float dentro = z.alcance - Vector3.Distance(posicionMundo, z.transform.position) + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            return margenDentro >= 0f;
        }

        public event Action<ZonaDeColor> AlComenzar;
        public event Action<ZonaDeColor> AlRetirar;

        public TecnicaDeColor Tecnica
        {
            get => tecnica;
            set
            {
                if (tecnica == value) return;
                tecnica = value;
                if (fundidas.Contains(this)) secasSucias = true;
                if (activas.Contains(this) || fundidas.Contains(this)) Subir();
            }
        }

        public void Preparar(GameObject signo, Renderer[] letrero, Color[] p, float a) =>
            Preparar(signo, letrero, p, a, TecnicaDeColor.Acuarela);

        public void Preparar(GameObject signo, Renderer[] letrero, Color[] p, float a, TecnicaDeColor t)
        {
            signoRehecho = signo; impresos = letrero; paleta = p; alcance = a; tecnica = t;
            if (fundidas.Contains(this)) secasSucias = true;
            if (activas.Contains(this) || fundidas.Contains(this)) Subir();
        }

        public void ConfigurarTiempos(float nuevaDuracion, float nuevoSecado)
        {
            duracion = Mathf.Max(0.01f, nuevaDuracion);
            secado = Mathf.Max(0f, nuevoSecado);
        }

        /// <summary>La ciudad usa el signo: empieza a volver el color.</summary>
        public void Comenzar() => Fijar(0f);

        /// <summary>Coloca la zona en un momento del avance, en segundos. Al completar el secado se funde automáticamente.</summary>
        public void Fijar(float segundos)
        {
            bool eraActiva = Activa;
            tiempo = segundos;
            Mostrar(true);
            if (tiempo >= duracion) RetirarImpresos();

            if (tiempo >= Total)
            {
                activas.Remove(this);
                if (!fundidas.Contains(this))
                {
                    if (fundidas.Count >= MaximoFundidas) { Debug.LogWarning("Demasiadas zonas secas fundidas.", this); return; }
                    fundidas.Add(this);
                }
                secasSucias = true;
                Subir();
                if (!eraActiva) AlComenzar?.Invoke(this);
                return;
            }

            if (fundidas.Remove(this)) secasSucias = true;
            if (!activas.Contains(this))
            {
                FundirSecasEnActivas();
                if (activas.Count == Maximo) { Debug.LogWarning("Demasiadas zonas de color a la vez.", this); return; }
                activas.Add(this);
            }
            Subir();
            if (!eraActiva) AlComenzar?.Invoke(this);
        }

        public void Retirar()
        {
            Mostrar(false);
            bool cambio = activas.Remove(this);
            if (fundidas.Remove(this)) { secasSucias = true; cambio = true; }
            if (cambio) { Subir(); AlRetirar?.Invoke(this); }
        }

        /// <summary>Solo cede el letrero de este signo; los demás simulacros resisten el color.</summary>
        void Mostrar(bool rehecho)
        {
            if (signoRehecho) signoRehecho.SetActive(rehecho);
            if (impresos == null || impresos.Length == 0) return;
            var bloque = new MaterialPropertyBlock();
            bloque.SetFloat("_Cede", rehecho ? 1f : 0f);
            foreach (Renderer r in impresos)
            {
                if (!r) continue;
                r.enabled = true;
                r.SetPropertyBlock(bloque);
            }
        }

        void OnDisable()
        {
            bool cambio = activas.Remove(this);
            if (fundidas.Remove(this)) { secasSucias = true; cambio = true; }
            if (cambio) { Subir(); AlRetirar?.Invoke(this); }
        }

        void Update()
        {
            if (!activas.Contains(this)) return;
            tiempo += Time.deltaTime;
            if (tiempo >= duracion) RetirarImpresos();
            if (tiempo >= Total)
            {
                activas.Remove(this);
                if (!fundidas.Contains(this) && fundidas.Count < MaximoFundidas) fundidas.Add(this);
                secasSucias = true;
            }
            Subir();
        }

        // Al terminar no puede quedar ningún resto del simulacro.
        void RetirarImpresos()
        {
            if (impresos == null) return;
            foreach (Renderer r in impresos)
                if (r) r.enabled = false;
        }

        static void FundirSecasEnActivas()
        {
            for (int i = activas.Count - 1; i >= 0; i--)
            {
                ZonaDeColor z = activas[i];
                if (!z || !z.Seca) continue;
                activas.RemoveAt(i);
                if (!fundidas.Contains(z) && fundidas.Count < MaximoFundidas) fundidas.Add(z);
                secasSucias = true;
            }
        }

        static void Subir()
        {
            bool tieneTintaCorrida = false;
            bool tieneOtrasTecnicas = false;
            float tcMinX = float.PositiveInfinity, tcMaxX = float.NegativeInfinity;
            float tcMinZ = float.PositiveInfinity, tcMaxZ = float.NegativeInfinity;

            for (int i = 0; i < activas.Count; i++)
            {
                ZonaDeColor z = activas[i];
                Vector3 o = z.transform.position;
                float t = Mathf.Clamp01(z.tiempo / z.duracion);
                // Capilaridad: sale rápido y se frena. Dos pulsos, como una mano que vuelve a cargar agua.
                float avance = 1f - Mathf.Pow(1f - t, 2.2f) + Mathf.Sin(t * Mathf.PI * 4f) * 0.018f * (1f - t);
                float rActual = z.alcance * avance;
                zona[i] = new Vector4(o.x, o.y, o.z, rActual);
                float humedad = 1f - Mathf.SmoothStep(0f, 1f, (z.tiempo - z.duracion * 0.6f) / (z.duracion * 0.4f + z.secado));
                estado[i] = new Vector4(humedad, (float)z.tecnica, t, 0f);
                for (int c = 0; c < 4; c++)
                    colores[i * 4 + c] = z.paleta != null && c < z.paleta.Length ? z.paleta[c].linear : Color.white;

                if (z.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida)
                {
                    tieneTintaCorrida = true;
                    float r = rActual + MargenMapa;
                    if (o.x - r < tcMinX) tcMinX = o.x - r;
                    if (o.x + r > tcMaxX) tcMaxX = o.x + r;
                    if (o.z - r < tcMinZ) tcMinZ = o.z - r;
                    if (o.z + r > tcMaxZ) tcMaxZ = o.z + r;
                }
                if (z.tecnica != TecnicaDeColor.Acuarela) tieneOtrasTecnicas = true;
            }

            if (secasSucias)
            {
                SubirSecas();
                secasSucias = false;
            }

            for (int i = 0; i < visiblesSecas.Count; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                if (z.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida)
                {
                    tieneTintaCorrida = true;
                    Vector3 o = z.transform.position;
                    float r = z.alcance + MargenMapa;
                    if (o.x - r < tcMinX) tcMinX = o.x - r;
                    if (o.x + r > tcMaxX) tcMaxX = o.x + r;
                    if (o.z - r < tcMinZ) tcMinZ = o.z - r;
                    if (o.z + r > tcMaxZ) tcMaxZ = o.z + r;
                }
                if (z.tecnica != TecnicaDeColor.Acuarela) tieneOtrasTecnicas = true;
            }

            Shader.SetGlobalVectorArray("_PSZona", zona);
            Shader.SetGlobalVectorArray("_PSZonaEstado", estado);
            Shader.SetGlobalVectorArray("_PSPaleta", colores);
            Shader.SetGlobalFloat("_PSZonas", activas.Count);
            Shader.SetGlobalFloat("_PSZonasSecas", visiblesSecas.Count);
            Shader.SetGlobalFloat("_PSTieneTintaCorrida", tieneTintaCorrida ? 1f : 0f);
            Shader.SetGlobalVector("_PSTintaCorridaRect", tieneTintaCorrida ? new Vector4(tcMinX, tcMinZ, tcMaxX, tcMaxZ) : Vector4.zero);
            Shader.SetGlobalFloat("_PSTieneOtrasTecnicas", tieneOtrasTecnicas ? 1f : 0f);
        }

        /// <summary>
        /// Compacta las zonas ya secas en dos texturas globales: una rejilla espacial XZ (O(1) en GPU)
        /// y un banco RGBAFloat sin pérdida de precisión. Las zonas envueltas por otra idéntica se omiten.
        /// </summary>
        static void SubirSecas()
        {
            visiblesSecas.Clear();
            for (int i = 0; i < fundidas.Count; i++)
            {
                ZonaDeColor a = fundidas[i];
                if (!a || a.alcance <= 0f) continue;
                bool eclipsada = false;
                for (int j = i + 1; j < fundidas.Count; j++)
                {
                    ZonaDeColor b = fundidas[j];
                    if (!b || !Eclipsa(b, a)) continue;
                    eclipsada = true;
                    break;
                }
                if (!eclipsada) visiblesSecas.Add(a);
            }

            int total = visiblesSecas.Count;
            if (total == 0)
            {
                AsegurarTexturas(1);
                Shader.SetGlobalVector("_PSMapaRect", Vector4.zero);
                Shader.SetGlobalVector("_PSMapaTam", new Vector4(LadoMapa, LadoMapa, 0f, 1f / LadoMapa));
                Shader.SetGlobalVector("_PSDatosTam", new Vector4(5f, 1f / capacidadDatos, capacidadDatos, 0f));
                Shader.SetGlobalTexture("_PSMapaSeco", mapaSeco);
                Shader.SetGlobalTexture("_PSDatosSecos", datosSecos);
                return;
            }

            AsegurarTexturas(total);

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;

            for (int i = 0; i < total; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                Vector3 o = z.transform.position;
                float r = z.alcance + MargenMapa;
                if (o.x - r < minX) minX = o.x - r;
                if (o.x + r > maxX) maxX = o.x + r;
                if (o.z - r < minZ) minZ = o.z - r;
                if (o.z + r > maxZ) maxZ = o.z + r;

                int fila = i * 5;
                pixelesDatos[fila] = new Color(o.x, o.y, o.z, z.alcance);
                for (int c = 0; c < 4; c++)
                {
                    Color lin = z.paleta != null && c < z.paleta.Length ? z.paleta[c].linear : Color.white;
                    pixelesDatos[fila + 1 + c] = new Color(lin.r, lin.g, lin.b, c == 0 ? (float)z.tecnica : 0f);
                }
            }
            datosSecos.SetPixels(pixelesDatos);
            datosSecos.Apply(false, false);

            float tamX = Mathf.Max(maxX - minX, 0.1f);
            float tamZ = Mathf.Max(maxZ - minZ, 0.1f);
            float pasoX = tamX / LadoMapa;
            float pasoZ = tamZ / LadoMapa;

            Array.Clear(celdasMapa, 0, celdasMapa.Length);
            bool desborde = false;

            for (int i = 0; i < total; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                Vector3 o = z.transform.position;
                float r = z.alcance + MargenMapa;
                float r2 = r * r;
                byte codigo = (byte)(i + 1);

                int x0 = Mathf.Clamp(Mathf.FloorToInt(((o.x - r) - minX) / tamX * LadoMapa), 0, LadoMapa - 1);
                int x1 = Mathf.Clamp(Mathf.FloorToInt(((o.x + r) - minX) / tamX * LadoMapa), 0, LadoMapa - 1);
                int z0 = Mathf.Clamp(Mathf.FloorToInt(((o.z - r) - minZ) / tamZ * LadoMapa), 0, LadoMapa - 1);
                int z1 = Mathf.Clamp(Mathf.FloorToInt(((o.z + r) - minZ) / tamZ * LadoMapa), 0, LadoMapa - 1);

                for (int cz = z0; cz <= z1; cz++)
                {
                    float celMinZ = minZ + cz * pasoZ, celMaxZ = celMinZ + pasoZ;
                    float dz = o.z < celMinZ ? celMinZ - o.z : (o.z > celMaxZ ? o.z - celMaxZ : 0f);
                    float dz2 = dz * dz;
                    int filaMapa = cz * (LadoMapa * 2);

                    for (int cx = x0; cx <= x1; cx++)
                    {
                        float celMinX = minX + cx * pasoX, celMaxX = celMinX + pasoX;
                        float dx = o.x < celMinX ? celMinX - o.x : (o.x > celMaxX ? o.x - celMaxX : 0f);
                        if (dx * dx + dz2 > r2) continue;

                        if (!InsertarEnCelda(filaMapa + cx * 2, codigo)) desborde = true;
                    }
                }
            }

            mapaSeco.SetPixels32(celdasMapa);
            mapaSeco.Apply(false, false);

            Shader.SetGlobalVector("_PSMapaRect", new Vector4(minX, minZ, 1f / tamX, 1f / tamZ));
            Shader.SetGlobalVector("_PSMapaTam", new Vector4(LadoMapa, LadoMapa, desborde ? 1f : 0f, 1f / LadoMapa));
            Shader.SetGlobalVector("_PSDatosTam", new Vector4(5f, 1f / capacidadDatos, capacidadDatos, 0f));
            Shader.SetGlobalTexture("_PSMapaSeco", mapaSeco);
            Shader.SetGlobalTexture("_PSDatosSecos", datosSecos);
        }

        static bool InsertarEnCelda(int baseIdx, byte codigo)
        {
            ref Color32 c0 = ref celdasMapa[baseIdx];
            if (c0.r == 0) { c0.r = codigo; return true; }
            if (c0.g == 0) { c0.g = codigo; return true; }
            if (c0.b == 0) { c0.b = codigo; return true; }
            if (c0.a == 0) { c0.a = codigo; return true; }

            ref Color32 c1 = ref celdasMapa[baseIdx + 1];
            if (c1.r == 0) { c1.r = codigo; return true; }
            if (c1.g == 0) { c1.g = codigo; return true; }
            if (c1.b == 0) { c1.b = codigo; return true; }
            if (c1.a == 0) { c1.a = codigo; return true; }
            return false;
        }

        static bool Eclipsa(ZonaDeColor mayor, ZonaDeColor menor)
        {
            if (mayor.tecnica != menor.tecnica) return false;
            Vector3 pm = mayor.transform.position, pn = menor.transform.position;
            if (Vector3.Distance(pm, pn) + menor.alcance > mayor.alcance) return false;
            bool usaChorro = mayor.tecnica == TecnicaDeColor.Acuarela || mayor.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida;
            if (usaChorro && pn.y > pm.y + 0.01f) return false;
            return MismaPaleta(mayor.paleta, menor.paleta);
        }

        static bool MismaPaleta(Color[] a, Color[] b)
        {
            if (a == null || b == null || a.Length < 4 || b.Length < 4) return false;
            for (int c = 0; c < 4; c++)
            {
                Color d = a[c] - b[c];
                if (Mathf.Abs(d.r) > 0.002f || Mathf.Abs(d.g) > 0.002f || Mathf.Abs(d.b) > 0.002f) return false;
            }
            return true;
        }

        static void AsegurarTexturas(int necesarias)
        {
            if (!mapaSeco)
            {
                mapaSeco = new Texture2D(LadoMapa * 2, LadoMapa, TextureFormat.RGBA32, false, true)
                {
                    name = "PS_MapaSeco",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                celdasMapa = new Color32[LadoMapa * 2 * LadoMapa];
                mapaSeco.SetPixels32(celdasMapa);
                mapaSeco.Apply(false, false);
            }

            int nuevaCap = Math.Max(16, capacidadDatos);
            while (nuevaCap < necesarias) nuevaCap *= 2;
            if (nuevaCap > MaximoFundidas) nuevaCap = MaximoFundidas;

            if (!datosSecos || nuevaCap != capacidadDatos)
            {
                if (datosSecos) DestroyImmediate(datosSecos);
                capacidadDatos = nuevaCap;
                datosSecos = new Texture2D(5, capacidadDatos, TextureFormat.RGBAFloat, false, true)
                {
                    name = "PS_DatosSecos",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                pixelesDatos = new Color[5 * capacidadDatos];
                datosSecos.SetPixels(pixelesDatos);
                datosSecos.Apply(false, false);
            }
        }
    }
}
