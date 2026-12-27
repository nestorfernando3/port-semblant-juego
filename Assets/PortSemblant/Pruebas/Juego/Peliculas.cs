using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Graba en Capturas/ películas y láminas paso a paso en modo de juego.
    /// Solo se ejecuta cuando se pide explícitamente con -testFilter.
    /// </summary>
    [Explicit]
    public sealed class Peliculas
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(300000)]
        public IEnumerator Recorrido([Values(0, 1)] int variante)
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            Object.FindAnyObjectByType<Grisalla>().Actual = variante;
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 24;

            string carpeta = $"Capturas/pelicula-{variante}";
            Directory.CreateDirectory(carpeta);
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            var destino = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var imagen = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = destino;
            int n = 0;
            for (int i = 0; i < 24 * 20; i++)
            {
                figura.Avanzar(new Vector2(Mathf.Sin(i * 0.025f) * 0.25f, 1f), 1f / 24f);
                yield return null;
                bool graba = i is >= 24 and < 96 or >= 408;
                if (!graba) continue;
                RenderTexture.active = destino;
                imagen.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{carpeta}/{n++:0000}.jpg", imagen.EncodeToJPG(93));
            }
            cam.targetTexture = null;
            Object.Destroy(imagen);
            Object.Destroy(destino);
            Assert.That(n, Is.EqualTo(144));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Color([Values(0, 1)] int persona)
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);

            Object.FindAnyObjectByType<CamaraCompuesta>().enabled = false;
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            yield return null;
            yield return null;
            figura.enabled = false;
            var cuerpo = figura.GetComponent<CharacterController>();
            cuerpo.enabled = false;
            figura.transform.SetPositionAndRotation(new Vector3(-3.4f, 0.05f, 15.9f), Quaternion.Euler(0f, -50f, 0f));
            Time.captureFramerate = 24;

            string carpeta = $"Capturas/color-{persona}";
            Directory.CreateDirectory(carpeta);
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            var destino = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var imagen = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = destino;
            const int total = 24 * 11;
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("seco");
            string idPersona = persona == 0 ? "quien-seca" : "quien-pesca";
            string paleta = persona == 0 ? "seco" : "pesca";

            for (int i = 0; i < total; i++)
            {
                if (i == 18) clave.AplicarRehecho("pescado-tendido", idPersona, paleta, null, inmediato: false);
                float t = Mathf.SmoothStep(0f, 1f, (float)i / total);
                cam.transform.position = Vector3.Lerp(new Vector3(0.9f, 1.8f, 17.0f), new Vector3(1.9f, 2.3f, 18.4f), t);
                cam.transform.LookAt(new Vector3(-7f, 1.6f, 19.6f));
                yield return null;
                RenderTexture.active = destino;
                imagen.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{carpeta}/{i:0000}.jpg", imagen.EncodeToJPG(93));
            }
            cam.targetTexture = null;
            Object.Destroy(imagen);
            Object.Destroy(destino);
        }

        /// <summary>
        /// Captura las láminas Capturas/mundo1-*.png de cada paso real del Mundo 1 y los fotogramas del vídeo corto.
        /// </summary>
        [UnityTest, Timeout(360000)]
        public IEnumerator Mundo1CapturasYVideo()
        {
            string rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-mundo1.json");
            new ProgresoDePartida { RutaPersonalizada = rutaGuardado }.Borrar();

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            ControladorDeGramatica ctrl = gestor.Controlador;

            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 24;

            Directory.CreateDirectory("Capturas");
            string carpetaVideo = "Capturas/mundo1-frames";
            if (Directory.Exists(carpetaVideo)) Directory.Delete(carpetaVideo, true);
            Directory.CreateDirectory(carpetaVideo);

            int fotogramaVideo = 0;

            void GrabarPng(string nombre)
            {
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"Capturas/{nombre}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                Object.Destroy(rt);
            }

            void GrabarFotogramaVideo()
            {
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"{carpetaVideo}/{fotogramaVideo++:0000}.jpg", tex.EncodeToJPG(92));
                Object.Destroy(tex);
                Object.Destroy(rt);
            }

            IEnumerator ColocarYAsentar(Vector3 pos, float giroY, int pasos = 6)
            {
                camComp.CancelarCelebracion();
                var cc = figura.GetComponent<CharacterController>();
                cc.enabled = false;
                figura.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
                cc.enabled = true;
                Physics.SyncTransforms();
                if (hilo) { hilo.Reiniciar(); hilo.Simular(80); }
                if (gestor.HoraDelDia) gestor.HoraDelDia.AplicarParaZ(pos.z);
                camComp.Actualizar(0f, inmediato: true);
                for (int i = 0; i < pasos; i++) yield return null;
            }

            IEnumerator SoltarCaminando()
            {
                for (int i = 0; i < 16 && camComp.EstaEncuadrando; i++)
                {
                    figura.Avanzar(Vector2.up, 1f / 24f);
                    yield return null;
                    if (ctrl.AbsorcionVisible) break;
                }
                figura.Avanzar(Vector2.zero, 1f / 24f);
                yield return null;
            }

            // 01. Prólogo en el muelle: la figura ante la pared iluminada con el cartel de círculo cerrado.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, -51.5f), -18f, 8);
            GrabarPng("mundo1-01-prologo");
            for (int i = 0; i < 36; i++)
            {
                figura.Avanzar(Vector2.up, 1f / 24f);
                yield return null;
                GrabarFotogramaVideo();
            }
            figura.Avanzar(Vector2.zero, 1f / 24f);

            // 01b. Entrada del mercado: cartel de la figura en pose de vendedora (círculo cerrado) y dibujo «la que vende».
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 8.2f), 0f, 6);
            GrabarPng("mundo1-01b-cartel-y-la-que-vende");

            // 02. Umbral de las dos cestas encuadrado (formas y elementos completos sin recortar).
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            Vector3 posUmbral = umbral.Encuadrable.CentroActivacionMundo;
            posUmbral.y = 0.05f;
            yield return ColocarYAsentar(posUmbral, -58f, 6);
            camComp.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo1-02-umbral-encuadre");
            for (int i = 0; i < 16; i++) { yield return null; GrabarFotogramaVideo(); }

            // 03. Umbral: distinguir las dos cestas, enlazar gaviotas y persona, y pintar forma reconocible sobre el letrero.
            Assert.That(ctrl.TrazarPorId("umbral-cestas", "umbral-cesta-vacia"), Is.True);
            yield return null;
            for (int i = 0; i < 10; i++) { yield return null; GrabarFotogramaVideo(); }
            Assert.That(ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar"), Is.True);
            Assert.That(ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("mundo1-03-umbral-trazo");
            for (int i = 0; i < 16; i++) { yield return null; GrabarFotogramaVideo(); }

            // 04. Soltar umbral: la cámara permanece en el cuadro mientras avanza la acuarela y vuelve el gesto propio.
            yield return SoltarCaminando();
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(camComp.EstaCelebrando, Is.True);
            umbral.ZonaActiva.Fijar(4.8f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("mundo1-04-umbral-color");
            for (int i = 0; i < 20; i++) { yield return null; GrabarFotogramaVideo(); }

            // 05. Puesto clave («Seca el pescado») en grisalla pura (sin sangrado del umbral) con vínculo débil.
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            yield return ColocarYAsentar(new Vector3(-3.8f, 0.05f, 18.6f), -75f, 6);
            camComp.IntentarEncuadrarSigno(seco.Encuadrable, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("seco", "pescado-seco"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(ctrl.AvisoDebilActivo, Is.True);
            GrabarPng("mundo1-05-aviso-debil");
            for (int i = 0; i < 24; i++) { yield return null; GrabarFotogramaVideo(); }

            // 06. Soltar débil: cartel impreso compacto (trazo impreso + hueco vacío con silueta de persona) sin marcas encima.
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo1-06-absorcion");
            for (int i = 0; i < 26; i++) { yield return null; GrabarFotogramaVideo(); }

            // 07. Reintento inmediato añadiendo a quien seca: firmeza firme, tinta temblorosa y tres dibujos a línea de tinta.
            Assert.That(ctrl.TrazarPorId("pescado-seco", "quien-seca"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(ctrl.AvisoDebilActivo, Is.False);
            GrabarPng("mundo1-07-propuesta-firme");
            for (int i = 0; i < 20; i++) { yield return null; GrabarFotogramaVideo(); }

            // 08. Soltar clave con quien seca: la cámara mantiene el cuadro para ver el color y el gesto del vendedor.
            yield return SoltarCaminando();
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(camComp.EstaCelebrando, Is.True);
            seco.ZonaActiva.Fijar(5.2f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("mundo1-08-clave-uso-seca");
            for (int i = 0; i < 24; i++) { yield return null; GrabarFotogramaVideo(); }

            // 09. Relectura del signo clave (sin reiniciar partida) hacia el segundo uso (quien pesca): azul y pez que salta.
            yield return ColocarYAsentar(new Vector3(-3.8f, 0.05f, 18.6f), -75f, 6);
            camComp.IntentarEncuadrarSigno(seco.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("seco", "pescado-seco"), Is.True);
            Assert.That(ctrl.TrazarPorId("pescado-seco", "quien-pesca"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("pez-salto"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(seco.PaletaElegida, Is.EqualTo("pesca"));
            Assert.That(camComp.EstaCelebrando, Is.True);
            seco.ZonaActiva.Fijar(5.4f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("mundo1-09-clave-uso-pesca");

            // 10. Completar todos los letreros y los toldos; capturar los toldos en su cuadro de celebración.
            string[][] resto =
            {
                new[] { "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota" },
                new[] { "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola" },
                new[] { "frito", "pescado-frito", "quien-frie", "sarten" },
                new[] { "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque" },
                new[] { "toldos", "lona-de-sombra", "quien-tiende-toldo", "franjas" },
            };
            foreach (string[] paso in resto)
            {
                SignoEnEscena s = gestor.BuscarSignoEnEscena(paso[0]);
                if (s.EstaRehecho) continue;
                Vector3 posSigno = s.Encuadrable.CentroActivacionMundo;
                posSigno.y = 0.05f;
                yield return ColocarYAsentar(posSigno, 0f, 2);
                camComp.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId(paso[0], paso[1]), Is.True);
                Assert.That(ctrl.TrazarPorId(paso[1], paso[2]), Is.True);
                yield return null;
                Assert.That(ctrl.ProponerFormaPorId(paso[3]), Is.True);
                yield return null;
                yield return SoltarCaminando();
                Assert.That(s.EstaRehecho, Is.True);
                s.ZonaActiva.Fijar(s.ZonaActiva.Total);
            }

            // Captura de los toldos recién rehechos en su propio cuadro antes de pasar a la salida.
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("mundo1-10-toldos");

            // 11. Mercado en color al amanecer y salida hacia los almacenes abierta; camina hasta cruzar el umbral.
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 41.0f), 0f, 8);
            GrabarPng("mundo1-11-salida-abierta");

            for (int i = 0; i < 240 && !gestor.SalidaActiva.HaSidoCruzada; i++)
            {
                figura.Avanzar(Vector2.up, 1f / 24f);
                yield return null;
                GrabarFotogramaVideo();
            }
            Assert.That(gestor.SalidaActiva.HaSidoCruzada, Is.True);

            gestor.Progreso.Borrar();
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);
        }

        /// <summary>
        /// Película del Banco de Verbos: captura antes, durante y después de cada uno de los cinco verbos
        /// y los carteles de absorción de las cuatro faltas nuevas.
        /// </summary>
        [UnityTest, Timeout(360000)]
        public IEnumerator BancoDeVerbos()
        {
            string rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-banco.json");
            new ProgresoDePartida { RutaPersonalizada = rutaGuardado }.Borrar();

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/PortSemblant/Escenas/BancoDeVerbos.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("BancoDeVerbos", LoadSceneMode.Single);
#endif
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            ControladorDeGramatica ctrl = gestor.Controlador;

            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 24;
            Directory.CreateDirectory("Capturas");

            void GrabarPng(string nombre)
            {
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"Capturas/{nombre}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                Object.Destroy(rt);
            }

            IEnumerator ColocarFrente(SignoEnEscena signo, int pasos = 4)
            {
                camComp.CancelarCelebracion();
                var cc = figura.GetComponent<CharacterController>();
                cc.enabled = false;
                Vector3 pos = signo.Encuadrable.CentroActivacionMundo;
                pos.y = 0.05f;
                figura.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, -90f, 0f));
                cc.enabled = true;
                Physics.SyncTransforms();
                if (hilo) { hilo.Reiniciar(); hilo.Simular(60); }
                camComp.Actualizar(0f, inmediato: true);
                for (int i = 0; i < pasos; i++) yield return null;
            }

            IEnumerator SoltarCaminando()
            {
                for (int i = 0; i < 16 && camComp.EstaEncuadrando; i++)
                {
                    figura.Avanzar(Vector2.up, 1f / 24f);
                    yield return null;
                    if (ctrl.AbsorcionVisible) break;
                }
                figura.Avanzar(Vector2.zero, 1f / 24f);
                yield return null;
            }

            // 1. Distinguir (antes, durante, después)
            SignoEnEscena sDist = gestor.BuscarSignoEnEscena("banco-distinguir");
            yield return ColocarFrente(sDist);
            camComp.IntentarEncuadrarSigno(sDist.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-1-distinguir-01-antes");

            Assert.That(ctrl.TrazarPorId("banco-distinguir", "banco-distinguir-gemelo"), Is.True);
            Assert.That(ctrl.TrazarPorId("banco-distinguir", "cosa-distinguir"), Is.True);
            Assert.That(ctrl.TrazarPorId("cosa-distinguir", "persona-distinguir"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-1-distinguir-02-durante");

            yield return SoltarCaminando();
            Assert.That(sDist.EstaRehecho, Is.True);
            sDist.ZonaActiva.Fijar(5.0f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("banco-1-distinguir-03-despues");

            // 2. Rastrear (antes, absorción huella, durante siguiendo huella fuera del cuadro, después)
            SignoEnEscena sRast = gestor.BuscarSignoEnEscena("banco-rastrear");
            yield return ColocarFrente(sRast);
            camComp.IntentarEncuadrarSigno(sRast.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-2-rastrear-01-antes");

            Assert.That(ctrl.TrazarPorId("banco-rastrear", "persona-rastro-a"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("huella"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-absorcion-huella");

            Assert.That(ctrl.TrazarPorId("banco-rastrear", "huella-1"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("huella-1", "huella-2"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-2-rastrear-02-durante");

            Assert.That(ctrl.TrazarPorId("huella-2", "huella-3"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("saco"), Is.True);
            yield return SoltarCaminando();
            Assert.That(sRast.EstaRehecho, Is.True);
            sRast.ZonaActiva.Fijar(5.2f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("banco-2-rastrear-03-despues");

            // 3. Desmontar (antes, absorción parte, durante con marco ampliado, después con original dentro)
            SignoEnEscena sDesm = gestor.BuscarSignoEnEscena("banco-desmontar");
            yield return ColocarFrente(sDesm);
            camComp.IntentarEncuadrarSigno(sDesm.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-3-desmontar-01-antes");

            Assert.That(ctrl.TrazarPorId("banco-desmontar", "parte-izq"), Is.True);
            Assert.That(ctrl.TrazarPorId("banco-desmontar", "persona-desmontar-a"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-absorcion-parte");

            Assert.That(ctrl.TrazarPorId("banco-desmontar", "parte-der"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-3-desmontar-02-durante");

            yield return SoltarCaminando();
            Assert.That(sDesm.EstaRehecho, Is.True);
            sDesm.ZonaActiva.Fijar(5.2f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("banco-3-desmontar-03-despues");

            // 4. Disputar (antes, absorción respaldo, durante con dos respaldos, después con ambos nombres y base impresa)
            SignoEnEscena sDisp = gestor.BuscarSignoEnEscena("banco-disputar");
            yield return ColocarFrente(sDisp);
            camComp.IntentarEncuadrarSigno(sDisp.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-4-disputar-01-antes");

            Assert.That(ctrl.TrazarPorId("banco-disputar", "nombre-a"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-a", "respaldo-a"), Is.True);
            Assert.That(ctrl.TrazarPorId("banco-disputar", "persona-disputar-a"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-absorcion-respaldo");

            Assert.That(ctrl.TrazarPorId("banco-disputar", "nombre-b"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-b", "respaldo-b"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-4-disputar-02-durante");

            yield return SoltarCaminando();
            Assert.That(sDisp.EstaRehecho, Is.True);
            sDisp.ZonaActiva.Fijar(5.2f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("banco-4-disputar-03-despues");

            // 5. Dudar (antes, absorción extremo atado, durante con extremo abierto y candidatos mirando, después tras apartarse 3 m)
            SignoEnEscena sDud = gestor.BuscarSignoEnEscena("banco-dudar");
            yield return ColocarFrente(sDud);
            camComp.IntentarEncuadrarSigno(sDud.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-5-dudar-01-antes");

            Assert.That(ctrl.TrazarPorId("banco-dudar", "cosa-dudar"), Is.True);
            Assert.That(ctrl.TrazarPorId("cosa-dudar", "persona-dudar-izq"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("banco-absorcion-extremo-atado");

            Assert.That(ctrl.TrazarPorId("cosa-dudar", "persona-dudar-izq"), Is.True); // borra la atadura
            Assert.That(ctrl.DejarExtremoAbiertoPorId("cosa-dudar"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
            for (int i = 0; i < 8; i++) yield return null;
            GrabarPng("banco-5-dudar-02-durante");

            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            // Se aparta >= 3 m hacia el lado izquierdo (-Z) para que lo tome persona-dudar-izq.
            var ccDud = figura.GetComponent<CharacterController>();
            ccDud.enabled = false;
            figura.transform.position += Vector3.back * 3.6f;
            ccDud.enabled = true;
            Physics.SyncTransforms();
            for (int i = 0; i < 6; i++) yield return null;

            Assert.That(sDud.EstaRehecho, Is.True);
            sDud.ZonaActiva.Fijar(5.4f);
            for (int i = 0; i < 60; i++) yield return null;
            GrabarPng("banco-5-dudar-03-despues");

            gestor.Progreso.Borrar();
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);
        }
    }
}
