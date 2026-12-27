using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>Posturas expresivas de la figura sin perder su carácter etéreo.</summary>
    public enum PosturaFigura
    {
        Quieta,
        Caminar,
        Senalar,
        Soltar,
    }

    /// <summary>
    /// Presencia visual de la figura: círculo abierto que nunca se cierra, un solo brazo articulado con codo,
    /// muñeca y mano, velo reactivo al giro, arranque y parada, cuatro posturas (quieta, caminar, señalar, soltar)
    /// y hasta cinco manchas del pigmento elegido en el signo clave de cada mundo.
    /// <see cref="Definicion"/> sube 0,2 por cada mundo (de 0 a 1).
    /// </summary>
    [DefaultExecutionOrder(-5)]
    public sealed class FiguraEterea : MonoBehaviour
    {
        public const int MaximoManchas = 5;

        [SerializeField, Range(0f, 1f)] float definicion;
        [SerializeField] Transform cuerpo;
        [SerializeField] Renderer[] aguadas;
        [SerializeField] Renderer trazoCabeza;
        [SerializeField] Transform hombro;
        [SerializeField] Transform codo;
        [SerializeField] Transform muneca;
        [SerializeField] Transform pulgar;
        [SerializeField] Transform indice;
        [SerializeField] Transform dedos;
        [SerializeField] float arrastre = 0.11f;

        static readonly int IdDefinicion = Shader.PropertyToID("_Definicion");
        static readonly int IdMovimiento = Shader.PropertyToID("_Movimiento");
        static readonly int IdArrastre = Shader.PropertyToID("_Arrastre");
        static readonly int IdGiroVelo = Shader.PropertyToID("_GiroVelo");
        static readonly int IdPosturaVelo = Shader.PropertyToID("_PosturaVelo");
        static readonly int IdApertura = Shader.PropertyToID("_Apertura");
        static readonly int IdPigmentoMancha = Shader.PropertyToID("_PigmentoMancha");
        static readonly int IdCantidadMancha = Shader.PropertyToID("_CantidadMancha");
        static readonly int IdPigmentoMancha2 = Shader.PropertyToID("_PigmentoMancha2");
        static readonly int IdPigmentoMancha3 = Shader.PropertyToID("_PigmentoMancha3");
        static readonly int IdPigmentoMancha4 = Shader.PropertyToID("_PigmentoMancha4");
        static readonly int IdPigmentoMancha5 = Shader.PropertyToID("_PigmentoMancha5");
        static readonly int IdCantidadManchas = Shader.PropertyToID("_CantidadManchas");

        readonly List<(string idMundo, int orden, Color color)> manchas = new();

        MaterialPropertyBlock bloque;
        Vector3 posicionPrevia, velocidad, velocidadPrevia, arrastreMuelle, velArrastre;
        float anguloPrevio, velocidadGiro, giroMuelle, velGiroMuelle;
        float fasePaso, relojPostura;
        PosturaFigura postura = PosturaFigura.Quieta;
        bool posturaForzada;

        Color pigmentoMancha;
        float cantidadMancha;

        // Estado suavizado de las articulaciones del único brazo.
        Vector3 rotHombro, rotCodo, rotMuneca, rotCuerpo;
        float cierrePulgar, cierreIndice, cierreDedos;
        Vector3 desplCabeza, desplCuerpo;

        public float Definicion
        {
            get => definicion;
            set { definicion = Mathf.Clamp01(value); Aplicar(); }
        }

        public PosturaFigura Postura
        {
            get => postura;
            set => FijarPostura(value, false);
        }

        public bool PosturaAutomatica
        {
            get => !posturaForzada;
            set => posturaForzada = !value;
        }

        public bool TieneMancha => cantidadMancha > 0.01f || manchas.Count > 0;
        public Color PigmentoMancha => pigmentoMancha;
        public int CantidadManchas => manchas.Count > 0 ? manchas.Count : (cantidadMancha > 0.01f ? 1 : 0);

        /// <summary>Apertura real del círculo de la cabeza. Nunca llega a cerrarse del todo.</summary>
        public float AperturaActual => Mathf.Lerp(0.32f, 0.09f, definicion);
        /// <summary>Alias conservado para las comprobaciones de partida y regreso.</summary>
        public float AperturaCirculoCabeza => AperturaActual;
        public bool CirculoCabezaAbierto => AperturaActual > 0.01f;

        /// <summary>La figura conserva siempre un único brazo.</summary>
        public int CantidadBrazos => hombro ? 1 : 0;

        public Transform Hombro => hombro;
        public Transform Codo => codo;
        public Transform Muneca => muneca;
        public Renderer TrazoCabeza => trazoCabeza;

        public void FijarMancha(Color color, float intensidad = 0.85f)
        {
            pigmentoMancha = color;
            cantidadMancha = Mathf.Clamp01(intensidad);
            Aplicar();
        }

        public void FijarManchaDeMundo(string idMundo, int ordenMundo, Color color, float intensidad = 0.85f)
        {
            if (string.IsNullOrWhiteSpace(idMundo))
            {
                FijarMancha(color, intensidad);
                return;
            }

            bool encontrada = false;
            for (int i = 0; i < manchas.Count; i++)
            {
                if (manchas[i].idMundo == idMundo)
                {
                    manchas[i] = (idMundo, ordenMundo, color);
                    encontrada = true;
                    break;
                }
            }
            if (!encontrada)
            {
                if (manchas.Count >= MaximoManchas) manchas.RemoveAt(0);
                manchas.Add((idMundo, ordenMundo, color));
            }
            manchas.Sort((a, b) => a.orden.CompareTo(b.orden));

            pigmentoMancha = color;
            cantidadMancha = Mathf.Clamp01(intensidad);
            Aplicar();
        }

        public bool TryObtenerManchaDeMundo(string idMundo, out Color color)
        {
            for (int i = 0; i < manchas.Count; i++)
            {
                if (manchas[i].idMundo == idMundo)
                {
                    color = manchas[i].color;
                    return true;
                }
            }
            color = Color.clear;
            return false;
        }

        public Color[] ObtenerManchasOrdenadas()
        {
            if (manchas.Count == 0)
                return cantidadMancha > 0.01f ? new[] { pigmentoMancha } : Array.Empty<Color>();
            var res = new Color[manchas.Count];
            for (int i = 0; i < manchas.Count; i++) res[i] = manchas[i].color;
            return res;
        }

        public void LimpiarMancha()
        {
            manchas.Clear();
            pigmentoMancha = Color.clear;
            cantidadMancha = 0f;
            Aplicar();
        }

        /// <summary>Interfaz original conservada para compatibilidad.</summary>
        public void Preparar(Transform c, Renderer[] a, Renderer t)
        {
            cuerpo = c;
            aguadas = a;
            trazoCabeza = t;
        }

        /// <summary>Configura el brazo único articulado con codo, muñeca y mano capaz de sostener y trazar.</summary>
        public void PrepararArticulacion(Transform h, Transform co, Transform mu, Transform pu, Transform ind, Transform de)
        {
            hombro = h;
            codo = co;
            muneca = mu;
            pulgar = pu;
            indice = ind;
            dedos = de;
        }

        /// <summary>Fija una postura explícita (útil para el gameplay de trazado, capturas y pruebas).</summary>
        public void FijarPostura(PosturaFigura nueva, bool inmediato = false)
        {
            postura = nueva;
            posturaForzada = true;
            if (inmediato)
            {
                AplicarPostura(1f);
                Aplicar();
            }
        }

        /// <summary>Vuelve a elegir automáticamente entre quieta y caminar según el movimiento.</summary>
        public void LiberarPostura() => posturaForzada = false;

        void OnEnable()
        {
            posicionPrevia = transform.position;
            anguloPrevio = transform.eulerAngles.y;
            AplicarPostura(1f);
            Aplicar();
        }

        void LateUpdate() => AvanzarPostura(Mathf.Max(Time.deltaTime, 0.0001f));

        /// <summary>Avanza la física del velo y las posturas en un paso concreto; usable desde pruebas y editor.</summary>
        public void AvanzarPostura(float dt)
        {
            dt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) relojPostura += dt;

            // Velocidad horizontal, arranque y parada para el velo reactivo.
            Vector3 instantanea = (transform.position - posicionPrevia) / dt;
            instantanea.y = 0f;
            posicionPrevia = transform.position;
            Vector3 velLimitada = Vector3.ClampMagnitude(instantanea, 6f);
            velocidadPrevia = velocidad;
            velocidad = Vector3.Lerp(velocidad, velLimitada, 1f - Mathf.Exp(-6f * dt));

            if (reducir)
            {
                arrastreMuelle = Vector3.Lerp(arrastreMuelle, velocidad * (arrastre * 0.12f), 1f - Mathf.Exp(-8f * dt));
                velArrastre = Vector3.zero;
                giroMuelle = Mathf.Lerp(giroMuelle, 0f, 1f - Mathf.Exp(-8f * dt));
                velGiroMuelle = 0f;
                anguloPrevio = transform.eulerAngles.y;
            }
            else
            {
                // Aceleración: positiva al arrancar (tira hacia atrás), negativa al parar (el bajo rebota adelante).
                Vector3 aceleracion = (velocidad - velocidadPrevia) / dt;
                Vector3 objetivoArrastre = velocidad * arrastre + Vector3.ClampMagnitude(aceleracion, 14f) * (arrastre * 0.22f);
                // Muelle subamortiguado en el bajo del velo para que arranque y parada tengan inercia líquida.
                velArrastre += (objetivoArrastre - arrastreMuelle) * (28f * dt);
                velArrastre *= Mathf.Exp(-5.5f * dt);
                arrastreMuelle += velArrastre * dt;

                // Velocidad angular alrededor de Y: hace girar en espiral el velo al doblar.
                float angActual = transform.eulerAngles.y;
                float deltaAng = Mathf.DeltaAngle(anguloPrevio, angActual);
                anguloPrevio = angActual;
                float giroInst = Mathf.Clamp(deltaAng / dt * Mathf.Deg2Rad, -8f, 8f);
                velocidadGiro = Mathf.Lerp(velocidadGiro, giroInst, 1f - Mathf.Exp(-7f * dt));
                velGiroMuelle += (velocidadGiro - giroMuelle) * (24f * dt);
                velGiroMuelle *= Mathf.Exp(-5f * dt);
                giroMuelle += velGiroMuelle * dt;
            }

            float rapidez = velocidad.magnitude;
            if (!posturaForzada)
                postura = rapidez > 0.22f ? PosturaFigura.Caminar : PosturaFigura.Quieta;
            if (postura == PosturaFigura.Caminar && !reducir)
                fasePaso += dt * Mathf.Lerp(3.2f, 5.4f, Mathf.Clamp01(rapidez / 3.2f));

            float mezcla = 1f - Mathf.Exp(-7.5f * dt);
            AplicarPostura(mezcla);
            Aplicar();
        }

        void AplicarPostura(float mezcla)
        {
            if (!cuerpo) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float t = relojPostura;
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.4f);
            float flotar = 0.05f + (reducir ? 0f : 0.01f + respiro * 0.032f);
            Vector3 localVel = transform.InverseTransformDirection(velocidad);
            float escalaInclinacion = reducir ? 0.20f : 1f;

            Vector3 objCuerpoRot, objCuerpoPos, objCabPos;
            Vector3 objHom, objCod, objMun;
            float objPul, objInd, objDed;

            switch (postura)
            {
                case PosturaFigura.Caminar:
                    float vaiven = reducir ? 0f : Mathf.Sin(fasePaso);
                    flotar += Mathf.Abs(vaiven) * 0.025f;
                    objCuerpoPos = new Vector3(0f, flotar, 0.03f * escalaInclinacion);
                    objCuerpoRot = new Vector3((9.5f + localVel.z * 2.2f) * escalaInclinacion, vaiven * 4.5f, (-localVel.x * 2.6f - giroMuelle * 5f) * escalaInclinacion);
                    objCabPos = new Vector3(0f, 1.74f + respiro * 0.015f, 0.07f * escalaInclinacion);
                    // Brazo único acompaña el paso con curva suave de codo y dedos relajados (sin pliegues en pico).
                    objHom = new Vector3(10f + vaiven * 9f, 10f, 22f);
                    objCod = new Vector3(-26f - vaiven * 6f, -5f, 8f);
                    objMun = new Vector3(-8f, -6f, -10f);
                    objPul = 0.28f; objInd = 0.18f; objDed = 0.30f;
                    break;

                case PosturaFigura.Senalar:
                    // Inclinación atenta hacia delante; el único brazo se extiende con codo, muñeca e índice trazando.
                    objCuerpoPos = new Vector3(0f, flotar + 0.02f * escalaInclinacion, 0.08f * escalaInclinacion);
                    objCuerpoRot = new Vector3(11f, -10f, -3f) * escalaInclinacion;
                    objCabPos = new Vector3(0.02f * escalaInclinacion, 1.73f, 0.11f * escalaInclinacion);
                    objHom = new Vector3(-54f, 12f, 32f);
                    objCod = new Vector3(-20f, -6f, 8f);
                    objMun = new Vector3(-12f, 8f, -10f);
                    objPul = 0.26f; objInd = 0.02f; objDed = 0.44f; // índice extendido para trazar
                    break;

                case PosturaFigura.Soltar:
                    // Paso atrás y apertura generosa: codo curvo y mano abierta con dedos sueltos, sin quiebres angulosos.
                    objCuerpoPos = new Vector3(-0.04f * escalaInclinacion, flotar + 0.03f * escalaInclinacion, -0.10f * escalaInclinacion);
                    objCuerpoRot = new Vector3(-9f, 14f, 4.5f) * escalaInclinacion;
                    objCabPos = new Vector3(-0.03f * escalaInclinacion, 1.76f, -0.05f * escalaInclinacion);
                    objHom = new Vector3(-22f, -16f, 44f);
                    objCod = new Vector3(-24f, 10f, 12f);
                    objMun = new Vector3(14f, 16f, 12f);
                    objPul = -0.06f; objInd = -0.05f; objDed = -0.06f; // dedos suavemente abiertos
                    break;

                default: // Quieta
                    objCuerpoPos = new Vector3(0f, flotar, 0f);
                    objCuerpoRot = new Vector3((localVel.z * 2.0f + respiro * 1.4f) * escalaInclinacion, reducir ? 0f : Mathf.Sin(t * 0.6f) * 2.5f, -localVel.x * 2.0f * escalaInclinacion);
                    objCabPos = new Vector3(0f, 1.74f + respiro * 0.018f, 0.02f);
                    // Brazo separado suavemente del velo (legible en espacio negativo como en Muerte y mano).
                    objHom = new Vector3(-16f + respiro * 3f, 8f, 26f);
                    objCod = new Vector3(-38f + respiro * 4f, -6f, 12f);
                    objMun = new Vector3(-6f, 5f, -12f);
                    objPul = 0.34f; objInd = 0.16f; objDed = 0.34f; // mano sosteniendo suavemente el hilo
                    break;
            }

            desplCuerpo = Vector3.Lerp(desplCuerpo, objCuerpoPos, mezcla);
            rotCuerpo = Vector3.Lerp(rotCuerpo, objCuerpoRot, mezcla);
            desplCabeza = Vector3.Lerp(desplCabeza, objCabPos, mezcla);
            rotHombro = Vector3.Lerp(rotHombro, objHom, mezcla);
            rotCodo = Vector3.Lerp(rotCodo, objCod, mezcla);
            rotMuneca = Vector3.Lerp(rotMuneca, objMun, mezcla);
            cierrePulgar = Mathf.Lerp(cierrePulgar, objPul, mezcla);
            cierreIndice = Mathf.Lerp(cierreIndice, objInd, mezcla);
            cierreDedos = Mathf.Lerp(cierreDedos, objDed, mezcla);

            cuerpo.SetLocalPositionAndRotation(desplCuerpo, Quaternion.Euler(rotCuerpo));
            if (trazoCabeza) trazoCabeza.transform.localPosition = desplCabeza;
            if (hombro) hombro.localRotation = Quaternion.Euler(rotHombro);
            if (codo) codo.localRotation = Quaternion.Euler(rotCodo);
            if (muneca) muneca.localRotation = Quaternion.Euler(rotMuneca);
            if (pulgar) pulgar.localRotation = Quaternion.Euler(-cierrePulgar * 14f, 16f - cierrePulgar * 22f, -14f + cierrePulgar * 18f);
            if (indice) indice.localRotation = Quaternion.Euler(-cierreIndice * 22f, 0f, 0f);
            if (dedos) dedos.localRotation = Quaternion.Euler(-cierreDedos * 28f, 0f, 0f);
        }

        public void Aplicar()
        {
            bloque ??= new MaterialPropertyBlock();

            Color c1 = manchas.Count > 0 ? manchas[0].color : pigmentoMancha;
            Color c2 = manchas.Count > 1 ? manchas[1].color : Color.clear;
            Color c3 = manchas.Count > 2 ? manchas[2].color : Color.clear;
            Color c4 = manchas.Count > 3 ? manchas[3].color : Color.clear;
            Color c5 = manchas.Count > 4 ? manchas[4].color : Color.clear;
            int totalManchas = CantidadManchas;

            Vector4 arr = new(arrastreMuelle.x, arrastreMuelle.y, arrastreMuelle.z, velArrastre.magnitude);
            float enMovimiento = postura == PosturaFigura.Caminar
                ? Mathf.Clamp01(Mathf.Max(0.75f, velocidad.magnitude / 1.8f))
                : Mathf.Clamp01(velocidad.magnitude / 1.8f);
            Vector4 postVelo = postura switch
            {
                PosturaFigura.Caminar => new Vector4(0f, 0f, -0.8f, 0f),
                PosturaFigura.Senalar => new Vector4(-0.25f, 0f, 0.7f, 0f),
                PosturaFigura.Soltar => new Vector4(0.35f, 0f, -0.9f, 0f),
                _ => Vector4.zero,
            };

            if (aguadas != null)
            {
                foreach (Renderer r in aguadas)
                {
                    if (!r) continue;
                    r.GetPropertyBlock(bloque);
                    bloque.SetFloat(IdDefinicion, definicion);
                    bloque.SetFloat(IdMovimiento, enMovimiento);
                    bloque.SetVector(IdArrastre, arr);
                    bloque.SetFloat(IdGiroVelo, giroMuelle);
                    bloque.SetVector(IdPosturaVelo, postVelo);
                    bloque.SetColor(IdPigmentoMancha, c1.linear);
                    bloque.SetFloat(IdCantidadMancha, cantidadMancha);
                    bloque.SetColor(IdPigmentoMancha2, c2.linear);
                    bloque.SetColor(IdPigmentoMancha3, c3.linear);
                    bloque.SetColor(IdPigmentoMancha4, c4.linear);
                    bloque.SetColor(IdPigmentoMancha5, c5.linear);
                    bloque.SetFloat(IdCantidadManchas, totalManchas);
                    r.SetPropertyBlock(bloque);
                }
            }
            if (trazoCabeza)
            {
                trazoCabeza.GetPropertyBlock(bloque);
                bloque.SetFloat(IdApertura, AperturaActual); // nunca se cierra del todo
                bloque.SetFloat(IdMovimiento, enMovimiento);
                trazoCabeza.SetPropertyBlock(bloque);
            }
        }
    }
}
