using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Partitura de la ciudad: una o varias piezas por lugar, con fundido entre mundos. Donde hay varias se
    /// turnan: pasa a la siguiente cuando la que suena termina o cuando la figura deja el lugar. Bajo la grisalla suena
    /// velada y se abre a medida que los signos del mundo se rehacen. Se retira cerca de un simulacro
    /// que suena o cuando sube su aviso, para que nunca compitan dos melodías, y vuelve al rehacer el signo.
    /// </summary>
    public sealed class MusicaDeLaCiudad : MonoBehaviour
    {
        /// <summary>Lugar 0: título y muelle. Lugares 1 a 5: mundos. Lugar 6: Regreso.</summary>
        [Serializable]
        public struct PiezaDeLugar
        {
            public int lugar;
            public AudioClip clip;
            [Range(0f, 1f)] public float volumen;
        }

        public const int LugarMuelle = 0;
        const float CorteVelado = 5200f;
        const float CorteAbierto = 22000f;
        const float NivelVelado = 0.72f;
        const float RetiradaMaxima = 0.85f;
        /// <summary>Respiro final de cada pieza (Tools/musica/preparar.py): pararse ahí es haber terminado.</summary>
        const float ColaEnSilencio = 4f;

        [SerializeField] PiezaDeLugar[] piezas = Array.Empty<PiezaDeLugar>();
        [SerializeField] Transform objetivo;
        [SerializeField] float cruceMercadoZ = 10f;
        [SerializeField] float margenCruceZ = 4f;
        [SerializeField] float duracionFundido = 4f;

        AudioSource[] fuentes = Array.Empty<AudioSource>();
        AudioLowPassFilter[] filtros = Array.Empty<AudioLowPassFilter>();
        float[] pesos = Array.Empty<float>();
        float[] ultimosTiempos = Array.Empty<float>();
        readonly Dictionary<int, int> turnos = new();
        GestorDeMundo gestor;
        int lugarActual = LugarMuelle;
        float apertura;
        float retirada;
        float siguienteConsulta;
        float cercaniaSimulacro;

        public int LugarActual => lugarActual;
        public float Apertura => apertura;
        public int CantidadPiezas => piezas.Length;

        public AudioClip ClipDe(int lugar)
        {
            int i = Indice(lugar);
            return i >= 0 ? piezas[i].clip : null;
        }

        public float VolumenDe(int lugar)
        {
            int i = Indice(lugar);
            return i >= 0 && i < fuentes.Length && fuentes[i] ? fuentes[i].volume : 0f;
        }

        public void Preparar(PiezaDeLugar[] nuevas, Transform seguir)
        {
            piezas = nuevas ?? Array.Empty<PiezaDeLugar>();
            objetivo = seguir;
        }

        public void CambiarALugar(int lugar)
        {
            if (Indice(lugar) >= 0) lugarActual = lugar;
        }

        void OnEnable()
        {
            CrearFuentes();
            MezcladorDeVolumen.AlCambiarVolumenes += Aplicar;
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= Aplicar;
            for (int i = 0; i < fuentes.Length; i++)
                if (fuentes[i]) fuentes[i].Stop();
        }

        void Update()
        {
            if (Time.unscaledTime >= siguienteConsulta)
            {
                siguienteConsulta = Time.unscaledTime + 0.25f;
                if (!gestor) gestor = FindAnyObjectByType<GestorDeMundo>();
                if (gestor) CambiarALugar(ResolverLugar());
                cercaniaSimulacro = CercaniaDeSimulacro();
            }

            float metaApertura = gestor ? FraccionRehecha(gestor) : 0f;
            float aviso = gestor && gestor.AvisoSimulacro ? gestor.AvisoSimulacro.NivelActual : 0f;
            Avanzar(Time.unscaledDeltaTime, metaApertura, Mathf.Max(aviso, cercaniaSimulacro));
        }

        /// <summary>Avanza fundidos, apertura y retirada. Público para pruebas deterministas.</summary>
        public void Avanzar(float dt, float metaApertura, float simulacro)
        {
            CrearFuentes();
            dt = Mathf.Max(0f, dt);
            // El Regreso y el muelle no van velados: allí la partitura ya está abierta.
            if (lugarActual == LugarMuelle || lugarActual > 5) metaApertura = 1f;
            apertura = Mathf.MoveTowards(apertura, Mathf.Clamp01(metaApertura), dt / 6f);
            retirada = Mathf.MoveTowards(retirada, Mathf.Clamp01(simulacro), dt / 1.2f);
            CederAlTerminar();
            int enTurno = Indice(lugarActual);
            for (int i = 0; i < pesos.Length; i++)
            {
                float previo = pesos[i];
                pesos[i] = Mathf.MoveTowards(previo, i == enTurno ? 1f : 0f, dt / duracionFundido);
                if (previo > 0f && pesos[i] <= 0f && Indice(piezas[i].lugar) == i) PasarTurno(piezas[i].lugar);
            }
            Aplicar();
        }

        /// <summary>Da paso a la siguiente pieza del lugar. Con una sola pieza no cambia nada.</summary>
        public void PasarTurno(int lugar)
        {
            int actual = Indice(lugar);
            if (actual < 0) return;
            for (int paso = 1; paso < piezas.Length; paso++)
            {
                int i = (actual + paso) % piezas.Length;
                if (piezas[i].lugar != lugar) continue;
                turnos[lugar] = i;
                return;
            }
        }

        /// <summary>Si la pieza en turno llegó a su final, la siguiente entra sin fundido, desde su propio silencio.</summary>
        void CederAlTerminar()
        {
            if (!Application.isPlaying) return;
            int i = Indice(lugarActual);
            if (i < 0 || !fuentes[i] || !fuentes[i].clip || fuentes[i].loop) return;
            if (fuentes[i].isPlaying)
            {
                ultimosTiempos[i] = fuentes[i].time;
                return;
            }
            if (ultimosTiempos[i] <= 0f || ultimosTiempos[i] < fuentes[i].clip.length - ColaEnSilencio) return;

            float peso = pesos[i];
            pesos[i] = 0f;
            ultimosTiempos[i] = 0f;
            PasarTurno(lugarActual);
            pesos[Indice(lugarActual)] = peso;
        }

        void Aplicar()
        {
            float comun = Mathf.Lerp(NivelVelado, 1f, apertura)
                * (1f - RetiradaMaxima * retirada)
                * MezcladorDeVolumen.Musica;
            float corte = CorteVelado * Mathf.Pow(CorteAbierto / CorteVelado, apertura);

            for (int i = 0; i < fuentes.Length; i++)
            {
                AudioSource f = fuentes[i];
                if (!f) continue;
                f.volume = Mathf.Sin(pesos[i] * Mathf.PI * 0.5f) * piezas[i].volumen * comun;
                filtros[i].cutoffFrequency = corte;
                if (!Application.isPlaying || !f.clip) continue;
                if (pesos[i] > 0f && !f.isPlaying && isActiveAndEnabled) f.Play();
                else if (pesos[i] <= 0f && f.isPlaying)
                {
                    f.Stop();
                    ultimosTiempos[i] = 0f;
                }
            }
        }

        int ResolverLugar()
        {
            if (gestor.Menu && gestor.Menu.PantallaActual == PantallaMenu.Titulo) return LugarMuelle;
            if (!gestor.MundoActivo) return lugarActual;

            int orden = gestor.MundoActivo.orden;
            if (orden != 1 || !objetivo) return orden;

            // Margen para que la pieza no alterne al caminar justo sobre el límite.
            float limite = lugarActual == 1 ? cruceMercadoZ - margenCruceZ : cruceMercadoZ;
            return objetivo.position.z >= limite ? 1 : LugarMuelle;
        }

        /// <summary>De 0 (ninguno al alcance) a 1 (junto a un simulacro que suena).</summary>
        float CercaniaDeSimulacro()
        {
            if (!objetivo || MezcladorDeVolumen.Simulacro <= 0f) return 0f;
            float mayor = 0f;
            foreach (SonidoSimulacro sim in FindObjectsByType<SonidoSimulacro>(FindObjectsSortMode.None))
            {
                if (!sim.EstaSonando) continue;
                float d = Vector3.Distance(sim.transform.position, objetivo.position);
                // Se retira del todo a un tercio del alcance: antes de eso el reclamo apenas asoma.
                float cerca = Mathf.InverseLerp(sim.DistanciaMaxima, sim.DistanciaMaxima * 0.35f, d);
                mayor = Mathf.Max(mayor, cerca * sim.IntensidadSinEscala);
            }
            return mayor;
        }

        static float FraccionRehecha(GestorDeMundo g)
        {
            DatosDeMundo mundo = g.MundoActivo;
            if (!mundo || mundo.signos == null || g.Gramatica == null) return 0f;
            int total = 0, rehechos = 0;
            foreach (DatosDeSigno ds in mundo.signos)
            {
                if (!ds || string.IsNullOrWhiteSpace(ds.idSigno)) continue;
                total++;
                if (g.TryObtenerSignoGramatica(ds.idSigno, out Signo s) && g.Gramatica.SignosRehechos.ContainsKey(s))
                    rehechos++;
            }
            return total > 0 ? (float)rehechos / total : 0f;
        }

        /// <summary>Índice de la pieza en turno del lugar, o -1 si no tiene música.</summary>
        int Indice(int lugar)
        {
            if (turnos.TryGetValue(lugar, out int turno) && turno < piezas.Length && piezas[turno].lugar == lugar)
                return turno;
            for (int i = 0; i < piezas.Length; i++)
                if (piezas[i].lugar == lugar) return i;
            return -1;
        }

        void CrearFuentes()
        {
            if (fuentes.Length == piezas.Length) return;
            fuentes = new AudioSource[piezas.Length];
            filtros = new AudioLowPassFilter[piezas.Length];
            pesos = new float[piezas.Length];
            ultimosTiempos = new float[piezas.Length];
            for (int i = 0; i < piezas.Length; i++)
            {
                int lugar = piezas[i].lugar;
                var go = new GameObject("Música · Lugar " + lugar);
                go.transform.SetParent(transform, false);
                AudioSource f = go.AddComponent<AudioSource>();
                f.clip = piezas[i].clip;
                f.loop = Array.FindAll(piezas, p => p.lugar == lugar).Length < 2;
                f.playOnAwake = false;
                f.spatialBlend = 0f;
                f.dopplerLevel = 0f;
                f.volume = 0f;
                f.priority = 0;
                fuentes[i] = f;
                filtros[i] = go.AddComponent<AudioLowPassFilter>();
            }
        }
    }
}
