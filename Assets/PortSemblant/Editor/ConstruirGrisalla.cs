using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PortSemblant.Edicion
{
    /// <summary>Genera las texturas pictóricas y las variantes de grisalla, e instala la pasada de tinta en el renderizador.</summary>
    [InitializeOnLoad]
    public static class ConstruirGrisalla
    {
        const string RutaTextura = "Assets/PortSemblant/Texturas/Pigmento.png";
        public const string RutaOleo = "Assets/PortSemblant/Texturas/OleoPinceladas.png";
        const string CarpetaEstilos = "Assets/PortSemblant/Settings/";
        const string RutaRender = "Assets/PortSemblant/Settings/PortSemblant_Renderer.asset";
        const int Lado = 1024;

        public static readonly string[] Nombres = { "Aguada", "Empaste" };

        // Con una zona abierta sin la escena base, los shaders necesitan igualmente sus parámetros.
        static ConstruirGrisalla() => EditorApplication.delayCall += () => Estilo(Nombres[0])?.Aplicar();

        static EstiloGrisalla Estilo(string n) => AssetDatabase.LoadAssetAtPath<EstiloGrisalla>(CarpetaEstilos + "Grisalla_" + n + ".asset");

        [MenuItem("Port-Semblant/Reconstruir grisalla")]
        public static EstiloGrisalla[] Ejecutar()
        {
            if (!File.Exists(RutaTextura)) Pigmento();
            if (!File.Exists(RutaOleo)) OleoPinceladas();
            InstalarTinta();
            var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTextura);
            var oleo = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaOleo);
            var estilos = Nombres.Select(n => Variante(n, textura, oleo)).ToArray();
            AssetDatabase.SaveAssets();
            return estilos;
        }

        /// <summary>Reconstruye siempre OleoPinceladas.png y la vincula a los estilos de grisalla sin alterar los parámetros.</summary>
        [MenuItem("Port-Semblant/Reconstruir textura de óleo")]
        public static Texture2D ReconstruirOleo()
        {
            OleoPinceladas();
            var oleo = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaOleo);
            foreach (string n in Nombres)
            {
                EstiloGrisalla e = Estilo(n);
                if (!e) continue;
                e.oleo = oleo;
                EditorUtility.SetDirty(e);
            }
            AssetDatabase.SaveAssets();
            return oleo;
        }

        static EstiloGrisalla Variante(string nombre, Texture2D pigmento, Texture2D oleo)
        {
            EstiloGrisalla e = Estilo(nombre);
            bool nuevo = !e;
            if (nuevo) e = ScriptableObject.CreateInstance<EstiloGrisalla>();
            e.pigmento = pigmento;
            e.oleo = oleo;
            switch (nombre)
            {
                case "Aguada": // City Lights
                    e.suavidad = 0.05f; e.irregularidad = 0.26f; e.tonoSombra = 0.42f; e.tonoMedio = 0.80f; e.charco = 0.20f; e.quiebreSombra = 0.28f;
                    e.mancha = 0.34f; e.trazo = 0.06f; e.grano = 0.26f; e.seco = 0f; e.escalaPincel = 0.16f; e.escalaGrano = 0.75f;
                    e.grosor = 1.5f; e.desvio = 3.2f; e.desfase = 0f; e.rotura = 0.40f; e.opacidad = 0.92f;
                    break;
                case "Empaste": // Staring at the woods
                    e.suavidad = 0.02f; e.irregularidad = 0.50f; e.tonoSombra = 0.34f; e.tonoMedio = 0.76f; e.charco = 0f; e.quiebreSombra = 0.38f;
                    e.mancha = 0.12f; e.trazo = 0.42f; e.grano = 0.08f; e.seco = 0.38f; e.escalaPincel = 0.30f; e.escalaGrano = 0.9f;
                    e.grosor = 2.8f; e.desvio = 4.2f; e.desfase = 0f; e.rotura = 0.46f; e.opacidad = 0.9f;
                    break;
            }
            if (nuevo) AssetDatabase.CreateAsset(e, CarpetaEstilos + "Grisalla_" + nombre + ".asset");
            EditorUtility.SetDirty(e);
            return e;
        }

        static void InstalarTinta()
        {
            var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RutaRender);
            PasadaDeTinta tinta = datos.rendererFeatures.OfType<PasadaDeTinta>().FirstOrDefault();
            if (!tinta)
            {
                tinta = ScriptableObject.CreateInstance<PasadaDeTinta>();
                tinta.name = "Pasada de tinta";
                AssetDatabase.AddObjectToAsset(tinta, datos);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(tinta, out _, out long id);
                var so = new SerializedObject(datos);
                SerializedProperty lista = so.FindProperty("m_RendererFeatures"), mapa = so.FindProperty("m_RendererFeatureMap");
                int i = lista.arraySize;
                lista.InsertArrayElementAtIndex(i);
                lista.GetArrayElementAtIndex(i).objectReferenceValue = tinta;
                mapa.InsertArrayElementAtIndex(i);
                mapa.GetArrayElementAtIndex(i).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            tinta.Shader = Shader.Find("Hidden/PortSemblant/PasadaDeTinta");
            tinta.Create();
            EditorUtility.SetDirty(tinta);
            EditorUtility.SetDirty(datos);
        }

        // ---- Textura que se repite sin costura: R mancha, G trazo, B grano, A borde ----

        static void Pigmento()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaTextura));
            float[] mancha = new float[Lado * Lado], grano = new float[Lado * Lado], borde = new float[Lado * Lado];
            Parallel.For(0, Lado, y =>
            {
                for (int x = 0; x < Lado; x++)
                {
                    float u = (float)x / Lado, v = (float)y / Lado;
                    float a = Fbm(u, v, 4, 3, 11), b = Fbm(u, v, 4, 3, 23);
                    int i = y * Lado + x;
                    // Mancha deformada: bordes de charco en vez de nubes.
                    float m = Fbm(u + (a - 0.5f) * 0.28f, v + (b - 0.5f) * 0.28f, 5, 6, 37);
                    float cresta = 1f - Mathf.Abs(Fbm(u + a * 0.2f, v + b * 0.2f, 6, 4, 53) * 2f - 1f);
                    mancha[i] = m - Mathf.Pow(cresta, 10f) * 0.12f;
                    // Papel prensado en frío: poros con luz de un lado.
                    float p1 = Fbm(u, v, 110, 2, 71), p2 = Fbm(u + 0.0016f, v + 0.0016f, 110, 2, 71);
                    grano[i] = (p1 - p2) * 1.5f + (Fbm(u, v, 220, 2, 89) - 0.5f) * 0.7f;
                    borde[i] = Fbm(u, v, 22, 4, 97);
                }
            });
            float[] trazo = Trazos();
            Normalizar(mancha); Normalizar(grano); Normalizar(borde); Normalizar(trazo);

            var pixeles = new Color[Lado * Lado];
            for (int i = 0; i < pixeles.Length; i++) pixeles[i] = new Color(mancha[i], trazo[i], grano[i], borde[i]);
            var t = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false, true);
            t.SetPixels(pixeles);
            File.WriteAllBytes(RutaTextura, t.EncodeToPNG());
            AssetDatabase.ImportAsset(RutaTextura);
            var imp = (TextureImporter)AssetImporter.GetAtPath(RutaTextura);
            imp.sRGBTexture = false;
            imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        /// <summary>
        /// Textura de pinceladas anchas y contadas para el óleo (1 baldosa = 2,4 m en el mundo, pinceladas largas de 22 a 60+ cm).
        /// R y G guardan la pendiente del relieve calculada en coma flotante (cero curvas de nivel);
        /// B guarda las crestas suaves de borde y pocas cerdas largas; A guarda un tono casi plano por pincelada.
        /// </summary>
        static void OleoPinceladas()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaOleo));
            int n = Lado * Lado;
            var altura = Enumerable.Repeat(0.28f, n).ToArray();
            var cresta = Enumerable.Repeat(0.06f, n).ToArray();
            var tono = Enumerable.Repeat(0.50f, n).ToArray();

            var azar = new System.Random(2209);
            float R(float a, float b) => a + (float)azar.NextDouble() * (b - a);

            // Dos capas de pinceladas contadas y alargadas: 12 de fondo (cobertura total) y 14 superiores bien legibles.
            for (int capa = 0; capa < 2; capa++)
            {
                int cols = capa == 0 ? 4 : 4;
                int filas = capa == 0 ? 3 : 3;
                int total = capa == 0 ? cols * filas : cols * filas + 2;
                int[] orden = Enumerable.Range(0, total).OrderBy(_ => azar.Next()).ToArray();
                float[] tonos = Enumerable.Range(0, total).Select(idx => (idx + 0.5f) / total).OrderBy(_ => azar.Next()).ToArray();

                for (int k = 0; k < total; k++)
                {
                    int cel = orden[k];
                    float cx, cy;
                    if (cel < cols * filas)
                    {
                        int col = cel % cols, fila = cel / cols;
                        float pasoX = (float)Lado / cols, pasoY = (float)Lado / filas;
                        float desfase = capa == 1 ? 0.48f : 0f;
                        float jx = capa == 0 ? 0.25f : 0.34f;
                        float jy = capa == 0 ? 0.25f : 0.34f;
                        cx = ((col + 0.5f + desfase) * pasoX + R(-jx, jx) * pasoX + Lado) % Lado;
                        cy = ((fila + 0.5f + desfase) * pasoY + R(-jy, jy) * pasoY + Lado) % Lado;
                    }
                    else
                    {
                        cx = R(0f, Lado);
                        cy = R(0f, Lado);
                    }

                    // 1024 px = 2,4 m: pinceladas largas y variadas (ancho 22 a 39 cm, largo 52 a 90 cm; relación ~2,6:1 a 3,6:1).
                    float ancho = capa == 0 ? R(195f, 260f) : R(96f, 168f);
                    float largo = capa == 0 ? R(420f, 560f) : R(240f, 405f);
                    float giro = R(-0.22f, 0.22f);
                    float curva = R(-0.00038f, 0.00038f);
                    float faseBorde = R(0f, 6.28f);
                    float sesgoLado = R(-0.28f, 0.28f); // ligera asimetría del apoyo de la mano
                    float tonoTrazo = Mathf.Lerp(0.08f, 0.92f, tonos[k]);

                    // Entre 3 y 6 cerdas largas y paralelas, suaves y continuas.
                    int nCerdas = azar.Next(3, 7);
                    float[] posCerda = new float[nCerdas], anchoCerda = new float[nCerdas], profCerda = new float[nCerdas];
                    for (int c = 0; c < nCerdas; c++)
                    {
                        float baseU = -0.64f + 1.28f * (c + 0.5f) / nCerdas;
                        posCerda[c] = baseU + R(-0.07f, 0.07f);
                        anchoCerda[c] = R(0.065f, 0.115f);
                        profCerda[c] = R(0.06f, 0.12f);
                    }
                    // Final suavemente deshilachado en 3 a 5 mechones largos.
                    int nMechones = azar.Next(4, 6);
                    float[] finMechon = Enumerable.Range(0, nMechones).Select(_ => R(0.80f, 0.99f)).ToArray();

                    EstamparPinceladaOleo(altura, cresta, tono, cx, cy, ancho, largo, giro, curva, faseBorde, sesgoLado,
                                          tonoTrazo, posCerda, anchoCerda, profCerda, finMechon);
                }
            }

            // Dos pasadas suaves en coma flotante para lomos mantecosos sin escalones duros ni ruido.
            float[] suave = SuavizarPeriodico(SuavizarPeriodico(altura));

            var pixeles = new Color[n];
            Parallel.For(0, Lado, y =>
            {
                int ym = (y - 1 + Lado) % Lado, yp = (y + 1) % Lado;
                for (int x = 0; x < Lado; x++)
                {
                    int xm = (x - 1 + Lado) % Lado, xp = (x + 1) % Lado;
                    float gx = (suave[ym * Lado + xp] + 2f * suave[y * Lado + xp] + suave[yp * Lado + xp])
                             - (suave[ym * Lado + xm] + 2f * suave[y * Lado + xm] + suave[yp * Lado + xm]);
                    float gy = (suave[yp * Lado + xm] + 2f * suave[yp * Lado + x] + suave[yp * Lado + xp])
                             - (suave[ym * Lado + xm] + 2f * suave[ym * Lado + x] + suave[ym * Lado + xp]);

                    int i = y * Lado + x;
                    float nx = 0.5f + Mathf.Clamp(gx * 0.85f, -0.5f, 0.5f);
                    float ny = 0.5f + Mathf.Clamp(gy * 0.85f, -0.5f, 0.5f);
                    pixeles[i] = new Color(nx, ny, Mathf.Clamp01(cresta[i]), Mathf.Clamp01(tono[i]));
                }
            });

            var t = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false, true);
            t.SetPixels(pixeles);
            File.WriteAllBytes(RutaOleo, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);

            AssetDatabase.ImportAsset(RutaOleo);
            var imp = (TextureImporter)AssetImporter.GetAtPath(RutaOleo);
            imp.sRGBTexture = false;
            imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        static void EstamparPinceladaOleo(float[] altura, float[] cresta, float[] tono,
            float cx, float cy, float ancho, float largo, float giro, float curva, float faseBorde, float sesgoLado,
            float tonoTrazo, float[] posCerda, float[] anchoCerda, float[] profCerda, float[] finMechon)
        {
            float co = Mathf.Cos(giro), se = Mathf.Sin(giro);
            float radio = Mathf.Sqrt(ancho * ancho + largo * largo) * 0.56f + 16f;
            int minDx = -Mathf.CeilToInt(radio), maxDx = Mathf.CeilToInt(radio);
            int minDy = -Mathf.CeilToInt(radio), maxDy = Mathf.CeilToInt(radio);
            float medioAncho = ancho * 0.5f;

            for (int dy = minDy; dy <= maxDy; dy++)
            {
                int py = ((Mathf.RoundToInt(cy) + dy) % Lado + Lado) % Lado;
                for (int dx = minDx; dx <= maxDx; dx++)
                {
                    float tLocal = dx * co + dy * se;
                    float sLocal = -dx * se + dy * co;
                    tLocal -= curva * sLocal * sLocal;

                    float v = sLocal / largo + 0.5f;      // 0..1 de principio a final
                    if (v < -0.04f || v > 1.04f) continue;

                    // Silueta almendrada de pincel lengua de gato / plano cargado: se afina en los extremos, sin esquinas de pegatina.
                    float perfilAncho = 1f - 0.22f * Mathf.Pow(2f * Mathf.Clamp01(v) - 1f, 2f);
                    float u = tLocal / (medioAncho * perfilAncho);
                    if (u < -1.12f || u > 1.12f) continue;

                    float vaiven = Mathf.Sin(v * 4.2f + faseBorde) * 0.045f;
                    float uOrg = u + vaiven;
                    float au = Mathf.Abs(uOrg);

                    // Principio redondeado suave (el pincel apoya y entra en la pasta).
                    float vInicio = 0.08f * u * u;
                    float mInicio = Smooth(vInicio, vInicio + 0.13f, v);

                    // Final deshilachado suave en pocos mechones (sin escalón tajante en el suelo).
                    float idxM = Mathf.Clamp01(u * 0.5f + 0.5f) * (finMechon.Length - 1);
                    int m0 = Mathf.FloorToInt(idxM), m1 = Mathf.Min(m0 + 1, finMechon.Length - 1);
                    float vFin = Mathf.Lerp(finMechon[m0], finMechon[m1], Smooth(0f, 1f, idxM - m0));
                    float mFin = Smooth(vFin, vFin - 0.22f, v);
                    float mLado = Smooth(1.0f, 0.78f, au);

                    float alfa = mInicio * mFin * mLado;
                    if (alfa <= 0.002f) continue;

                    // Relieve mantecoso: interior plano, rebordes laterales suaves que mueren en los extremos, pocas cerdas largas.
                    float envolventeV = Mathf.Sin(Mathf.Clamp01((v - vInicio) / Mathf.Max(0.15f, vFin - vInicio)) * Mathf.PI);
                    float pesoLado = uOrg >= 0f ? (1f + sesgoLado) : (1f - sesgoLado);
                    float bordeLateral = Mathf.Exp(-Mathf.Pow((au - 0.80f) / 0.115f, 2f)) * 0.34f * pesoLado * Mathf.Pow(envolventeV, 0.55f);
                    float bordeInicio = Mathf.Exp(-Mathf.Pow((v - (vInicio + 0.09f)) / 0.075f, 2f)) * 0.15f * (1f - 0.5f * au * au);

                    float surcos = 0f, lomosCerda = 0f;
                    float pesoCerda = Smooth(vInicio + 0.04f, vInicio + 0.18f, v) * Smooth(vFin, vFin - 0.20f, v);
                    for (int c = 0; c < posCerda.Length; c++)
                    {
                        float d = (uOrg - posCerda[c]) / anchoCerda[c];
                        float g = Mathf.Exp(-d * d);
                        surcos -= g * profCerda[c];
                        float dL = (Mathf.Abs(uOrg - posCerda[c]) - anchoCerda[c] * 1.18f) / (anchoCerda[c] * 0.85f);
                        lomosCerda += Mathf.Exp(-dL * dL) * profCerda[c] * 0.48f;
                    }
                    surcos *= pesoCerda;
                    lomosCerda *= pesoCerda;

                    // La pasta se funde en espesor hacia la salida para no dejar sombra de teja.
                    float espesor = 0.42f + 0.16f * envolventeV;
                    float hTrazo = espesor + bordeLateral + bordeInicio + surcos + lomosCerda;
                    float cTrazo = Mathf.Clamp01(0.06f + bordeLateral * 2.1f + bordeInicio * 1.3f + lomosCerda * 2.6f);

                    int px = ((Mathf.RoundToInt(cx) + dx) % Lado + Lado) % Lado;
                    int i = py * Lado + px;

                    // La pincelada cubre con bisel suave de pasta sobre la anterior.
                    altura[i] = Mathf.Lerp(altura[i] * 0.80f, hTrazo, alfa);
                    cresta[i] = Mathf.Lerp(cresta[i] * 0.55f, cTrazo, alfa);
                    // Color casi plano dentro de cada pincelada (muy ligera descarga al final).
                    float tonoLocal = Mathf.Clamp01(tonoTrazo + (0.5f - v) * 0.025f);
                    tono[i] = Mathf.Lerp(tono[i], tonoLocal, Smooth(0.22f, 0.78f, alfa));
                }
            }
        }

        static float[] SuavizarPeriodico(float[] src)
        {
            var tmp = new float[Lado * Lado];
            var dst = new float[Lado * Lado];
            Parallel.For(0, Lado, y =>
            {
                int fila = y * Lado;
                for (int x = 0; x < Lado; x++)
                    tmp[fila + x] = 0.25f * src[fila + (x - 1 + Lado) % Lado] + 0.5f * src[fila + x] + 0.25f * src[fila + (x + 1) % Lado];
            });
            Parallel.For(0, Lado, y =>
            {
                int ym = (y - 1 + Lado) % Lado, yp = (y + 1) % Lado;
                for (int x = 0; x < Lado; x++)
                    dst[y * Lado + x] = 0.25f * tmp[ym * Lado + x] + 0.5f * tmp[y * Lado + x] + 0.25f * tmp[yp * Lado + x];
            });
            return dst;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Pinceladas con cerdas, superpuestas, que dan la vuelta por los bordes.</summary>
        static float[] Trazos()
        {
            var lienzo = Enumerable.Repeat(0.5f, Lado * Lado).ToArray();
            var azar = new System.Random(7);
            float R(float a, float b) => a + (float)azar.NextDouble() * (b - a);
            for (int k = 0; k < 1500; k++)
            {
                float cx = R(0, Lado), cy = R(0, Lado), largo = R(130, 340), ancho = R(16, 42), giro = R(-0.16f, 0.16f), curva = R(-0.0006f, 0.0006f);
                float tono = R(0.15f, 0.85f);
                var cerdas = Enumerable.Range(0, 64).Select(_ => R(-1f, 1f)).ToArray();
                float co = Mathf.Cos(giro), se = Mathf.Sin(giro);
                for (float s = -largo / 2; s < largo / 2; s += 0.7f)
                    for (float t = -ancho / 2; t < ancho / 2; t += 0.7f)
                    {
                        float av = s / largo + 0.5f, tr = t / ancho + 0.5f;
                        float cerda = cerdas[(int)(tr * 63.99f)];
                        float fin = 0.72f + cerda * 0.26f;                      // cada cerda se agota en un punto distinto
                        float alfa = Mathf.SmoothStep(0f, 1f, av * 14f) * Mathf.Clamp01((fin - av) * 7f) * Mathf.Clamp01(Mathf.Min(tr, 1f - tr) * 9f) * 0.8f;
                        if (alfa <= 0f) continue;
                        float yy = t + curva * s * s;
                        int px = ((int)(cx + s * co - yy * se) % Lado + Lado) % Lado, py = ((int)(cy + s * se + yy * co) % Lado + Lado) % Lado;
                        int i = py * Lado + px;
                        lienzo[i] = Mathf.Lerp(lienzo[i], tono + cerda * 0.2f, alfa);
                    }
            }
            return lienzo;
        }

        static float Fbm(float u, float v, int periodo, int octavas, int semilla)
        {
            float suma = 0f, peso = 0.5f, total = 0f;
            for (int o = 0; o < octavas; o++, periodo *= 2, peso *= 0.5f, semilla += 101)
            {
                suma += Ruido(u * periodo, v * periodo, periodo, semilla) * peso;
                total += peso;
            }
            return suma / total;
        }

        static float Ruido(float x, float y, int periodo, int semilla)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float H(int a, int b)
            {
                a = (a % periodo + periodo) % periodo; b = (b % periodo + periodo) % periodo;
                uint h = (uint)(a * 374761393 + b * 668265263 + semilla * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
            return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
        }

        /// <summary>Centra en 0,5 y reparte tres desviaciones a cada lado: la media no cambia al alejarse la textura.</summary>
        static void Normalizar(float[] v)
        {
            double media = v.Average(), varianza = v.Sum(x => (x - media) * (x - media)) / v.Length;
            float k = (float)(1.0 / (6.0 * Math.Sqrt(varianza)));
            for (int i = 0; i < v.Length; i++) v[i] = Mathf.Clamp01(0.5f + (v[i] - (float)media) * k);
        }
    }
}
