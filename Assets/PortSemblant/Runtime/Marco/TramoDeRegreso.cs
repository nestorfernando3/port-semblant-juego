using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Un tramo del muelle de regreso correspondiente al signo clave de uno de los cinco mundos.
    /// Si el jugador rehízo ese signo, aparece con la forma, el uso, la paleta, la técnica y las personas
    /// elegidas; si falta, queda en grisalla.
    /// </summary>
    public sealed class TramoDeRegreso : MonoBehaviour
    {
        [SerializeField] int ordenMundo = 1;
        [SerializeField] string idMundo = "mundo-1";
        [SerializeField] TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;
        [SerializeField] ZonaDeColor zona;
        [SerializeField] GameObject visualUsoA;
        [SerializeField] GameObject visualUsoB;
        [SerializeField] FormaVisualOpcional[] formasUsoA = Array.Empty<FormaVisualOpcional>();
        [SerializeField] FormaVisualOpcional[] formasUsoB = Array.Empty<FormaVisualOpcional>();
        [SerializeField] GameObject[] visualesComunesAlColor = Array.Empty<GameObject>();
        [SerializeField] Renderer[] impresosBase = Array.Empty<Renderer>();
        [SerializeField] HabitanteEnEscena habitante;
        [SerializeField] HabitanteEnEscena[] habitantesUsoA = Array.Empty<HabitanteEnEscena>();
        [SerializeField] HabitanteEnEscena[] habitantesUsoB = Array.Empty<HabitanteEnEscena>();
        [SerializeField] SonidoVivoPuesto sonidoUsoA;
        [SerializeField] SonidoVivoPuesto sonidoUsoB;
        [SerializeField] float distanciaSonidoPlena = 5.5f;
        [SerializeField] float distanciaSonidoMaxima = 14.5f;

        Transform oyenteCacheado;

        public int OrdenMundo => ordenMundo;
        public string IdMundo => idMundo;
        public TecnicaDeColor Tecnica => tecnica;
        public ZonaDeColor Zona => zona;
        public GameObject VisualUsoA => visualUsoA;
        public GameObject VisualUsoB => visualUsoB;
        public IReadOnlyList<FormaVisualOpcional> FormasUsoA => formasUsoA;
        public IReadOnlyList<FormaVisualOpcional> FormasUsoB => formasUsoB;
        public IReadOnlyList<Renderer> ImpresosBase => impresosBase;
        public HabitanteEnEscena Habitante => habitante;
        public IReadOnlyList<HabitanteEnEscena> HabitantesUsoA => habitantesUsoA;
        public IReadOnlyList<HabitanteEnEscena> HabitantesUsoB => habitantesUsoB;
        public SonidoVivoPuesto SonidoUsoA => sonidoUsoA;
        public SonidoVivoPuesto SonidoUsoB => sonidoUsoB;
        public SonidoVivoPuesto SonidoActivo => TieneColor ? (IndiceUsoAplicado == 1 && sonidoUsoB ? sonidoUsoB : sonidoUsoA) : null;

        public bool TieneColor { get; private set; }
        public int IndiceUsoAplicado { get; private set; } = -1;
        public string IdSignoAplicado { get; private set; }
        public string FormaAplicada { get; private set; }
        public TecnicaDeColor TecnicaAplicada { get; private set; }
        public Color[] PaletaAplicada { get; private set; }
        public Color PigmentoManchaAplicado { get; private set; }

        public void Preparar(
            int orden, string mundo, TecnicaDeColor tec,
            ZonaDeColor zonaColor, GameObject usoA, GameObject usoB, HabitanteEnEscena hab)
        {
            PrepararCompleto(
                orden, mundo, tec, zonaColor, usoA, usoB,
                Array.Empty<FormaVisualOpcional>(), Array.Empty<FormaVisualOpcional>(),
                Array.Empty<GameObject>(), Array.Empty<Renderer>(),
                hab,
                hab ? new[] { hab } : Array.Empty<HabitanteEnEscena>(),
                hab ? new[] { hab } : Array.Empty<HabitanteEnEscena>());
        }

        public void PrepararCompleto(
            int orden, string mundo, TecnicaDeColor tec,
            ZonaDeColor zonaColor, GameObject usoA, GameObject usoB,
            FormaVisualOpcional[] formasA, FormaVisualOpcional[] formasB,
            GameObject[] comunesAlColor, Renderer[] impresos,
            HabitanteEnEscena habPrincipal,
            HabitanteEnEscena[] habsA, HabitanteEnEscena[] habsB)
        {
            ordenMundo = orden;
            idMundo = mundo;
            tecnica = tec;
            zona = zonaColor;
            visualUsoA = usoA;
            visualUsoB = usoB;
            formasUsoA = formasA ?? Array.Empty<FormaVisualOpcional>();
            formasUsoB = formasB ?? Array.Empty<FormaVisualOpcional>();
            visualesComunesAlColor = comunesAlColor ?? Array.Empty<GameObject>();
            impresosBase = impresos ?? Array.Empty<Renderer>();
            habitante = habPrincipal;
            habitantesUsoA = habsA ?? Array.Empty<HabitanteEnEscena>();
            habitantesUsoB = habsB ?? Array.Empty<HabitanteEnEscena>();
        }

        public void PrepararSonido(SonidoVivoPuesto usoA, SonidoVivoPuesto usoB)
        {
            sonidoUsoA = usoA;
            sonidoUsoB = usoB;
            SilenciarSonidos();
        }

        void Update()
        {
            if (Application.isPlaying) SincronizarSonido();
        }

        void OnDisable() => SilenciarSonidos();

        /// <summary>Actualiza la presencia del banco vivo elegido según cercanía y avance del color.</summary>
        public void SincronizarSonido()
        {
            if (!TieneColor || (zona && !zona.Activa))
            {
                SilenciarSonidos();
                return;
            }
            SincronizarSonido(ObtenerPosicionOyente());
        }

        /// <summary>Versión determinista para pruebas: evalúa cercanía desde una posición dada.</summary>
        public void SincronizarSonido(Vector3 posicionOyente)
        {
            if (!TieneColor || (zona && !zona.Activa))
            {
                SilenciarSonidos();
                return;
            }

            float presenciaColor = zona
                ? SonidoPuesto.CalcularPresenciaViva(zona.Tiempo, zona.Duracion, zona.Secado)
                : 1f;
            Vector3 centro = zona ? zona.transform.position : transform.position;
            float distancia = Vector3.Distance(posicionOyente, centro);
            float maxDist = Mathf.Max(distanciaSonidoPlena + 0.5f, distanciaSonidoMaxima);
            float u = Mathf.InverseLerp(distanciaSonidoPlena, maxDist, distancia);
            float presenciaDistancia = 1f - Mathf.SmoothStep(0f, 1f, u);
            float presencia = Mathf.Clamp01(presenciaColor * presenciaDistancia);

            SonidoVivoPuesto activo = SonidoActivo;
            if (sonidoUsoA) sonidoUsoA.Presencia = sonidoUsoA == activo ? presencia : 0f;
            if (sonidoUsoB) sonidoUsoB.Presencia = sonidoUsoB == activo ? presencia : 0f;
        }

        public bool AplicarDesdeProgreso(DatosDeProgreso progreso, DatosDeMundo datosMundo = null)
        {
            OcultarVisualesDeColor();

            bool encontrado = PaletasDeRegreso.ResolverSignoClave(
                progreso, ordenMundo, datosMundo,
                out SignoGuardado signo, out int usoIdx, out Color[] paleta, out Color pigmento);

            if (!encontrado)
            {
                TieneColor = false;
                IndiceUsoAplicado = -1;
                IdSignoAplicado = null;
                FormaAplicada = null;
                TecnicaAplicada = datosMundo ? datosMundo.tecnica : tecnica;
                PaletaAplicada = null;
                PigmentoManchaAplicado = Color.clear;
                if (zona) zona.Retirar();
                RestaurarImpresos();
                AplicarEstadoHabitantes(activo: false, indiceUso: -1);
                SilenciarSonidos();
                return false;
            }

            TecnicaDeColor tecnicaReal = datosMundo ? datosMundo.tecnica : tecnica;
            TieneColor = true;
            IndiceUsoAplicado = usoIdx;
            IdSignoAplicado = signo.idSigno;
            TecnicaAplicada = tecnicaReal;
            PaletaAplicada = paleta;
            PigmentoManchaAplicado = pigmento;

            GameObject elegido = usoIdx == 1 && visualUsoB ? visualUsoB : visualUsoA;
            FormaVisualOpcional[] formas = usoIdx == 1 ? formasUsoB : formasUsoA;
            FormaAplicada = AplicarForma(formas, signo.forma);
            if (elegido) elegido.SetActive(true);

            for (int i = 0; i < visualesComunesAlColor.Length; i++)
                if (visualesComunesAlColor[i]) visualesComunesAlColor[i].SetActive(true);

            if (zona)
            {
                zona.Preparar(elegido, impresosBase ?? Array.Empty<Renderer>(), paleta, zona.Alcance, tecnicaReal);
                zona.Fijar(zona.Total);
            }

            AplicarEstadoHabitantes(activo: true, indiceUso: usoIdx);
            SincronizarSonido();
            return true;
        }

        public void RetirarColor()
        {
            TieneColor = false;
            IndiceUsoAplicado = -1;
            IdSignoAplicado = null;
            FormaAplicada = null;
            TecnicaAplicada = tecnica;
            PaletaAplicada = null;
            PigmentoManchaAplicado = Color.clear;
            OcultarVisualesDeColor();
            if (zona) zona.Retirar();
            RestaurarImpresos();
            AplicarEstadoHabitantes(activo: false, indiceUso: -1);
            SilenciarSonidos();
        }

        void SilenciarSonidos()
        {
            if (sonidoUsoA) sonidoUsoA.Presencia = 0f;
            if (sonidoUsoB) sonidoUsoB.Presencia = 0f;
        }

        Vector3 ObtenerPosicionOyente()
        {
            if (!oyenteCacheado)
            {
                var mov = FindAnyObjectByType<MovimientoFigura>();
                if (mov) oyenteCacheado = mov.transform;
                else
                {
                    var fig = FindAnyObjectByType<FiguraEterea>();
                    if (fig) oyenteCacheado = fig.transform;
                    else if (Camera.main) oyenteCacheado = Camera.main.transform;
                }
            }
            return oyenteCacheado ? oyenteCacheado.position : (zona ? zona.transform.position : transform.position);
        }

        void OcultarVisualesDeColor()
        {
            if (visualUsoA) visualUsoA.SetActive(false);
            if (visualUsoB) visualUsoB.SetActive(false);
            OcultarFormas(formasUsoA);
            OcultarFormas(formasUsoB);
            if (visualesComunesAlColor != null)
            {
                for (int i = 0; i < visualesComunesAlColor.Length; i++)
                    if (visualesComunesAlColor[i]) visualesComunesAlColor[i].SetActive(false);
            }
        }

        static void OcultarFormas(FormaVisualOpcional[] formas)
        {
            if (formas == null) return;
            for (int i = 0; i < formas.Length; i++)
                if (formas[i]?.visual) formas[i].visual.SetActive(false);
        }

        static string AplicarForma(FormaVisualOpcional[] formas, string formaGuardada)
        {
            if (formas == null || formas.Length == 0) return formaGuardada;
            OcultarFormas(formas);

            if (!string.IsNullOrEmpty(formaGuardada))
            {
                for (int i = 0; i < formas.Length; i++)
                {
                    if (formas[i] != null && string.Equals(formas[i].idForma, formaGuardada, StringComparison.Ordinal))
                    {
                        if (formas[i].visual) formas[i].visual.SetActive(true);
                        return formas[i].idForma;
                    }
                }
            }

            if (formas[0]?.visual) formas[0].visual.SetActive(true);
            return formas[0]?.idForma ?? formaGuardada;
        }

        void RestaurarImpresos()
        {
            if (impresosBase == null) return;
            for (int i = 0; i < impresosBase.Length; i++)
                if (impresosBase[i]) impresosBase[i].enabled = true;
        }

        void AplicarEstadoHabitantes(bool activo, int indiceUso)
        {
            bool tieneSeparados = (habitantesUsoA != null && habitantesUsoA.Length > 0) ||
                                  (habitantesUsoB != null && habitantesUsoB.Length > 0);
            if (!tieneSeparados)
            {
                if (habitante) habitante.AplicarEstado(activo, inmediato: true);
                return;
            }

            if (habitantesUsoA != null)
                for (int i = 0; i < habitantesUsoA.Length; i++)
                    if (habitantesUsoA[i]) habitantesUsoA[i].AplicarEstado(activo && indiceUso == 0, inmediato: true);

            if (habitantesUsoB != null)
                for (int i = 0; i < habitantesUsoB.Length; i++)
                    if (habitantesUsoB[i]) habitantesUsoB[i].AplicarEstado(activo && indiceUso == 1, inmediato: true);
        }
    }
}
