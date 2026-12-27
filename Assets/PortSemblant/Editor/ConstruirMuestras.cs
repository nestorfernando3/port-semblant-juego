using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Construye la escena de prueba MuestrasTecnicas.unity, genera las láminas Capturas/tecnica-*.png
    /// con las cinco paletas clave y el patio de fusión (>8 zonas secas), verifica la regresión de acuarela
    /// y mide el coste de cada técnica a 2560x1440.
    /// </summary>
    public static class ConstruirMuestras
    {
        public const string RutaEscena = ConstruirEscenas.Carpeta + "MuestrasTecnicas.unity";
        const string CarpetaMateriales = "Assets/PortSemblant/Materiales/Muestras/";

        // Cinco signos clave con sus dos paletas.
        static readonly Color[] Paleta1A = { new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f) }; // ocre, coral, turquesa
        static readonly Color[] Paleta1B = { new(0.12f, 0.31f, 0.70f), new(0.20f, 0.62f, 0.52f), new(0.94f, 0.50f, 0.14f), new(0.50f, 0.68f, 0.80f) }; // azul, verde, naranja
        static readonly Color[] Paleta2A = { new(0.68f, 0.26f, 0.18f), new(0.24f, 0.46f, 0.25f), new(0.44f, 0.62f, 0.24f), new(0.80f, 0.66f, 0.52f) }; // verdes y tierra roja
        static readonly Color[] Paleta2B = { new(0.16f, 0.24f, 0.52f), new(0.68f, 0.31f, 0.16f), new(0.86f, 0.81f, 0.70f), new(0.48f, 0.54f, 0.64f) }; // añil, óxido, hueso
        static readonly Color[] Paleta3A = { new(0.74f, 0.14f, 0.24f), new(0.11f, 0.38f, 0.29f), new(0.94f, 0.89f, 0.76f), new(0.86f, 0.76f, 0.68f) }; // carmín, verde hondo, crema
        static readonly Color[] Paleta3B = { new(0.40f, 0.21f, 0.58f), new(0.92f, 0.76f, 0.20f), new(0.36f, 0.48f, 0.60f), new(0.68f, 0.70f, 0.78f) }; // violeta, amarillo, gris azul
        static readonly Color[] Paleta4A = { new(0.48f, 0.12f, 0.18f), new(0.76f, 0.59f, 0.22f), new(0.13f, 0.20f, 0.38f), new(0.74f, 0.68f, 0.56f) }; // granate, oro viejo, azul noche
        static readonly Color[] Paleta4B = { new(0.90f, 0.41f, 0.14f), new(0.76f, 0.16f, 0.48f), new(0.18f, 0.68f, 0.60f), new(0.88f, 0.74f, 0.62f) }; // naranja, magenta, verde agua
        static readonly Color[] Paleta5A = { new(0.84f, 0.55f, 0.18f), new(0.12f, 0.34f, 0.42f), new(0.72f, 0.44f, 0.47f), new(0.68f, 0.56f, 0.42f) }; // ámbar, azul petróleo, rosa sucio
        static readonly Color[] Paleta5B = { new(0.78f, 0.16f, 0.16f), new(0.10f, 0.60f, 0.62f), new(0.95f, 0.91f, 0.82f), new(0.74f, 0.44f, 0.36f) }; // rojo, turquesa, blanco cálido

        static Material muro, suelo, oscuro, hierro, principal, secundario, acento, soporte, toldo, impresoM, impresoA;

        [MenuItem("Port-Semblant/Muestras/1. Construir escena de muestras")]
        public static void Ejecutar()
        {
            ConstruirGrisalla.ReconstruirOleo();
            Directory.CreateDirectory(CarpetaMateriales);
            CargarMateriales();

            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = new GameObject("Luz de muestra").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.5f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(22f, 52f, 0f);
            ConfigurarAmbiente();

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.farClipPlane = 420f;
            cam.clearFlags = CameraClearFlags.Skybox;

            var grisalla = new GameObject("Grisalla").AddComponent<Grisalla>();
            grisalla.Variantes = CargarEstilos();

            Transform raiz = new GameObject("Muestras").transform;
            ConstruirMuestra1Acuarela(raiz, new Vector3(0f, 0f, 0f));
            ConstruirMuestra2TintaCorrida(raiz, new Vector3(80f, 0f, 0f));
            ConstruirMuestra3Acrilico(raiz, new Vector3(160f, 0f, 0f));
            ConstruirMuestra4AcrilicoDenso(raiz, new Vector3(240f, 0f, 0f));
            ConstruirMuestra5Oleo(raiz, new Vector3(320f, 0f, 0f));
            ConstruirPatioFusion(raiz, new Vector3(0f, 0f, 95f));

            if (!EditorSceneManager.SaveScene(escena, RutaEscena))
                throw new IOException("No se pudo guardar " + RutaEscena);
            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Escena de muestras reconstruida en " + RutaEscena);
        }

        [MenuItem("Port-Semblant/Muestras/2. Construir, capturar láminas y regresión")]
        public static void EjecutarYCapturar()
        {
            Ejecutar();
            CapturarRegresionDespues();
            CapturarLaminas();
        }

        public static void CapturarRegresionAntes() => CapturarRegresion("regresion-acuarela-antes");

        public static void CapturarRegresionDespues() => CapturarRegresion("regresion-acuarela-despues");

        [MenuItem("Port-Semblant/Muestras/3. Capturar láminas de técnicas")]
        public static void CapturarLaminas()
        {
            EditorSceneManager.OpenScene(RutaEscena);
            Directory.CreateDirectory("Capturas");

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            Light sol = Object.FindAnyObjectByType<Light>();
            Camera cam = Camera.main;
            var zonas = Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None)
                .ToDictionary(z => z.name, z => z);

            RetirarTodas(zonas.Values);
            grisalla.Actual = 0;
            cam.Render();

            var capturasBase = new List<(string titulo, Texture2D img)>();

            // Mundo 1: Acuarela (amanecer)
            sol.transform.rotation = Quaternion.Euler(18f, 52f, 0f);
            sol.intensity = 1.5f;
            grisalla.Actual = 0;
            capturasBase.Add(("1. Acuarela", CapturarPar("tecnica-1-acuarela", "tecnica-1b-acuarela",
                zonas["Zona_1A"], zonas["Zona_1B"], null, 4.4f,
                cam, new Vector3(1.8f, 2.5f, -7.8f), new Vector3(-0.3f, 1.8f, 0.8f))));

            // Mundo 2: Acuarela con tinta corrida (media mañana)
            sol.transform.rotation = Quaternion.Euler(28f, 44f, 0f);
            sol.intensity = 1.5f;
            grisalla.Actual = 0;
            capturasBase.Add(("2. Tinta corrida", CapturarPar("tecnica-2-tinta-corrida", "tecnica-2b-tinta-corrida",
                zonas["Zona_2A"], zonas["Zona_2B"], null, 4.8f,
                cam, new Vector3(81.8f, 2.5f, -7.8f), new Vector3(79.7f, 1.9f, 0.8f))));

            // Mundo 3: Acrílico (mediodía)
            sol.transform.rotation = Quaternion.Euler(44f, 34f, 0f);
            sol.intensity = 1.5f;
            grisalla.Actual = 0;
            capturasBase.Add(("3. Acrilico", CapturarPar("tecnica-3-acrilico", "tecnica-3b-acrilico",
                zonas["Zona_3A"], zonas["Zona_3B"], null, 4.6f,
                cam, new Vector3(161.8f, 2.5f, -8.0f), new Vector3(159.7f, 2.0f, 0.8f))));

            // Mundo 4: Acrílico denso (atardecer)
            sol.transform.rotation = Quaternion.Euler(16f, -52f, 0f);
            sol.intensity = 1.5f;
            grisalla.Actual = 0;
            capturasBase.Add(("4. Acrilico denso", CapturarPar("tecnica-4-acrilico-denso", "tecnica-4b-acrilico-denso",
                zonas["Zona_4A"], zonas["Zona_4B"], null, 5.0f,
                cam, new Vector3(241.8f, 2.6f, -8.2f), new Vector3(239.6f, 2.0f, 0.8f))));

            // Mundo 5: Óleo sobre Grisalla_Empaste (noche con luz rasante y mezcla húmeda entre dos zonas)
            sol.transform.rotation = Quaternion.Euler(22f, 60f, 0f);
            sol.intensity = 1.45f;
            grisalla.Actual = 1;
            Texture2D imgOleo = CapturarPar("tecnica-5-oleo", "tecnica-5b-oleo",
                zonas["Zona_5A"], zonas["Zona_5B"], zonas["Zona_5_Vecina"], 5.2f,
                cam, new Vector3(321.6f, 2.6f, -8.0f), new Vector3(319.7f, 2.0f, 0.8f));
            capturasBase.Add(("5. Oleo (Empaste)", imgOleo));

            // Recorte 1:1 a tamaño real (sin reescalar) de fachada, postigo, borde húmedo, bola y suelo.
            GuardarRecorteReal(imgOleo, "Capturas/tecnica-5-detalle.png", 440, 120, 840, 660);

            // Plano a media distancia y secuencia breve con la cámara en movimiento para comprobar ausencia de parpadeo.
            zonas["Zona_5_Vecina"].Fijar(zonas["Zona_5_Vecina"].Total);
            zonas["Zona_5A"].Fijar(5.2f);
            GuardarVista(cam, "tecnica-5-media", new Vector3(324.0f, 3.6f, -13.5f), new Vector3(319.8f, 2.0f, 1.0f));
            CapturarMovimientoOleo(cam);
            zonas["Zona_5A"].Retirar();
            zonas["Zona_5_Vecina"].Retirar();

            // Patio de fusión: 12 zonas secas fundidas + 1 activa a la vez
            grisalla.Actual = 0;
            sol.transform.rotation = Quaternion.Euler(32f, 46f, 0f);
            sol.intensity = 1.5f;
            RetirarTodas(zonas.Values);
            for (int i = 0; i < 12; i++)
            {
                ZonaDeColor zf = zonas[$"Zona_Fusion_{i:00}"];
                zf.Fijar(zf.Total);
            }
            ZonaDeColor zActiva = zonas["Zona_Fusion_Activa"];
            zActiva.Fijar(3.2f);
            Debug.Log($"[Muestras] Patio de fusión: Activas={ZonaDeColor.Activas}, Fundidas={ZonaDeColor.Fundidas}, FundidasEnGpu={ZonaDeColor.FundidasEnGpu}");
            Texture2D imgFusion = GuardarVista(cam, "tecnica-fusion", new Vector3(0f, 13.5f, 70.5f), new Vector3(0f, 1.0f, 94.5f), conservar: true);
            capturasBase.Add(("6. Fusion 12+1", imgFusion));
            RetirarTodas(zonas.Values);

            // Lámina comparativa en escala de grises de las cinco técnicas
            ConstruirLaminaGrises(capturasBase, "Capturas/tecnica-grises.png");
            foreach (var par in capturasBase) Object.DestroyImmediate(par.img);
        }

        [MenuItem("Port-Semblant/Muestras/4. Medir coste de técnicas a 1440p")]
        public static void MedirTecnicas()
        {
            EditorSceneManager.OpenScene(RutaEscena);
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            Light sol = Object.FindAnyObjectByType<Light>();
            Camera cam = Camera.main;
            var zonas = Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None)
                .ToDictionary(z => z.name, z => z);

            RetirarTodas(zonas.Values);
            var destino = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;

            // Medición controlada sobre exactamente la misma geometría y cámara (Muestra 3, pared amplia y suelo),
            // alternando solo la técnica de ZonaDeColor para aislar el coste real del shader.
            sol.transform.rotation = Quaternion.Euler(28f, 46f, 0f);
            cam.transform.position = new Vector3(161.8f, 2.5f, -8.0f);
            cam.transform.LookAt(new Vector3(159.7f, 2.0f, 0.8f));
            ZonaDeColor zControl = zonas["Zona_3A"];
            TecnicaDeColor original = zControl.Tecnica;

            grisalla.Actual = 0;
            zControl.Tecnica = TecnicaDeColor.Acuarela;
            zControl.Fijar(4.6f);
            double msAcuarela = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Acuarela (base, Aguada): {msAcuarela:0.00} ms");

            zControl.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
            double msTinta = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] AcuarelaConTintaCorrida (Aguada): {msTinta:0.00} ms (delta {msTinta - msAcuarela:+0.00;-0.00} ms)");

            zControl.Tecnica = TecnicaDeColor.Acrilico;
            double msAcrilico = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Acrilico (Aguada): {msAcrilico:0.00} ms (delta {msAcrilico - msAcuarela:+0.00;-0.00} ms)");

            zControl.Tecnica = TecnicaDeColor.AcrilicoDenso;
            double msDenso = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] AcrilicoDenso (Aguada): {msDenso:0.00} ms (delta {msDenso - msAcuarela:+0.00;-0.00} ms)");

            zControl.Tecnica = TecnicaDeColor.Oleo;
            double msOleoAguada = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Oleo (Aguada): {msOleoAguada:0.00} ms (delta {msOleoAguada - msAcuarela:+0.00;-0.00} ms)");

            grisalla.Actual = 1;
            zControl.Tecnica = TecnicaDeColor.Acuarela;
            double msAcuarelaEmpaste = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Acuarela (Empaste, control grisalla): {msAcuarelaEmpaste:0.00} ms (delta vs Aguada {msAcuarelaEmpaste - msAcuarela:+0.00;-0.00} ms)");

            zControl.Tecnica = TecnicaDeColor.Oleo;
            double msOleoEmpaste = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Oleo (Empaste): {msOleoEmpaste:0.00} ms (delta vs Acuarela Empaste {msOleoEmpaste - msAcuarelaEmpaste:+0.00;-0.00} ms, vs Aguada {msOleoEmpaste - msAcuarela:+0.00;-0.00} ms)");

            zControl.Tecnica = original;
            zControl.Retirar();

            // Medición de patio de fusión: 8 zonas activas frente a 12 zonas secas fundidas + 1 activa.
            grisalla.Actual = 0;
            cam.transform.position = new Vector3(0f, 13.5f, 70.5f);
            cam.transform.LookAt(new Vector3(0f, 1.0f, 94.5f));
            ZonaDeColor zActiva = zonas["Zona_Fusion_Activa"];
            TecnicaDeColor tecActivaOrig = zActiva.Tecnica;
            var originales = new TecnicaDeColor[12];
            for (int i = 0; i < 12; i++) originales[i] = zonas[$"Zona_Fusion_{i:00}"].Tecnica;

            for (int i = 0; i < 8; i++)
            {
                ZonaDeColor zf = zonas[$"Zona_Fusion_{i:00}"];
                zf.Tecnica = TecnicaDeColor.Acuarela;
                zf.Fijar(4.5f);
            }
            double msPatio8Activas = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Patio 8 zonas activas (Acuarela): {msPatio8Activas:0.00} ms");

            zActiva.Tecnica = TecnicaDeColor.Acuarela;
            zActiva.Fijar(3.2f);
            for (int i = 0; i < 12; i++)
            {
                ZonaDeColor zf = zonas[$"Zona_Fusion_{i:00}"];
                zf.Tecnica = TecnicaDeColor.Acuarela;
                zf.Fijar(zf.Total);
            }
            double msPatio12Acuarela = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Patio 12 secas fundidas + 1 activa (Acuarela): {msPatio12Acuarela:0.00} ms (delta vs 8 activas {msPatio12Acuarela - msPatio8Activas:+0.00;-0.00} ms)");

            for (int i = 0; i < 12; i++)
            {
                ZonaDeColor zf = zonas[$"Zona_Fusion_{i:00}"];
                zf.Tecnica = originales[i];
                zf.Fijar(zf.Total);
            }
            zActiva.Tecnica = tecActivaOrig;
            zActiva.Fijar(3.2f);
            double msPatioFusion = Mediana(cam, destino);
            Debug.Log($"[MedidaTecnica] Patio 12 secas fundidas + 1 activa (5 tecnicas mezcladas): {msPatioFusion:0.00} ms (delta vs 8 activas {msPatioFusion - msPatio8Activas:+0.00;-0.00} ms)");

            RetirarTodas(zonas.Values);
            cam.targetTexture = null;
            destino.Release();
            Object.DestroyImmediate(destino);
        }

        static Texture2D CapturarPar(string nombreA, string nombreB, ZonaDeColor za, ZonaDeColor zb, ZonaDeColor vecina,
                                     float tiempoAvance, Camera cam, Vector3 posCam, Vector3 mira)
        {
            if (vecina) vecina.Fijar(vecina.Total);
            za.Fijar(tiempoAvance);
            Texture2D imgA = GuardarVista(cam, nombreA, posCam, mira, conservar: true);
            za.Retirar();

            zb.Fijar(tiempoAvance);
            GuardarVista(cam, nombreB, posCam, mira);
            zb.Retirar();
            if (vecina) vecina.Retirar();
            return imgA;
        }

        static void ConstruirLaminaGrises(List<(string titulo, Texture2D img)> capturas, string ruta)
        {
            const int tw = 800, th = 450;
            const int cols = 3, filas = 2;
            var lienzo = new Texture2D(tw * cols, th * filas, TextureFormat.RGB24, false);
            var fondo = Enumerable.Repeat(new Color(0.14f, 0.14f, 0.14f), tw * cols * th * filas).ToArray();
            lienzo.SetPixels(fondo);

            for (int idx = 0; idx < capturas.Count; idx++)
            {
                Texture2D src = capturas[idx].img;
                int col = idx % cols;
                int fila = (filas - 1) - (idx / cols);
                int ox = col * tw, oy = fila * th;
                Color[] pix = src.GetPixels();
                int sw = src.width, sh = src.height;
                var bloque = new Color[tw * th];
                for (int y = 0; y < th; y++)
                {
                    int sy = y * sh / th;
                    for (int x = 0; x < tw; x++)
                    {
                        int sx = x * sw / tw;
                        Color c = pix[sy * sw + sx];
                        float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                        bloque[y * tw + x] = new Color(l, l, l, 1f);
                    }
                }
                lienzo.SetPixels(ox, oy, tw, th, bloque);
            }
            lienzo.Apply();
            File.WriteAllBytes(ruta, lienzo.EncodeToPNG());
            Object.DestroyImmediate(lienzo);
        }

        // ---- Dioramas de las cinco técnicas y patio de fusión ----

        static void ConstruirMuestra1Acuarela(Transform padre, Vector3 o)
        {
            Transform g = Isla("Muestra_1_Acuarela", padre, o);
            Caja("Pared fondo", g, 0f, 2.8f, 3.4f, 14f, 5.6f, 0.5f, muro);
            Caja("Mostrador", g, -0.8f, 0.55f, 0.7f, 4.6f, 1.1f, 1.1f, secundario);
            Caja("Poste izq", g, -3.0f, 1.7f, 1.1f, 0.16f, 3.4f, 0.16f, hierro);
            Caja("Poste der", g, 1.4f, 1.7f, 1.1f, 0.16f, 3.4f, 0.16f, hierro);
            Transform t = Caja("Toldo", g, -0.8f, 3.3f, 0.6f, 5.0f, 0.1f, 2.4f, toldo);
            t.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Caja("Tabla letrero", g, -0.8f, 2.55f, 1.45f, 3.6f, 0.95f, 0.08f, soporte);
            for (int i = 0; i < 4; i++)
                Pieza(PrimitiveType.Capsule, "Pescado", g, new Vector3(-2.0f + i * 0.8f, 2.48f, 1.38f), new Vector3(0.18f, 0.34f, 0.08f), acento);
            Habitante(g, new Vector3(-2.8f, 0f, -0.6f), acento);
            CartelImpreso(g, new Vector3(3.4f, 1.85f, 1.8f));

            CrearZona(g, "Zona_1A", new Vector3(-2.2f, 1.3f, -0.2f), 5.6f, TecnicaDeColor.Acuarela, Paleta1A);
            CrearZona(g, "Zona_1B", new Vector3(-2.2f, 1.3f, -0.2f), 5.6f, TecnicaDeColor.Acuarela, Paleta1B);
        }

        static void ConstruirMuestra2TintaCorrida(Transform padre, Vector3 o)
        {
            Transform g = Isla("Muestra_2_TintaCorrida", padre, o);
            Caja("Muro almacén", g, 0f, 3.1f, 3.2f, 14f, 6.2f, 0.6f, muro);
            Caja("Portón", g, -1.6f, 2.1f, 2.86f, 3.8f, 4.2f, 0.14f, oscuro);
            Caja("Viga alta", g, 0f, 4.3f, 2.75f, 12f, 0.22f, 0.24f, hierro);
            Caja("Columna izq", g, -3.8f, 2.2f, 1.2f, 0.26f, 4.4f, 0.26f, hierro);
            Caja("Columna der", g, 1.4f, 2.2f, 1.2f, 0.26f, 4.4f, 0.26f, hierro);
            // Cajas de carga y sacos de café con báscula.
            Caja("Caja 1", g, -2.5f, 0.55f, 0.8f, 1.2f, 1.1f, 1.1f, principal);
            Caja("Caja 2", g, -2.4f, 1.5f, 0.85f, 0.95f, 0.8f, 0.95f, secundario);
            Pieza(PrimitiveType.Capsule, "Saco café A", g, new Vector3(-0.7f, 0.65f, 0.5f), new Vector3(0.85f, 0.65f, 0.65f), principal);
            Pieza(PrimitiveType.Capsule, "Saco café B", g, new Vector3(0.2f, 0.55f, 0.7f), new Vector3(0.75f, 0.55f, 0.62f), soporte);
            Caja("Báscula base", g, -0.3f, 0.2f, -0.45f, 1.1f, 0.4f, 0.9f, hierro);
            Caja("Báscula vara", g, -0.8f, 0.95f, -0.45f, 0.12f, 1.5f, 0.12f, hierro);
            Habitante(g, new Vector3(-3.3f, 0f, -0.8f), acento);
            CartelImpreso(g, new Vector3(3.3f, 1.85f, 1.9f));

            CrearZona(g, "Zona_2A", new Vector3(-1.8f, 1.5f, -0.2f), 5.6f, TecnicaDeColor.AcuarelaConTintaCorrida, Paleta2A);
            CrearZona(g, "Zona_2B", new Vector3(-1.8f, 1.5f, -0.2f), 5.6f, TecnicaDeColor.AcuarelaConTintaCorrida, Paleta2B);
        }

        static void ConstruirMuestra3Acrilico(Transform padre, Vector3 o)
        {
            Transform g = Isla("Muestra_3_Acrilico", padre, o);
            // Galería del Pasaje: muros amplios y planos para leer con nitidez el pincel plano y la segunda mano.
            Caja("Muro pasaje", g, 0f, 3.2f, 3.2f, 15f, 6.4f, 0.5f, muro);
            Caja("Pilastra izq", g, -3.6f, 2.8f, 2.75f, 0.55f, 5.6f, 0.55f, soporte);
            Caja("Pilastra cen", g, 1.3f, 2.8f, 2.75f, 0.55f, 5.6f, 0.55f, soporte);
            Caja("Cornisa", g, -1.15f, 4.7f, 2.65f, 6.4f, 0.36f, 0.6f, oscuro);
            // Telón pintado y mostrador de postales.
            Caja("Telón", g, -1.15f, 2.25f, 2.35f, 3.9f, 3.2f, 0.12f, principal);
            Caja("Mostrador pasaje", g, -1.1f, 0.55f, 0.25f, 3.6f, 1.1f, 0.9f, secundario);
            Transform toldoP = Caja("Toldo pasaje", g, -1.1f, 3.95f, 1.2f, 4.4f, 0.08f, 2.1f, toldo);
            toldoP.localRotation = Quaternion.Euler(16f, 0f, 0f);
            Habitante(g, new Vector3(-3.1f, 0f, -0.5f), acento);
            CartelImpreso(g, new Vector3(3.4f, 1.9f, 1.9f));

            CrearZona(g, "Zona_3A", new Vector3(-2.0f, 1.4f, -0.2f), 5.6f, TecnicaDeColor.Acrilico, Paleta3A);
            CrearZona(g, "Zona_3B", new Vector3(-2.0f, 1.4f, -0.2f), 5.6f, TecnicaDeColor.Acrilico, Paleta3B);
        }

        static void ConstruirMuestra4AcrilicoDenso(Transform padre, Vector3 o)
        {
            Transform g = Isla("Muestra_4_AcrilicoDenso", padre, o);
            // Ciudad Alta: fachada de biblioteca de hierro y plaza con placa disputada.
            Caja("Fachada biblioteca", g, 0f, 3.4f, 3.2f, 15f, 6.8f, 0.6f, muro);
            Caja("Zócalo", g, 0f, 0.45f, 2.5f, 13f, 0.9f, 1.2f, oscuro);
            Caja("Grada", g, -1.2f, 0.18f, 1.3f, 6.5f, 0.36f, 1.6f, soporte);
            Caja("Placa ciudad", g, -1.2f, 2.75f, 2.82f, 3.8f, 1.35f, 0.12f, principal);
            Caja("Banco plaza", g, -1.2f, 0.45f, -0.35f, 3.0f, 0.55f, 0.72f, secundario);
            Caja("Respaldo banco", g, -1.2f, 0.95f, -0.02f, 3.0f, 0.55f, 0.12f, secundario);
            Caja("Farola", g, -3.8f, 2.3f, 0.6f, 0.18f, 4.6f, 0.18f, hierro);
            Habitante(g, new Vector3(-3.0f, 0f, -0.8f), acento);
            CartelImpreso(g, new Vector3(3.5f, 1.95f, 1.9f));

            CrearZona(g, "Zona_4A", new Vector3(-2.1f, 1.4f, -0.3f), 5.8f, TecnicaDeColor.AcrilicoDenso, Paleta4A);
            CrearZona(g, "Zona_4B", new Vector3(-2.1f, 1.4f, -0.3f), 5.8f, TecnicaDeColor.AcrilicoDenso, Paleta4B);
        }

        static void ConstruirMuestra5Oleo(Transform padre, Vector3 o)
        {
            Transform g = Isla("Muestra_5_Oleo", padre, o);
            // Barrio Viejo: casa de la postal con volúmenes que recogen luz rasante sobre la pasta de óleo.
            Caja("Casa fachada", g, -0.8f, 2.8f, 3.0f, 9.6f, 5.6f, 1.8f, principal);
            Transform tejado = Caja("Tejado", g, -0.8f, 5.8f, 3.0f, 10.2f, 1.2f, 2.6f, oscuro);
            tejado.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Caja("Muro vecino", g, 5.4f, 2.5f, 3.3f, 4.6f, 5.0f, 1.2f, muro);
            Caja("Ventana izq", g, -2.8f, 2.9f, 2.04f, 1.25f, 1.65f, 0.16f, secundario);
            Caja("Ventana der", g, 0.8f, 2.9f, 2.04f, 1.25f, 1.65f, 0.16f, secundario);
            Caja("Puerta casa", g, -1.0f, 1.2f, 2.04f, 1.35f, 2.4f, 0.16f, oscuro);
            Caja("Balcón", g, -0.8f, 2.0f, 1.65f, 5.2f, 0.16f, 0.9f, hierro);
            Caja("Pilar curvo", g, -4.4f, 1.8f, 0.9f, 0.65f, 3.6f, 0.65f, soporte);
            Pieza(PrimitiveType.Sphere, "Macetero", g, new Vector3(1.1f, 0.55f, 0.65f), new Vector3(0.95f, 0.95f, 0.95f), secundario);
            Habitante(g, new Vector3(-2.6f, 0f, -0.5f), acento);
            CartelImpreso(g, new Vector3(3.4f, 1.85f, 1.8f));

            // Dos zonas de óleo cercanas para lucir la mezcla húmeda en el borde compartido.
            CrearZona(g, "Zona_5A", new Vector3(-2.1f, 1.5f, -0.1f), 5.6f, TecnicaDeColor.Oleo, Paleta5A);
            CrearZona(g, "Zona_5B", new Vector3(-2.1f, 1.5f, -0.1f), 5.6f, TecnicaDeColor.Oleo, Paleta5B);
            CrearZona(g, "Zona_5_Vecina", new Vector3(2.4f, 1.5f, 1.2f), 3.0f, TecnicaDeColor.Oleo, Paleta5B);
        }

        static void ConstruirPatioFusion(Transform padre, Vector3 o)
        {
            Transform g = new GameObject("Patio_Fusion").transform;
            g.SetParent(padre, false);
            g.localPosition = o;
            Caja("Suelo patio", g, 0f, -0.5f, 2f, 44f, 1f, 34f, suelo);
            Caja("Muro norte", g, 0f, 2.2f, 16f, 44f, 4.4f, 0.6f, muro);

            Color[][] paletas = { Paleta1A, Paleta1B, Paleta2A, Paleta2B, Paleta3A, Paleta3B, Paleta4A, Paleta4B, Paleta5A, Paleta5B, Paleta1A, Paleta3A };
            TecnicaDeColor[] tecnicas =
            {
                TecnicaDeColor.Acuarela, TecnicaDeColor.Acuarela,
                TecnicaDeColor.AcuarelaConTintaCorrida, TecnicaDeColor.AcuarelaConTintaCorrida,
                TecnicaDeColor.Acrilico, TecnicaDeColor.Acrilico,
                TecnicaDeColor.AcrilicoDenso, TecnicaDeColor.AcrilicoDenso,
                TecnicaDeColor.Oleo, TecnicaDeColor.Oleo,
                TecnicaDeColor.Acuarela, TecnicaDeColor.Acrilico,
            };

            // 12 puestos en cuadrícula 4x3, todos secos y fundidos a la vez (>8 plazas activas).
            for (int i = 0; i < 12; i++)
            {
                int col = i % 4, fila = i / 4;
                float x = -11.2f + col * 7.5f;
                float z = -5.5f + fila * 7.8f;
                Caja($"Puesto_{i:00}", g, x, 0.9f, z, 2.2f, 1.8f, 1.4f, i % 2 == 0 ? principal : secundario);
                Caja($"Letrero_{i:00}", g, x, 2.2f, z, 2.4f, 0.7f, 0.14f, soporte);
                CrearZona(g, $"Zona_Fusion_{i:00}", new Vector3(x, 1.0f, z), 3.3f, tecnicas[i], paletas[i]);
            }

            // 13.ª zona activa húmeda en primer plano mientras las 12 anteriores están secas y fundidas.
            Caja("Hito activo", g, 0f, 1.0f, -10.5f, 2.8f, 2.0f, 1.0f, acento);
            CrearZona(g, "Zona_Fusion_Activa", new Vector3(0f, 1.0f, -10.5f), 3.8f, TecnicaDeColor.Acrilico, Paleta3B);
            CartelImpreso(g, new Vector3(13.5f, 1.6f, -9.5f));
        }

        // ---- Regresión determinista de la acuarela del mundo 1 ----

        static void CapturarRegresion(string prefijo)
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            Directory.CreateDirectory("Capturas");

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            grisalla.Actual = 0;
            // Congela el redibujado temporal de la tinta para comparar píxel a píxel sin depender de _Time.y.
            Vector4 linea2 = Shader.GetGlobalVector("_PSLinea2");
            Shader.SetGlobalVector("_PSLinea2", new Vector4(0f, linea2.y, linea2.z, linea2.w));

            var figura = Object.FindAnyObjectByType<MovimientoFigura>().gameObject;
            figura.SetActive(false);

            Camera cam = Camera.main;
            cam.Render();

            ZonaDeColor[] zonas = Object.FindObjectsByType<ZonaDeColor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ZonaDeColor z in zonas) z.Retirar();
            ZonaDeColor z1 = System.Array.Find(zonas, z => z.name.EndsWith("quien lo seca"));
            z1.Fijar(3.5f);
            GuardarVista(cam, $"{prefijo}-1-035", new Vector3(-2.6f, 0f, 16.6f) + new Vector3(3.6f, 1.9f, 0.6f), new Vector3(-7.2f, 1.7f, 19.2f));
            z1.Fijar(z1.Total);
            GuardarVista(cam, $"{prefijo}-1-140", new Vector3(-2.6f, 0f, 16.6f) + new Vector3(3.6f, 1.9f, 0.6f), new Vector3(-7.2f, 1.7f, 19.2f));

            z1.Retirar();
            ZonaDeColor z2 = System.Array.Find(zonas, z => z.name.EndsWith("quien lo pesca"));
            z2.Fijar(z2.Total);
            GuardarVista(cam, $"{prefijo}-2-140", new Vector3(-2.6f, 0f, 16.6f) + new Vector3(3.6f, 1.9f, 0.6f), new Vector3(-7.2f, 1.7f, 19.2f));
            GuardarVista(cam, $"{prefijo}-mercado", new Vector3(0f, 0f, 14f) + new Vector3(1.5f, 2.4f, -6f), new Vector3(0f, 1.8f, 14f));

            z2.Retirar();
            figura.SetActive(true);
            Shader.SetGlobalVector("_PSLinea2", linea2);
        }

        // ---- Utilidades ----

        static Transform Isla(string nombre, Transform padre, Vector3 origen)
        {
            Transform g = new GameObject(nombre).transform;
            g.SetParent(padre, false);
            g.localPosition = origen;
            Caja("Suelo", g, 0f, -0.5f, 0f, 22f, 1f, 20f, suelo);
            return g;
        }

        static void Habitante(Transform padre, Vector3 pos, Material m)
        {
            // Silueta neutra teñida por la paleta; sin rostros ni ojos.
            Pieza(PrimitiveType.Capsule, "Habitante", padre, pos + new Vector3(0f, 0.92f, 0f), new Vector3(0.54f, 0.86f, 0.48f), m);
            Pieza(PrimitiveType.Sphere, "Cabeza", padre, pos + new Vector3(0f, 1.94f, 0f), new Vector3(0.42f, 0.46f, 0.42f), m);
        }

        static void CartelImpreso(Transform padre, Vector3 pos)
        {
            Caja("Poste impreso", padre, pos.x, pos.y * 0.5f, pos.z + 0.08f, 0.1f, pos.y, 0.1f, hierro);
            Caja("Cartel impreso", padre, pos.x, pos.y, pos.z, 2.1f, 1.15f, 0.06f, impresoM);
            Caja("Franja impresa", padre, pos.x, pos.y, pos.z - 0.04f, 1.35f, 0.34f, 0.03f, impresoA);
        }

        static ZonaDeColor CrearZona(Transform padre, string nombre, Vector3 localPos, float alcance, TecnicaDeColor tecnica, Color[] paleta)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(null, Array.Empty<Renderer>(), paleta, alcance, tecnica);
            return z;
        }

        static void RetirarTodas(IEnumerable<ZonaDeColor> zonas)
        {
            foreach (ZonaDeColor z in zonas) z.Retirar();
        }

        static void GuardarRecorteReal(Texture2D src, string ruta, int x, int yDesdeArriba, int ancho, int alto)
        {
            int y = Mathf.Clamp(src.height - yDesdeArriba - alto, 0, src.height - alto);
            x = Mathf.Clamp(x, 0, src.width - ancho);
            Color[] pix = src.GetPixels(x, y, ancho, alto);
            var recorte = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            recorte.SetPixels(pix);
            recorte.Apply(false, false);
            File.WriteAllBytes(ruta, recorte.EncodeToPNG());
            Object.DestroyImmediate(recorte);
        }

        static void CapturarMovimientoOleo(Camera cam)
        {
            // Congela el redibujado temporal de la tinta para medir solo estabilidad de la pintura al mover la cámara.
            Vector4 linea2 = Shader.GetGlobalVector("_PSLinea2");
            Shader.SetGlobalVector("_PSLinea2", new Vector4(0f, linea2.y, linea2.z, linea2.w));
            string carpeta = "Capturas/oleo-movimiento";
            Directory.CreateDirectory(carpeta);
            const int pasos = 12;
            for (int i = 0; i < pasos; i++)
            {
                float t = (float)i / (pasos - 1);
                Vector3 pos = Vector3.Lerp(new Vector3(318.2f, 2.4f, -8.4f), new Vector3(323.4f, 3.0f, -10.8f), t);
                Vector3 mira = Vector3.Lerp(new Vector3(319.6f, 2.0f, 0.8f), new Vector3(320.0f, 2.1f, 0.8f), t);
                GuardarVista(cam, $"oleo-movimiento/{i:00}", pos, mira);
            }
            Shader.SetGlobalVector("_PSLinea2", linea2);
        }

        static Texture2D GuardarVista(Camera cam, string nombre, Vector3 origen, Vector3 mira, bool conservar = false)
        {
            cam.transform.position = origen;
            cam.transform.LookAt(mira);
            var destino = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;
            cam.Render();
            RenderTexture.active = destino;
            var imagen = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            imagen.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            imagen.Apply(false, false);
            File.WriteAllBytes($"Capturas/{nombre}.png", imagen.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            destino.Release();
            Object.DestroyImmediate(destino);
            if (!conservar) { Object.DestroyImmediate(imagen); return null; }
            return imagen;
        }

        static double Mediana(Camera cam, RenderTexture destino)
        {
            var tiempos = new double[150];
            var reloj = new Stopwatch();
            for (int i = -30; i < tiempos.Length; i++)
            {
                reloj.Restart();
                cam.Render();
                AsyncGPUReadback.Request(destino, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
                if (i >= 0) tiempos[i] = reloj.Elapsed.TotalMilliseconds;
            }
            return tiempos.OrderBy(t => t).ElementAt(tiempos.Length / 2);
        }

        static void ConfigurarAmbiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
        }

        static EstiloGrisalla[] CargarEstilos() =>
            ConstruirGrisalla.Nombres
                .Select(n => AssetDatabase.LoadAssetAtPath<EstiloGrisalla>($"Assets/PortSemblant/Settings/Grisalla_{n}.asset"))
                .ToArray();

        static void CargarMateriales()
        {
            suelo = Gris("Muestra_Suelo", 0.80f, 3);
            muro = Gris("Muestra_Muro", 0.78f, 3);
            oscuro = Gris("Muestra_Oscuro", 0.36f, 1);
            hierro = Gris("Muestra_Hierro", 0.14f, 3);
            principal = Gris("Muestra_Principal", 0.62f, 0);
            secundario = Gris("Muestra_Secundario", 0.68f, 1);
            acento = Gris("Muestra_Acento", 0.52f, 2);
            soporte = Gris("Muestra_Soporte", 0.88f, 3);
            toldo = Gris("Muestra_Toldo", 0.56f, 0, franjas: new Vector2(7f, 0f));
            impresoM = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Impreso_Carmin.mat");
            impresoA = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Impreso_Mostaza.mat");
        }

        static Material Gris(string nombre, float valor, int pigmento, Vector2 franjas = default)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(Shader.Find("PortSemblant/Grisalla"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = Shader.Find("PortSemblant/Grisalla");
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", franjas);
            m.SetFloat("_SoloConColor", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Caja(string nombre, Transform padre, float x, float y, float z, float w, float h, float d, Material m) =>
            Pieza(PrimitiveType.Cube, nombre, padre, new Vector3(x, y, z), new Vector3(w, h, d), m);

        static Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            return go.transform;
        }
    }
}
