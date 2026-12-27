using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PortSemblant.Marco
{
    public enum RolTexto
    {
        Titulo = 0,
        Cabecera = 1,
        Boton = 2,
        Cuerpo = 3,
        Secundario = 4,
    }

    /// <summary>
    /// Marca de foco en papel y tinta sin rectángulos de interfaz: solo un trazo de pincel a la izquierda,
    /// una aguada tenue sin borde y un subrayado de tinta viva bajo el texto.
    /// </summary>
    public sealed class FocoDeTinta : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        UnityEngine.UI.Selectable control;
        UnityEngine.UI.Image aguadaFoco;
        UnityEngine.UI.Image trazoIzquierdo;
        UnityEngine.UI.Image subrayadoFoco;
        UnityEngine.UI.Text[] textos;
        bool tieneFoco;
        bool esPestanaActiva;

        public bool TieneFoco => tieneFoco;
        public UnityEngine.UI.Selectable Control => control;
        public event Action<RectTransform> AlRecibirFoco;

        public void Configurar(
            UnityEngine.UI.Selectable sel,
            UnityEngine.UI.Image imgAguada,
            UnityEngine.UI.Image imgTrazo,
            UnityEngine.UI.Image imgSubrayado,
            params UnityEngine.UI.Text[] txts)
        {
            control = sel;
            aguadaFoco = imgAguada;
            trazoIzquierdo = imgTrazo;
            subrayadoFoco = imgSubrayado;
            textos = txts;
            AplicarVisual();
        }

        public void FijarPestanaActiva(bool activa)
        {
            esPestanaActiva = activa;
            AplicarVisual();
        }

        public void OnSelect(BaseEventData eventData)
        {
            tieneFoco = true;
            AplicarVisual();
            AlRecibirFoco?.Invoke(transform as RectTransform);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            tieneFoco = false;
            AplicarVisual();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (control && control.IsInteractable() && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void RefrescarDesdeSeleccion()
        {
            tieneFoco = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            AplicarVisual();
        }

        public void AplicarVisual()
        {
            bool interactivo = !control || control.IsInteractable();
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;

            if (aguadaFoco)
            {
                aguadaFoco.enabled = tieneFoco && interactivo;
                aguadaFoco.color = EstiloPapelTinta.AguadaFoco(alto);
            }

            if (trazoIzquierdo)
            {
                trazoIzquierdo.enabled = tieneFoco && interactivo;
                trazoIzquierdo.color = EstiloPapelTinta.TrazoFoco(alto);
            }

            if (subrayadoFoco)
            {
                bool mostrarLinea = (tieneFoco && interactivo) || esPestanaActiva;
                subrayadoFoco.enabled = mostrarLinea;
                subrayadoFoco.color = tieneFoco && interactivo
                    ? EstiloPapelTinta.TrazoFoco(alto)
                    : EstiloPapelTinta.SubrayadoPestanaActiva(alto);
            }

            Color colorTexto = EstiloPapelTinta.TextoOpcion(tieneFoco, esPestanaActiva, interactivo, alto);
            if (textos != null)
            {
                for (int i = 0; i < textos.Length; i++)
                {
                    if (!textos[i]) continue;
                    textos[i].color = colorTexto;
                    textos[i].fontStyle = (tieneFoco || esPestanaActiva || i == 1) ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }
    }

    /// <summary>
    /// Permite ajustar un valor de opción con izquierda y derecha desde teclado o mando cuando la fila tiene el foco.
    /// </summary>
    public sealed class FilaDeOpcion : MonoBehaviour, IMoveHandler
    {
        Action<int> alAjustar;

        public void Configurar(Action<int> ajustar) => alAjustar = ajustar;

        public void OnMove(AxisEventData eventData)
        {
            if (eventData == null || alAjustar == null) return;
            if (eventData.moveDir == MoveDirection.Left)
            {
                alAjustar(-1);
                eventData.Use();
            }
            else if (eventData.moveDir == MoveDirection.Right)
            {
                alAjustar(1);
                eventData.Use();
            }
        }
    }

    /// <summary>
    /// Etiqueta cuyo tamaño, altura reservada y contraste se actualizan en vivo al cambiar las opciones.
    /// </summary>
    public sealed class TextoAdaptable : MonoBehaviour
    {
        UnityEngine.UI.Text componente;
        int tamanoBase;
        RolTexto rol;
        bool respetarColorPropio;
        float altoBaseLayout;

        public UnityEngine.UI.Text Componente => componente;
        public int TamanoBase => tamanoBase;

        public void Configurar(UnityEngine.UI.Text t, int basePx, RolTexto rolTexto, bool colorPropio = false, float altoBase = 0f)
        {
            componente = t;
            tamanoBase = basePx;
            rol = rolTexto;
            respetarColorPropio = colorPropio;
            altoBaseLayout = altoBase;
            Aplicar();
        }

        public void Aplicar()
        {
            if (!componente) return;
            float escala = rol == RolTexto.Titulo
                ? Mathf.Lerp(1f, OpcionesDelJuego.EscalaTexto, 0.45f)
                : OpcionesDelJuego.EscalaTexto;
            componente.fontSize = Mathf.Max(20, Mathf.RoundToInt(tamanoBase * escala));

            if (altoBaseLayout > 0f)
            {
                var le = GetComponent<UnityEngine.UI.LayoutElement>();
                if (le)
                {
                    float h = Mathf.Round(altoBaseLayout * Mathf.Lerp(1f, escala, 0.72f));
                    le.minHeight = h;
                    le.preferredHeight = h;
                }
            }

            if (!respetarColorPropio)
            {
                bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
                componente.color = rol == RolTexto.Secundario
                    ? EstiloPapelTinta.TintaSecundaria(alto)
                    : EstiloPapelTinta.TintaPrincipal(alto);
            }
        }
    }

    /// <summary>
    /// Sistema visual de papel y tinta (nunca impreso) para toda la interfaz de Port-Semblant:
    /// tipografía libre Lato (SIL OFL 1.1), rótulo «Port-Semblant» pintado a pincel por código,
    /// hojas con borde rasgado de acuarela y opciones sin recuadros marcadas con trazos de tinta.
    /// </summary>
    public static class EstiloPapelTinta
    {
        static Font fuenteBase;
        static Sprite spriteHoja;
        static Sprite spriteHojaIrregular;
        static Sprite spriteAguadaFoco;
        static Sprite spriteTrazo;
        static Sprite spriteLinea;
        static Sprite spriteRotuloNormal;
        static Sprite spriteRotuloAlto;

        public static Font Fuente
        {
            get
            {
                if (fuenteBase) return fuenteBase;
                fuenteBase = Resources.Load<Font>("Fuentes/Lato-Regular");
                if (!fuenteBase) fuenteBase = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return fuenteBase;
            }
        }

        public static Color PapelBase(bool altoContraste) => altoContraste
            ? new Color(0.985f, 0.98f, 0.96f, 0.98f)
            : new Color(0.955f, 0.942f, 0.912f, 0.96f);

        public static Color PapelIrregularTitulo(bool altoContraste) => altoContraste
            ? new Color(0.985f, 0.98f, 0.96f, 0.94f)
            : new Color(0.955f, 0.942f, 0.912f, 0.88f);

        public static Color VeloFondo(bool altoContraste) => altoContraste
            ? new Color(0.05f, 0.05f, 0.06f, 0.62f)
            : new Color(0.10f, 0.10f, 0.12f, 0.42f);

        public static Color TintaPrincipal(bool altoContraste) => altoContraste
            ? new Color(0.01f, 0.01f, 0.015f, 1f)
            : new Color(0.08f, 0.08f, 0.10f, 1f);

        public static Color TintaSecundaria(bool altoContraste) => altoContraste
            ? new Color(0.10f, 0.10f, 0.12f, 1f)
            : new Color(0.28f, 0.27f, 0.25f, 1f);

        public static Color AvisoConflictoFondo(bool altoContraste) => altoContraste
            ? new Color(0.95f, 0.88f, 0.82f, 0.92f)
            : new Color(0.94f, 0.88f, 0.81f, 0.78f);

        public static Color AvisoConflictoTinta(bool altoContraste) => altoContraste
            ? new Color(0.36f, 0.04f, 0.04f, 1f)
            : new Color(0.46f, 0.11f, 0.07f, 1f);

        public static Color AguadaFoco(bool altoContraste) => altoContraste
            ? new Color(0.05f, 0.05f, 0.07f, 0.14f)
            : new Color(0.14f, 0.13f, 0.12f, 0.10f);

        public static Color TrazoFoco(bool altoContraste) => altoContraste
            ? new Color(0.01f, 0.01f, 0.015f, 1f)
            : new Color(0.08f, 0.08f, 0.10f, 0.95f);

        public static Color SubrayadoPestanaActiva(bool altoContraste) => altoContraste
            ? new Color(0.02f, 0.02f, 0.03f, 0.92f)
            : new Color(0.12f, 0.11f, 0.13f, 0.72f);

        public static Color TextoOpcion(bool foco, bool pestanaActiva, bool interactivo, bool altoContraste)
        {
            if (!interactivo)
                return altoContraste ? new Color(0.35f, 0.34f, 0.32f, 0.72f) : new Color(0.48f, 0.46f, 0.43f, 0.68f);
            if (foco)
                return altoContraste ? new Color(0.005f, 0.005f, 0.01f, 1f) : new Color(0.04f, 0.04f, 0.06f, 1f);
            if (pestanaActiva)
                return TintaPrincipal(altoContraste);
            return altoContraste ? new Color(0.06f, 0.06f, 0.08f, 0.95f) : new Color(0.18f, 0.17f, 0.16f, 0.92f);
        }

        /// <summary>Hoja de papel con grano y borde rasgado de acuarela, sin marco rígido de ventana.</summary>
        public static Sprite SpriteHojaPapel()
        {
            if (spriteHoja) return spriteHoja;
            const int N = 160;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "UI_HojaPapel",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    int borde = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y));
                    float grano = (Mathf.PerlinNoise(x * 0.11f + 3.1f, y * 0.11f + 7.7f) - 0.5f) * 0.042f
                                + (Mathf.PerlinNoise(x * 0.36f, y * 0.36f) - 0.5f) * 0.022f;
                    float rasgado = (Mathf.PerlinNoise(x * 0.06f + 19f, y * 0.06f + 11f) - 0.5f) * 6.5f
                                  + (Mathf.PerlinNoise(x * 0.19f + 2f, y * 0.19f + 5f) - 0.5f) * 2.4f;
                    float dist = borde + rasgado;
                    float alfa = Mathf.SmoothStep(0f, 1f, (dist - 3.5f) / 4.2f);
                    float orilla = Mathf.Exp(-Mathf.Pow((dist - 7.8f) * 0.45f, 2f)) * 0.05f;
                    float v = Mathf.Clamp01(0.986f + grano - orilla);
                    pix[y * N + x] = new Color(v, v * 0.994f, v * 0.980f, alfa);
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteHoja = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(26, 26, 26, 26));
            spriteHoja.hideFlags = HideFlags.HideAndDontSave;
            return spriteHoja;
        }

        /// <summary>
        /// Hoja irregular de aguada para el título en el borde derecho: borde izquierdo rasgado a mano
        /// que se funde con el cielo del muelle sin parecer una ventana rectangular.
        /// </summary>
        public static Sprite SpriteHojaIrregularTitulo()
        {
            if (spriteHojaIrregular) return spriteHojaIrregular;
            const int W = 256, H = 384;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_HojaIrregularTitulo",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                // Borde izquierdo orgánico y ondulado, más retirado arriba y abajo para dejar respirar el cielo.
                float curva = Mathf.Sin(ny * Mathf.PI) * 0.06f;
                float ondaIzq = 0.17f - curva
                              + (Mathf.PerlinNoise(ny * 4.2f + 1.7f, 3.1f) - 0.5f) * 0.11f
                              + (Mathf.PerlinNoise(ny * 13.0f + 9.4f, 6.2f) - 0.5f) * 0.032f;
                for (int x = 0; x < W; x++)
                {
                    float nx = (float)x / (W - 1);
                    float distIzq = nx - ondaIzq;
                    float distArriba = (1f - ny) + (Mathf.PerlinNoise(nx * 5.2f, 12.4f) - 0.5f) * 0.045f;
                    float distAbajo = ny + (Mathf.PerlinNoise(nx * 5.2f + 7f, 2.1f) - 0.5f) * 0.045f;

                    float aIzq = Mathf.SmoothStep(0f, 1f, distIzq / 0.085f);
                    float aVert = Mathf.SmoothStep(0f, 1f, distArriba / 0.045f) * Mathf.SmoothStep(0f, 1f, distAbajo / 0.045f);
                    float alfa = aIzq * aVert;

                    float grano = (Mathf.PerlinNoise(x * 0.08f + 4.1f, y * 0.08f + 8.3f) - 0.5f) * 0.045f
                                + (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.025f;
                    float charco = Mathf.Exp(-Mathf.Pow((distIzq - 0.045f) / 0.035f, 2f)) * 0.055f;
                    float v = Mathf.Clamp01(0.985f + grano - charco);
                    pix[y * W + x] = new Color(v, v * 0.994f, v * 0.978f, alfa);
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteHojaIrregular = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteHojaIrregular.hideFlags = HideFlags.HideAndDontSave;
            return spriteHojaIrregular;
        }

        /// <summary>Aguada suave sin bordes duros que arropa el texto cuando una opción tiene el foco.</summary>
        public static Sprite SpriteAguadaFoco()
        {
            if (spriteAguadaFoco) return spriteAguadaFoco;
            const int W = 128, H = 40;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_AguadaFoco",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                float fy = Mathf.SmoothStep(0f, 1f, Mathf.Min(ny, 1f - ny) * 4.5f);
                for (int x = 0; x < W; x++)
                {
                    float nx = (float)x / (W - 1);
                    float fx = Mathf.SmoothStep(0f, 1f, nx * 8f) * Mathf.SmoothStep(0f, 1f, (1f - nx) * 2.2f);
                    float ruido = 0.72f + 0.28f * Mathf.PerlinNoise(nx * 9f + 2f, ny * 4f + 5f);
                    pix[y * W + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(fx * fy * ruido));
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteAguadaFoco = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteAguadaFoco.hideFlags = HideFlags.HideAndDontSave;
            return spriteAguadaFoco;
        }

        public static Sprite SpriteTrazoFoco()
        {
            if (spriteTrazo) return spriteTrazo;
            const int W = 20, H = 56;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_TrazoFoco",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                float punta = Mathf.Sin(ny * Mathf.PI);
                float curva = (Mathf.PerlinNoise(ny * 4.5f, 2.3f) - 0.5f) * 0.24f;
                float centro = 0.45f + curva;
                float medio = Mathf.Lerp(0.08f, 0.34f, punta);
                for (int x = 0; x < W; x++)
                {
                    float nx = (float)x / (W - 1);
                    float d = Mathf.Abs(nx - centro);
                    float fibra = 0.78f + 0.22f * Mathf.PerlinNoise(nx * 16f, ny * 11f);
                    float a = Mathf.Clamp01((medio - d) / 0.12f) * fibra;
                    pix[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteTrazo = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteTrazo.hideFlags = HideFlags.HideAndDontSave;
            return spriteTrazo;
        }

        public static Sprite SpriteLineaTinta()
        {
            if (spriteLinea) return spriteLinea;
            const int W = 192, H = 10;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_LineaTinta",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (y + 0.5f) / H;
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float centro = 0.5f + (Mathf.PerlinNoise(u * 6.5f + 1.2f, 4.1f) - 0.5f) * 0.28f;
                    float grosor = Mathf.Lerp(0.18f, 0.42f, Mathf.Sin(u * Mathf.PI)) * (0.76f + 0.24f * Mathf.PerlinNoise(u * 14f, 7.3f));
                    float dy = Mathf.Abs(ny - centro);
                    float extremo = Mathf.SmoothStep(0f, 1f, Mathf.Min(u * 14f, (1f - u) * 10f));
                    float a = Mathf.Clamp01((grosor - dy) / 0.14f) * extremo;
                    pix[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteLinea = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteLinea.hideFlags = HideFlags.HideAndDontSave;
            return spriteLinea;
        }

        /// <summary>
        /// Rótulo «Port-Semblant» pintado por código con trazos de pincel de presión variable y grano seco,
        /// sin depender de la tipografía del sistema.
        /// </summary>
        public static Sprite SpriteRotuloPortSemblant(bool altoContraste)
        {
            if (altoContraste && spriteRotuloAlto) return spriteRotuloAlto;
            if (!altoContraste && spriteRotuloNormal) return spriteRotuloNormal;

            const int W = 1024, H = 224;
            var tinta = new float[W * H];

            // Coordenadas normalizadas: x en [0..14.6] (avance de letras), y en [0..2.2] (línea base en y=0.62, altura x=1.22, mayúsculas=1.82).
            float sx = W / 14.8f;
            float sy = H / 2.35f;
            float ox = 0.38f;
            float oy = 0.46f;

            void Trazo(float grosorBase, params Vector2[] pts)
            {
                if (pts == null || pts.Length < 2) return;
                int pasos = Mathf.Max(28, pts.Length * 26);
                for (int s = 0; s <= pasos; s++)
                {
                    float u = (float)s / pasos;
                    Vector2 p = EvaluarPolilineaSuave(pts, u);
                    Vector2 pNext = EvaluarPolilineaSuave(pts, Mathf.Min(1f, u + 0.015f));
                    Vector2 pPrev = EvaluarPolilineaSuave(pts, Mathf.Max(0f, u - 0.015f));
                    Vector2 tan = (pNext - pPrev).normalized;

                    // Pluma inclinada ~32°: trazos descendentes más cargados, horizontales más finos.
                    float angPluma = Mathf.Abs(tan.y * 0.85f - tan.x * 0.52f);
                    float presion = Mathf.Lerp(0.52f, 1.18f, angPluma);
                    float puntas = Mathf.SmoothStep(0f, 1f, Mathf.Min(u * 10f, (1f - u) * 9f));
                    float radioPx = grosorBase * presion * Mathf.Lerp(0.45f, 1.0f, puntas);

                    float px = (p.x + ox) * sx;
                    float py = (p.y + oy) * sy;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(px - radioPx - 2f));
                    int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(px + radioPx + 2f));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(py - radioPx - 2f));
                    int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(py + radioPx + 2f));

                    for (int iy = y0; iy <= y1; iy++)
                    {
                        float dy = iy - py;
                        for (int ix = x0; ix <= x1; ix++)
                        {
                            float dx = ix - px;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            float cerda = 0.80f + 0.28f * Mathf.PerlinNoise(ix * 0.22f + u * 5f, iy * 0.22f);
                            float cobertura = Mathf.Clamp01((radioPx * cerda - dist) / 1.85f);
                            if (cobertura > 0f)
                            {
                                int idx = iy * W + ix;
                                float actual = tinta[idx];
                                tinta[idx] = Mathf.Clamp01(actual + cobertura * (1f - actual * 0.45f));
                            }
                        }
                    }
                }
            }

            float gMay = 8.4f;
            float gMin = 7.0f;

            // P
            float x = 0.0f;
            Trazo(gMay, new(x + 0.06f, 0.00f), new(x + 0.09f, 0.85f), new(x + 0.14f, 1.54f));
            Trazo(gMay * 0.92f, new(x - 0.04f, 1.46f), new(x + 0.46f, 1.56f), new(x + 0.88f, 1.42f), new(x + 0.90f, 1.04f), new(x + 0.56f, 0.78f), new(x + 0.11f, 0.76f));

            // o (trazo ligeramente abierto, eco del círculo abierto)
            x = 1.10f;
            Trazo(gMin, new(x + 0.52f, 0.84f), new(x + 0.18f, 0.80f), new(x + 0.02f, 0.44f), new(x + 0.14f, 0.08f), new(x + 0.50f, 0.04f), new(x + 0.76f, 0.34f), new(x + 0.72f, 0.70f));

            // r
            x = 2.08f;
            Trazo(gMin, new(x + 0.08f, 0.02f), new(x + 0.10f, 0.48f), new(x + 0.12f, 0.84f));
            Trazo(gMin * 0.9f, new(x + 0.11f, 0.56f), new(x + 0.30f, 0.80f), new(x + 0.58f, 0.82f));

            // t
            x = 2.86f;
            Trazo(gMin, new(x + 0.24f, 1.24f), new(x + 0.20f, 0.52f), new(x + 0.24f, 0.08f), new(x + 0.52f, 0.04f));
            Trazo(gMin * 0.82f, new(x - 0.02f, 0.82f), new(x + 0.30f, 0.84f), new(x + 0.58f, 0.82f));

            // - (guion a pincel)
            x = 3.72f;
            Trazo(gMin * 0.82f, new(x + 0.00f, 0.46f), new(x + 0.28f, 0.48f), new(x + 0.54f, 0.45f));

            // S
            x = 4.56f;
            Trazo(gMay, new(x + 0.82f, 1.38f), new(x + 0.46f, 1.56f), new(x + 0.08f, 1.36f), new(x + 0.14f, 0.98f), new(x + 0.58f, 0.76f), new(x + 0.86f, 0.42f), new(x + 0.62f, 0.06f), new(x + 0.16f, 0.04f), new(x - 0.02f, 0.22f));

            // e
            x = 5.66f;
            Trazo(gMin, new(x + 0.08f, 0.44f), new(x + 0.54f, 0.48f), new(x + 0.74f, 0.64f), new(x + 0.54f, 0.84f), new(x + 0.16f, 0.74f), new(x + 0.04f, 0.36f), new(x + 0.22f, 0.06f), new(x + 0.64f, 0.06f), new(x + 0.78f, 0.16f));

            // m
            x = 6.66f;
            Trazo(gMin, new(x + 0.04f, 0.02f), new(x + 0.06f, 0.46f), new(x + 0.08f, 0.82f));
            Trazo(gMin * 0.95f, new(x + 0.08f, 0.62f), new(x + 0.34f, 0.84f), new(x + 0.58f, 0.64f), new(x + 0.58f, 0.02f));
            Trazo(gMin * 0.95f, new(x + 0.58f, 0.62f), new(x + 0.86f, 0.84f), new(x + 1.10f, 0.64f), new(x + 1.12f, 0.02f));

            // b
            x = 8.06f;
            Trazo(gMin, new(x + 0.08f, 0.02f), new(x + 0.08f, 0.82f), new(x + 0.10f, 1.54f));
            Trazo(gMin * 0.95f, new(x + 0.10f, 0.62f), new(x + 0.42f, 0.84f), new(x + 0.78f, 0.64f), new(x + 0.76f, 0.22f), new(x + 0.44f, 0.02f), new(x + 0.10f, 0.12f));

            // l
            x = 9.10f;
            Trazo(gMin, new(x + 0.14f, 1.54f), new(x + 0.12f, 0.76f), new(x + 0.14f, 0.08f), new(x + 0.32f, 0.02f));

            // a
            x = 9.66f;
            Trazo(gMin, new(x + 0.72f, 0.66f), new(x + 0.44f, 0.84f), new(x + 0.10f, 0.66f), new(x + 0.04f, 0.28f), new(x + 0.28f, 0.04f), new(x + 0.66f, 0.18f), new(x + 0.74f, 0.66f));
            Trazo(gMin * 0.95f, new(x + 0.74f, 0.78f), new(x + 0.74f, 0.32f), new(x + 0.80f, 0.02f));

            // n
            x = 10.74f;
            Trazo(gMin, new(x + 0.06f, 0.02f), new(x + 0.08f, 0.46f), new(x + 0.10f, 0.82f));
            Trazo(gMin * 0.95f, new(x + 0.10f, 0.62f), new(x + 0.42f, 0.84f), new(x + 0.72f, 0.64f), new(x + 0.74f, 0.02f));

            // t
            x = 11.74f;
            Trazo(gMin, new(x + 0.26f, 1.24f), new(x + 0.22f, 0.50f), new(x + 0.26f, 0.08f), new(x + 0.58f, 0.04f));
            Trazo(gMin * 0.82f, new(x - 0.02f, 0.82f), new(x + 0.32f, 0.84f), new(x + 0.62f, 0.82f));

            // Trazo libre de tinta bajo el rótulo (extremo abierto a la derecha).
            Trazo(3.6f, new(0.15f, -0.22f), new(4.2f, -0.18f), new(8.6f, -0.24f), new(12.6f, -0.16f), new(13.8f, -0.04f));

            Color col = TintaPrincipal(altoContraste);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = altoContraste ? "UI_RotuloPortSemblant_Alto" : "UI_RotuloPortSemblant",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int i = 0; i < pix.Length; i++)
            {
                float a = Mathf.Clamp01(tinta[i]);
                pix[i] = new Color(col.r, col.g, col.b, a);
            }
            tex.SetPixels(pix);
            tex.Apply();

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.HideAndDontSave;
            if (altoContraste) spriteRotuloAlto = sp;
            else spriteRotuloNormal = sp;
            return sp;
        }

        static Vector2 EvaluarPolilineaSuave(Vector2[] pts, float u)
        {
            if (pts.Length == 2) return Vector2.Lerp(pts[0], pts[1], u);
            float f = Mathf.Clamp01(u) * (pts.Length - 1);
            int i = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(f));
            float t = f - i;
            Vector2 p0 = pts[Mathf.Max(0, i - 1)];
            Vector2 p1 = pts[i];
            Vector2 p2 = pts[i + 1];
            Vector2 p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
            // Catmull-Rom para trazos continuos de pincel.
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public static GameObject CrearHoja(Transform padre, string nombre, Vector2 tamano, bool esIrregularTitulo = false)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = tamano;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = esIrregularTitulo ? SpriteHojaIrregularTitulo() : SpriteHojaPapel();
            img.type = esIrregularTitulo ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            img.color = esIrregularTitulo ? PapelIrregularTitulo(alto) : PapelBase(alto);
            return go;
        }

        public static UnityEngine.UI.Image CrearRotuloPortSemblant(Transform padre, string nombre, float alto = 96f)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, alto);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = alto;
            le.preferredHeight = alto;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = SpriteRotuloPortSemblant(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static UnityEngine.UI.Text CrearTexto(
            Transform padre,
            string nombre,
            string contenido,
            int tamanoBase,
            RolTexto rol,
            FontStyle estilo = FontStyle.Normal,
            TextAnchor alineacion = TextAnchor.MiddleLeft,
            float altoMinimo = 38f,
            bool colorPropio = false)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, altoMinimo);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = altoMinimo;
            le.preferredHeight = altoMinimo;

            var txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.text = contenido;
            txt.font = Fuente;
            txt.fontStyle = estilo;
            txt.alignment = alineacion;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;

            var adapt = go.AddComponent<TextoAdaptable>();
            adapt.Configurar(txt, tamanoBase, rol, colorPropio, altoMinimo);
            return txt;
        }

        public static UnityEngine.UI.Image CrearSeparador(Transform padre, string nombre = "SeparadorTinta")
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 8f);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 8f;
            le.preferredHeight = 8f;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = SpriteLineaTinta();
            img.raycastTarget = false;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            img.color = new Color(0.08f, 0.08f, 0.10f, alto ? 0.72f : 0.34f);
            return img;
        }

        /// <summary>
        /// Opción sobre la hoja de papel sin recuadro ni borde: solo texto, aguada suave y trazos de tinta al enfocar.
        /// </summary>
        public static UnityEngine.UI.Button CrearBoton(
            Transform padre,
            string nombre,
            string etiqueta,
            out UnityEngine.UI.Text texto,
            UnityEngine.Events.UnityAction accion,
            float alto = 54f,
            int tamanoBase = 26,
            TextAnchor alineacion = TextAnchor.MiddleLeft,
            bool compacto = false)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, alto);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = alto;
            le.preferredHeight = alto;

            // Zona de clic transparente (sin caja ni borde rectangular).
            var hit = go.AddComponent<UnityEngine.UI.Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var aguadaGo = new GameObject("AguadaFoco");
            aguadaGo.transform.SetParent(go.transform, false);
            var rtAg = aguadaGo.AddComponent<RectTransform>();
            rtAg.anchorMin = Vector2.zero;
            rtAg.anchorMax = Vector2.one;
            rtAg.offsetMin = new Vector2(4f, 2f);
            rtAg.offsetMax = new Vector2(-4f, -2f);
            var imgAguada = aguadaGo.AddComponent<UnityEngine.UI.Image>();
            imgAguada.sprite = SpriteAguadaFoco();
            imgAguada.raycastTarget = false;

            var trazoGo = new GameObject("TrazoFoco");
            trazoGo.transform.SetParent(go.transform, false);
            var rtTrazo = trazoGo.AddComponent<RectTransform>();
            rtTrazo.anchorMin = new Vector2(0f, 0.14f);
            rtTrazo.anchorMax = new Vector2(0f, 0.86f);
            rtTrazo.pivot = new Vector2(0f, 0.5f);
            rtTrazo.anchoredPosition = new Vector2(4f, 0f);
            rtTrazo.sizeDelta = new Vector2(compacto ? 7f : 10f, 0f);
            var imgTrazo = trazoGo.AddComponent<UnityEngine.UI.Image>();
            imgTrazo.sprite = SpriteTrazoFoco();
            imgTrazo.raycastTarget = false;

            var subGo = new GameObject("SubrayadoTinta");
            subGo.transform.SetParent(go.transform, false);
            var rtSub = subGo.AddComponent<RectTransform>();
            rtSub.anchorMin = new Vector2(0f, 0f);
            rtSub.anchorMax = new Vector2(1f, 0f);
            rtSub.pivot = new Vector2(0.5f, 0f);
            rtSub.offsetMin = new Vector2(compacto ? 12f : 22f, 1f);
            rtSub.offsetMax = new Vector2(compacto ? -12f : -16f, 7f);
            var imgSub = subGo.AddComponent<UnityEngine.UI.Image>();
            imgSub.sprite = SpriteLineaTinta();
            imgSub.raycastTarget = false;

            var txtGo = new GameObject("Etiqueta");
            txtGo.transform.SetParent(go.transform, false);
            var rtTxt = txtGo.AddComponent<RectTransform>();
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(compacto ? 14f : 24f, 4f);
            rtTxt.offsetMax = new Vector2(compacto ? -10f : -14f, -6f);
            texto = txtGo.AddComponent<UnityEngine.UI.Text>();
            texto.text = etiqueta;
            texto.font = Fuente;
            texto.alignment = alineacion;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Truncate;
            texto.raycastTarget = false;

            var adapt = txtGo.AddComponent<TextoAdaptable>();
            adapt.Configurar(texto, tamanoBase, RolTexto.Boton, colorPropio: true);

            var boton = go.AddComponent<UnityEngine.UI.Button>();
            boton.targetGraphic = hit;
            boton.transition = UnityEngine.UI.Selectable.Transition.None;
            if (accion != null) boton.onClick.AddListener(accion);

            var foco = go.AddComponent<FocoDeTinta>();
            foco.Configurar(boton, imgAguada, imgTrazo, imgSub, texto);
            return boton;
        }

        /// <summary>Fila etiqueta-valor sobre papel sin recuadro rectangular; editable con izquierda y derecha.</summary>
        public static UnityEngine.UI.Button CrearFilaValor(
            Transform padre,
            string nombre,
            out UnityEngine.UI.Text etiquetaIzq,
            out UnityEngine.UI.Text valorDer,
            Action<int> alAjustar,
            float alto = 54f,
            int tamanoBase = 24)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, alto);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = alto;
            le.preferredHeight = alto;

            var hit = go.AddComponent<UnityEngine.UI.Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var aguadaGo = new GameObject("AguadaFoco");
            aguadaGo.transform.SetParent(go.transform, false);
            var rtAg = aguadaGo.AddComponent<RectTransform>();
            rtAg.anchorMin = Vector2.zero;
            rtAg.anchorMax = Vector2.one;
            rtAg.offsetMin = new Vector2(4f, 2f);
            rtAg.offsetMax = new Vector2(-4f, -2f);
            var imgAguada = aguadaGo.AddComponent<UnityEngine.UI.Image>();
            imgAguada.sprite = SpriteAguadaFoco();
            imgAguada.raycastTarget = false;

            var trazoGo = new GameObject("TrazoFoco");
            trazoGo.transform.SetParent(go.transform, false);
            var rtTrazo = trazoGo.AddComponent<RectTransform>();
            rtTrazo.anchorMin = new Vector2(0f, 0.14f);
            rtTrazo.anchorMax = new Vector2(0f, 0.86f);
            rtTrazo.pivot = new Vector2(0f, 0.5f);
            rtTrazo.anchoredPosition = new Vector2(4f, 0f);
            rtTrazo.sizeDelta = new Vector2(10f, 0f);
            var imgTrazo = trazoGo.AddComponent<UnityEngine.UI.Image>();
            imgTrazo.sprite = SpriteTrazoFoco();
            imgTrazo.raycastTarget = false;

            var subGo = new GameObject("SubrayadoTinta");
            subGo.transform.SetParent(go.transform, false);
            var rtSub = subGo.AddComponent<RectTransform>();
            rtSub.anchorMin = new Vector2(0f, 0f);
            rtSub.anchorMax = new Vector2(1f, 0f);
            rtSub.pivot = new Vector2(0.5f, 0f);
            rtSub.offsetMin = new Vector2(22f, 1f);
            rtSub.offsetMax = new Vector2(-14f, 7f);
            var imgSub = subGo.AddComponent<UnityEngine.UI.Image>();
            imgSub.sprite = SpriteLineaTinta();
            imgSub.raycastTarget = false;

            var izqGo = new GameObject("Etiqueta");
            izqGo.transform.SetParent(go.transform, false);
            var rtIzq = izqGo.AddComponent<RectTransform>();
            rtIzq.anchorMin = new Vector2(0f, 0f);
            rtIzq.anchorMax = new Vector2(0.58f, 1f);
            rtIzq.offsetMin = new Vector2(24f, 4f);
            rtIzq.offsetMax = new Vector2(-8f, -6f);
            etiquetaIzq = izqGo.AddComponent<UnityEngine.UI.Text>();
            etiquetaIzq.font = Fuente;
            etiquetaIzq.alignment = TextAnchor.MiddleLeft;
            etiquetaIzq.horizontalOverflow = HorizontalWrapMode.Wrap;
            etiquetaIzq.verticalOverflow = VerticalWrapMode.Truncate;
            etiquetaIzq.raycastTarget = false;
            izqGo.AddComponent<TextoAdaptable>().Configurar(etiquetaIzq, tamanoBase, RolTexto.Boton, colorPropio: true);

            var derGo = new GameObject("Valor");
            derGo.transform.SetParent(go.transform, false);
            var rtDer = derGo.AddComponent<RectTransform>();
            rtDer.anchorMin = new Vector2(0.58f, 0f);
            rtDer.anchorMax = new Vector2(1f, 1f);
            rtDer.offsetMin = new Vector2(8f, 4f);
            rtDer.offsetMax = new Vector2(-14f, -6f);
            valorDer = derGo.AddComponent<UnityEngine.UI.Text>();
            valorDer.font = Fuente;
            valorDer.fontStyle = FontStyle.Bold;
            valorDer.alignment = TextAnchor.MiddleRight;
            valorDer.horizontalOverflow = HorizontalWrapMode.Wrap;
            valorDer.verticalOverflow = VerticalWrapMode.Truncate;
            valorDer.raycastTarget = false;
            derGo.AddComponent<TextoAdaptable>().Configurar(valorDer, tamanoBase, RolTexto.Boton, colorPropio: true);

            var boton = go.AddComponent<UnityEngine.UI.Button>();
            boton.targetGraphic = hit;
            boton.transition = UnityEngine.UI.Selectable.Transition.None;
            if (alAjustar != null) boton.onClick.AddListener(() => alAjustar(1));

            var fila = go.AddComponent<FilaDeOpcion>();
            fila.Configurar(alAjustar);

            var foco = go.AddComponent<FocoDeTinta>();
            foco.Configurar(boton, imgAguada, imgTrazo, imgSub, etiquetaIzq, valorDer);
            return boton;
        }

        public static void CablearNavegacionVertical(IReadOnlyList<UnityEngine.UI.Selectable> lista)
        {
            if (lista == null) return;
            var activos = new List<UnityEngine.UI.Selectable>(lista.Count);
            for (int i = 0; i < lista.Count; i++)
                if (lista[i] && lista[i].gameObject.activeSelf && lista[i].interactable)
                    activos.Add(lista[i]);

            for (int i = 0; i < activos.Count; i++)
            {
                UnityEngine.UI.Navigation nav = activos[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp = activos[(i - 1 + activos.Count) % activos.Count];
                nav.selectOnDown = activos[(i + 1) % activos.Count];
                nav.selectOnLeft = null;
                nav.selectOnRight = null;
                activos[i].navigation = nav;
            }
        }

        public static void RefrescarTodoEn(Transform raiz)
        {
            if (!raiz) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float esc = OpcionesDelJuego.EscalaTexto;

            foreach (TextoAdaptable t in raiz.GetComponentsInChildren<TextoAdaptable>(true))
                t.Aplicar();

            foreach (FocoDeTinta f in raiz.GetComponentsInChildren<FocoDeTinta>(true))
                f.RefrescarDesdeSeleccion();

            foreach (UnityEngine.UI.LayoutElement le in raiz.GetComponentsInChildren<UnityEngine.UI.LayoutElement>(true))
            {
                if (!le.GetComponent<FocoDeTinta>()) continue;
                if (le.name.StartsWith("Teclado_", StringComparison.Ordinal) ||
                    le.name.StartsWith("Mando_", StringComparison.Ordinal))
                    continue;
                if (le.name.StartsWith("Pestana_", StringComparison.Ordinal))
                {
                    float hTab = Mathf.Round(54f * Mathf.Lerp(1f, esc, 0.35f));
                    le.minHeight = hTab;
                    le.preferredHeight = hTab;
                    continue;
                }
                float altoBase = le.GetComponent<FilaDeOpcion>() ? 54f : 56f;
                float nuevoAlto = Mathf.Round(altoBase * Mathf.Lerp(1f, esc, 0.45f));
                le.minHeight = nuevoAlto;
                le.preferredHeight = nuevoAlto;
            }

            foreach (UnityEngine.UI.Image img in raiz.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (img.name == "SeparadorTinta")
                    img.color = new Color(0.08f, 0.08f, 0.10f, alto ? 0.72f : 0.34f);
                else if (img.name == "RotuloPortSemblant")
                    img.sprite = SpriteRotuloPortSemblant(alto);
            }

            var rt = raiz as RectTransform;
            if (rt) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
    }
}