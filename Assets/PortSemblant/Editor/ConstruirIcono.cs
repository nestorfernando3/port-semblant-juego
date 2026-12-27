using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Dibuja por código el icono de la aplicación Port-Semblant a partir de la figura
    /// (el círculo de la cabeza que nunca se cierra, el velo de aguada y el hilo de tinta)
    /// y lo asigna en PlayerSettings para macOS y como icono por defecto del proyecto.
    /// </summary>
    public static class ConstruirIcono
    {
        public const string RutaIcono = "Assets/PortSemblant/Texturas/IconoPortSemblant.png";
        public const int Tamano = 1024;
        public const string VersionAplicacion = "1.0.0";
        public const string NombreAplicacion = "Port-Semblant";

        // Geometría normalizada [0, 1] del círculo abierto de la cabeza (expuesta para verificación en pruebas).
        public static readonly Vector2 CentroCabezaUv = new(0.50f, 0.640f);
        public const float RadioCabezaUv = 0.155f;
        public const float AnguloAperturaGrados = -90f; // Apertura inferior hacia el cuello: el círculo nunca se cierra.
        public const float MediaAperturaGrados = 44f;

        [MenuItem("Port-Semblant/Generar icono de aplicación")]
        public static void Aplicar()
        {
            PlayerSettings.companyName = NombreAplicacion;
            PlayerSettings.productName = NombreAplicacion;
            PlayerSettings.bundleVersion = VersionAplicacion;

            Texture2D generada = GenerarTextura(Tamano);
            try
            {
                string carpeta = Path.GetDirectoryName(RutaIcono);
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);
                File.WriteAllBytes(RutaIcono, generada.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(generada);
            }

            AssetDatabase.ImportAsset(RutaIcono, ImportAssetOptions.ForceUpdate);
            var importador = AssetImporter.GetAtPath(RutaIcono) as TextureImporter;
            if (importador != null)
            {
                bool cambios = false;
                if (importador.textureType != TextureImporterType.Default) { importador.textureType = TextureImporterType.Default; cambios = true; }
                if (!importador.sRGBTexture) { importador.sRGBTexture = true; cambios = true; }
                if (!importador.alphaIsTransparency) { importador.alphaIsTransparency = true; cambios = true; }
                if (importador.mipmapEnabled) { importador.mipmapEnabled = false; cambios = true; }
                if (importador.npotScale != TextureImporterNPOTScale.None) { importador.npotScale = TextureImporterNPOTScale.None; cambios = true; }
                if (importador.maxTextureSize < Tamano) { importador.maxTextureSize = Tamano; cambios = true; }
                if (importador.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importador.textureCompression = TextureImporterCompression.Uncompressed;
                    cambios = true;
                }
                if (cambios) importador.SaveAndReimport();
            }

            Texture2D icono = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaIcono);
            if (!icono) throw new InvalidOperationException("No se pudo cargar el icono generado en " + RutaIcono);

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);

            int[] tamanosStandalone = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            if (tamanosStandalone != null && tamanosStandalone.Length > 0)
            {
                var lista = new Texture2D[tamanosStandalone.Length];
                for (int i = 0; i < lista.Length; i++) lista[i] = icono;
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, lista, IconKind.Application);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Genera la textura RGBA32 del icono por procedimiento: papel de aguada con grano,
        /// velo translúcido de la figura con manchas discretas de pigmento, hilo de tinta
        /// y el círculo abierto de la cabeza.
        /// </summary>
        public static Texture2D GenerarTextura(int tamano = Tamano)
        {
            int n = Mathf.Clamp(tamano, 128, 2048);
            var pix = new Color[n * n];

            Color papelBase = new(0.955f, 0.942f, 0.908f, 1f);
            Color papelSombra = new(0.870f, 0.852f, 0.808f, 1f);
            Color tinta = new(0.055f, 0.055f, 0.070f, 1f);
            Color aguadaGris = new(0.32f, 0.33f, 0.36f, 1f);
            Color pigmentoCoral = new(0.84f, 0.25f, 0.19f, 1f);
            Color pigmentoTurquesa = new(0.09f, 0.48f, 0.52f, 1f);
            Color pigmentoOcre = new(0.91f, 0.67f, 0.24f, 1f);

            // Puntos de control del brazo y el hilo de tinta en un solo trazo continuo desde el hombro derecho.
            Vector2 h0 = new(0.542f, 0.468f);
            Vector2 h1 = new(0.625f, 0.370f);
            Vector2 h2 = new(0.730f, 0.235f);
            Vector2 h3 = new(0.875f, 0.268f);

            for (int y = 0; y < n; y++)
            {
                float v = (y + 0.5f) / n;
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n;

                    // 1. Papel de aguada con grano fino y viñeta suave de borde húmedo (sin marco cuadrado para encajar en macOS).
                    float g1 = RuidoValor(u * 38f, v * 38f);
                    float g2 = RuidoValor(u * 124f + 17.3f, v * 124f + 9.1f);
                    float grano = (g1 * 0.65f + g2 * 0.35f) - 0.5f;

                    float dxC = u - 0.5f;
                    float dyC = v - 0.5f;
                    float rBorde = Mathf.Sqrt(dxC * dxC + dyC * dyC);
                    float vineta = Smooth(0.32f, 0.74f, rBorde + grano * 0.045f);

                    Color col = Color.Lerp(papelBase, papelSombra, vineta * 0.62f);
                    col.r = Mathf.Clamp01(col.r + grano * 0.034f);
                    col.g = Mathf.Clamp01(col.g + grano * 0.032f);
                    col.b = Mathf.Clamp01(col.b + grano * 0.028f);

                    // 2. Velo translúcido de la figura (cuerpo que nace bajo el cuello y se disuelve al pie).
                    if (v >= 0.11f && v <= 0.535f)
                    {
                        float tCuerpo = Mathf.InverseLerp(0.515f, 0.125f, v); // 0 en cuello, 1 al pie
                        float centroX = 0.50f + Mathf.Sin(tCuerpo * 2.5f) * 0.009f;
                        float ancho = Mathf.Lerp(0.032f, 0.156f, Mathf.Pow(tCuerpo, 0.78f));
                        float bordeIrreg = (RuidoValor(u * 16f + 3.1f, v * 16f + 5.7f) - 0.5f) * 0.018f;
                        float distX = Mathf.Abs(u - centroX) - (ancho + bordeIrreg);

                        float dentro = 1f - Smooth(-0.008f, 0.010f, distX);
                        float desvanecerPie = 1f - Smooth(0.66f, 1.0f, tCuerpo + grano * 0.09f);
                        float desvanecerCuello = Smooth(0.0f, 0.12f, tCuerpo);
                        float alfaVelo = dentro * desvanecerPie * desvanecerCuello;

                        if (alfaVelo > 0.001f)
                        {
                            // Lavado base de tinta grisalla + manchas suaves de pigmento en el velo.
                            float mCoral = Mathf.Exp(-((u - 0.44f) * (u - 0.44f) / 0.008f + (v - 0.35f) * (v - 0.35f) / 0.016f));
                            float mTurq = Mathf.Exp(-((u - 0.56f) * (u - 0.56f) / 0.010f + (v - 0.26f) * (v - 0.26f) / 0.014f));
                            float mOcre = Mathf.Exp(-((u - 0.49f) * (u - 0.49f) / 0.012f + (v - 0.43f) * (v - 0.43f) / 0.012f));

                            Color tonoVelo = aguadaGris;
                            tonoVelo = Color.Lerp(tonoVelo, pigmentoCoral, Mathf.Clamp01(mCoral * 0.88f));
                            tonoVelo = Color.Lerp(tonoVelo, pigmentoTurquesa, Mathf.Clamp01(mTurq * 0.74f));
                            tonoVelo = Color.Lerp(tonoVelo, pigmentoOcre, Mathf.Clamp01(mOcre * 0.48f));

                            // Borde de acuarela ligeramente más cargado de tinta.
                            float orilla = Smooth(-0.022f, -0.002f, distX) * dentro;
                            col = Mezclar(col, tonoVelo, alfaVelo * (0.50f + 0.14f * g1));
                            col = Mezclar(col, tinta, orilla * desvanecerPie * desvanecerCuello * 0.48f);
                        }
                    }

                    // 3. Hilo de tinta curvo en un solo trazo continuo desde el hombro hacia el borde derecho.
                    float distHilo = DistanciaBezierCubica(new Vector2(u, v), h0, h1, h2, h3, out float tHilo);
                    float grosorHilo = Mathf.Lerp(0.0092f, 0.0036f, tHilo) + grano * 0.0011f;
                    float entradaHilo = Smooth(0.0f, 0.05f, tHilo);
                    float alfaHilo = (1f - Smooth(grosorHilo * 0.45f, grosorHilo * 1.25f, distHilo))
                        * Mathf.Lerp(0.90f, 0.74f, tHilo) * (0.45f + 0.55f * entradaHilo);
                    col = Mezclar(col, tinta, alfaHilo);

                    // 4. Cabeza: papel luminoso interior + el círculo de tinta que NUNCA se cierra.
                    float hx = u - CentroCabezaUv.x;
                    float hy = v - CentroCabezaUv.y;
                    float rCabeza = Mathf.Sqrt(hx * hx + hy * hy);

                    // Luminosidad interior de papel limpio dentro de la cabeza.
                    float discoCabeza = 1f - Smooth(RadioCabezaUv - 0.016f, RadioCabezaUv + 0.008f, rCabeza);
                    col = Mezclar(col, new Color(0.985f, 0.978f, 0.955f, 1f), discoCabeza * 0.76f);

                    float angGrados = Mathf.Atan2(hy, hx) * Mathf.Rad2Deg;
                    float deltaApertura = Mathf.Abs(Mathf.DeltaAngle(angGrados, AnguloAperturaGrados));

                    // Modulación orgánica del trazo caligráfico a lo largo del arco abierto.
                    float ruidoArco = (RuidoValor(u * 26f + 7.2f, v * 26f + 2.4f) - 0.5f);
                    float radioMod = RadioCabezaUv + ruidoArco * 0.0065f;
                    float avancePunta = Mathf.Clamp01((deltaApertura - MediaAperturaGrados) / 30f);
                    float grosorArco = Mathf.Lerp(0.009f, 0.027f, Smooth(0f, 1f, avancePunta))
                        + Mathf.Sin((angGrados - 90f) * Mathf.Deg2Rad) * 0.0048f
                        + ruidoArco * 0.0035f;

                    float distAnillo = Mathf.Abs(rCabeza - radioMod);
                    float mascaraApertura = Smooth(MediaAperturaGrados - 3f, MediaAperturaGrados + 8f, deltaApertura);
                    float alfaAnillo = (1f - Smooth(grosorArco * 0.58f, grosorArco * 1.18f, distAnillo)) * mascaraApertura;

                    // Pequeña textura de pincel seco en el borde del trazo.
                    float tintaSeca = Mathf.Clamp01(0.91f + g2 * 0.15f);
                    col = Mezclar(col, tinta, alfaAnillo * tintaSeca);

                    col.a = 1f;
                    pix[y * n + x] = col;
                }
            }

            var tex = new Texture2D(n, n, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = "IconoPortSemblant",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels(pix);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return tex;
        }

        static Color Mezclar(Color baseCol, Color encima, float alfa)
        {
            float a = Mathf.Clamp01(alfa);
            return new Color(
                Mathf.Lerp(baseCol.r, encima.r, a),
                Mathf.Lerp(baseCol.g, encima.g, a),
                Mathf.Lerp(baseCol.b, encima.b, a),
                1f);
        }

        static float Smooth(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge0, edge1)) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float RuidoValor(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);

            float a = Hash(xi, yi);
            float b = Hash(xi + 1, yi);
            float c = Hash(xi, yi + 1);
            float d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777215f;
            }
        }

        static float DistanciaBezierCubica(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, out float mejorT)
        {
            const int pasos = 28;
            float mejorDist = float.PositiveInfinity;
            mejorT = 0f;
            Vector2 anterior = p0;
            for (int i = 1; i <= pasos; i++)
            {
                float t = (float)i / pasos;
                Vector2 actual = EvaluarBezier(p0, p1, p2, p3, t);
                Vector2 seg = actual - anterior;
                float l2 = seg.sqrMagnitude;
                float u = l2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - anterior, seg) / l2) : 0f;
                float d = Vector2.Distance(p, anterior + seg * u);
                if (d < mejorDist)
                {
                    mejorDist = d;
                    mejorT = ((i - 1) + u) / pasos;
                }
                anterior = actual;
            }
            return mejorDist;
        }

        static Vector2 EvaluarBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float it = 1f - t;
            return it * it * it * p0
                 + 3f * it * it * t * p1
                 + 3f * it * t * t * p2
                 + t * t * t * p3;
        }
    }
}
