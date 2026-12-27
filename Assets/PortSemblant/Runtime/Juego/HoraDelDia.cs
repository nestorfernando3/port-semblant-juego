using PortSemblant.Marco;
using PortSemblant.Datos;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Paso gradual de la hora entre el prólogo (antes del amanecer, en el muelle)
    /// y el Mercado de Hierro (amanecer de luz baja y rasante desde el este).
    /// Modula tanto la dirección solar como las bandas, tonos y niebla globales de <c>Grisalla.shader</c>.
    /// </summary>
    public sealed class HoraDelDia : MonoBehaviour
    {
        [SerializeField] Light luzPrincipal;
        [SerializeField] Transform figura;
        [SerializeField] float zPrologo = -44f;
        [SerializeField] float zMercado = 10f;

        static readonly int IdBandas = Shader.PropertyToID("_PSBandas");
        static readonly int IdTonos = Shader.PropertyToID("_PSTonos");
        static readonly int IdNiebla = Shader.PropertyToID("_PSNiebla");
        static readonly int IdNocheCielo = Shader.PropertyToID("_PSNocheCielo");

        // Antes del amanecer (muelle): noche honda que conserva sombras oscuras, pero deja leer las tablas del embarcadero
        // sobre el mar y hace destacar sola la pared iluminada del prólogo.
        static readonly Vector3 RotacionPrologo = new(12.5f, -62f, 0f);
        static readonly Vector4 BandasPrologo = new(0.16f, 0.74f, 0.05f, 0.26f);
        static readonly Vector4 TonosPrologo = new(0.20f, 0.56f, 0.22f, 0.28f);
        const float NieblaPrologo = 0.44f;
        const float IntensidadPrologo = 0.72f;

        // Amanecer (mercado): luz baja y rasante del este que cruza los listones de hierro en bandas largas.
        // Coincide exactamente con Grisalla_Aguada al llegar al mercado (z >= 10).
        static readonly Vector3 RotacionAmanecer = new(10f, -72f, 0f);
        static readonly Vector4 BandasAmanecer = new(0.13f, 0.55f, 0.05f, 0.26f);
        static readonly Vector4 TonosAmanecer = new(0.42f, 0.80f, 0.20f, 0.28f);
        const float NieblaAmanecer = 0.84f;
        const float IntensidadAmanecer = 1.48f;

        Grisalla grisalla;
        float? fraccionFija;
        LuzDeMundo luzDeMundo;

        public float FraccionAmanecer { get; private set; }
        /// <summary>Si tiene valor (por ejemplo 0 en Regreso), fija la hora del día independientemente de Z.</summary>
        public float? FraccionFija
        {
            get => fraccionFija;
            set
            {
                fraccionFija = value.HasValue ? Mathf.Clamp01(value.Value) : (float?)null;
                AplicarParaZ(figura ? figura.position.z : zPrologo);
            }
        }

        public void Preparar(Light sol, Transform objetivo)
        {
            luzPrincipal = sol;
            figura = objetivo;
        }

        /// <summary>Aplica la luz y la grisalla del mundo activo; <c>null</c> o inactiva devuelve la hora del primer mundo.</summary>
        public void FijarMundo(LuzDeMundo luz)
        {
            luzDeMundo = luz is { activa: true } ? luz : null;
            BuscarGrisalla();
            if (grisalla && grisalla.Variantes is { Length: > 0 })
                grisalla.Actual = Mathf.Clamp(luzDeMundo?.variante ?? 0, 0, grisalla.Variantes.Length - 1);
            if (figura) AplicarParaZ(figura.position.z);
        }

        void BuscarGrisalla()
        {
            if (!grisalla) grisalla = FindAnyObjectByType<Grisalla>();
        }

        void Start()
        {
            BuscarGrisalla();
            if (!figura)
            {
                var mov = FindAnyObjectByType<MovimientoFigura>();
                if (mov) figura = mov.transform;
            }
            if (!luzPrincipal)
            {
                foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { luzPrincipal = l; break; }
            }
            if (figura) AplicarParaZ(figura.position.z);
        }

        void LateUpdate()
        {
            if (figura) AplicarParaZ(figura.position.z);
        }

        void OnDisable()
        {
            // Restaura los parámetros base de la grisalla activa para no dejar estado alterado entre escenas.
            Shader.SetGlobalFloat(IdNocheCielo, 0f);
            if (grisalla && grisalla.Variantes is { Length: > 0 })
                grisalla.Variantes[grisalla.Actual]?.Aplicar();
            if (Application.isPlaying)
                OpcionesDelJuego.AplicarAjustesVisualesDeShader();
        }

        public void AplicarParaZ(float z)
        {
            if (luzDeMundo != null && !fraccionFija.HasValue)
            {
                FraccionAmanecer = 1f;
                if (luzPrincipal)
                {
                    luzPrincipal.transform.rotation = Quaternion.Euler(luzDeMundo.rotacion);
                    luzPrincipal.intensity = luzDeMundo.intensidad;
                }
                float nocheCielo = luzDeMundo.nocheCielo > 0.001f
                    ? luzDeMundo.nocheCielo
                    : (luzDeMundo.variante == 1 && luzDeMundo.niebla <= 0.48f ? 0.88f : 0f);
                AplicarGrisalla(luzDeMundo.bandas, luzDeMundo.tonos, luzDeMundo.niebla, nocheCielo);
                return;
            }

            float u = Mathf.InverseLerp(zPrologo, zMercado, z);
            FraccionAmanecer = fraccionFija.HasValue ? fraccionFija.Value : Mathf.SmoothStep(0f, 1f, u);

            if (luzPrincipal)
            {
                luzPrincipal.transform.rotation = Quaternion.Euler(Vector3.Lerp(RotacionPrologo, RotacionAmanecer, FraccionAmanecer));
                luzPrincipal.intensity = Mathf.Lerp(IntensidadPrologo, IntensidadAmanecer, FraccionAmanecer);
            }

            Vector4 bandasBase = BandasAmanecer;
            Vector4 tonosBase = TonosAmanecer;
            float nieblaBase = NieblaAmanecer;
            if (grisalla && grisalla.Variantes is { Length: > 0 })
            {
                EstiloGrisalla estilo = grisalla.Variantes[grisalla.Actual];
                if (estilo)
                {
                    bandasBase = new Vector4(estilo.umbralSombra, estilo.umbralLuz, estilo.suavidad, estilo.irregularidad);
                    tonosBase = new Vector4(estilo.tonoSombra, estilo.tonoMedio, estilo.charco, estilo.quiebreSombra);
                    nieblaBase = estilo.niebla;
                }
            }

            Vector4 bandas = Vector4.Lerp(BandasPrologo, bandasBase, FraccionAmanecer);
            Vector4 tonos = Vector4.Lerp(TonosPrologo, tonosBase, FraccionAmanecer);
            float niebla = Mathf.Lerp(NieblaPrologo, nieblaBase, FraccionAmanecer);

            AplicarGrisalla(bandas, tonos, niebla, 0f);
        }

        static void AplicarGrisalla(Vector4 bandas, Vector4 tonos, float niebla, float nocheCielo = 0f)
        {
            float noche = Mathf.Clamp01(nocheCielo);
            Shader.SetGlobalVector(IdBandas, bandas);
            Shader.SetGlobalVector(IdTonos, tonos);
            Shader.SetGlobalFloat(IdNiebla, niebla);
            Shader.SetGlobalFloat(IdNocheCielo, noche);
            float factorNiebla = Mathf.Lerp(0.90f, 0.52f, noche);
            RenderSettings.fogColor = new Color(niebla * factorNiebla, niebla * factorNiebla, niebla * factorNiebla);
        }
    }
}
