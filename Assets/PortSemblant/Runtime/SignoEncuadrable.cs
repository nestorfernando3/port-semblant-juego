using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Signo que la figura puede encuadrar para iniciar la gramática del signo rehecho.
    /// Compone un cuadro exacto que contiene todos los elementos que pueden unirse.
    /// </summary>
    public sealed class SignoEncuadrable : MonoBehaviour
    {
        [SerializeField] Transform[] elementos;
        [SerializeField] Vector3 centroActivacion = new(0f, 0f, 3.6f);
        [SerializeField] float radioActivacion = 4.8f;
        [SerializeField] Vector3 direccionVista = new(0f, 0.08f, 1f);
        [SerializeField, Range(24f, 60f)] float campoDeVision = 40f;
        [SerializeField, Range(0.02f, 0.2f)] float margenPantalla = 0.08f;
        [SerializeField, Range(30f, 70f)] float campoMaximoSiHayMuro = 56f;

        static readonly List<SignoEncuadrable> activos = new();
        readonly List<Transform> elementosDinamicos = new();
        bool usarElementosDinamicos;

        public static IReadOnlyList<SignoEncuadrable> Activos => activos;
        public IReadOnlyList<Transform> Elementos => elementos;
        public bool TieneCuadroDinamico => usarElementosDinamicos && elementosDinamicos.Count > 0;
        public Vector3 CentroActivacionMundo => transform.TransformPoint(centroActivacion);
        public float RadioActivacion => radioActivacion;
        public float MargenPantalla => margenPantalla;

        /// <summary>
        /// Sustituye temporalmente los elementos encuadrados (por ejemplo al seguir huellas de Rastrear fuera del primer cuadro).
        /// CamaraCompuesta suaviza el desplazamiento hacia el nuevo encuadre sin tocar su código.
        /// </summary>
        public void FijarElementosDinamicos(IEnumerable<Transform> visibles)
        {
            elementosDinamicos.Clear();
            if (visibles != null)
            {
                foreach (Transform t in visibles)
                    if (t && !elementosDinamicos.Contains(t))
                        elementosDinamicos.Add(t);
            }
            usarElementosDinamicos = elementosDinamicos.Count > 0;
        }

        public void RestaurarCuadroBase()
        {
            elementosDinamicos.Clear();
            usarElementosDinamicos = false;
        }

        public static void Recoger(List<SignoEncuadrable> destino)
        {
            destino.Clear();
            if (activos.Count > 0)
            {
                for (int i = 0; i < activos.Count; i++)
                    if (activos[i]) destino.Add(activos[i]);
                return;
            }
            destino.AddRange(FindObjectsByType<SignoEncuadrable>(FindObjectsSortMode.None));
        }

        public void Preparar(
            Transform[] elems, Vector3 centroLocal, float radio,
            Vector3 vistaLocal, float fov = 40f, float margen = 0.08f)
        {
            elementos = elems;
            centroActivacion = centroLocal;
            radioActivacion = Mathf.Max(0.5f, radio);
            direccionVista = vistaLocal.sqrMagnitude > 0.0001f ? vistaLocal.normalized : Vector3.forward;
            campoDeVision = Mathf.Clamp(fov, 24f, 60f);
            margenPantalla = Mathf.Clamp(margen, 0.02f, 0.2f);
        }

        public bool EstaAlAlcance(Vector3 puntoMundo)
        {
            Vector3 d = puntoMundo - CentroActivacionMundo;
            d.y = 0f;
            return d.sqrMagnitude <= radioActivacion * radioActivacion;
        }

        public float DistanciaHorizontal(Vector3 puntoMundo)
        {
            Vector3 d = puntoMundo - CentroActivacionMundo;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>
        /// Calcula una posición, rotación y campo de visión exactos para que las cajas envolventes de todos
        /// los elementos queden dentro del encuadre con el margen pedido, para el aspecto actual.
        /// </summary>
        public void CalcularCuadro(
            float aspecto, out Vector3 posicion, out Quaternion rotacion, out float fov,
            LayerMask mascaraObstaculos = default, Transform ignorar = null)
        {
            aspecto = Mathf.Max(0.5f, aspecto);
            Vector3 vistaBase = transform.TransformDirection(direccionVista);
            if (vistaBase.sqrMagnitude < 0.0001f) vistaBase = transform.forward;
            vistaBase.Normalize();

            var esquinas = new List<Vector3>(elementos != null ? elementos.Length * 8 : 8);
            Vector3 origen = RecogerEsquinas(esquinas);

            Vector3 vistaElegida = ElegirVistaDespejada(vistaBase, esquinas, origen, aspecto, mascaraObstaculos, ignorar);
            CalcularParaVista(vistaElegida, esquinas, origen, aspecto, mascaraObstaculos, ignorar,
                out posicion, out rotacion, out fov);
        }

        Vector3 ElegirVistaDespejada(
            Vector3 vistaBase, List<Vector3> esquinas, Vector3 origen,
            float aspecto, LayerMask mascaraObstaculos, Transform ignorar)
        {
            float[] desvios = { 0f, 12f, -12f, 20f, -20f };
            Vector3 mejorVista = vistaBase;
            float mejorPuntaje = float.NegativeInfinity;

            for (int i = 0; i < desvios.Length; i++)
            {
                Vector3 vista = (Quaternion.AngleAxis(desvios[i], Vector3.up) * vistaBase).normalized;
                CalcularParaVista(vista, esquinas, origen, aspecto, mascaraObstaculos, ignorar,
                    out Vector3 pos, out _, out float fovUsado);

                bool libreDeMuros = mascaraObstaculos.value == 0 || ElementosSinObstaculoExterno(pos, mascaraObstaculos, ignorar);
                float holguraFigura = DistanciaFiguraAlEje(pos, origen, ignorar);
                bool figuraLibre = holguraFigura >= 1.15f;

                if (libreDeMuros && figuraLibre && fovUsado <= campoDeVision + 0.5f)
                    return vista;

                float puntaje = (libreDeMuros ? 100f : 0f)
                                + Mathf.Min(holguraFigura, 2.5f) * 12f
                                - (fovUsado - campoDeVision) * 2f
                                - Mathf.Abs(desvios[i]) * 0.25f;
                if (puntaje > mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejorVista = vista;
                }
            }
            return mejorVista;
        }

        void CalcularParaVista(
            Vector3 vistaMundo, List<Vector3> esquinas, Vector3 origen,
            float aspecto, LayerMask mascaraObstaculos, Transform ignorar,
            out Vector3 posicion, out Quaternion rotacion, out float fov)
        {
            Vector3 adelante = -vistaMundo;
            rotacion = Quaternion.LookRotation(adelante, Vector3.up);
            Vector3 derecha = rotacion * Vector3.right;
            Vector3 arriba = rotacion * Vector3.up;

            fov = campoDeVision;
            CalcularAjuste(esquinas, origen, derecha, arriba, adelante, fov, aspecto, margenPantalla,
                out float cx, out float cy, out float d, out float dMinimo);

            Vector3 ejeCentro = origen + derecha * cx + arriba * cy;
            posicion = ejeCentro - adelante * d;

            if (mascaraObstaculos.value == 0) return;

            // Si un muro o columna detrás del pasillo limita el retroceso, acerca la cámara y abre el campo de visión.
            Vector3 salida = ejeCentro - adelante * dMinimo;
            float retroceso = d - dMinimo;
            if (retroceso <= 0.05f) return;

            if (BuscarObstaculo(salida, -adelante, retroceso, 0.24f, mascaraObstaculos, ignorar, out float limite))
            {
                float dPermitido = dMinimo + Mathf.Max(0f, limite - 0.16f);
                if (dPermitido < d)
                {
                    float bajo = campoDeVision, alto = Mathf.Max(campoDeVision, campoMaximoSiHayMuro);
                    for (int i = 0; i < 8; i++)
                    {
                        float medio = (bajo + alto) * 0.5f;
                        CalcularAjuste(esquinas, origen, derecha, arriba, adelante, medio, aspecto, margenPantalla,
                            out float _, out float _, out float dPrueba, out float _);
                        if (dPrueba <= dPermitido) alto = medio;
                        else bajo = medio;
                    }
                    fov = alto;
                    CalcularAjuste(esquinas, origen, derecha, arriba, adelante, fov, aspecto, margenPantalla,
                        out cx, out cy, out d, out dMinimo);
                    posicion = origen + derecha * cx + arriba * cy - adelante * Mathf.Min(d, dPermitido);
                }
            }
        }

        /// <summary>Comprueba que ningún volumen externo al puesto tape los elementos enlazables.</summary>
        public bool ElementosSinObstaculoExterno(Vector3 desdeCamara, LayerMask mascara, Transform ignorar = null)
        {
            IReadOnlyList<Transform> activosCuadro = ObtenerElementosParaCuadro();
            if (activosCuadro == null) return true;
            for (int i = 0; i < activosCuadro.Count; i++)
            {
                if (!activosCuadro[i]) continue;
                Bounds b = LimitesDeElemento(activosCuadro[i]);
                Vector3 destino = new(b.center.x, Mathf.Lerp(b.center.y, b.max.y, 0.2f), b.center.z);
                Vector3 vec = destino - desdeCamara;
                float dist = vec.magnitude;
                if (dist < 0.05f) continue;

                RaycastHit[] impactos = Physics.RaycastAll(desdeCamara, vec / dist, dist, mascara, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < impactos.Length; h++)
                {
                    Collider col = impactos[h].collider;
                    if (!col || col.transform.IsChildOf(transform)) continue;
                    if (ignorar && (col.transform == ignorar || col.transform.IsChildOf(ignorar))) continue;
                    return false;
                }
            }
            return true;
        }

        static float DistanciaFiguraAlEje(Vector3 camPos, Vector3 objetivo, Transform figura)
        {
            if (!figura) return 10f;
            Vector3 p = figura.position + Vector3.up * 1.0f;
            Vector3 ab = objetivo - camPos;
            float largoSq = ab.sqrMagnitude;
            if (largoSq < 0.001f) return 10f;
            float t = Vector3.Dot(p - camPos, ab) / largoSq;
            if (t <= 0.05f || t >= 0.95f) return 10f;
            Vector3 proy = camPos + ab * t;
            Vector3 diff = p - proy;
            diff.y *= 0.4f;
            return diff.magnitude;
        }

        public static Bounds LimitesDeElemento(Transform elemento)
        {
            var reservado = elemento.GetComponent<VolumenDeEncuadre>();
            if (reservado) return reservado.ObtenerLimitesMundo();

            var renderers = elemento.GetComponentsInChildren<Renderer>();
            bool tiene = false;
            Bounds limites = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i].enabled) continue;
                if (!tiene) { limites = renderers[i].bounds; tiene = true; }
                else limites.Encapsulate(renderers[i].bounds);
            }
            if (tiene) return limites;

            var colisionadores = elemento.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colisionadores.Length; i++)
            {
                if (!colisionadores[i].enabled || colisionadores[i].isTrigger) continue;
                if (!tiene) { limites = colisionadores[i].bounds; tiene = true; }
                else limites.Encapsulate(colisionadores[i].bounds);
            }
            return tiene ? limites : new Bounds(elemento.position, Vector3.one * 0.3f);
        }

        Vector3 RecogerEsquinas(List<Vector3> destino)
        {
            destino.Clear();
            IReadOnlyList<Transform> activosCuadro = ObtenerElementosParaCuadro();
            if (activosCuadro != null && activosCuadro.Count > 0)
            {
                for (int i = 0; i < activosCuadro.Count; i++)
                {
                    if (!activosCuadro[i]) continue;
                    AgregarEsquinas(LimitesDeElemento(activosCuadro[i]), destino);
                }
            }
            if (destino.Count == 0)
                AgregarEsquinas(new Bounds(transform.position + Vector3.up * 1.4f, Vector3.one * 2f), destino);

            Vector3 suma = Vector3.zero;
            for (int i = 0; i < destino.Count; i++) suma += destino[i];
            return suma / destino.Count;
        }

        IReadOnlyList<Transform> ObtenerElementosParaCuadro() =>
            usarElementosDinamicos && elementosDinamicos.Count > 0 ? elementosDinamicos : elementos;

        static void AgregarEsquinas(Bounds b, List<Vector3> destino)
        {
            Vector3 c = b.center, e = b.extents;
            destino.Add(new Vector3(c.x - e.x, c.y - e.y, c.z - e.z));
            destino.Add(new Vector3(c.x - e.x, c.y - e.y, c.z + e.z));
            destino.Add(new Vector3(c.x - e.x, c.y + e.y, c.z - e.z));
            destino.Add(new Vector3(c.x - e.x, c.y + e.y, c.z + e.z));
            destino.Add(new Vector3(c.x + e.x, c.y - e.y, c.z - e.z));
            destino.Add(new Vector3(c.x + e.x, c.y - e.y, c.z + e.z));
            destino.Add(new Vector3(c.x + e.x, c.y + e.y, c.z - e.z));
            destino.Add(new Vector3(c.x + e.x, c.y + e.y, c.z + e.z));
        }

        static void CalcularAjuste(
            List<Vector3> esquinas, Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 adelante,
            float fovGrados, float aspecto, float margen,
            out float cx, out float cy, out float d, out float dMinimo)
        {
            float escala = Mathf.Max(0.1f, 1f - 2f * margen);
            float kV = Mathf.Tan(fovGrados * 0.5f * Mathf.Deg2Rad) * escala;
            float kH = kV * aspecto;

            float lx = float.NegativeInfinity, rx = float.PositiveInfinity;
            float ly = float.NegativeInfinity, ry = float.PositiveInfinity;
            float zMin = float.PositiveInfinity;

            for (int i = 0; i < esquinas.Count; i++)
            {
                Vector3 rel = esquinas[i] - origen;
                float px = Vector3.Dot(rel, derecha);
                float py = Vector3.Dot(rel, arriba);
                float pz = Vector3.Dot(rel, adelante);

                lx = Mathf.Max(lx, px - pz * kH);
                rx = Mathf.Min(rx, px + pz * kH);
                ly = Mathf.Max(ly, py - pz * kV);
                ry = Mathf.Min(ry, py + pz * kV);
                zMin = Mathf.Min(zMin, pz);
            }

            cx = 0.5f * (lx + rx);
            cy = 0.5f * (ly + ry);
            float dx = (lx - rx) / (2f * kH);
            float dy = (ly - ry) / (2f * kV);
            dMinimo = -zMin + 1.0f;
            d = Mathf.Max(dx, dy, dMinimo);
        }

        bool BuscarObstaculo(Vector3 inicio, Vector3 direccion, float distancia, float radio, LayerMask mascara, Transform ignorar, out float menorDistancia)
        {
            menorDistancia = distancia;
            RaycastHit[] impactos = Physics.SphereCastAll(inicio, radio, direccion, distancia, mascara, QueryTriggerInteraction.Ignore);
            bool hallado = false;
            for (int i = 0; i < impactos.Length; i++)
            {
                Collider col = impactos[i].collider;
                if (!col || col.transform.IsChildOf(transform)) continue;
                if (ignorar && col.transform.IsChildOf(ignorar)) continue;
                if (impactos[i].distance < menorDistancia)
                {
                    menorDistancia = impactos[i].distance;
                    hallado = true;
                }
            }
            return hallado;
        }

        void OnEnable() { if (!activos.Contains(this)) activos.Add(this); }
        void OnDisable() => activos.Remove(this);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.35f, 0.55f, 0.7f);
            Gizmos.DrawWireSphere(CentroActivacionMundo, radioActivacion);
            if (elementos == null) return;
            foreach (Transform e in elementos)
            {
                if (!e) continue;
                Bounds b = LimitesDeElemento(e);
                Gizmos.DrawWireCube(b.center, b.size);
            }
        }
    }
}
