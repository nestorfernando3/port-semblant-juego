using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>Hilo de tinta que la figura lleva en la mano. Es la misma línea con la que trazará vínculos.</summary>
    [DefaultExecutionOrder(15)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class HiloDeTinta : MonoBehaviour
    {
        [SerializeField] int puntos = 26;
        [SerializeField] float tramo = 0.078f;
        [SerializeField] float peso = 1.45f;
        [SerializeField] float viento = 0.82f;
        [SerializeField] float alturaMinima = 0.05f;

        const float Paso = 1f / 60f;
        const float SaltoMaximo = 1.5f;
        const float RadioTorso = 0.42f;

        LineRenderer linea;
        FiguraEterea figura;
        Vector3[] actual, previo;
        float resto, reloj;
        Vector3? anclaExterna;

        public Vector3 OrigenMundo => transform.position;
        public Vector3 PuntaMundo => actual != null && actual.Length > 0 ? actual[actual.Length - 1] : transform.position;

        /// <summary>Cuando se fija al encuadrar o trazar, el hilo se tiende hacia el punto activo del cuadro.</summary>
        public Vector3? AnclaExterna
        {
            get => anclaExterna;
            set
            {
                bool soltoAncla = anclaExterna.HasValue && !value.HasValue;
                anclaExterna = value;
                if (soltoAncla && actual != null && actual.Length == puntos)
                {
                    // Al soltar un ancla estirada evita que los segmentos colapsen quebrados sobre el torso.
                    Reiniciar();
                    Simular(24);
                }
            }
        }

        Transform RaizFigura => figura ? figura.transform : transform.root;

        void OnEnable() => Reiniciar();

        public void Reiniciar()
        {
            linea = GetComponent<LineRenderer>();
            figura = GetComponentInParent<FiguraEterea>();
            linea.useWorldSpace = true;
            linea.positionCount = puntos;
            actual = new Vector3[puntos];
            previo = new Vector3[puntos];

            Transform raiz = RaizFigura;
            Vector3 afuera = DireccionSalidaMano(raiz);
            Vector3 centroCuerpo = raiz.position;
            float suelo = centroCuerpo.y + alturaMinima;
            for (int i = 0; i < puntos; i++)
            {
                Vector3 p = transform.position + afuera * (tramo * i);
                if (i > 0) p = DespejarTorso(p, centroCuerpo, afuera);
                if (p.y < suelo) p.y = suelo;
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
        }

        void LateUpdate()
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            // Si la figura salta de lugar, el hilo aparece con ella en vez de cruzar la escena.
            if ((transform.position - actual[0]).sqrMagnitude > SaltoMaximo * SaltoMaximo) Reiniciar();

            if (anclaExterna.HasValue)
            {
                TenderHacia(anclaExterna.Value, Time.time);
                return;
            }

            resto = Mathf.Min(resto + Time.deltaTime, 0.1f);
            for (; resto >= Paso; resto -= Paso) Avanzar();
            actual[0] = transform.position;
            linea.SetPositions(actual);
        }

        public void TenderHacia(Vector3 destino, float tiempo = 0f)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            Transform raiz = RaizFigura;
            Vector3 origen = transform.position;
            float distancia = Vector3.Distance(origen, destino);
            float comba = Mathf.Min(0.45f, distancia * 0.12f);
            float pasoT = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Floor(tiempo * 4f) * 1.17f;
            float amplitudTemblor = OpcionesDelJuego.ReducirMovimiento ? 0f : 0.035f;
            Vector3 salida = DireccionSalidaMano(raiz);
            // Punto de control adelantado hacia fuera de la mano para salir limpio sin cortar el torso.
            Vector3 control = Vector3.Lerp(origen, destino, 0.35f) + salida * Mathf.Min(0.65f, distancia * 0.25f);
            Vector3 centroCuerpo = raiz.position;

            for (int i = 0; i < puntos; i++)
            {
                float t = (float)i / (puntos - 1);
                float u = 1f - t;
                Vector3 p = u * u * origen + 2f * u * t * control + t * t * destino;
                float arco = Mathf.Sin(t * Mathf.PI);
                p.y -= comba * arco;
                float n = (Mathf.PerlinNoise(t * 5.3f + pasoT, 2.7f) - 0.5f) * amplitudTemblor * arco;
                p += Vector3.up * n;
                if (i > 0 && i < puntos - 1)
                    p = DespejarTorso(p, centroCuerpo, salida);
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
        }

        /// <summary>Adelanta la simulación; sirve para las capturas, donde no corre el tiempo de juego.</summary>
        public void Simular(int pasos)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            for (int i = 0; i < pasos; i++) Avanzar();
            actual[0] = transform.position;
            linea.SetPositions(actual);
        }

        void Avanzar()
        {
            reloj += Paso;
            Transform raiz = RaizFigura;
            float suelo = raiz.position.y + alturaMinima;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float vientoEfectivo = reducir ? viento * 0.2f : viento;
            float rafaga = reducir ? 0.8f : 3.2f;

            // El hilo nace de la muñeca articulada pero el viento usa la raíz de la figura para jamás cruzar el torso.
            Vector3 afuera = raiz.right;
            afuera.y = 0f;
            if (afuera.sqrMagnitude < 0.0001f) afuera = Vector3.right;
            afuera.Normalize();

            Vector3 delante = raiz.forward;
            delante.y = 0f;
            if (delante.sqrMagnitude < 0.0001f) delante = Vector3.forward;
            delante.Normalize();

            Vector3 centroCuerpo = raiz.position;
            PosturaFigura postura = figura ? figura.Postura : PosturaFigura.Quieta;
            float pesoActual = postura == PosturaFigura.Soltar ? peso * 0.45f : peso;

            for (int i = 1; i < puntos; i++)
            {
                float u = (float)i / (puntos - 1);
                float n = Mathf.PerlinNoise(reloj * 0.45f, i * 0.13f) - 0.5f;
                float m = Mathf.PerlinNoise(i * 0.17f, reloj * 0.6f + 7f) - 0.45f;
                Vector3 fuerza = afuera * (vientoEfectivo * (0.95f + n * 1.15f))
                               + Vector3.up * (-pesoActual + m * rafaga * 0.65f)
                               + delante * (vientoEfectivo * (0.20f + n * 1.25f));

                if (!reducir)
                {
                    // Al señalar proyecta el primer tercio; al soltar se abre hacia fuera con ligereza.
                    if (postura == PosturaFigura.Senalar)
                        fuerza += (delante * 1.45f + Vector3.up * 0.35f) * (1f - u * 0.7f);
                    else if (postura == PosturaFigura.Soltar)
                        fuerza += (delante * 0.9f + afuera * 0.75f + Vector3.up * 0.55f) * u;
                }

                Vector3 nuevo = actual[i] + (actual[i] - previo[i]) * 0.960f + fuerza * (Paso * Paso);
                previo[i] = actual[i];
                actual[i] = nuevo;
            }
            for (int vuelta = 0; vuelta < 10; vuelta++)
            {
                actual[0] = transform.position;
                for (int i = 1; i < puntos; i++)
                {
                    Vector3 d = actual[i] - actual[i - 1];
                    Vector3 ajuste = d * ((d.magnitude - tramo) / Mathf.Max(d.magnitude, 0.0001f));
                    if (i == 1) actual[i] -= ajuste;
                    else { actual[i] -= ajuste * 0.5f; actual[i - 1] += ajuste * 0.5f; }
                    actual[i] = DespejarTorso(actual[i], centroCuerpo, afuera);
                    if (actual[i].y < suelo) actual[i].y = suelo;
                }
            }
        }

        static Vector3 DireccionSalidaMano(Transform raiz)
        {
            Vector3 dir = raiz.right * 0.85f + raiz.forward * 0.22f - Vector3.up * 0.14f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
        }

        static Vector3 DespejarTorso(Vector3 p, Vector3 centroCuerpo, Vector3 respaldoAfuera)
        {
            if (p.y < centroCuerpo.y + 0.05f || p.y > centroCuerpo.y + 1.65f) return p;
            Vector2 horiz = new(p.x - centroCuerpo.x, p.z - centroCuerpo.z);
            float dist = horiz.magnitude;
            if (dist >= RadioTorso) return p;

            Vector2 dir = dist > 0.001f
                ? horiz / dist
                : new Vector2(respaldoAfuera.x, respaldoAfuera.z).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            p.x = centroCuerpo.x + dir.x * RadioTorso;
            p.z = centroCuerpo.z + dir.y * RadioTorso;
            return p;
        }
    }
}
