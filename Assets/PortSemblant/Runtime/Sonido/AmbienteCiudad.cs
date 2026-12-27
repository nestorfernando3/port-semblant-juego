using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Ambiente casi en silencio de la ciudad: conserva el cruce por coordenada Z entre muelle
    /// y mercado en el mundo 1, y cruza suavemente con los ambientes de los mundos 2 a 5,
    /// descargando de memoria los clips de los mundos que no están cargados.
    /// </summary>
    public sealed class AmbienteCiudad : MonoBehaviour
    {
        [Serializable]
        public struct AmbienteDeMundo
        {
            public int ordenMundo;
            public string nombreEscena;
            public AudioClip clip;
            [Range(0f, 0.5f)] public float volumenMaximo;
        }

        [SerializeField] AudioClip clipMuelle;
        [SerializeField] AudioClip clipMercado;
        [SerializeField] Transform objetivo;
        [SerializeField, Range(0f, 0.5f)] float volumenMaximo = 0.13f;
        [SerializeField] float inicioCruceZ = 6f;
        [SerializeField] float finCruceZ = 14f;
        [SerializeField] AmbienteDeMundo[] ambientesMundos = Array.Empty<AmbienteDeMundo>();
        [SerializeField] float duracionCruceMundo = 2.2f;

        AudioSource fuenteMuelle;
        AudioSource fuenteMercado;
        AudioSource[] fuentesMundos = Array.Empty<AudioSource>();
        float[] factoresMundos = Array.Empty<float>();
        bool[] retenidosMundos = Array.Empty<bool>();
        bool retenidoMuelle;
        bool retenidoMercado;

        GestorDeMundo gestorEnlazado;
        float pesoMuelle = 1f;
        float pesoMercado;
        float factorMundo1 = 1f;
        int mundoObjetivo = 1;

        public float PesoMuelle => pesoMuelle;
        public float PesoMercado => pesoMercado;
        public int MundoObjetivo => mundoObjetivo;
        public float VolumenMaximo { get => volumenMaximo; set => volumenMaximo = Mathf.Clamp01(value); }
        public float VolumenEfectivoMuelle => fuenteMuelle ? fuenteMuelle.volume : 0f;
        public float VolumenEfectivoMercado => fuenteMercado ? fuenteMercado.volume : 0f;

        public float PesoMundo(int ordenMundo)
        {
            if (ordenMundo <= 1) return factorMundo1;
            int idx = IndiceMundo(ordenMundo);
            return idx >= 0 && idx < factoresMundos.Length ? factoresMundos[idx] : 0f;
        }

        public float VolumenEfectivoMundo(int ordenMundo)
        {
            if (ordenMundo <= 1) return Mathf.Max(VolumenEfectivoMuelle, VolumenEfectivoMercado);
            int idx = IndiceMundo(ordenMundo);
            return idx >= 0 && idx < fuentesMundos.Length && fuentesMundos[idx] ? fuentesMundos[idx].volume : 0f;
        }

        public void Preparar(AudioClip muelle, AudioClip mercado, Transform seguir, float volumen = 0.13f)
        {
            clipMuelle = muelle;
            clipMercado = mercado;
            objetivo = seguir;
            volumenMaximo = Mathf.Clamp(volumen, 0f, 0.5f);
            AsegurarFuentes();
            Actualizar();
        }

        public void PrepararMundos(AmbienteDeMundo[] mundos, float duracionCruce = 2.2f)
        {
            ambientesMundos = mundos ?? Array.Empty<AmbienteDeMundo>();
            duracionCruceMundo = Mathf.Max(0.1f, duracionCruce);
            AsegurarFuentes();
            Actualizar();
        }

        public void CambiarAMundo(int ordenMundo, bool inmediato = false)
        {
            AsegurarFuentes();
            int objetivoResuelto = ResolverOrden(ordenMundo);
            mundoObjetivo = objetivoResuelto;
            if (inmediato)
            {
                factorMundo1 = mundoObjetivo == 1 ? 1f : 0f;
                for (int i = 0; i < factoresMundos.Length; i++)
                    factoresMundos[i] = ambientesMundos[i].ordenMundo == mundoObjetivo ? 1f : 0f;
            }
            AplicarVolumenes();
        }

        /// <summary>Avanza el cruce suave entre mundos. Público para pruebas deterministas.</summary>
        public void AvanzarCruce(float dt)
        {
            AsegurarFuentes();
            float paso = Mathf.Max(0f, dt) / Mathf.Max(0.05f, duracionCruceMundo);
            factorMundo1 = Mathf.MoveTowards(factorMundo1, mundoObjetivo == 1 ? 1f : 0f, paso);
            for (int i = 0; i < factoresMundos.Length; i++)
            {
                float meta = ambientesMundos[i].ordenMundo == mundoObjetivo ? 1f : 0f;
                factoresMundos[i] = Mathf.MoveTowards(factoresMundos[i], meta, paso);
            }
            AplicarVolumenes();
        }

        void Awake() => AsegurarFuentes();

        void OnEnable()
        {
            AsegurarFuentes();
            MezcladorDeVolumen.AlCambiarVolumenes += Actualizar;
            if (Application.isPlaying)
            {
                SceneManager.sceneLoaded += AlCargarEscena;
                SceneManager.sceneUnloaded += AlDescargarEscena;
                SincronizarMundoActivo(inmediato: true);
            }
            Actualizar();
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= Actualizar;
            if (gestorEnlazado) gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
            gestorEnlazado = null;
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneUnloaded -= AlDescargarEscena;

            DetenerYDescargar(fuenteMuelle, clipMuelle, ref retenidoMuelle);
            DetenerYDescargar(fuenteMercado, clipMercado, ref retenidoMercado);
            for (int i = 0; i < fuentesMundos.Length; i++)
                DetenerYDescargar(fuentesMundos[i], ambientesMundos[i].clip, ref retenidosMundos[i]);
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                SincronizarMundoActivo(inmediato: false);
                AvanzarCruce(Time.deltaTime);
            }
            Actualizar();
        }

        public void Actualizar()
        {
            if (!objetivo)
            {
                var mov = FindAnyObjectByType<MovimientoFigura>();
                if (mov) objetivo = mov.transform;
                else if (Camera.main) objetivo = Camera.main.transform;
            }
            float z = objetivo ? objetivo.position.z : -50f;
            ActualizarConPosicion(z);
        }

        /// <summary>Calcula la mezcla de igual potencia entre muelle y mercado para una coordenada Z.</summary>
        public void ActualizarConPosicion(float z)
        {
            AsegurarFuentes();
            float u = Mathf.InverseLerp(inicioCruceZ, finCruceZ, z);
            pesoMuelle = Mathf.Cos(u * Mathf.PI * 0.5f);
            pesoMercado = Mathf.Sin(u * Mathf.PI * 0.5f);
            AplicarVolumenes();
        }

        void AlCambiarDeMundo(DatosDeMundo mundo)
        {
            if (mundo) CambiarAMundo(mundo.orden, inmediato: false);
        }

        void AlCargarEscena(Scene escena, LoadSceneMode modo) => SincronizarMundoActivo(inmediato: false, forzarEscenas: true);

        void AlDescargarEscena(Scene escena)
        {
            SincronizarMundoActivo(inmediato: false, forzarEscenas: true);
            AplicarVolumenes();
        }

        void SincronizarMundoActivo(bool inmediato, bool forzarEscenas = false)
        {
            if (!gestorEnlazado)
            {
                gestorEnlazado = FindAnyObjectByType<GestorDeMundo>();
                if (gestorEnlazado)
                {
                    gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
                    gestorEnlazado.AlCambiarDeMundo += AlCambiarDeMundo;
                }
            }

            if (gestorEnlazado && gestorEnlazado.MundoActivo)
            {
                int orden = gestorEnlazado.MundoActivo.orden;
                if (ResolverOrden(orden) != mundoObjetivo)
                    CambiarAMundo(orden, inmediato);
                return;
            }

            if (!forzarEscenas) return;
            int porEscenas = DetectarMundoPorEscenas();
            if (porEscenas > 0 && ResolverOrden(porEscenas) != mundoObjetivo)
                CambiarAMundo(porEscenas, inmediato);
        }

        int DetectarMundoPorEscenas()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                for (int m = 0; m < ambientesMundos.Length; m++)
                    if (string.Equals(ambientesMundos[m].nombreEscena, s.name, StringComparison.Ordinal))
                        return ambientesMundos[m].ordenMundo;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && (s.name == "Mercado" || s.name == "Muelle")) return 1;
            }
            return 0;
        }

        int ResolverOrden(int ordenMundo)
        {
            if (ordenMundo <= 1 || ordenMundo > 5) return 1;
            return IndiceMundo(ordenMundo) >= 0 ? ordenMundo : 1;
        }

        int IndiceMundo(int ordenMundo)
        {
            if (ambientesMundos == null) return -1;
            for (int i = 0; i < ambientesMundos.Length; i++)
                if (ambientesMundos[i].ordenMundo == ordenMundo)
                    return i;
            return -1;
        }

        void AplicarVolumenes()
        {
            AsegurarFuentes();
            float escalaGlobal = MezcladorDeVolumen.Ambiente;
            float ganancia1 = Mathf.Sin(Mathf.Clamp01(factorMundo1) * Mathf.PI * 0.5f);

            float volMuelle = pesoMuelle * ganancia1 * volumenMaximo * escalaGlobal;
            float volMercado = pesoMercado * ganancia1 * volumenMaximo * escalaGlobal;
            AplicarAFuente(fuenteMuelle, clipMuelle, volMuelle, factorMundo1 > 0.0005f, ref retenidoMuelle);
            AplicarAFuente(fuenteMercado, clipMercado, volMercado, factorMundo1 > 0.0005f, ref retenidoMercado);

            for (int i = 0; i < ambientesMundos.Length; i++)
            {
                float f = factoresMundos[i];
                float gan = Mathf.Sin(Mathf.Clamp01(f) * Mathf.PI * 0.5f);
                float maxV = ambientesMundos[i].volumenMaximo > 0.0001f ? ambientesMundos[i].volumenMaximo : volumenMaximo;
                float vol = gan * maxV * escalaGlobal;
                AplicarAFuente(fuentesMundos[i], ambientesMundos[i].clip, vol, f > 0.0005f, ref retenidosMundos[i]);
            }
        }

        void AplicarAFuente(AudioSource fuente, AudioClip clip, float volumen, bool activo, ref bool retenido)
        {
            if (!fuente) return;
            if (!Application.isPlaying)
            {
                fuente.clip = clip;
                fuente.volume = volumen;
                return;
            }

            if (activo && clip)
            {
                if (!retenido)
                {
                    MemoriaSonido.Retener(clip);
                    retenido = true;
                }
                if (fuente.clip != clip) fuente.clip = clip;
                fuente.volume = volumen;
                if (isActiveAndEnabled && !fuente.isPlaying)
                {
                    MemoriaSonido.AsegurarCargado(clip);
                    fuente.Play();
                }
            }
            else
            {
                DetenerYDescargar(fuente, clip, ref retenido);
            }
        }

        static void DetenerYDescargar(AudioSource fuente, AudioClip clip, ref bool retenido)
        {
            if (fuente)
            {
                fuente.volume = 0f;
                if (fuente.isPlaying) fuente.Stop();
                if (Application.isPlaying) fuente.clip = null;
            }
            if (!Application.isPlaying || !clip) return;
            if (retenido)
            {
                retenido = false;
                MemoriaSonido.Liberar(clip);
            }
            else
            {
                MemoriaSonido.DescargarSiSinUso(clip);
            }
        }

        void AsegurarFuentes()
        {
            if (!fuenteMuelle) fuenteMuelle = CrearFuente("Ambiente · Muelle", clipMuelle);
            if (!fuenteMercado) fuenteMercado = CrearFuente("Ambiente · Mercado", clipMercado);
            if (!Application.isPlaying)
            {
                fuenteMuelle.clip = clipMuelle;
                fuenteMercado.clip = clipMercado;
            }

            int n = ambientesMundos != null ? ambientesMundos.Length : 0;
            if (fuentesMundos.Length != n)
            {
                fuentesMundos = new AudioSource[n];
                factoresMundos = new float[n];
                retenidosMundos = new bool[n];
            }
            for (int i = 0; i < n; i++)
            {
                if (!fuentesMundos[i])
                    fuentesMundos[i] = CrearFuente($"Ambiente · Mundo {ambientesMundos[i].ordenMundo}", ambientesMundos[i].clip);
                if (!Application.isPlaying)
                    fuentesMundos[i].clip = ambientesMundos[i].clip;
            }
        }

        AudioSource CrearFuente(string nombre, AudioClip clip)
        {
            Transform previo = transform.Find(nombre);
            GameObject go = previo ? previo.gameObject : new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var f = go.GetComponent<AudioSource>() ? go.GetComponent<AudioSource>() : go.AddComponent<AudioSource>();
            if (!Application.isPlaying) f.clip = clip;
            f.loop = true;
            f.playOnAwake = false;
            f.spatialBlend = 0f;
            f.dopplerLevel = 0f;
            return f;
        }
    }
}
