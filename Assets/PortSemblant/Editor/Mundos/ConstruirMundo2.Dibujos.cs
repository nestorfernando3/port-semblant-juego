using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Generador de dibujos a trazo de pincel y tablas irregulares para los letreros rehechos del Mundo 2.
    /// Todas las mallas se guardan en <c>Datos/Mundo2/Mallas/</c> y usan materiales <c>_SoloConColor = 1</c>
    /// para aparecer exclusivamente al volver el color con tinta corrida, sin rectángulos ni círculos geométricos.
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        public const string CarpetaMallasM2 = CarpetaDatos + "Mallas/";

        static Mesh GuardarMallaM2(string nombre, Mesh malla)
        {
            AsegurarCarpetaAsset(CarpetaMallasM2);
            malla.name = nombre;
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            string ruta = CarpetaMallasM2 + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa)
            {
                AssetDatabase.CreateAsset(malla, ruta);
                return malla;
            }
            EditorUtility.CopySerialized(malla, previa);
            EditorUtility.SetDirty(previa);
            return previa;
        }

        static Transform InstanciarMallaDibujo(string nombre, Transform padre, Mesh malla, Vector3 posLocal, Material mat, float giroZ = 0f)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.Euler(0f, 0f, giroZ));
            go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Crea una tabla pintada de borde irregular a pulso (nunca un rectángulo mecánico).</summary>
        static Transform CrearTablaPintadaM2(string idMalla, Transform padre, Vector3 pos, float ancho, float alto, float giroZ, Material mat, int semilla)
        {
            const int segX = 16;
            const int segY = 6;
            float hw = ancho * 0.5f;
            float hh = alto * 0.5f;
            var contorno = new List<Vector2>(segX * 2 + segY * 2);

            float Pulso(float t, float s) =>
                Mathf.Sin(t * 7.3f + s) * 0.022f + Mathf.Cos(t * 13.1f + s * 1.9f) * 0.011f;

            for (int i = 0; i < segX; i++)
            {
                float u = (float)i / segX;
                float x = Mathf.Lerp(-hw, hw, u);
                contorno.Add(new Vector2(x, -hh + Pulso(u, semilla)));
            }
            for (int i = 0; i < segY; i++)
            {
                float u = (float)i / segY;
                float y = Mathf.Lerp(-hh, hh, u);
                contorno.Add(new Vector2(hw + Pulso(u, semilla + 3.1f), y));
            }
            for (int i = 0; i < segX; i++)
            {
                float u = (float)i / segX;
                float x = Mathf.Lerp(hw, -hw, u);
                contorno.Add(new Vector2(x, hh + Pulso(u, semilla + 6.7f)));
            }
            for (int i = 0; i < segY; i++)
            {
                float u = (float)i / segY;
                float y = Mathf.Lerp(hh, -hh, u);
                contorno.Add(new Vector2(-hw + Pulso(u, semilla + 9.4f), y));
            }

            Mesh malla = ConstruirPoligonoExtrudido(contorno, fondo: 0.045f);
            return InstanciarMallaDibujo(idMalla, padre, GuardarMallaM2(idMalla, malla), pos, mat, giroZ);
        }

        /// <summary>Crea un trazo caligráfico de pincel con grosor variable y leve pulso manual.</summary>
        static Transform CrearTrazoPincelM2(
            string idMalla, Transform padre, Vector3 pos,
            Vector2[] puntos, float grosorIni, float grosorMedio, float grosorFin,
            Material mat, float fondo = 0.026f, int semilla = 1)
        {
            var muestra = MuestrearCurvaSuave(puntos, pasosPorTramo: 5);
            int n = muestra.Count;
            var izq = new List<Vector2>(n);
            var der = new List<Vector2>(n);

            for (int i = 0; i < n; i++)
            {
                float u = n > 1 ? (float)i / (n - 1) : 0f;
                Vector2 tang = i == 0 ? (muestra[1] - muestra[0])
                    : (i == n - 1 ? (muestra[n - 1] - muestra[n - 2]) : (muestra[i + 1] - muestra[i - 1]));
                if (tang.sqrMagnitude < 1e-6f) tang = Vector2.right;
                tang.Normalize();
                Vector2 norm = new(-tang.y, tang.x);

                float g = u < 0.5f
                    ? Mathf.Lerp(grosorIni, grosorMedio, u * 2f)
                    : Mathf.Lerp(grosorMedio, grosorFin, (u - 0.5f) * 2f);
                g *= 1f + Mathf.Sin(u * 11.4f + semilla * 2.1f) * 0.12f;

                izq.Add(muestra[i] + norm * (g * 0.5f));
                der.Add(muestra[i] - norm * (g * 0.5f));
            }

            var contorno = new List<Vector2>(n * 2);
            for (int i = 0; i < n; i++) contorno.Add(izq[i]);
            for (int i = n - 1; i >= 0; i--) contorno.Add(der[i]);

            Mesh malla = ConstruirPoligonoExtrudido(contorno, fondo);
            return InstanciarMallaDibujo(idMalla, padre, GuardarMallaM2(idMalla, malla), pos, mat);
        }

        /// <summary>Crea una silueta orgánica pintada en relieve fino a partir de un contorno cerrado 2D.</summary>
        static Transform CrearSiluetaPintadaM2(string idMalla, Transform padre, Vector3 pos, Vector2[] contorno, Material mat, float fondo = 0.026f)
        {
            var suave = MuestrearCurvaCerrada(contorno, pasosPorTramo: 3);
            Mesh malla = ConstruirPoligonoExtrudido(suave, fondo);
            return InstanciarMallaDibujo(idMalla, padre, GuardarMallaM2(idMalla, malla), pos, mat);
        }

        // ---- 1. Dibujo rehecho del Umbral: dos pisadas caminando + brochazo curvo con gotas ----

        static void DibujarRehechoUmbral(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material tinta = MaterialM2("rehecho_tinta") ?? m.CuerdaS;
            CrearTablaPintadaM2("M2_Tabla_Umbral", raiz, centroTabla, 2.68f, 0.96f, -1.4f, m.TablaS, semilla: 3);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Brochazo arqueado que cruza la tabla y termina goteando hacia la huella 1.
            CrearTrazoPincelM2("M2_Umbral_ArcoPincel", raiz, plano,
                new[] { new Vector2(-1.05f, 0.14f), new Vector2(-0.35f, 0.28f), new Vector2(0.38f, 0.18f), new Vector2(0.96f, -0.06f) },
                0.05f, 0.12f, 0.04f, m.OlaS, semilla: 5);

            // Tres hilos de pintura cayendo desde el brochazo.
            CrearTrazoPincelM2("M2_Umbral_GotaA", raiz, plano,
                new[] { new Vector2(-0.78f, 0.16f), new Vector2(-0.80f, -0.10f), new Vector2(-0.77f, -0.34f) },
                0.045f, 0.032f, 0.055f, m.AcentoS, semilla: 7);
            CrearTrazoPincelM2("M2_Umbral_GotaB", raiz, plano,
                new[] { new Vector2(0.86f, -0.02f), new Vector2(0.88f, -0.22f), new Vector2(0.85f, -0.38f) },
                0.042f, 0.030f, 0.052f, m.AcentoS, semilla: 11);

            // Dos huellas de zapato pintadas a pincel (suela delantera + tacón separado).
            DibujarPisadaEnLetrero("M2_Umbral_PieA", raiz, plano + new Vector3(-0.32f, -0.06f, 0.015f), 0.78f, 12f, m.AcentoS, tinta);
            DibujarPisadaEnLetrero("M2_Umbral_PieB", raiz, plano + new Vector3(0.36f, 0.06f, 0.015f), 0.78f, -10f, tinta, m.OlaS);
        }

        static void DibujarPisadaEnLetrero(string prefijo, Transform raiz, Vector3 centro, float escala, float giroDeg, Material matSuela, Material matTacon)
        {
            float rad = giroDeg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            Vector2[] Rotar(Vector2[] pts)
            {
                var r = new Vector2[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 p = pts[i] * escala;
                    r[i] = new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
                }
                return r;
            }

            Vector2[] suela = Rotar(new[]
            {
                new Vector2(-0.04f, -0.11f), new Vector2(0.14f, -0.16f), new Vector2(0.30f, -0.10f),
                new Vector2(0.34f, 0.02f), new Vector2(0.24f, 0.14f), new Vector2(0.06f, 0.13f), new Vector2(-0.04f, 0.07f),
            });
            Vector2[] tacon = Rotar(new[]
            {
                new Vector2(-0.30f, -0.09f), new Vector2(-0.14f, -0.11f),
                new Vector2(-0.14f, 0.11f), new Vector2(-0.30f, 0.08f),
            });
            CrearSiluetaPintadaM2(prefijo + "_Suela", raiz, centro, suela, matSuela, 0.024f);
            CrearSiluetaPintadaM2(prefijo + "_Tacon", raiz, centro, tacon, matTacon, 0.024f);
        }

        // ---- 2. Dibujo rehecho de Desarrollo Cajas: melaza cayendo, cristales de sal y ladera de tierra ----

        static void DibujarRehechoCajas(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material tierra = MaterialM2("rehecho_tierra") ?? m.PezS;
            Material tinta = MaterialM2("rehecho_tinta") ?? m.CuerdaS;
            CrearTablaPintadaM2("M2_Tabla_Cajas", raiz, centroTabla, 2.28f, 0.90f, 1.3f, m.TablaS, semilla: 13);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Izquierda: chorro ondulado de melaza oscura con gota colgante.
            CrearTrazoPincelM2("M2_Cajas_MelazaA", raiz, plano,
                new[] { new Vector2(-0.88f, 0.24f), new Vector2(-0.68f, 0.14f), new Vector2(-0.76f, -0.06f), new Vector2(-0.62f, -0.24f) },
                0.08f, 0.13f, 0.05f, tinta, semilla: 17);
            CrearTrazoPincelM2("M2_Cajas_MelazaB", raiz, plano,
                new[] { new Vector2(-0.56f, 0.18f), new Vector2(-0.46f, -0.02f), new Vector2(-0.48f, -0.20f) },
                0.06f, 0.09f, 0.04f, m.CuerdaS, semilla: 19);

            // Centro: tres picos cristalinos de sal marina dibujados a pincel angular.
            CrearTrazoPincelM2("M2_Cajas_SalPicos", raiz, plano,
                new[] { new Vector2(-0.30f, -0.18f), new Vector2(-0.14f, 0.18f), new Vector2(0.00f, -0.04f), new Vector2(0.14f, 0.26f), new Vector2(0.30f, -0.18f) },
                0.06f, 0.095f, 0.06f, m.OlaS, semilla: 23);

            // Derecha: surcos curvos de tierra roja de ladera.
            CrearTrazoPincelM2("M2_Cajas_TierraA", raiz, plano,
                new[] { new Vector2(0.40f, -0.14f), new Vector2(0.64f, 0.16f), new Vector2(0.92f, 0.02f) },
                0.07f, 0.13f, 0.06f, m.AcentoS, semilla: 29);
            CrearTrazoPincelM2("M2_Cajas_TierraB", raiz, plano,
                new[] { new Vector2(0.44f, -0.26f), new Vector2(0.70f, -0.04f), new Vector2(0.94f, -0.16f) },
                0.05f, 0.09f, 0.04f, tierra, semilla: 31);

            // Ola de mar portuaria uniendo las tres materias abajo.
            CrearTrazoPincelM2("M2_Cajas_OlaBase", raiz, plano + new Vector3(0f, 0f, 0.012f),
                new[] { new Vector2(-0.92f, -0.30f), new Vector2(-0.32f, -0.24f), new Vector2(0.28f, -0.33f), new Vector2(0.92f, -0.26f) },
                0.035f, 0.055f, 0.035f, m.OlaS, semilla: 37);
        }

        // ---- 3A. Dibujo rehecho Clave Café · Uso 1 (quien lo cultivó): mano abierta y ramas de cafeto ----

        static void DibujarRehechoCafeCultivaMano(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material hoja = MaterialM2("rehecho_hoja") ?? m.OlaS;
            Material tierra = MaterialM2("rehecho_tierra") ?? m.PezS;
            CrearTablaPintadaM2("M2_Tabla_CafeCultivaA", raiz, centroTabla, 2.74f, 0.98f, -1.2f, m.TablaS, semilla: 41);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Mano abierta de 5 dedos dibujada a pincel en tierra roja en el centro.
            Vector2[] palma =
            {
                new(-0.15f, -0.24f), new(0.14f, -0.24f), new(0.20f, -0.04f),
                new(0.16f, 0.10f), new(-0.14f, 0.10f), new(-0.19f, -0.04f),
            };
            CrearSiluetaPintadaM2("M2_Cafe_Palma", raiz, plano, palma, tierra, 0.026f);
            Vector2[][] dedos =
            {
                new[] { new Vector2(-0.16f, -0.06f), new Vector2(-0.28f, 0.02f), new Vector2(-0.36f, 0.12f) },
                new[] { new Vector2(-0.11f, 0.07f), new Vector2(-0.15f, 0.22f), new Vector2(-0.18f, 0.34f) },
                new[] { new Vector2(-0.01f, 0.09f), new Vector2(-0.01f, 0.26f), new Vector2(0.00f, 0.39f) },
                new[] { new Vector2(0.09f, 0.08f), new Vector2(0.13f, 0.23f), new Vector2(0.16f, 0.34f) },
                new[] { new Vector2(0.16f, 0.02f), new Vector2(0.24f, 0.14f), new Vector2(0.29f, 0.24f) },
            };
            for (int i = 0; i < dedos.Length; i++)
                CrearTrazoPincelM2($"M2_Cafe_Dedo_{i}", raiz, plano, dedos[i], 0.062f, 0.056f, 0.036f, tierra, semilla: 43 + i);

            // Dos ramas arqueadas de hojas de cafeto flanqueando la mano (verdes vivos).
            CrearTrazoPincelM2("M2_Cafe_TalloIzq", raiz, plano,
                new[] { new Vector2(-1.12f, -0.26f), new Vector2(-0.82f, -0.04f), new Vector2(-0.56f, 0.26f) },
                0.045f, 0.038f, 0.022f, hoja, semilla: 53);
            CrearTrazoPincelM2("M2_Cafe_HojaIzqA", raiz, plano,
                new[] { new Vector2(-0.96f, -0.10f), new Vector2(-0.86f, 0.14f), new Vector2(-0.72f, 0.28f) },
                0.03f, 0.14f, 0.02f, m.AcentoS, semilla: 55);
            CrearTrazoPincelM2("M2_Cafe_HojaIzqB", raiz, plano,
                new[] { new Vector2(-0.78f, -0.06f), new Vector2(-0.56f, -0.14f), new Vector2(-0.42f, -0.24f) },
                0.03f, 0.13f, 0.02f, hoja, semilla: 57);

            CrearTrazoPincelM2("M2_Cafe_TalloDer", raiz, plano,
                new[] { new Vector2(1.12f, -0.26f), new Vector2(0.82f, -0.04f), new Vector2(0.56f, 0.26f) },
                0.045f, 0.038f, 0.022f, hoja, semilla: 59);
            CrearTrazoPincelM2("M2_Cafe_HojaDerA", raiz, plano,
                new[] { new Vector2(0.96f, -0.10f), new Vector2(0.86f, 0.14f), new Vector2(0.72f, 0.28f) },
                0.03f, 0.14f, 0.02f, m.AcentoS, semilla: 61);
            CrearTrazoPincelM2("M2_Cafe_HojaDerB", raiz, plano,
                new[] { new Vector2(0.78f, -0.06f), new Vector2(0.56f, -0.14f), new Vector2(0.42f, -0.24f) },
                0.03f, 0.13f, 0.02f, hoja, semilla: 63);
        }

        // ---- 3B. Dibujo rehecho Clave Café · Uso 1 forma alternativa: rama y sendero de granos ----

        static void DibujarRehechoCafeCultivaRastro(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material hoja = MaterialM2("rehecho_hoja") ?? m.OlaS;
            Material tierra = MaterialM2("rehecho_tierra") ?? m.PezS;
            CrearTablaPintadaM2("M2_Tabla_CafeCultivaB", raiz, centroTabla, 2.74f, 0.98f, 1.1f, m.TablaS, semilla: 67);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Línea de ladera sinuosa de extremo a extremo.
            CrearTrazoPincelM2("M2_Cafe_Ladera", raiz, plano,
                new[] { new Vector2(-1.14f, -0.24f), new Vector2(-0.42f, -0.02f), new Vector2(0.38f, 0.08f), new Vector2(1.12f, -0.12f) },
                0.05f, 0.085f, 0.045f, hoja, semilla: 71);

            // Cuatro granos de café con hendidura pintada siguiendo el arco.
            Vector2[] centrosGrano = { new(-0.76f, 0.06f), new(-0.24f, 0.18f), new(0.28f, 0.22f), new(0.78f, 0.08f) };
            for (int i = 0; i < centrosGrano.Length; i++)
            {
                Vector2 cg = centrosGrano[i];
                CrearTrazoPincelM2($"M2_Cafe_Grano_{i}", raiz, plano,
                    new[] { cg + new Vector2(-0.13f, -0.08f), cg + new Vector2(0f, 0.02f), cg + new Vector2(0.13f, 0.09f) },
                    0.04f, 0.16f, 0.04f, tierra, semilla: 73 + i);
                CrearTrazoPincelM2($"M2_Cafe_HojaR_{i}", raiz, plano,
                    new[] { cg + new Vector2(-0.04f, -0.14f), cg + new Vector2(0.14f, -0.22f), cg + new Vector2(0.28f, -0.16f) },
                    0.02f, 0.09f, 0.02f, m.AcentoS, semilla: 81 + i);
            }
        }

        // ---- 3C. Dibujo rehecho Clave Café · Uso 2 (quien lo carga en el puerto): gancho de grúa, cabo y saco atado ----

        static void DibujarRehechoCafeCarga(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material tinta = MaterialM2("rehecho_tinta") ?? m.CuerdaS;
            CrearTablaPintadaM2("M2_Tabla_CafeCarga", raiz, centroTabla, 2.74f, 0.98f, 1.5f, m.TablaS, semilla: 89);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Silueta pintada de un saco atado a la izquierda (en óxido/acento) con cuello fruncido.
            Vector2[] saco =
            {
                new(-0.92f, -0.32f), new(-0.34f, -0.32f), new(-0.28f, -0.08f), new(-0.38f, 0.14f),
                new(-0.52f, 0.24f), new(-0.46f, 0.34f), new(-0.78f, 0.34f), new(-0.72f, 0.24f),
                new(-0.88f, 0.12f), new(-0.98f, -0.10f),
            };
            CrearSiluetaPintadaM2("M2_Carga_SacoSilueta", raiz, plano, saco, m.AcentoS, 0.026f);
            // Atadura cruzada del saco en añil.
            CrearTrazoPincelM2("M2_Carga_CuerdaSaco", raiz, plano + new Vector3(0f, 0f, 0.012f),
                new[] { new Vector2(-0.78f, 0.22f), new Vector2(-0.62f, 0.20f), new Vector2(-0.46f, 0.23f) },
                0.045f, 0.055f, 0.045f, m.OlaS, semilla: 91);

            // Cabo tenso diagonal + gancho de grúa forjado a la derecha (en añil y tinta).
            CrearTrazoPincelM2("M2_Carga_CaboGrua", raiz, plano,
                new[] { new Vector2(-0.48f, 0.24f), new Vector2(0.06f, 0.30f), new Vector2(0.56f, 0.32f), new Vector2(0.62f, 0.06f) },
                0.042f, 0.052f, 0.048f, m.OlaS, semilla: 97);
            CrearTrazoPincelM2("M2_Carga_Gancho", raiz, plano + new Vector3(0f, 0f, 0.010f),
                new[]
                {
                    new Vector2(0.62f, 0.10f), new Vector2(0.62f, -0.16f), new Vector2(0.76f, -0.30f),
                    new Vector2(0.96f, -0.24f), new Vector2(0.98f, -0.06f), new Vector2(0.86f, 0.02f),
                },
                0.055f, 0.075f, 0.038f, tinta, semilla: 101);

            // Olas portuarias rápidas bajo el gancho.
            CrearTrazoPincelM2("M2_Carga_OlaMuelle", raiz, plano,
                new[] { new Vector2(-0.18f, -0.26f), new Vector2(0.14f, -0.16f), new Vector2(0.42f, -0.28f), new Vector2(0.68f, -0.20f) },
                0.035f, 0.055f, 0.032f, m.OlaS, semilla: 103);
        }

        // ---- 4. Dibujo rehecho de Relectura Hielo: picos de escarcha y espirales de vapor frío ----

        static void DibujarRehechoHielo(Transform raiz, Vector3 centroTabla, MaterialesBase m)
        {
            Material tinta = MaterialM2("rehecho_tinta") ?? m.CuerdaS;
            CrearTablaPintadaM2("M2_Tabla_Hielo", raiz, centroTabla, 2.42f, 0.90f, 1.2f, m.TablaS, semilla: 107);

            Vector3 plano = centroTabla + new Vector3(0f, 0f, 0.048f);

            // Tres agujas / bloques partidos de hielo pintados en trazo anguloso.
            Vector2[] picoIzq = { new(-0.88f, -0.16f), new(-0.62f, 0.28f), new(-0.32f, -0.14f) };
            Vector2[] picoCen = { new(-0.34f, -0.18f), new(0.02f, 0.36f), new(0.36f, -0.16f) };
            Vector2[] picoDer = { new(0.32f, -0.14f), new(0.66f, 0.24f), new(0.92f, -0.16f) };
            CrearSiluetaPintadaM2("M2_Hielo_PicoIzq", raiz, plano, picoIzq, m.OlaS, 0.026f);
            CrearSiluetaPintadaM2("M2_Hielo_PicoCen", raiz, plano + new Vector3(0f, 0f, 0.012f), picoCen, m.AcentoS, 0.028f);
            CrearSiluetaPintadaM2("M2_Hielo_PicoDer", raiz, plano, picoDer, m.OlaS, 0.026f);

            // Dos espirales / corrientes de aire frío y salmuera bajo los picos.
            CrearTrazoPincelM2("M2_Hielo_FrioA", raiz, plano + new Vector3(0f, 0f, 0.016f),
                new[] { new Vector2(-0.92f, -0.26f), new Vector2(-0.36f, -0.18f), new Vector2(0.18f, -0.32f), new Vector2(0.88f, -0.22f) },
                0.036f, 0.058f, 0.032f, tinta, semilla: 109);
            CrearTrazoPincelM2("M2_Hielo_Estrella", raiz, plano + new Vector3(0f, 0f, 0.018f),
                new[] { new Vector2(-0.14f, 0.06f), new Vector2(0.02f, 0.14f), new Vector2(0.18f, 0.04f) },
                0.028f, 0.042f, 0.026f, tinta, semilla: 113);
        }

        // ---- Utilidades geométricas de mallas 2D extruidas ----

        static List<Vector2> MuestrearCurvaSuave(Vector2[] pts, int pasosPorTramo)
        {
            var salida = new List<Vector2>();
            if (pts == null || pts.Length < 2) return salida;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)];
                Vector2 p1 = pts[i];
                Vector2 p2 = pts[i + 1];
                Vector2 p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                int pasos = i == pts.Length - 2 ? pasosPorTramo + 1 : pasosPorTramo;
                for (int k = 0; k < pasos; k++)
                {
                    float t = (float)k / pasosPorTramo;
                    salida.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            return salida;
        }

        static List<Vector2> MuestrearCurvaCerrada(Vector2[] pts, int pasosPorTramo)
        {
            var salida = new List<Vector2>();
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[(i - 1 + n) % n];
                Vector2 p1 = pts[i];
                Vector2 p2 = pts[(i + 1) % n];
                Vector2 p3 = pts[(i + 2) % n];
                for (int k = 0; k < pasosPorTramo; k++)
                    salida.Add(CatmullRom(p0, p1, p2, p3, (float)k / pasosPorTramo));
            }
            return salida;
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static Mesh ConstruirPoligonoExtrudido(List<Vector2> contorno, float fondo)
        {
            int n = contorno.Count;
            // Garantiza orientación antihoraria en el plano XY (cara frontal hacia +Z).
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = contorno[i], b = contorno[(i + 1) % n];
                area += (a.x * b.y - b.x * a.y);
            }
            if (area < 0f) contorno.Reverse();

            float zFront = fondo * 0.5f;
            float zBack = -fondo * 0.5f;

            // Triangulación por recorte de orejas (ear-clipping) para cualquier silueta cóncava.
            List<int> tris2D = TriangularPoligono(contorno);

            var verts = new List<Vector3>(n * 6);
            var tris = new List<int>(tris2D.Count * 2 + n * 6);

            // Cara frontal (+Z): en el sistema izquierdo de Unity, contorno antihorario en XY da Cross(b-a, c-a) = +Z.
            int baseF = verts.Count;
            for (int i = 0; i < n; i++) verts.Add(new Vector3(contorno[i].x, contorno[i].y, zFront));
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(baseF + tris2D[i]);
                tris.Add(baseF + tris2D[i + 1]);
                tris.Add(baseF + tris2D[i + 2]);
            }

            // Cara trasera (-Z): orden inverso para normal -Z.
            int baseB = verts.Count;
            for (int i = 0; i < n; i++) verts.Add(new Vector3(contorno[i].x, contorno[i].y, zBack));
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(baseB + tris2D[i]);
                tris.Add(baseB + tris2D[i + 2]);
                tris.Add(baseB + tris2D[i + 1]);
            }

            // Cantos laterales hacia fuera con vértices duplicados por arista para bisel limpio en la pasada de tinta.
            for (int i = 0; i < n; i++)
            {
                Vector2 a = contorno[i];
                Vector2 b = contorno[(i + 1) % n];
                int idx = verts.Count;
                verts.Add(new Vector3(a.x, a.y, zFront));
                verts.Add(new Vector3(b.x, b.y, zFront));
                verts.Add(new Vector3(b.x, b.y, zBack));
                verts.Add(new Vector3(a.x, a.y, zBack));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        static List<int> TriangularPoligono(List<Vector2> pts)
        {
            var indices = new List<int>(pts.Count);
            for (int i = 0; i < pts.Count; i++) indices.Add(i);
            var res = new List<int>(Mathf.Max(0, (pts.Count - 2) * 3));

            int guarda = pts.Count * pts.Count;
            while (indices.Count > 3 && guarda-- > 0)
            {
                bool corto = false;
                int m = indices.Count;
                for (int i = 0; i < m; i++)
                {
                    int ia = indices[(i - 1 + m) % m];
                    int ib = indices[i];
                    int ic = indices[(i + 1) % m];
                    Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                    if (Cruz2D(a, b, c) <= 1e-6f) continue;

                    bool contiene = false;
                    for (int j = 0; j < m; j++)
                    {
                        int ij = indices[j];
                        if (ij == ia || ij == ib || ij == ic) continue;
                        if (PuntoEnTriangulo(pts[ij], a, b, c)) { contiene = true; break; }
                    }
                    if (contiene) continue;

                    res.Add(ia); res.Add(ib); res.Add(ic);
                    indices.RemoveAt(i);
                    corto = true;
                    break;
                }
                if (!corto) break;
            }
            if (indices.Count == 3)
            {
                res.Add(indices[0]); res.Add(indices[1]); res.Add(indices[2]);
            }
            return res;
        }

        static float Cruz2D(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool PuntoEnTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = Cruz2D(a, b, p);
            float c2 = Cruz2D(b, c, p);
            float c3 = Cruz2D(c, a, p);
            return c1 >= -1e-6f && c2 >= -1e-6f && c3 >= -1e-6f;
        }
    }
}
