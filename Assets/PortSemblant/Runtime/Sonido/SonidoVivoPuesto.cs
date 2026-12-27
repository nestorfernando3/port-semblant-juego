using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Compone en el momento el sonido vivo de un signo rehecho a partir de un banco de piezas
    /// cortas identificado en datos por <c>idPersona</c> (o el par del mundo 1), sin repetir secuencia.
    /// </summary>
    public sealed class SonidoVivoPuesto : MonoBehaviour
    {
        [SerializeField] TipoPuestoVivo version = TipoPuestoVivo.Secador;
        [SerializeField] string idPersona;
        [SerializeField] BancoSonidoVivo banco;
        [SerializeField] AudioClip[] piezas = Array.Empty<AudioClip>();
        [SerializeField] int[] familias = Array.Empty<int>();
        [SerializeField] int semilla = 101;
        [SerializeField, Range(0f, 1f)] float volumenBase = 0.68f;
        [SerializeField] float radioDispersion = 1.5f;
        [SerializeField] float distanciaMinima = 1.8f;
        [SerializeField] float distanciaMaxima = 12f;
        [SerializeField] int cantidadVoces = 3;
        [SerializeField] float esperaMinima = 0.45f;
        [SerializeField] float esperaMaxima = 1.55f;
        [SerializeField] float alturaMinima = 0.88f;
        [SerializeField] float alturaMaxima = 1.14f;
        [SerializeField] float intensidadMinima = 0.52f;
        [SerializeField] float intensidadMaxima = 1.0f;
        [SerializeField] bool sinPulsoRegular;

        readonly List<AudioSource> voces = new();
        readonly List<EventoVivo> historial = new();

        SecuenciadorVivo secuenciador;
        System.Random azarEspacio;
        float presencia;
        float cuentaAtras;
        int indiceVoz;
        bool clipsRetenidos;

        public TipoPuestoVivo Version => version;
        public string IdPersona => !string.IsNullOrWhiteSpace(idPersona) ? idPersona : (banco ? banco.idPersona : string.Empty);
        public BancoSonidoVivo Banco => banco;
        public IReadOnlyList<AudioClip> Piezas => piezas;
        public bool SinPulsoRegular => sinPulsoRegular;
        public int Semilla => semilla;
        public IReadOnlyList<EventoVivo> Historial => historial;

        public float Presencia
        {
            get => presencia;
            set
            {
                float previo = presencia;
                presencia = Mathf.Clamp01(value);
                if (presencia <= 0.001f)
                {
                    SilenciarVoces();
                    LiberarClips();
                }
                else if (previo <= 0.001f)
                {
                    RetenerClips();
                    cuentaAtras = Mathf.Min(cuentaAtras, 0.15f);
                }
            }
        }

        public void Preparar(TipoPuestoVivo tipo, AudioClip[] clips, int[] familiasClips, int semillaInicial, float volumen = 0.68f)
        {
            LiberarClips();
            version = tipo;
            banco = null;
            idPersona = tipo == TipoPuestoVivo.Pescador ? "quien-pesca" : "quien-seca";
            piezas = clips ?? Array.Empty<AudioClip>();
            familias = familiasClips ?? Array.Empty<int>();
            semilla = semillaInicial;
            volumenBase = Mathf.Clamp01(volumen);
            esperaMinima = 0.45f;
            esperaMaxima = 1.55f;
            alturaMinima = 0.88f;
            alturaMaxima = 1.14f;
            intensidadMinima = 0.52f;
            intensidadMaxima = 1.0f;
            sinPulsoRegular = false;
            Reiniciar(semilla);
        }

        /// <summary>Configura el sonido vivo desde un banco de datos asociado a <c>UsoDato.idPersona</c>.</summary>
        public void Preparar(BancoSonidoVivo bancoDatos, int semillaPersonalizada = 0)
        {
            LiberarClips();
            banco = bancoDatos;
            if (!bancoDatos)
            {
                idPersona = string.Empty;
                piezas = Array.Empty<AudioClip>();
                familias = Array.Empty<int>();
                Reiniciar(semillaPersonalizada != 0 ? semillaPersonalizada : semilla);
                return;
            }

            idPersona = bancoDatos.idPersona;
            piezas = bancoDatos.piezas ?? Array.Empty<AudioClip>();
            familias = bancoDatos.familias ?? Array.Empty<int>();
            volumenBase = Mathf.Clamp01(bancoDatos.volumenBase);
            esperaMinima = bancoDatos.esperaMinima;
            esperaMaxima = bancoDatos.esperaMaxima;
            alturaMinima = bancoDatos.alturaMinima;
            alturaMaxima = bancoDatos.alturaMaxima;
            intensidadMinima = bancoDatos.intensidadMinima;
            intensidadMaxima = bancoDatos.intensidadMaxima;
            sinPulsoRegular = bancoDatos.sinPulsoRegular;
            Reiniciar(semillaPersonalizada != 0 ? semillaPersonalizada : bancoDatos.semillaPorDefecto);
        }

        void Awake()
        {
            SincronizarDesdeBancoSiFalta();
            Reiniciar(semilla);
        }

        void OnEnable()
        {
            SincronizarDesdeBancoSiFalta();
            MezcladorDeVolumen.AlCambiarVolumenes += ActualizarVolumenVoces;
            if (presencia > 0.001f) RetenerClips();
            else MemoriaSonido.DescargarTodosSiSinUso(piezas);
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= ActualizarVolumenVoces;
            SilenciarVoces();
            LiberarClips();
            MemoriaSonido.DescargarTodosSiSinUso(piezas);
        }

        void ActualizarVolumenVoces()
        {
            float escala = MezcladorDeVolumen.Voces;
            for (int i = 0; i < voces.Count; i++)
                if (voces[i] && voces[i].isPlaying)
                    voces[i].volume = volumenBase * presencia * escala;
        }

        public void Reiniciar(int nuevaSemilla)
        {
            semilla = nuevaSemilla;
            int n = piezas != null ? piezas.Length : 0;
            secuenciador = n > 0
                ? new SecuenciadorVivo(
                    n, familias, semilla,
                    esperaMinima, esperaMaxima,
                    alturaMinima, alturaMaxima,
                    intensidadMinima, intensidadMaxima,
                    sinPulsoRegular)
                : null;
            azarEspacio = new System.Random(semilla ^ 0x5A17);
            historial.Clear();
            cuentaAtras = 0.1f;
            SilenciarVoces();
        }

        void Update() => Avanzar(Time.deltaTime);

        /// <summary>Avanza el reloj interno y dispara piezas cuando corresponde. Público para pruebas.</summary>
        public void Avanzar(float dt)
        {
            if (presencia <= 0.001f || piezas == null || piezas.Length == 0) return;
            if (secuenciador == null) Reiniciar(semilla);

            cuentaAtras -= Mathf.Max(0f, dt);
            int guardia = 0;
            while (cuentaAtras <= 0f && guardia++ < 4)
            {
                EventoVivo ev = secuenciador.Siguiente();
                historial.Add(ev);
                Disparar(ev);
                cuentaAtras += ev.Espera;
            }
        }

        void Disparar(EventoVivo ev)
        {
            if (ev.Indice < 0 || ev.Indice >= piezas.Length) return;
            AudioClip clip = piezas[ev.Indice];
            if (!clip) return;

            AudioSource voz = ObtenerVozLibre();
            float angulo = (float)(azarEspacio.NextDouble() * Math.PI * 2.0);
            float dist = (float)(azarEspacio.NextDouble() * radioDispersion);
            voz.transform.localPosition = new Vector3(Mathf.Cos(angulo) * dist, 0.35f, Mathf.Sin(angulo) * dist);
            voz.clip = clip;
            voz.pitch = ev.Altura;
            voz.volume = ev.Intensidad * volumenBase * presencia * MezcladorDeVolumen.Voces;
            if (Application.isPlaying && isActiveAndEnabled)
            {
                MemoriaSonido.AsegurarCargado(clip);
                voz.Play();
            }
        }

        void SincronizarDesdeBancoSiFalta()
        {
            if (!banco) return;
            if (string.IsNullOrWhiteSpace(idPersona)) idPersona = banco.idPersona;
            if ((piezas == null || piezas.Length == 0) && banco.piezas is { Length: > 0 })
            {
                piezas = banco.piezas;
                familias = banco.familias;
                sinPulsoRegular = banco.sinPulsoRegular;
            }
        }

        void RetenerClips()
        {
            if (clipsRetenidos || !Application.isPlaying) return;
            clipsRetenidos = true;
            MemoriaSonido.RetenerTodos(piezas);
        }

        void LiberarClips()
        {
            if (!clipsRetenidos) return;
            clipsRetenidos = false;
            MemoriaSonido.LiberarTodos(piezas);
        }

        AudioSource ObtenerVozLibre()
        {
            AsegurarVoces();
            for (int i = 0; i < voces.Count; i++)
                if (!voces[i].isPlaying) return voces[i];
            AudioSource elegida = voces[indiceVoz % voces.Count];
            indiceVoz++;
            return elegida;
        }

        void AsegurarVoces()
        {
            int objetivo = Mathf.Max(1, cantidadVoces);
            if (voces.Count >= objetivo) return;
            for (int i = voces.Count; i < objetivo; i++)
            {
                var go = new GameObject($"Voz {i + 1}");
                go.transform.SetParent(transform, false);
                var f = go.AddComponent<AudioSource>();
                f.playOnAwake = false;
                f.loop = false;
                f.dopplerLevel = 0f;
                f.spatialBlend = 1f;
                f.minDistance = distanciaMinima;
                f.maxDistance = distanciaMaxima;
                f.rolloffMode = AudioRolloffMode.Custom;
                f.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.25f, 0.9f),
                    new Keyframe(0.75f, 0.25f),
                    new Keyframe(1f, 0f)));
                voces.Add(f);
            }
        }

        void SilenciarVoces()
        {
            for (int i = 0; i < voces.Count; i++)
            {
                if (!voces[i]) continue;
                voces[i].volume = 0f;
                if (voces[i].isPlaying) voces[i].Stop();
                if (Application.isPlaying) voces[i].clip = null;
            }
        }
    }
}
