using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class VarianteVisualDeUso
    {
        public string idPersona;
        public ZonaDeColor zona;
        public GameObject visualRehecho;
        public HabitanteEnEscena habitante;
        public FormaVisualOpcional[] formasOpcionales = Array.Empty<FormaVisualOpcional>();
    }

    [Serializable]
    public sealed class FormaVisualOpcional
    {
        public string idForma;
        public GameObject visual;
    }

    [Serializable]
    public sealed class HuellaEnEscena
    {
        public string idHuella;
        public GameObject visual;
        public PuntoDeElemento punto;
        public Transform objetivoCuadro;
    }

    [Serializable]
    public sealed class ParteEnEscena
    {
        public string idParte;
        public GameObject trozoPintado;
        public Vector3 ensancharMarco = new(0.65f, 0.18f, 0f);
    }

    [Serializable]
    public sealed class NombreEnEscena
    {
        public string idNombre;
        public GameObject visualRespaldado;
        public GameObject visualRehecho;
    }

    [Serializable]
    public sealed class CandidatoDudarEnEscena
    {
        public string idPersona;
        public int lado = -1;
        public HabitanteEnEscena habitante;
    }

    /// <summary>
    /// Enlaza un signo de la escena con sus datos, puntos enlazables, variantes de color,
    /// representaciones de los cinco verbos y líneas tenues permanentes.
    /// </summary>
    [RequireComponent(typeof(SignoEncuadrable))]
    public sealed class SignoEnEscena : MonoBehaviour
    {
        [SerializeField] DatosDeSigno datos;
        [SerializeField] SignoEncuadrable encuadrable;
        [SerializeField] PuntoDeElemento[] puntos = Array.Empty<PuntoDeElemento>();
        [SerializeField] VarianteVisualDeUso[] variantes = Array.Empty<VarianteVisualDeUso>();
        [SerializeField] Transform soporteFormas;
        [SerializeField] Transform soporteAbsorcion;
        [SerializeField] Transform letreroImpreso;
        [SerializeField] Transform etiquetaGemela;
        [SerializeField] Transform[] toldosVecinos = Array.Empty<Transform>();
        [SerializeField] Renderer[] impresosVecinos = Array.Empty<Renderer>();
        [SerializeField] HabitanteEnEscena[] habitantesVecinos = Array.Empty<HabitanteEnEscena>();

        [Header("Verbos")]
        [SerializeField] HuellaEnEscena[] huellas = Array.Empty<HuellaEnEscena>();
        [SerializeField] ParteEnEscena[] partes = Array.Empty<ParteEnEscena>();
        [SerializeField] Transform marcoAmpliable;
        [SerializeField] Transform imagenOriginalDesmontar;
        [SerializeField] NombreEnEscena[] nombres = Array.Empty<NombreEnEscena>();
        [SerializeField] Transform impresoBaseDisputar;
        [SerializeField] CandidatoDudarEnEscena[] candidatosDudar = Array.Empty<CandidatoDudarEnEscena>();
        [SerializeField] Transform soporteExtremoAbierto;

        readonly List<LineRenderer> lineasTenues = new();
        readonly List<(Vector3 pos, Quaternion rot)> estadoInicialVecinos = new();

        bool vecinosGuardados;
        Vector3 posInicialGemela;
        Quaternion rotInicialGemela;
        bool gemelaGuardada;
        Vector3 escalaInicialLetrero;
        bool letreroGuardado;
        Vector3 escalaInicialMarco;
        bool marcoGuardado;
        bool distinguido;

        LineRenderer lineaExtremoAbierto;
        Material matExtremoAbierto;
        bool extremoAbiertoActivo;
        Vector3 origenExtremoMundo;
        Vector3 puntaExtremoMundo;
        bool extremoDebil;
        float extremoPulso;

        public DatosDeSigno Datos => datos;
        public SignoEncuadrable Encuadrable => encuadrable ? encuadrable : encuadrable = GetComponent<SignoEncuadrable>();
        public IReadOnlyList<PuntoDeElemento> Puntos => puntos;
        public IReadOnlyList<VarianteVisualDeUso> Variantes => variantes;
        public IReadOnlyList<HuellaEnEscena> Huellas => huellas;
        public IReadOnlyList<ParteEnEscena> Partes => partes;
        public IReadOnlyList<NombreEnEscena> Nombres => nombres;
        public IReadOnlyList<CandidatoDudarEnEscena> CandidatosDudar => candidatosDudar;
        public Transform SoporteFormas => soporteFormas ? soporteFormas : transform;
        public Transform SoporteAbsorcion => soporteAbsorcion ? soporteAbsorcion : SoporteFormas;
        public Vector3 PosicionExtremoAbiertoMundo => soporteExtremoAbierto
            ? soporteExtremoAbierto.position
            : (SoporteFormas.position + Vector3.down * 0.55f);

        public bool PermiteRelectura => datos && datos.permiteRelectura;
        public bool EstaRehecho { get; private set; }
        public string FormaElegida { get; private set; }
        public string PersonaElegida { get; private set; }
        public string PaletaElegida { get; private set; }
        public ZonaDeColor ZonaActiva { get; private set; }
        public bool VecinosAlterados { get; private set; }
        public int LineasTenuesVisibles => lineasTenues.Count;
        public bool ExtremoAbiertoVisible => extremoAbiertoActivo && lineaExtremoAbierto && lineaExtremoAbierto.enabled;
        public Vector3 EscalaMarcoAmpliable => marcoAmpliable ? marcoAmpliable.localScale : Vector3.one;
        public Vector3 EscalaInicialMarco => marcoGuardado ? escalaInicialMarco : (marcoAmpliable ? marcoAmpliable.localScale : Vector3.one);

        public int HuellasVisiblesCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < huellas.Length; i++)
                    if (huellas[i]?.visual && huellas[i].visual.activeSelf) n++;
                return n;
            }
        }

        public int PartesVisiblesCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < partes.Length; i++)
                    if (partes[i]?.trozoPintado && partes[i].trozoPintado.activeSelf) n++;
                return n;
            }
        }

        public int NombresRehechosVisiblesCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < nombres.Length; i++)
                    if (nombres[i]?.visualRehecho && nombres[i].visualRehecho.activeSelf) n++;
                return n;
            }
        }

        public bool ImagenOriginalDesmontarVisible =>
            imagenOriginalDesmontar && imagenOriginalDesmontar.gameObject.activeInHierarchy &&
            TieneRendererActivo(imagenOriginalDesmontar);

        public bool ImpresoBaseDisputarVisible =>
            impresoBaseDisputar && impresoBaseDisputar.gameObject.activeInHierarchy &&
            TieneRendererActivo(impresoBaseDisputar);

        public void Preparar(
            DatosDeSigno datosSigno, PuntoDeElemento[] pts, VarianteVisualDeUso[] vars,
            Transform sopFormas, Transform sopAbsorcion,
            Transform gemela = null,
            Transform[] vecinos = null, Renderer[] impVecinos = null, HabitanteEnEscena[] habVecinos = null,
            Transform letrero = null)
        {
            datos = datosSigno;
            encuadrable = GetComponent<SignoEncuadrable>();
            puntos = pts ?? Array.Empty<PuntoDeElemento>();
            variantes = vars ?? Array.Empty<VarianteVisualDeUso>();
            soporteFormas = sopFormas;
            soporteAbsorcion = sopAbsorcion;
            letreroImpreso = letrero;
            etiquetaGemela = gemela;
            toldosVecinos = vecinos ?? Array.Empty<Transform>();
            impresosVecinos = impVecinos ?? Array.Empty<Renderer>();
            habitantesVecinos = habVecinos ?? Array.Empty<HabitanteEnEscena>();
        }

        public void PrepararRastrear(HuellaEnEscena[] hs) => huellas = hs ?? Array.Empty<HuellaEnEscena>();

        public void PrepararDesmontar(Transform marco, Transform original, ParteEnEscena[] ps)
        {
            marcoAmpliable = marco;
            imagenOriginalDesmontar = original;
            partes = ps ?? Array.Empty<ParteEnEscena>();
        }

        public void PrepararDisputar(Transform impresoBase, NombreEnEscena[] ns)
        {
            impresoBaseDisputar = impresoBase;
            nombres = ns ?? Array.Empty<NombreEnEscena>();
        }

        public void PrepararDudar(Transform sopExtremo, CandidatoDudarEnEscena[] cands)
        {
            soporteExtremoAbierto = sopExtremo;
            candidatosDudar = cands ?? Array.Empty<CandidatoDudarEnEscena>();
        }

        /// <summary>Hace latir el propio letrero impreso al compás de la melodía cuando el vínculo es débil.</summary>
        public void FijarLatidoAviso(bool activo, float pulso)
        {
            GuardarEstadoInicial();
            if (!letreroImpreso) return;
            if (!activo || OpcionesDelJuego.ReducirMovimiento)
            {
                letreroImpreso.localScale = escalaInicialLetrero;
                return;
            }
            float latido = 1f + pulso * 0.055f;
            letreroImpreso.localScale = new Vector3(
                escalaInicialLetrero.x * latido,
                escalaInicialLetrero.y * (1f + pulso * 0.075f),
                escalaInicialLetrero.z);
        }

        void Awake()
        {
            GuardarEstadoInicial();
            // Al arrancar sin partida guardada, todas las variantes comienzan en grisalla.
            foreach (VarianteVisualDeUso v in variantes)
            {
                if (v?.zona) v.zona.Retirar();
                if (v?.visualRehecho) v.visualRehecho.SetActive(false);
                if (v?.formasOpcionales != null)
                    foreach (FormaVisualOpcional fo in v.formasOpcionales)
                        if (fo?.visual) fo.visual.SetActive(false);
            }
            RestablecerVisualesDeVerbos();
        }

        void Update()
        {
            if (extremoAbiertoActivo)
                ActualizarLineaExtremoAbierto();
        }

        public PuntoDeElemento BuscarPunto(string idElemento)
        {
            if (puntos == null) return null;
            for (int i = 0; i < puntos.Length; i++)
                if (puntos[i] && puntos[i].IdElemento == idElemento)
                    return puntos[i];
            return null;
        }

        public VarianteVisualDeUso BuscarVariante(string idPersona)
        {
            if (variantes == null) return null;
            for (int i = 0; i < variantes.Length; i++)
                if (variantes[i] != null && variantes[i].idPersona == idPersona)
                    return variantes[i];
            return variantes.Length > 0 ? variantes[0] : null;
        }

        public ZonaDeColor AplicarRehecho(
            string forma, string idPersona, string paleta,
            IReadOnlyList<(string Primero, string Segundo)> vinculos,
            bool inmediato = false,
            IReadOnlyList<string> partesUnidas = null,
            IReadOnlyList<string> nombresRespaldados = null)
        {
            GuardarEstadoInicial();
            LimpiarLineasTenues();
            OcultarExtremoAbierto();
            ActualizarMiradaCandidatosDudar(false, Vector3.zero);
            Encuadrable?.RestaurarCuadroBase();

            foreach (VarianteVisualDeUso v in variantes)
            {
                if (v?.zona) v.zona.Retirar();
                if (v?.visualRehecho) v.visualRehecho.SetActive(false);
                if (v?.formasOpcionales != null)
                    foreach (FormaVisualOpcional fo in v.formasOpcionales)
                        if (fo?.visual) fo.visual.SetActive(false);
                if (v?.habitante) v.habitante.AplicarEstado(false, inmediato);
            }

            VarianteVisualDeUso elegida = BuscarVariante(idPersona);
            ZonaActiva = elegida?.zona;

            if (elegida != null)
            {
                if (elegida.habitante) elegida.habitante.AplicarEstado(true, inmediato);

                if (elegida.formasOpcionales is { Length: > 0 })
                {
                    bool encontro = false;
                    foreach (FormaVisualOpcional fo in elegida.formasOpcionales)
                    {
                        bool coincide = fo != null && !string.IsNullOrEmpty(forma) && fo.idForma == forma;
                        if (fo?.visual) fo.visual.SetActive(coincide);
                        if (coincide) encontro = true;
                    }
                    if (!encontro && elegida.formasOpcionales[0]?.visual)
                        elegida.formasOpcionales[0].visual.SetActive(true);
                }

                if (ZonaActiva)
                {
                    if (datos) ZonaActiva.Tecnica = datos.tecnica;
                    if (inmediato) ZonaActiva.Fijar(ZonaActiva.Total);
                    else ZonaActiva.Comenzar();
                }
                else if (elegida.visualRehecho)
                {
                    elegida.visualRehecho.SetActive(true);
                }
            }

            AplicarVisualRehechoDeVerbos(partesUnidas, nombresRespaldados);

            EstaRehecho = true;
            FormaElegida = forma;
            PersonaElegida = idPersona;
            PaletaElegida = paleta;

            CrearLineasTenues(vinculos);
            AplicarReaccionVecinos(true, inmediato);
            return ZonaActiva;
        }

        public void RetirarRehecho()
        {
            GuardarEstadoInicial();
            LimpiarLineasTenues();
            OcultarExtremoAbierto();
            ActualizarMiradaCandidatosDudar(false, Vector3.zero);
            Encuadrable?.RestaurarCuadroBase();

            foreach (VarianteVisualDeUso v in variantes)
            {
                if (v?.zona) v.zona.Retirar();
                if (v?.visualRehecho) v.visualRehecho.SetActive(false);
                if (v?.formasOpcionales != null)
                    foreach (FormaVisualOpcional fo in v.formasOpcionales)
                        if (fo?.visual) fo.visual.SetActive(false);
                if (v?.habitante) v.habitante.AplicarEstado(false, inmediato: true);
            }

            EstaRehecho = false;
            FormaElegida = null;
            PersonaElegida = null;
            PaletaElegida = null;
            ZonaActiva = null;

            if (gemelaGuardada && etiquetaGemela)
            {
                etiquetaGemela.localPosition = posInicialGemela;
                etiquetaGemela.localRotation = rotInicialGemela;
            }
            distinguido = false;
            RestablecerVisualesDeVerbos();
            AplicarReaccionVecinos(false, inmediato: true);
        }

        /// <summary>Separa visualmente una etiqueta gemela y destaca la cosa propia al aplicar Distinguir.</summary>
        public void AplicarDiferenciaDistinguir()
        {
            GuardarEstadoInicial();
            if (!distinguido && etiquetaGemela)
            {
                distinguido = true;
                etiquetaGemela.localPosition = posInicialGemela + new Vector3(0.28f, -0.14f, 0.08f);
                etiquetaGemela.localRotation = rotInicialGemela * Quaternion.Euler(0f, 12f, -18f);
            }
            foreach (PuntoDeElemento p in puntos)
                if (p && p.Tipo == TipoElementoSigno.Cosa)
                    p.DestacarDiferencia(2.6f);
        }

        /// <summary>Rastrear: solo se ve la primera huella al empezar; unir una muestra la siguiente.</summary>
        public void ActualizarHuellasVisibles(int huellasAlcanzadas, bool rastroCompleto = false)
        {
            if (huellas == null || huellas.Length == 0) return;
            int limite = rastroCompleto ? huellas.Length : Mathf.Clamp(huellasAlcanzadas, 0, huellas.Length - 1);
            for (int i = 0; i < huellas.Length; i++)
            {
                if (huellas[i]?.visual)
                    huellas[i].visual.SetActive(i <= limite);
            }
        }

        /// <summary>Desmontar: cada parte unida ensancha el marco impreso y revela ese trozo pintado sin borrar el original.</summary>
        public void ActualizarPartesDesmontadas(Func<string, bool> estaUnida)
        {
            GuardarEstadoInicial();
            if (partes == null || partes.Length == 0) return;

            Vector3 extra = Vector3.zero;
            for (int i = 0; i < partes.Length; i++)
            {
                ParteEnEscena parte = partes[i];
                if (parte == null) continue;
                bool activa = estaUnida != null && estaUnida(parte.idParte);
                if (parte.trozoPintado) parte.trozoPintado.SetActive(activa);
                if (activa) extra += parte.ensancharMarco;
            }
            if (marcoAmpliable && marcoGuardado)
                marcoAmpliable.localScale = escalaInicialMarco + extra;
            if (imagenOriginalDesmontar)
                AsegurarRenderersActivos(imagenOriginalDesmontar);
        }

        /// <summary>Disputar: muestra el respaldo visual de cada nombre mientras se trazan los vínculos.</summary>
        public void ActualizarNombresRespaldados(Func<string, bool> estaRespaldado)
        {
            if (nombres == null || nombres.Length == 0) return;
            for (int i = 0; i < nombres.Length; i++)
            {
                NombreEnEscena nm = nombres[i];
                if (nm == null) continue;
                bool ok = estaRespaldado != null && estaRespaldado(nm.idNombre);
                if (nm.visualRespaldado) nm.visualRespaldado.SetActive(ok);
            }
            if (impresoBaseDisputar)
                AsegurarRenderersActivos(impresoBaseDisputar);
        }

        /// <summary>Dudar: muestra el extremo abierto ondeando en el aire desde el último elemento unido.</summary>
        public void MostrarExtremoAbierto(Vector3 origenMundo, Vector3 puntaMundo, bool debil, float pulso)
        {
            extremoAbiertoActivo = true;
            origenExtremoMundo = origenMundo;
            puntaExtremoMundo = puntaMundo;
            extremoDebil = debil;
            extremoPulso = pulso;
            AsegurarLineaExtremoAbierto();
            lineaExtremoAbierto.enabled = true;
            ActualizarLineaExtremoAbierto();
        }

        public void OcultarExtremoAbierto()
        {
            extremoAbiertoActivo = false;
            if (lineaExtremoAbierto) lineaExtremoAbierto.enabled = false;
        }

        /// <summary>Dudar: quienes podrían tomar el signo miran el extremo abierto desde su lado antes de decidir.</summary>
        public void ActualizarMiradaCandidatosDudar(bool activo, Vector3 puntoExtremo, string idDestacado = null, bool inmediato = false)
        {
            if (candidatosDudar == null) return;
            for (int i = 0; i < candidatosDudar.Length; i++)
            {
                CandidatoDudarEnEscena c = candidatosDudar[i];
                if (c?.habitante == null) continue;
                if (!activo)
                    c.habitante.FijarMiradaTemporal(null, false, inmediato);
                else
                    c.habitante.FijarMiradaTemporal(puntoExtremo, !string.IsNullOrEmpty(idDestacado) && c.idPersona == idDestacado, inmediato);
            }
        }

        /// <summary>Dudar: elige qué candidato toma el signo según el lado por el que se apartó la figura.</summary>
        public CandidatoDudarEnEscena ElegirCandidatoPorApartarse(Vector3 origenApartarse, Vector3 posicionFigura, out int ladoElegido)
        {
            ladoElegido = -1;
            if (candidatosDudar == null || candidatosDudar.Length == 0) return null;
            if (candidatosDudar.Length == 1)
            {
                ladoElegido = candidatosDudar[0].lado != 0 ? candidatosDudar[0].lado : -1;
                return candidatosDudar[0];
            }

            CandidatoDudarEnEscena izq = null, der = null;
            for (int i = 0; i < candidatosDudar.Length; i++)
            {
                if (candidatosDudar[i] == null) continue;
                if (candidatosDudar[i].lado <= 0 && izq == null) izq = candidatosDudar[i];
                else if (candidatosDudar[i].lado > 0 && der == null) der = candidatosDudar[i];
            }
            izq ??= candidatosDudar[0];
            der ??= candidatosDudar[1];

            Vector3 ejeLateral;
            if (izq.habitante && der.habitante)
            {
                ejeLateral = der.habitante.transform.position - izq.habitante.transform.position;
                ejeLateral.y = 0f;
            }
            else
            {
                ejeLateral = transform.right;
                ejeLateral.y = 0f;
            }

            if (ejeLateral.sqrMagnitude < 0.0001f) ejeLateral = Vector3.right;
            ejeLateral.Normalize();

            Vector3 desp = posicionFigura - origenApartarse;
            desp.y = 0f;
            float proyeccion = Vector3.Dot(desp, ejeLateral);

            if (proyeccion > 0.05f)
            {
                ladoElegido = der.lado != 0 ? der.lado : 1;
                return der;
            }
            ladoElegido = izq.lado != 0 ? izq.lado : -1;
            return izq;
        }

        public void OcultarMarcasDeElementos()
        {
            if (puntos == null) return;
            foreach (PuntoDeElemento p in puntos)
                if (p) p.FijarEstado(false);
        }

        void AplicarVisualRehechoDeVerbos(IReadOnlyList<string> partesUnidas, IReadOnlyList<string> nombresRespaldados)
        {
            if (huellas is { Length: > 0 })
                ActualizarHuellasVisibles(huellas.Length, rastroCompleto: true);

            if (partes is { Length: > 0 })
            {
                bool tieneLista = partesUnidas != null && partesUnidas.Count > 0;
                int minimo = datos && datos.minimoPartes > 0 ? datos.minimoPartes : 2;
                var conjunto = new HashSet<string>(StringComparer.Ordinal);
                if (tieneLista)
                {
                    for (int i = 0; i < partesUnidas.Count; i++) conjunto.Add(partesUnidas[i]);
                }
                else
                {
                    for (int i = 0; i < Mathf.Min(minimo, partes.Length); i++)
                        if (partes[i] != null) conjunto.Add(partes[i].idParte);
                }
                ActualizarPartesDesmontadas(id => conjunto.Contains(id));
                if (imagenOriginalDesmontar) AsegurarRenderersActivos(imagenOriginalDesmontar);
            }

            if (nombres is { Length: > 0 })
            {
                bool tieneLista = nombresRespaldados != null && nombresRespaldados.Count > 0;
                int minimo = datos && datos.minimoNombresRespaldados > 0 ? datos.minimoNombresRespaldados : 2;
                var conjunto = new HashSet<string>(StringComparer.Ordinal);
                if (tieneLista)
                {
                    for (int i = 0; i < nombresRespaldados.Count; i++) conjunto.Add(nombresRespaldados[i]);
                }
                else
                {
                    for (int i = 0; i < Mathf.Min(minimo, nombres.Length); i++)
                        if (nombres[i] != null) conjunto.Add(nombres[i].idNombre);
                }

                for (int i = 0; i < nombres.Length; i++)
                {
                    NombreEnEscena nm = nombres[i];
                    if (nm == null) continue;
                    bool respaldo = conjunto.Contains(nm.idNombre);
                    if (nm.visualRespaldado) nm.visualRespaldado.SetActive(false);
                    if (nm.visualRehecho) nm.visualRehecho.SetActive(respaldo);
                }
                if (impresoBaseDisputar) AsegurarRenderersActivos(impresoBaseDisputar);
            }
        }

        void RestablecerVisualesDeVerbos()
        {
            if (huellas is { Length: > 0 })
                ActualizarHuellasVisibles(0, rastroCompleto: false);

            if (partes is { Length: > 0 })
                for (int i = 0; i < partes.Length; i++)
                    if (partes[i]?.trozoPintado) partes[i].trozoPintado.SetActive(false);

            if (marcoAmpliable && marcoGuardado)
                marcoAmpliable.localScale = escalaInicialMarco;
            if (imagenOriginalDesmontar)
                AsegurarRenderersActivos(imagenOriginalDesmontar);

            if (nombres is { Length: > 0 })
            {
                for (int i = 0; i < nombres.Length; i++)
                {
                    if (nombres[i]?.visualRespaldado) nombres[i].visualRespaldado.SetActive(false);
                    if (nombres[i]?.visualRehecho) nombres[i].visualRehecho.SetActive(false);
                }
            }
            if (impresoBaseDisputar)
                AsegurarRenderersActivos(impresoBaseDisputar);
        }

        void AsegurarLineaExtremoAbierto()
        {
            if (lineaExtremoAbierto) return;
            Shader s = Shader.Find("PortSemblant/LineaDeVinculo");
            var go = new GameObject("ExtremoAbierto");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, true);
            lineaExtremoAbierto = go.AddComponent<LineRenderer>();
            lineaExtremoAbierto.useWorldSpace = true;
            lineaExtremoAbierto.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineaExtremoAbierto.receiveShadows = false;
            lineaExtremoAbierto.numCornerVertices = 4;
            lineaExtremoAbierto.numCapVertices = 4;
            lineaExtremoAbierto.textureMode = LineTextureMode.Stretch;
            matExtremoAbierto = new Material(s) { hideFlags = HideFlags.DontSave };
            matExtremoAbierto.SetFloat("_PruebaZ", (float)UnityEngine.Rendering.CompareFunction.Always);
            lineaExtremoAbierto.sharedMaterial = matExtremoAbierto;
        }

        void ActualizarLineaExtremoAbierto()
        {
            if (!lineaExtremoAbierto) return;
            lineaExtremoAbierto.widthMultiplier = extremoDebil ? 0.076f : 0.064f;
            if (matExtremoAbierto)
            {
                matExtremoAbierto.SetFloat("_Impreso", extremoDebil ? 1f : 0f);
                matExtremoAbierto.SetFloat("_Opacidad", 0.96f);
                matExtremoAbierto.SetFloat("_Pulso", extremoPulso);
                matExtremoAbierto.SetFloat("_FiloPapel", 1f);
            }

            const int seg = 20;
            lineaExtremoAbierto.positionCount = seg;
            float t = Time.time;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float escalaOnda = reducir ? 0.12f : 1f;
            Vector3 lateral = transform.right;
            for (int i = 0; i < seg; i++)
            {
                float u = (float)i / (seg - 1);
                Vector3 p = Vector3.Lerp(origenExtremoMundo, puntaExtremoMundo, u);
                // El extremo libre ondea suavemente en el aire: crece hacia la punta (calmado al reducir movimiento).
                float onda = u * u * escalaOnda;
                p += Vector3.up * (Mathf.Sin(t * 2.6f - u * 4.2f) * 0.14f * onda);
                p += lateral * (Mathf.Cos(t * 1.9f - u * 3.5f) * 0.11f * onda);
                lineaExtremoAbierto.SetPosition(i, p);
            }
        }

        static bool TieneRendererActivo(Transform raiz)
        {
            Renderer[] rs = raiz.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
                if (rs[i] && rs[i].enabled && rs[i].gameObject.activeInHierarchy)
                    return true;
            return false;
        }

        static void AsegurarRenderersActivos(Transform raiz)
        {
            if (!raiz) return;
            raiz.gameObject.SetActive(true);
            Renderer[] rs = raiz.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
                if (rs[i]) rs[i].enabled = true;
        }

        void CrearLineasTenues(IReadOnlyList<(string Primero, string Segundo)> vinculos)
        {
            if (vinculos == null || vinculos.Count == 0) return;
            Shader s = Shader.Find("PortSemblant/LineaDeVinculo");
            if (!s) return;

            for (int i = 0; i < vinculos.Count; i++)
            {
                PuntoDeElemento a = BuscarPunto(vinculos[i].Primero);
                PuntoDeElemento b = BuscarPunto(vinculos[i].Segundo);
                if (!a || !b) continue;

                var go = new GameObject($"LineaTenue_{i}");
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(transform, true);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.numCornerVertices = 4;
                lr.textureMode = LineTextureMode.Stretch;
                lr.widthMultiplier = 0.036f;

                var mat = new Material(s) { hideFlags = HideFlags.DontSave };
                mat.SetFloat("_Impreso", 0f);
                mat.SetFloat("_Opacidad", 0.36f);
                mat.SetFloat("_FiloPapel", 0f);
                mat.SetFloat("_PruebaZ", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                lr.sharedMaterial = mat;

                const int seg = 18;
                lr.positionCount = seg;
                Vector3 pa = a.PosicionAnclaMundo;
                Vector3 pb = b.PosicionAnclaMundo;
                float arco = Mathf.Min(0.32f, Vector3.Distance(pa, pb) * 0.14f);
                for (int k = 0; k < seg; k++)
                {
                    float t = (float)k / (seg - 1);
                    Vector3 p = Vector3.Lerp(pa, pb, t);
                    p.y += Mathf.Sin(t * Mathf.PI) * arco;
                    lr.SetPosition(k, p);
                }
                lineasTenues.Add(lr);
            }
        }

        void LimpiarLineasTenues()
        {
            for (int i = 0; i < lineasTenues.Count; i++)
            {
                if (!lineasTenues[i]) continue;
                if (lineasTenues[i].sharedMaterial) Destroy(lineasTenues[i].sharedMaterial);
                Destroy(lineasTenues[i].gameObject);
            }
            lineasTenues.Clear();
        }

        void AplicarReaccionVecinos(bool activar, bool inmediato)
        {
            VecinosAlterados = activar && (toldosVecinos.Length > 0 || impresosVecinos.Length > 0 || habitantesVecinos.Length > 0);
            for (int i = 0; i < toldosVecinos.Length && i < estadoInicialVecinos.Count; i++)
            {
                if (!toldosVecinos[i]) continue;
                var (pos, rot) = estadoInicialVecinos[i];
                toldosVecinos[i].localPosition = activar ? pos + new Vector3(0f, 0.16f, 0.08f) : pos;
                toldosVecinos[i].localRotation = activar ? rot * Quaternion.Euler(-12f, 0f, i % 2 == 0 ? 4f : -4f) : rot;
            }
            for (int i = 0; i < impresosVecinos.Length; i++)
                if (impresosVecinos[i]) impresosVecinos[i].enabled = !activar;
            for (int i = 0; i < habitantesVecinos.Length; i++)
                if (habitantesVecinos[i]) habitantesVecinos[i].AplicarEstado(activar, inmediato);
        }

        void GuardarEstadoInicial()
        {
            if (!letreroGuardado && letreroImpreso)
            {
                escalaInicialLetrero = letreroImpreso.localScale;
                letreroGuardado = true;
            }
            if (!marcoGuardado && marcoAmpliable)
            {
                escalaInicialMarco = marcoAmpliable.localScale;
                marcoGuardado = true;
            }
            if (!gemelaGuardada && etiquetaGemela)
            {
                posInicialGemela = etiquetaGemela.localPosition;
                rotInicialGemela = etiquetaGemela.localRotation;
                gemelaGuardada = true;
            }
            if (!vecinosGuardados && toldosVecinos != null)
            {
                estadoInicialVecinos.Clear();
                for (int i = 0; i < toldosVecinos.Length; i++)
                    estadoInicialVecinos.Add(toldosVecinos[i]
                        ? (toldosVecinos[i].localPosition, toldosVecinos[i].localRotation)
                        : (Vector3.zero, Quaternion.identity));
                vecinosGuardados = true;
            }
        }

        void OnDestroy()
        {
            LimpiarLineasTenues();
            if (matExtremoAbierto) Destroy(matExtremoAbierto);
            if (lineaExtremoAbierto) Destroy(lineaExtremoAbierto.gameObject);
        }
    }
}
