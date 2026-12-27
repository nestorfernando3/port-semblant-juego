using System;
using PortSemblant.Datos;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Ancla discreta de un elemento enlazable dentro de un cuadro (signo, cosa o persona).
    /// Muestra una gota pequeña de tinta que tiembla; solo el elemento señalado crece.
    /// </summary>
    public sealed class PuntoDeElemento : MonoBehaviour
    {
        [SerializeField] string idElemento;
        [SerializeField] TipoElementoSigno tipo;
        [SerializeField] Vector3 desplazamientoAncla;
        [SerializeField] float escalaMarca = 0.18f;
        [SerializeField] string idMundoOrigen;
        [SerializeField] string idSignoOrigen;
        [SerializeField] GameObject visualSiRehecho;
        [SerializeField] GameObject visualSiRehechoUsoB;
        [SerializeField] GameObject visualSiGrisalla;
        [SerializeField] ZonaDeColor zonaColorSiRehecho;

        static readonly int IdEstado = Shader.PropertyToID("_Estado");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");

        static Mesh mallaCuadro;
        static Material materialMarca;

        Transform marca;
        MeshRenderer rendererMarca;
        MaterialPropertyBlock bloque;
        ZonaDeColor zonaRuntime;
        float tiempoDestaque;
        bool visible;

        public string IdElemento => idElemento;
        public TipoElementoSigno Tipo => tipo;
        public string IdMundoOrigen => idMundoOrigen;
        public string IdSignoOrigen => idSignoOrigen;
        public bool VieneDeOtroMundo => !string.IsNullOrWhiteSpace(idMundoOrigen) && !string.IsNullOrWhiteSpace(idSignoOrigen);
        public bool OrigenRehecho { get; private set; }
        public SignoGuardado EstadoOrigenAplicado { get; private set; }
        public int IndiceUsoOrigenAplicado { get; private set; } = -1;
        public Color[] PaletaOrigenAplicada { get; private set; }
        public TecnicaDeColor TecnicaOrigenAplicada { get; private set; }
        public ZonaDeColor ZonaColorOrigen => zonaColorSiRehecho ? zonaColorSiRehecho : zonaRuntime;

        public Vector3 PosicionAnclaMundo
        {
            get
            {
                if (desplazamientoAncla.sqrMagnitude > 0.0001f)
                    return transform.TransformPoint(desplazamientoAncla);
                Bounds b = SignoEncuadrable.LimitesDeElemento(transform);
                return b.center + Vector3.up * (b.extents.y * 0.25f);
            }
        }

        public void Preparar(string id, TipoElementoSigno tipoElemento, Vector3 anclaLocal = default, float escala = 0.18f)
        {
            idElemento = id;
            tipo = tipoElemento;
            desplazamientoAncla = anclaLocal;
            escalaMarca = Mathf.Clamp(escala, 0.12f, 0.26f);
        }

        /// <summary>
        /// Enlaza este elemento con un signo rehecho en otro mundo. Si el jugador no lo rehízo allí,
        /// aparece en grisalla y sirve igual como elemento enlazable.
        /// </summary>
        public void ConfigurarOrigenOtroMundo(
            string mundoOrigen, string signoOrigen,
            GameObject visualRehecho = null, GameObject visualGrisalla = null, ZonaDeColor zonaSiRehecho = null,
            GameObject visualRehechoUsoB = null)
        {
            idMundoOrigen = mundoOrigen;
            idSignoOrigen = signoOrigen;
            visualSiRehecho = visualRehecho;
            visualSiRehechoUsoB = visualRehechoUsoB;
            visualSiGrisalla = visualGrisalla;
            zonaColorSiRehecho = zonaSiRehecho;
        }

        public void AplicarEstadoOtroMundo(bool rehechoEnOrigen) =>
            AplicarEstadoOtroMundo(rehechoEnOrigen, null, null);

        /// <summary>
        /// Refleja lo que el jugador hizo realmente en el mundo origen: uso elegido, paleta real y técnica.
        /// Si aún no se rehízo en su mundo, queda en grisalla sin impedir ningún enlace.
        /// </summary>
        public void AplicarEstadoOtroMundo(bool rehechoEnOrigen, SignoGuardado signoOrigen, DatosDeMundo datosMundoOrigen = null)
        {
            OrigenRehecho = rehechoEnOrigen;
            if (!rehechoEnOrigen)
            {
                EstadoOrigenAplicado = null;
                IndiceUsoOrigenAplicado = -1;
                PaletaOrigenAplicada = null;
                if (visualSiRehecho) visualSiRehecho.SetActive(false);
                if (visualSiRehechoUsoB) visualSiRehechoUsoB.SetActive(false);
                if (visualSiGrisalla) visualSiGrisalla.SetActive(true);
                ZonaDeColor zonaActual = ZonaColorOrigen;
                if (zonaActual) zonaActual.Retirar();
                return;
            }

            EstadoOrigenAplicado = signoOrigen;
            int indiceUso = ResolverIndiceUsoOrigen(signoOrigen, datosMundoOrigen);
            Color[] paleta = ResolverPaletaOrigen(signoOrigen, datosMundoOrigen, indiceUso);
            TecnicaDeColor tecnica = ResolverTecnicaOrigen(datosMundoOrigen);

            IndiceUsoOrigenAplicado = indiceUso;
            PaletaOrigenAplicada = paleta;
            TecnicaOrigenAplicada = tecnica;

            bool usarB = indiceUso == 1 && visualSiRehechoUsoB != null;
            GameObject visualElegido = usarB ? visualSiRehechoUsoB : visualSiRehecho;

            if (visualSiRehecho) visualSiRehecho.SetActive(!usarB);
            if (visualSiRehechoUsoB) visualSiRehechoUsoB.SetActive(usarB);
            if (visualSiGrisalla) visualSiGrisalla.SetActive(false);

            ZonaDeColor zona = zonaColorSiRehecho;
            if (!zona && paleta is { Length: >= 4 })
                zona = AsegurarZonaRuntime(visualElegido);

            if (zona)
            {
                Color[] paletaFinal = paleta is { Length: >= 4 } ? paleta : zona.Paleta;
                if (paletaFinal is { Length: >= 4 })
                    zona.Preparar(visualElegido, Array.Empty<Renderer>(), paletaFinal, zona.Alcance, tecnica);
                zona.Fijar(zona.Total);
            }
        }

        int ResolverIndiceUsoOrigen(SignoGuardado signoOrigen, DatosDeMundo datosMundoOrigen)
        {
            if (signoOrigen == null || datosMundoOrigen == null) return 0;
            DatosDeSigno ds = datosMundoOrigen.BuscarSigno(idSignoOrigen);
            if (ds == null || ds.usos == null || ds.usos.Length == 0) return 0;

            for (int i = 0; i < ds.usos.Length; i++)
            {
                UsoDato u = ds.usos[i];
                if (u == null) continue;
                if (!string.IsNullOrEmpty(signoOrigen.idPersona) && u.idPersona == signoOrigen.idPersona)
                    return i;
                if (!string.IsNullOrEmpty(signoOrigen.paleta) && u.idPaleta == signoOrigen.paleta)
                    return i;
            }
            return 0;
        }

        Color[] ResolverPaletaOrigen(SignoGuardado signoOrigen, DatosDeMundo datosMundoOrigen, int indiceUso)
        {
            if (signoOrigen != null && signoOrigen.paletaColores is { Length: >= 4 } && TieneColorVisible(signoOrigen.paletaColores))
                return ClonarPaleta(signoOrigen.paletaColores);

            if (datosMundoOrigen != null)
            {
                DatosDeSigno ds = datosMundoOrigen.BuscarSigno(idSignoOrigen);
                if (ds != null && ds.usos != null && ds.usos.Length > 0)
                {
                    int idx = Mathf.Clamp(indiceUso, 0, ds.usos.Length - 1);
                    if (ds.usos[idx]?.paleta is { Length: >= 4 } && TieneColorVisible(ds.usos[idx].paleta))
                        return ClonarPaleta(ds.usos[idx].paleta);
                    if (ds.usos[0]?.paleta is { Length: >= 4 } && TieneColorVisible(ds.usos[0].paleta))
                        return ClonarPaleta(ds.usos[0].paleta);
                }
            }

            if (zonaColorSiRehecho && zonaColorSiRehecho.Paleta is { Length: >= 4 })
                return ClonarPaleta(zonaColorSiRehecho.Paleta);

            return null;
        }

        TecnicaDeColor ResolverTecnicaOrigen(DatosDeMundo datosMundoOrigen)
        {
            if (datosMundoOrigen != null) return datosMundoOrigen.tecnica;
            if (zonaColorSiRehecho) return zonaColorSiRehecho.Tecnica;
            return TecnicaDeColor.Acuarela;
        }

        ZonaDeColor AsegurarZonaRuntime(GameObject visualElegido)
        {
            if (zonaRuntime) return zonaRuntime;
            var go = new GameObject("ZonaColorOrigen");
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            go.transform.position = visualElegido ? visualElegido.transform.position : PosicionAnclaMundo;
            zonaRuntime = go.AddComponent<ZonaDeColor>();
            zonaRuntime.ConfigurarTiempos(0.1f, 0f);
            zonaRuntime.Preparar(visualElegido, Array.Empty<Renderer>(), new[] { Color.white, Color.white, Color.white, Color.white }, 0.90f, TecnicaDeColor.Acuarela);
            return zonaRuntime;
        }

        static bool TieneColorVisible(Color[] p)
        {
            for (int i = 0; i < 4; i++)
                if (p[i].a > 0.05f && (p[i].r + p[i].g + p[i].b) > 0.05f)
                    return true;
            return false;
        }

        static Color[] ClonarPaleta(Color[] origen)
        {
            var copia = new Color[4];
            for (int i = 0; i < 4; i++) copia[i] = origen[i];
            return copia;
        }

        public void FijarEstado(bool mostrar, int estado = 0, float opacidad = 0.90f)
        {
            visible = mostrar;
            if (!mostrar)
            {
                if (marca) marca.gameObject.SetActive(false);
                return;
            }

            AsegurarMarca();
            marca.gameObject.SetActive(true);
            marca.position = PosicionAnclaMundo;

            // Gota pequeña en reposo; solo crece al señalarla o destacar una diferencia.
            float baseEsc = Mathf.Min(escalaMarca, 0.20f);
            float factor = estado == 1 ? 1.65f : 1.0f;
            if (tiempoDestaque > 0f) factor *= 1.35f;
            marca.localScale = Vector3.one * (baseEsc * factor);

            bloque ??= new MaterialPropertyBlock();
            rendererMarca.GetPropertyBlock(bloque);
            bloque.SetFloat(IdEstado, estado);
            bloque.SetFloat(IdOpacidad, opacidad);
            bloque.SetFloat(IdPulso, tiempoDestaque > 0f ? 1f : 0f);
            rendererMarca.SetPropertyBlock(bloque);
        }

        public void DestacarDiferencia(float duracion = 2.4f) => tiempoDestaque = Mathf.Max(tiempoDestaque, duracion);

        void Update()
        {
            if (tiempoDestaque > 0f)
            {
                tiempoDestaque = Mathf.Max(0f, tiempoDestaque - Time.deltaTime);
                if (visible && marca)
                {
                    float baseEsc = Mathf.Min(escalaMarca, 0.20f);
                    marca.localScale = Vector3.one * (baseEsc * (1.25f + Mathf.Sin(Time.time * 8f) * 0.18f));
                }
            }
            if (visible && marca)
                marca.position = PosicionAnclaMundo;
        }

        void OnDisable()
        {
            if (marca) marca.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (marca) Destroy(marca.gameObject);
            if (zonaRuntime) Destroy(zonaRuntime.gameObject);
        }

        void AsegurarMarca()
        {
            if (marca) return;
            var go = new GameObject("Gota de tinta");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            marca = go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = ObtenerCuadro();
            rendererMarca = go.AddComponent<MeshRenderer>();
            rendererMarca.sharedMaterial = ObtenerMaterial();
            rendererMarca.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererMarca.receiveShadows = false;
        }

        internal static Mesh ObtenerCuadro()
        {
            if (mallaCuadro) return mallaCuadro;
            mallaCuadro = new Mesh
            {
                name = "CuadroMarca",
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
                bounds = new Bounds(Vector3.zero, Vector3.one * 2f),
            };
            mallaCuadro.hideFlags = HideFlags.DontSave;
            return mallaCuadro;
        }

        internal static Material ObtenerMaterial()
        {
            if (materialMarca) return materialMarca;
            Shader s = Shader.Find("PortSemblant/MarcaDeTinta");
            materialMarca = new Material(s) { hideFlags = HideFlags.DontSave };
            return materialMarca;
        }
    }
}
