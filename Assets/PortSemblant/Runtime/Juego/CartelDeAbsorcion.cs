using System.Collections.Generic;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Cartel impreso de absorción: compacto, sin tapar el puesto ni mostrar casillas tachadas.
    /// Transmite una sola idea: el trazo del jugador vuelto impreso, un hueco vacío y la silueta de lo que faltó.
    /// </summary>
    public sealed class CartelDeAbsorcion : MonoBehaviour
    {
        Transform cartel;
        Material matCartel;
        Texture2D texCartel;
        Shader shaderImpresoTex;

        public bool Visible => cartel && cartel.gameObject.activeSelf;
        public Falta UltimasFaltas { get; private set; }

        void Awake() => shaderImpresoTex = Shader.Find("PortSemblant/ImpresoTextura");

        public void Mostrar(
            SignoEnEscena signo,
            Falta faltantes,
            IReadOnlyList<(Vector3 a, Vector3 b)> trazosJugador)
        {
            Ocultar();
            if (!signo) return;
            UltimasFaltas = faltantes;
            if (!shaderImpresoTex) shaderImpresoTex = Shader.Find("PortSemblant/ImpresoTextura");

            texCartel = GenerarCartelImpreso(signo.SoporteAbsorcion, faltantes, trazosJugador);
            matCartel = new Material(shaderImpresoTex) { hideFlags = HideFlags.DontSave };
            matCartel.mainTexture = texCartel;

            var go = new GameObject("CartelDeAbsorcion");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(signo.SoporteAbsorcion, false);
            // Compacto sobre la zona del letrero para no tapar al vendedor ni la mercancía.
            go.transform.localPosition = new Vector3(0f, 0.34f, 0.16f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 2.2f);
            go.transform.localScale = new Vector3(1.82f, 1.08f, 1f);

            go.AddComponent<MeshFilter>().sharedMesh = PuntoDeElemento.ObtenerCuadro();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matCartel;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            cartel = go.transform;
        }

        public void Ocultar()
        {
            if (cartel) Destroy(cartel.gameObject);
            if (matCartel) Destroy(matCartel);
            if (texCartel) Destroy(texCartel);
            cartel = null;
            matCartel = null;
            texCartel = null;
            UltimasFaltas = Falta.Ninguna;
        }

        void OnDestroy() => Ocultar();

        /// <summary>Genera la textura impresa del cartel para una falta dada (útil en pruebas unitarias).</summary>
        public static Texture2D GenerarTexturaParaFalta(Falta faltantes) =>
            GenerarCartelImpreso(null, faltantes, null);

        static Texture2D GenerarCartelImpreso(
            Transform referencia,
            Falta faltantes,
            IReadOnlyList<(Vector3 a, Vector3 b)> trazos)
        {
            const int W = 512, H = 304;
            var pix = new Color[W * H];

            Color crema = PaletaImpresa.Crema;
            Color carmin = PaletaImpresa.Carmin;
            Color mostaza = PaletaImpresa.Mostaza;
            Color negro = PaletaImpresa.Negro;
            Color hueco = Color.Lerp(PaletaImpresa.Crema, Color.white, 0.35f);

            // Fondo crema impreso, marco carmin limpio y fina banda superior mostaza de Le Catalogue.
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    bool marco = x < 12 || x >= W - 12 || y < 12 || y >= H - 12;
                    bool banda = !marco && y >= H - 46;
                    pix[y * W + x] = marco ? carmin : banda ? mostaza : crema;
                }
            }

            // Marca de Le Catalogue en la banda: el aro cerrado entre dos filetes (sin texto de ayuda).
            Rectangulo(pix, W, H, 34, H - 31, W / 2 - 72, 5, carmin);
            Rectangulo(pix, W, H, W / 2 + 38, H - 31, W / 2 - 72, 5, carmin);
            Vector2 marca = new(0.5f, (H - 28.5f) / H);
            Disco(pix, W, H, marca, 14f, carmin);
            Disco(pix, W, H, marca, 6f, mostaza);

            // Mitad izquierda: el trazo real del jugador vuelto impresión plana carmin.
            Vector2 extremoDerechoTrazo = new(0.46f, 0.46f);
            if (referencia != null && trazos != null && trazos.Count > 0)
            {
                var ptsA = new Vector2[trazos.Count];
                var ptsB = new Vector2[trazos.Count];
                Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
                Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);

                for (int i = 0; i < trazos.Count; i++)
                {
                    Vector3 la = referencia.InverseTransformPoint(trazos[i].a);
                    Vector3 lb = referencia.InverseTransformPoint(trazos[i].b);
                    // -la.x alinea izquierda/derecha con la vista de la cámara mirando al puesto.
                    ptsA[i] = new Vector2(-la.x, la.y);
                    ptsB[i] = new Vector2(-lb.x, lb.y);
                    min = Vector2.Min(min, Vector2.Min(ptsA[i], ptsB[i]));
                    max = Vector2.Max(max, Vector2.Max(ptsA[i], ptsB[i]));
                }

                Vector2 centro = (min + max) * 0.5f;
                Vector2 tam = Vector2.Max(max - min, new Vector2(0.6f, 0.6f));
                float esc = Mathf.Min(0.36f / tam.x, 0.44f / tam.y);
                float maxX = 0f;

                for (int i = 0; i < trazos.Count; i++)
                {
                    Vector2 a = (ptsA[i] - centro) * esc + new Vector2(0.28f, 0.45f);
                    Vector2 b = (ptsB[i] - centro) * esc + new Vector2(0.28f, 0.45f);
                    Linea(pix, W, H, a, b, 6.5f, carmin);
                    Disco(pix, W, H, a, 10f, negro);
                    Disco(pix, W, H, b, 10f, negro);
                    if (a.x > maxX) { maxX = a.x; extremoDerechoTrazo = a; }
                    if (b.x > maxX) { maxX = b.x; extremoDerechoTrazo = b; }
                }
            }
            else
            {
                Linea(pix, W, H, new(0.14f, 0.46f), new(0.42f, 0.46f), 6.5f, carmin);
                Disco(pix, W, H, new(0.14f, 0.46f), 10f, negro);
                Disco(pix, W, H, new(0.42f, 0.46f), 10f, negro);
                extremoDerechoTrazo = new(0.42f, 0.46f);
            }

            // Mitad derecha: hueco vacío unido por línea discontinua, con la silueta clara del primer hueco.
            Vector2 centroHueco = new(0.75f, 0.45f);
            LineaDiscontinua(pix, W, H, extremoDerechoTrazo, new(centroHueco.x - 0.14f, centroHueco.y), 4.5f, carmin);

            // Contorno discontinuo del hueco vacío (sin casillas ni aspas).
            Disco(pix, W, H, centroHueco, 64f, hueco);
            AnilloDiscontinuo(pix, W, H, centroHueco, 64f, 5.5f, carmin);

            // Señala el primer hueco: primero las faltas propias de los verbos nuevos, después las tres base.
            if (faltantes.HasFlag(Falta.ExtremoAtado))
                DibujarSiluetaExtremoAtado(pix, W, H, centroHueco, carmin, negro, hueco);
            else if (faltantes.HasFlag(Falta.Huella))
                DibujarSiluetaHuella(pix, W, H, centroHueco, carmin, hueco);
            else if (faltantes.HasFlag(Falta.Parte))
                DibujarSiluetaParte(pix, W, H, centroHueco, carmin, hueco);
            else if (faltantes.HasFlag(Falta.Respaldo))
                DibujarSiluetaRespaldo(pix, W, H, centroHueco, carmin, hueco);
            else if (faltantes.HasFlag(Falta.QuienLaUsa))
                DibujarSiluetaPersona(pix, W, H, centroHueco, carmin, hueco);
            else if (faltantes.HasFlag(Falta.Cosa))
                DibujarSiluetaCosa(pix, W, H, centroHueco, carmin, hueco);
            else
                DibujarSiluetaForma(pix, W, H, centroHueco, carmin, hueco);

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        static void DibujarSiluetaPersona(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Silueta clara y limpia de cabeza y hombros huecos (esperando a quien use el signo).
            Vector2 cabeza = new(c.x, c.y + 0.105f);
            Disco(pix, W, H, cabeza, 19f, borde);
            Disco(pix, W, H, cabeza, 13.5f, fondo);

            Vector2 hombros = new(c.x, c.y - 0.115f);
            ElipseHueca(pix, W, H, hombros, 36f, 24f, 5.5f, borde, fondo, mitadSuperior: true);
            Linea(pix, W, H, new(c.x - 36f / W, c.y - 0.115f), new(c.x + 36f / W, c.y - 0.115f), 4.5f, borde);
        }

        static void DibujarSiluetaCosa(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Silueta limpia de un pez hueco esperando el vínculo con la cosa.
            ElipseHueca(pix, W, H, new(c.x - 0.025f, c.y), 32f, 16f, 5f, borde, fondo, mitadSuperior: false);
            Linea(pix, W, H, new(c.x + 0.032f, c.y), new(c.x + 0.085f, c.y + 0.065f), 4.5f, borde);
            Linea(pix, W, H, new(c.x + 0.032f, c.y), new(c.x + 0.085f, c.y - 0.065f), 4.5f, borde);
            Linea(pix, W, H, new(c.x + 0.085f, c.y + 0.065f), new(c.x + 0.085f, c.y - 0.065f), 4f, borde);
        }

        static void DibujarSiluetaForma(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Marco vacío de letrero esperando una forma pintada.
            int cx = Mathf.RoundToInt(c.x * W);
            int cy = Mathf.RoundToInt(c.y * H);
            Rectangulo(pix, W, H, cx - 36, cy - 24, 72, 48, borde);
            Rectangulo(pix, W, H, cx - 30, cy - 18, 60, 36, fondo);
        }

        static void DibujarSiluetaHuella(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Tres pasos de rastro en diagonal ascendente: el primero lleno, los siguientes huecos por seguir.
            Vector2 p1 = new(c.x - 0.062f, c.y - 0.095f);
            Vector2 p2 = new(c.x + 0.002f, c.y + 0.002f);
            Vector2 p3 = new(c.x + 0.064f, c.y + 0.095f);

            LineaDiscontinua(pix, W, H, p1, p2, 3.8f, borde);
            LineaDiscontinua(pix, W, H, p2, p3, 3.8f, borde);

            Disco(pix, W, H, p1, 13f, borde);
            Disco(pix, W, H, new(p1.x - 0.015f, p1.y - 0.035f), 6.5f, borde);

            ElipseHueca(pix, W, H, p2, 14f, 11f, 4.2f, borde, fondo, mitadSuperior: false);
            ElipseHueca(pix, W, H, p3, 15f, 12f, 4.2f, borde, fondo, mitadSuperior: false);
        }

        static void DibujarSiluetaParte(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Imagen pequeña al centro rodeada por las dos alas exteriores aún vacías por desmontar.
            int cx = Mathf.RoundToInt(c.x * W);
            int cy = Mathf.RoundToInt(c.y * H);

            // Marco exterior ampliado con huecos a ambos lados.
            LineaDiscontinua(pix, W, H, new((cx - 46f) / W, (cy + 30f) / H), new((cx + 46f) / W, (cy + 30f) / H), 4f, borde);
            LineaDiscontinua(pix, W, H, new((cx - 46f) / W, (cy - 30f) / H), new((cx + 46f) / W, (cy - 30f) / H), 4f, borde);
            LineaDiscontinua(pix, W, H, new((cx - 46f) / W, (cy - 30f) / H), new((cx - 46f) / W, (cy + 30f) / H), 4f, borde);
            LineaDiscontinua(pix, W, H, new((cx + 46f) / W, (cy - 30f) / H), new((cx + 46f) / W, (cy + 30f) / H), 4f, borde);

            // Cuadro interior impreso intacto.
            Rectangulo(pix, W, H, cx - 18, cy - 16, 36, 32, borde);
            Rectangulo(pix, W, H, cx - 13, cy - 11, 26, 22, fondo);

            // Escuadras en los dos bordes que faltan unir.
            Rectangulo(pix, W, H, cx - 44, cy - 14, 14, 28, borde);
            Rectangulo(pix, W, H, cx - 40, cy - 10, 8, 20, fondo);
            Rectangulo(pix, W, H, cx + 30, cy - 14, 14, 28, borde);
            Rectangulo(pix, W, H, cx + 32, cy - 10, 8, 20, fondo);
        }

        static void DibujarSiluetaRespaldo(Color[] pix, int W, int H, Vector2 c, Color borde, Color fondo)
        {
            // Dos placas de nombre en paralelo arriba y dos siluetas de respaldo debajo.
            int cx = Mathf.RoundToInt(c.x * W);
            int cy = Mathf.RoundToInt(c.y * H);

            Rectangulo(pix, W, H, cx - 40, cy + 12, 32, 20, borde);
            Rectangulo(pix, W, H, cx - 35, cy + 17, 22, 10, fondo);
            Rectangulo(pix, W, H, cx + 8, cy + 12, 32, 20, borde);
            Rectangulo(pix, W, H, cx + 13, cy + 17, 22, 10, fondo);

            Vector2 izq = new((cx - 24f) / W, (cy - 18f) / H);
            Vector2 der = new((cx + 24f) / W, (cy - 18f) / H);

            Disco(pix, W, H, new(izq.x, izq.y + 0.045f), 11f, borde);
            Disco(pix, W, H, new(izq.x, izq.y + 0.045f), 6.5f, fondo);
            ElipseHueca(pix, W, H, new(izq.x, izq.y - 0.055f), 19f, 13f, 4f, borde, fondo, mitadSuperior: true);

            Disco(pix, W, H, new(der.x, der.y + 0.045f), 11f, borde);
            Disco(pix, W, H, new(der.x, der.y + 0.045f), 6.5f, fondo);
            ElipseHueca(pix, W, H, new(der.x, der.y - 0.055f), 19f, 13f, 4f, borde, fondo, mitadSuperior: true);
        }

        static void DibujarSiluetaExtremoAtado(Color[] pix, int W, int H, Vector2 c, Color borde, Color nudo, Color fondo)
        {
            // Hilo tensado y anudado a un aro cerrado en vez de quedar suelto al aire.
            Vector2 izq = new(c.x - 0.085f, c.y - 0.025f);
            Vector2 centroNudo = new(c.x - 0.005f, c.y + 0.015f);
            Vector2 aro = new(c.x + 0.055f, c.y + 0.015f);

            Linea(pix, W, H, izq, centroNudo, 5.5f, borde);
            // Aro cerrado que representa a quien fue atado por error.
            Disco(pix, W, H, aro, 22f, borde);
            Disco(pix, W, H, aro, 15.5f, fondo);
            // Lazo y nudo apretado entre la línea y el aro.
            Disco(pix, W, H, centroNudo, 11.5f, nudo);
            Linea(pix, W, H, centroNudo, new(centroNudo.x - 0.028f, centroNudo.y + 0.085f), 4.5f, borde);
            Linea(pix, W, H, centroNudo, new(centroNudo.x - 0.025f, centroNudo.y - 0.090f), 4.5f, borde);
        }

        static void Rectangulo(Color[] pix, int W, int H, int x0, int y0, int rw, int rh, Color col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y0 + rh); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(W, x0 + rw); x++)
                    pix[y * W + x] = col;
        }

        static void Disco(Color[] pix, int W, int H, Vector2 uv, float radio, Color col)
        {
            float cx = uv.x * (W - 1), cy = uv.y * (H - 1);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radio - 1));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + radio + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radio - 1));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + radio + 1));
            float r2 = radio * radio;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                        pix[y * W + x] = col;
        }

        static void ElipseHueca(Color[] pix, int W, int H, Vector2 uv, float rx, float ry, float grosor, Color borde, Color fondo, bool mitadSuperior)
        {
            float cx = uv.x * (W - 1), cy = uv.y * (H - 1);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + rx + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(mitadSuperior ? cy : cy - ry - 2));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + ry + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d <= 1f)
                    {
                        float dIn = ((x - cx) / Mathf.Max(1f, rx - grosor)) * ((x - cx) / Mathf.Max(1f, rx - grosor))
                                    + ((y - cy) / Mathf.Max(1f, ry - grosor)) * ((y - cy) / Mathf.Max(1f, ry - grosor));
                        pix[y * W + x] = dIn >= 1f ? borde : fondo;
                    }
                }
            }
        }

        static void AnilloDiscontinuo(Color[] pix, int W, int H, Vector2 uv, float radio, float grosor, Color col)
        {
            float cx = uv.x * (W - 1), cy = uv.y * (H - 1);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radio - grosor - 1));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + radio + grosor + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radio - grosor - 1));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + radio + grosor + 1));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (Mathf.Abs(d - radio) > grosor * 0.5f) continue;
                    float ang = Mathf.Atan2(y - cy, x - cx) + Mathf.PI;
                    int tramo = Mathf.FloorToInt(ang / (Mathf.PI * 2f) * 24f);
                    if (tramo % 2 == 0) pix[y * W + x] = col;
                }
            }
        }

        static void Linea(Color[] pix, int W, int H, Vector2 a, Vector2 b, float grosor, Color col)
        {
            int pasos = Mathf.Max(16, Mathf.CeilToInt(Vector2.Distance(a, b) * W * 1.4f));
            for (int i = 0; i <= pasos; i++)
                Disco(pix, W, H, Vector2.Lerp(a, b, (float)i / pasos), grosor * 0.5f, col);
        }

        static void LineaDiscontinua(Color[] pix, int W, int H, Vector2 a, Vector2 b, float grosor, Color col)
        {
            int pasos = Mathf.Max(18, Mathf.CeilToInt(Vector2.Distance(a, b) * W * 1.4f));
            for (int i = 0; i <= pasos; i++)
            {
                float t = (float)i / pasos;
                if (Mathf.FloorToInt(t * 9f) % 2 == 0)
                    Disco(pix, W, H, Vector2.Lerp(a, b, t), grosor * 0.5f, col);
            }
        }
    }
}
