using System.Collections.Generic;
using PortSemblant.Datos;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Dibuja dos o tres formas pintadas a línea de tinta directamente sobre la cara del letrero
    /// cuando existen vínculos. Sin menús ni dianas sobre las tarjetas: solo el borde pintado responde al foco.
    /// </summary>
    public sealed class SelectorDeFormasEnLetrero : MonoBehaviour
    {
        public sealed class OpcionEnLetrero
        {
            public string IdForma;
            public Transform Raiz;
            public Vector3 PosicionMundo => Raiz ? Raiz.position : Vector3.zero;
            internal Material Material;
            internal Texture2D Textura;
            internal Vector3 EscalaBase;
        }

        static readonly int IdFoco = Shader.PropertyToID("_Foco");
        static readonly int IdElegida = Shader.PropertyToID("_Elegida");
        static readonly int IdDebil = Shader.PropertyToID("_Debil");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");

        readonly List<OpcionEnLetrero> opciones = new();
        Shader shaderForma;
        Transform contenedor;
        SignoEnEscena signoMostrado;

        public IReadOnlyList<OpcionEnLetrero> Opciones => opciones;
        public bool Visible => contenedor && contenedor.gameObject.activeSelf && opciones.Count > 0;

        void Awake() => shaderForma = Shader.Find("PortSemblant/FormaPintada");

        public void MostrarPara(SignoEnEscena signo)
        {
            if (!signo || !signo.Datos || signo.Datos.formas == null || signo.Datos.formas.Length == 0)
            {
                Ocultar();
                return;
            }

            if (signoMostrado == signo && Visible) return;

            Ocultar();
            signoMostrado = signo;
            if (!shaderForma) shaderForma = Shader.Find("PortSemblant/FormaPintada");

            var go = new GameObject("FormasPintadasEnLetrero");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(signo.SoporteFormas, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            go.transform.localRotation = Quaternion.identity;
            contenedor = go.transform;

            FormaDato[] formas = signo.Datos.formas;
            int n = Mathf.Min(formas.Length, 3);
            float paso = n == 2 ? 1.12f : 0.96f;
            float inicioX = -(n - 1) * paso * 0.5f;

            for (int i = 0; i < n; i++)
            {
                FormaDato f = formas[i];
                var placa = new GameObject("Forma_" + f.id);
                placa.hideFlags = HideFlags.DontSave;
                placa.layer = OclusionCamara.CapaIgnorarRayos;
                placa.transform.SetParent(contenedor, false);
                placa.transform.localPosition = new Vector3(inicioX + i * paso, 0f, 0f);
                // Giro de 180° en Y para que u=0 quede a la izquierda de la cámara mirando hacia el puesto.
                placa.transform.localRotation = Quaternion.Euler(0f, 180f, (i - (n - 1) * 0.5f) * 1.8f);
                Vector3 escalaBase = new(0.88f, 0.66f, 1f);
                placa.transform.localScale = escalaBase;

                Texture2D tex = DibujarIlustracionDeTinta(f.icono);
                var mat = new Material(shaderForma) { hideFlags = HideFlags.DontSave };
                mat.mainTexture = tex;

                placa.AddComponent<MeshFilter>().sharedMesh = PuntoDeElemento.ObtenerCuadro();
                var mr = placa.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                opciones.Add(new OpcionEnLetrero
                {
                    IdForma = f.id,
                    Raiz = placa.transform,
                    Material = mat,
                    Textura = tex,
                    EscalaBase = escalaBase,
                });
            }
        }

        public void ActualizarEstado(string formaEnfocada, string formaPropuesta, bool firmezaDebil, float pulso = 0f)
        {
            for (int i = 0; i < opciones.Count; i++)
            {
                OpcionEnLetrero op = opciones[i];
                if (!op.Raiz) continue;
                bool foco = op.IdForma == formaEnfocada;
                bool elegida = op.IdForma == formaPropuesta;

                float escala = elegida ? 1.16f : foco ? 1.09f : 0.96f;
                op.Raiz.localScale = op.EscalaBase * escala;
                Vector3 pos = op.Raiz.localPosition;
                pos.z = elegida ? 0.12f : foco ? 0.06f : 0f;
                op.Raiz.localPosition = pos;

                if (op.Material)
                {
                    op.Material.SetFloat(IdFoco, foco ? 1f : 0f);
                    op.Material.SetFloat(IdElegida, elegida ? 1f : 0f);
                    op.Material.SetFloat(IdDebil, elegida && firmezaDebil ? 1f : 0f);
                    op.Material.SetFloat(IdPulso, pulso);
                }
            }
        }

        public void Ocultar()
        {
            for (int i = 0; i < opciones.Count; i++)
            {
                if (opciones[i].Material) Destroy(opciones[i].Material);
                if (opciones[i].Textura) Destroy(opciones[i].Textura);
            }
            opciones.Clear();
            if (contenedor) Destroy(contenedor.gameObject);
            contenedor = null;
            signoMostrado = null;
        }

        void OnDestroy() => Ocultar();

        // ---- Generador de dibujos reconocibles a línea de tinta (R = tinta, G = aguada suave) ----

        static Texture2D DibujarIlustracionDeTinta(string icono)
        {
            const int W = 256, H = 192;
            var lienzo = new LienzoTinta(W, H);

            switch (icono)
            {
                case "gaviota":
                    // Dos olas suaves al pie y una gaviota con alas arqueadas sobre el mar.
                    lienzo.Onda(0.12f, 0.88f, 0.23f, 0.035f, 2.2f, 3.2f, aguada: true);
                    lienzo.Onda(0.18f, 0.84f, 0.15f, 0.028f, 2.0f, 2.6f, aguada: true);
                    lienzo.Curva(new(0.15f, 0.62f), new(0.32f, 0.82f), new(0.50f, 0.56f), 4.6f);
                    lienzo.Curva(new(0.50f, 0.56f), new(0.68f, 0.82f), new(0.86f, 0.62f), 4.6f);
                    lienzo.Curva(new(0.38f, 0.52f), new(0.50f, 0.48f), new(0.60f, 0.54f), 3.2f);
                    lienzo.Linea(new(0.58f, 0.54f), new(0.67f, 0.52f), 2.8f); // pico
                    lienzo.Punto(new(0.54f, 0.55f), 3.4f);
                    break;

                case "ola-cesta":
                    // Cesta tejida con borde curvo, dos colas de pescado asomando y una ola debajo.
                    lienzo.Onda(0.12f, 0.88f, 0.16f, 0.03f, 2.4f, 3.0f, aguada: true);
                    // Cuerpo curvo de la cesta.
                    lienzo.Curva(new(0.22f, 0.58f), new(0.26f, 0.25f), new(0.50f, 0.25f), 4.2f);
                    lienzo.Curva(new(0.78f, 0.58f), new(0.74f, 0.25f), new(0.50f, 0.25f), 4.2f);
                    lienzo.Curva(new(0.20f, 0.58f), new(0.50f, 0.64f), new(0.80f, 0.58f), 4.5f);
                    lienzo.Curva(new(0.20f, 0.58f), new(0.50f, 0.52f), new(0.80f, 0.58f), 3.4f);
                    // Entramado de mimbre en líneas cruzadas.
                    for (int k = 0; k < 4; k++)
                    {
                        float x = 0.30f + k * 0.13f;
                        lienzo.Linea(new(x, 0.54f), new(x + 0.05f, 0.28f), 2.2f);
                        lienzo.Linea(new(x + 0.07f, 0.54f), new(x - 0.03f, 0.28f), 2.2f);
                    }
                    lienzo.Curva(new(0.26f, 0.42f), new(0.50f, 0.37f), new(0.74f, 0.42f), 2.4f);
                    // Dos peces asomando de la cesta.
                    lienzo.PezContorno(new(0.40f, 0.72f), 0.14f, 0.06f, 32f);
                    lienzo.PezContorno(new(0.61f, 0.73f), 0.14f, 0.06f, -26f);
                    break;

                case "pescado-tendido":
                    // Cuerda horizontal y tres pescados colgados con contorno claro y ojos.
                    lienzo.Curva(new(0.10f, 0.78f), new(0.50f, 0.73f), new(0.90f, 0.79f), 3.6f);
                    for (int k = 0; k < 3; k++)
                    {
                        float cx = 0.26f + k * 0.24f;
                        float largo = k == 1 ? 0.21f : 0.18f;
                        lienzo.Linea(new(cx, 0.76f), new(cx, 0.66f), 2.2f);
                        lienzo.PezContorno(new(cx, 0.44f), largo, 0.072f, 90f);
                    }
                    break;

                case "espina":
                    // Espina de pescado reconocible: cabeza, columna, cinco costillas y cola abierta.
                    lienzo.Curva(new(0.18f, 0.50f), new(0.50f, 0.56f), new(0.78f, 0.50f), 4.4f);
                    // Cabeza triangular redondeada.
                    lienzo.Curva(new(0.14f, 0.50f), new(0.22f, 0.68f), new(0.30f, 0.52f), 4.0f);
                    lienzo.Curva(new(0.14f, 0.50f), new(0.22f, 0.32f), new(0.30f, 0.48f), 4.0f);
                    lienzo.Punto(new(0.22f, 0.54f), 3.5f);
                    // Costillas arqueadas.
                    for (int k = 0; k < 5; k++)
                    {
                        float x = 0.36f + k * 0.085f;
                        float h = 0.20f - Mathf.Abs(k - 1.8f) * 0.032f;
                        lienzo.Curva(new(x, 0.52f + h), new(x + 0.03f, 0.52f), new(x, 0.52f - h), 3.2f);
                    }
                    // Cola ahorquillada.
                    lienzo.Linea(new(0.76f, 0.50f), new(0.88f, 0.67f), 3.8f);
                    lienzo.Linea(new(0.76f, 0.50f), new(0.88f, 0.33f), 3.8f);
                    lienzo.Curva(new(0.88f, 0.67f), new(0.82f, 0.50f), new(0.88f, 0.33f), 3.0f);
                    break;

                case "pez-salto":
                    // Pez saltando en arco sobre dos crestas de agua.
                    lienzo.Onda(0.10f, 0.90f, 0.26f, 0.045f, 2.5f, 3.6f, aguada: true);
                    lienzo.Onda(0.16f, 0.86f, 0.16f, 0.032f, 2.0f, 2.8f, aguada: true);
                    lienzo.PezContorno(new(0.49f, 0.62f), 0.27f, 0.11f, -18f);
                    break;

                case "cola":
                    // Cola de pez saliendo de ondas concéntricas en el agua.
                    lienzo.Onda(0.12f, 0.88f, 0.28f, 0.035f, 2.2f, 3.2f, aguada: true);
                    lienzo.Curva(new(0.44f, 0.30f), new(0.46f, 0.56f), new(0.24f, 0.78f), 4.4f);
                    lienzo.Curva(new(0.56f, 0.30f), new(0.54f, 0.56f), new(0.76f, 0.78f), 4.4f);
                    lienzo.Curva(new(0.24f, 0.78f), new(0.50f, 0.60f), new(0.76f, 0.78f), 3.8f);
                    break;

                case "pescado-en-agua":
                    // Tina con superficie de agua y pez nadando dentro.
                    lienzo.Curva(new(0.16f, 0.44f), new(0.20f, 0.18f), new(0.50f, 0.18f), 4.0f);
                    lienzo.Curva(new(0.84f, 0.44f), new(0.80f, 0.18f), new(0.50f, 0.18f), 4.0f);
                    lienzo.Onda(0.16f, 0.84f, 0.44f, 0.025f, 3.0f, 3.2f, aguada: true);
                    lienzo.PezContorno(new(0.48f, 0.65f), 0.23f, 0.095f, 8f);
                    break;

                case "sarten":
                    // Sartén con mango inclinado y tres espirales de humo.
                    lienzo.Curva(new(0.16f, 0.44f), new(0.20f, 0.22f), new(0.42f, 0.22f), 4.4f);
                    lienzo.Curva(new(0.68f, 0.44f), new(0.64f, 0.22f), new(0.42f, 0.22f), 4.4f);
                    lienzo.Linea(new(0.16f, 0.44f), new(0.68f, 0.44f), 4.2f);
                    lienzo.Linea(new(0.66f, 0.42f), new(0.89f, 0.56f), 5.0f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.28f + k * 0.14f;
                        lienzo.Curva(new(x, 0.52f), new(x - 0.05f, 0.66f), new(x + 0.03f, 0.82f), 2.8f, aguada: true);
                    }
                    break;

                case "pescado-en-aceite":
                    // Pez sobre ondas de calor y vapor.
                    lienzo.PezContorno(new(0.48f, 0.38f), 0.26f, 0.10f, 0f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.30f + k * 0.19f;
                        lienzo.Curva(new(x, 0.56f), new(x + 0.05f, 0.69f), new(x - 0.03f, 0.84f), 3.0f, aguada: true);
                    }
                    break;

                case "bloque":
                    // Bloque de hielo en perspectiva isométrica con destellos diagonales.
                    lienzo.Poligono(new Vector2[] { new(0.50f, 0.84f), new(0.78f, 0.68f), new(0.50f, 0.52f), new(0.22f, 0.68f) }, 3.8f);
                    lienzo.Linea(new(0.22f, 0.68f), new(0.22f, 0.32f), 3.8f);
                    lienzo.Linea(new(0.50f, 0.52f), new(0.50f, 0.16f), 3.8f);
                    lienzo.Linea(new(0.78f, 0.68f), new(0.78f, 0.32f), 3.8f);
                    lienzo.Linea(new(0.22f, 0.32f), new(0.50f, 0.16f), 3.8f);
                    lienzo.Linea(new(0.78f, 0.32f), new(0.50f, 0.16f), 3.8f);
                    lienzo.Linea(new(0.32f, 0.52f), new(0.42f, 0.38f), 2.4f, aguada: true);
                    lienzo.Linea(new(0.58f, 0.48f), new(0.68f, 0.36f), 2.4f, aguada: true);
                    break;

                case "hielo-partido":
                    // Bloque partido en dos mitades con grieta en zigzag.
                    lienzo.Poligono(new Vector2[] { new(0.18f, 0.72f), new(0.44f, 0.76f), new(0.46f, 0.24f), new(0.20f, 0.26f) }, 3.8f);
                    lienzo.Poligono(new Vector2[] { new(0.56f, 0.76f), new(0.82f, 0.70f), new(0.80f, 0.24f), new(0.54f, 0.22f) }, 3.8f);
                    lienzo.Linea(new(0.50f, 0.84f), new(0.47f, 0.52f), 2.8f, aguada: true);
                    lienzo.Linea(new(0.47f, 0.52f), new(0.53f, 0.18f), 2.8f, aguada: true);
                    break;

                case "franjas":
                    // Toldo con festón inferior y franjas verticales dibujadas a pulso.
                    lienzo.Linea(new(0.14f, 0.78f), new(0.86f, 0.78f), 4.2f);
                    for (int k = 0; k <= 4; k++)
                    {
                        float x = 0.16f + k * 0.17f;
                        lienzo.Linea(new(x, 0.78f), new(x, 0.32f), k % 2 == 0 ? 4.0f : 2.6f);
                        if (k < 4)
                            lienzo.Curva(new(x, 0.32f), new(x + 0.085f, 0.18f), new(x + 0.17f, 0.32f), 3.6f);
                    }
                    break;

                case "huella":
                    // Tres huellas en arco que conducen hasta una marca de carga.
                    lienzo.Curva(new(0.14f, 0.24f), new(0.46f, 0.56f), new(0.84f, 0.74f), 2.8f, aguada: true);
                    lienzo.Punto(new(0.24f, 0.30f), 11f);
                    lienzo.Punto(new(0.49f, 0.50f), 11f);
                    lienzo.Punto(new(0.75f, 0.68f), 12f);
                    lienzo.Poligono(new Vector2[] { new(0.68f, 0.56f), new(0.86f, 0.56f), new(0.86f, 0.82f), new(0.68f, 0.82f) }, 3.4f);
                    break;

                case "saco":
                    // Saco atado en lo alto con marca de mano en el centro.
                    lienzo.Curva(new(0.26f, 0.20f), new(0.16f, 0.48f), new(0.36f, 0.72f), 4.2f);
                    lienzo.Curva(new(0.74f, 0.20f), new(0.84f, 0.48f), new(0.64f, 0.72f), 4.2f);
                    lienzo.Curva(new(0.26f, 0.20f), new(0.50f, 0.14f), new(0.74f, 0.20f), 4.2f);
                    lienzo.Linea(new(0.36f, 0.72f), new(0.64f, 0.72f), 4.4f);
                    lienzo.Curva(new(0.38f, 0.72f), new(0.50f, 0.88f), new(0.62f, 0.72f), 3.6f);
                    lienzo.Punto(new(0.50f, 0.46f), 9f, esAguada: true);
                    break;

                case "marco-ampliado":
                    // Cuadro interior conservado dentro de un marco exterior ampliado.
                    lienzo.Poligono(new Vector2[] { new(0.14f, 0.20f), new(0.86f, 0.20f), new(0.86f, 0.80f), new(0.14f, 0.80f) }, 4.2f);
                    lienzo.Poligono(new Vector2[] { new(0.34f, 0.34f), new(0.66f, 0.34f), new(0.66f, 0.66f), new(0.34f, 0.66f) }, 3.4f);
                    lienzo.Linea(new(0.18f, 0.50f), new(0.30f, 0.50f), 3.0f, aguada: true);
                    lienzo.Linea(new(0.70f, 0.50f), new(0.82f, 0.50f), 3.0f, aguada: true);
                    break;

                case "telon":
                    // Telón pintado sostenido por dos postes y un horizonte curvo detrás.
                    lienzo.Linea(new(0.18f, 0.16f), new(0.18f, 0.84f), 4.2f);
                    lienzo.Linea(new(0.82f, 0.16f), new(0.82f, 0.84f), 4.2f);
                    lienzo.Linea(new(0.14f, 0.80f), new(0.86f, 0.80f), 4.0f);
                    lienzo.Onda(0.20f, 0.80f, 0.48f, 0.07f, 1.8f, 3.2f, aguada: true);
                    lienzo.Curva(new(0.20f, 0.24f), new(0.50f, 0.36f), new(0.80f, 0.24f), 3.6f);
                    break;

                case "dos-nombres":
                    // Dos banderolas paralelas encima de la placa original sin tachar.
                    lienzo.Poligono(new Vector2[] { new(0.14f, 0.56f), new(0.48f, 0.56f), new(0.48f, 0.82f), new(0.14f, 0.82f) }, 4.0f);
                    lienzo.Poligono(new Vector2[] { new(0.52f, 0.56f), new(0.86f, 0.56f), new(0.86f, 0.82f), new(0.52f, 0.82f) }, 4.0f);
                    lienzo.Poligono(new Vector2[] { new(0.28f, 0.20f), new(0.72f, 0.20f), new(0.72f, 0.42f), new(0.28f, 0.42f) }, 2.8f);
                    lienzo.Linea(new(0.20f, 0.69f), new(0.42f, 0.69f), 3.0f, aguada: true);
                    lienzo.Linea(new(0.58f, 0.69f), new(0.80f, 0.69f), 3.0f, aguada: true);
                    break;

                case "plaza-canto":
                    // Arcos sonoros que brotan desde el suelo de la plaza hacia ambos lados.
                    lienzo.Linea(new(0.14f, 0.22f), new(0.86f, 0.22f), 4.0f);
                    lienzo.Curva(new(0.24f, 0.26f), new(0.50f, 0.64f), new(0.76f, 0.26f), 4.0f);
                    lienzo.Curva(new(0.16f, 0.40f), new(0.50f, 0.86f), new(0.84f, 0.40f), 3.2f, aguada: true);
                    lienzo.Punto(new(0.38f, 0.36f), 6f);
                    lienzo.Punto(new(0.62f, 0.36f), 6f);
                    break;

                case "casa-abierta":
                    // Casa de línea abierta con puerta sin cerrar y trazo que sigue en el aire.
                    lienzo.Linea(new(0.22f, 0.20f), new(0.22f, 0.56f), 4.2f);
                    lienzo.Linea(new(0.22f, 0.56f), new(0.50f, 0.82f), 4.2f);
                    lienzo.Linea(new(0.50f, 0.82f), new(0.78f, 0.56f), 4.2f);
                    lienzo.Linea(new(0.78f, 0.56f), new(0.78f, 0.20f), 4.2f);
                    lienzo.Curva(new(0.42f, 0.20f), new(0.50f, 0.50f), new(0.62f, 0.26f), 3.4f, aguada: true);
                    lienzo.Curva(new(0.62f, 0.26f), new(0.74f, 0.16f), new(0.88f, 0.30f), 3.2f);
                    break;

                case "hilo-abierto":
                    // Trazo ondulante que nace en un punto y queda suelto al viento sin cerrarse.
                    lienzo.Punto(new(0.18f, 0.48f), 9f);
                    lienzo.Curva(new(0.18f, 0.48f), new(0.42f, 0.78f), new(0.56f, 0.48f), 4.4f);
                    lienzo.Curva(new(0.56f, 0.48f), new(0.72f, 0.20f), new(0.86f, 0.56f), 4.0f);
                    lienzo.Onda(0.58f, 0.88f, 0.68f, 0.04f, 1.5f, 2.4f, aguada: true);
                    break;

                default: // "vela"
                    // Toldo en vela tensado por cuerdas al viento.
                    lienzo.Linea(new(0.22f, 0.16f), new(0.22f, 0.84f), 4.4f);
                    lienzo.Curva(new(0.22f, 0.80f), new(0.68f, 0.66f), new(0.82f, 0.28f), 4.2f);
                    lienzo.Curva(new(0.22f, 0.28f), new(0.52f, 0.36f), new(0.82f, 0.28f), 3.8f);
                    lienzo.Curva(new(0.32f, 0.64f), new(0.54f, 0.56f), new(0.68f, 0.42f), 2.6f, aguada: true);
                    break;
            }

            return lienzo.ATextura();
        }

        sealed class LienzoTinta
        {
            readonly int w, h;
            readonly float[] tinta, aguada;

            public LienzoTinta(int ancho, int alto)
            {
                w = ancho;
                h = alto;
                tinta = new float[w * h];
                aguada = new float[w * h];
            }

            public void Punto(Vector2 uv, float radio, bool esAguada = false)
            {
                float cx = uv.x * (w - 1);
                float cy = uv.y * (h - 1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radio - 2));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radio + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radio - 2));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radio + 2));
                float[] destino = esAguada ? aguada : tinta;

                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float a = 1f - Mathf.Clamp01((d - radio + 1.1f) / 1.8f);
                        int idx = y * w + x;
                        if (a > destino[idx]) destino[idx] = a;
                    }
                }
            }

            public void Linea(Vector2 a, Vector2 b, float grosor, bool aguada = false)
            {
                int pasos = Mathf.Max(12, Mathf.CeilToInt(Vector2.Distance(a, b) * w * 1.4f));
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float r = grosor * (0.88f + 0.16f * Mathf.Sin(t * Mathf.PI));
                    Punto(Vector2.Lerp(a, b, t), r, aguada);
                }
            }

            public void Curva(Vector2 a, Vector2 ctrl, Vector2 b, float grosor, bool aguada = false)
            {
                const int pasos = 48;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float u = 1f - t;
                    Vector2 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                    float r = grosor * (0.84f + 0.20f * Mathf.Sin(t * Mathf.PI));
                    Punto(p, r, aguada);
                }
            }

            public void Onda(float x0, float x1, float yBase, float amp, float ciclos, float grosor, bool aguada = false)
            {
                const int pasos = 64;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float x = Mathf.Lerp(x0, x1, t);
                    float y = yBase + Mathf.Sin(t * Mathf.PI * 2f * ciclos) * amp;
                    Punto(new Vector2(x, y), grosor, aguada);
                }
            }

            public void Poligono(Vector2[] pts, float grosor)
            {
                for (int i = 0; i < pts.Length; i++)
                    Linea(pts[i], pts[(i + 1) % pts.Length], grosor);
            }

            public void PezContorno(Vector2 centro, float semiejeX, float semiejeY, float giroGrados)
            {
                float rad = giroGrados * Mathf.Deg2Rad;
                float co = Mathf.Cos(rad), se = Mathf.Sin(rad);
                Vector2 Rotar(float lx, float ly) =>
                    centro + new Vector2((lx * co - ly * se), (lx * se + ly * co) * ((float)w / h));

                // Lomo y vientre del pez en tinta clara.
                Curva(Rotar(-semiejeX, 0f), Rotar(-semiejeX * 0.1f, semiejeY * 1.45f), Rotar(semiejeX * 0.72f, 0f), 3.6f);
                Curva(Rotar(-semiejeX, 0f), Rotar(-semiejeX * 0.1f, -semiejeY * 1.35f), Rotar(semiejeX * 0.72f, 0f), 3.6f);
                // Cola triangular abierta.
                Linea(Rotar(semiejeX * 0.70f, 0f), Rotar(semiejeX * 1.08f, semiejeY * 0.85f), 3.2f);
                Linea(Rotar(semiejeX * 0.70f, 0f), Rotar(semiejeX * 1.08f, -semiejeY * 0.85f), 3.2f);
                Curva(Rotar(semiejeX * 1.08f, semiejeY * 0.85f), Rotar(semiejeX * 0.90f, 0f), Rotar(semiejeX * 1.08f, -semiejeY * 0.85f), 2.6f);
                // Ojo y branquia.
                Punto(Rotar(-semiejeX * 0.56f, semiejeY * 0.18f), 3.4f);
                Curva(Rotar(-semiejeX * 0.34f, semiejeY * 0.45f), Rotar(-semiejeX * 0.24f, 0f), Rotar(-semiejeX * 0.34f, -semiejeY * 0.45f), 2.2f);
            }

            public Texture2D ATextura()
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
                var pix = new Color[w * h];
                for (int i = 0; i < pix.Length; i++)
                    pix[i] = new Color(tinta[i], aguada[i], 0f, 1f);
                tex.SetPixels(pix);
                tex.Apply();
                return tex;
            }
        }
    }
}
