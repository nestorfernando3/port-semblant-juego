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
    /// Película del Mundo 2 (Almacenes del muelle): graba en <c>Capturas/mundo2-*.png</c> trece láminas en orden
    /// desde la vista amplia al llegar hasta cruzar caminando la salida abierta hacia El Pasaje.
    /// Solo se ejecuta cuando se solicita explícitamente con <c>-testFilter PortSemblant.Pruebas.PeliculasMundo2</c>.
    /// </summary>
    [Explicit]
    public sealed class PeliculasMundo2
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(360000)]
        public IEnumerator Mundo2()
        {
            string rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-mundo2.json");
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.IrAMundo("Almacenes");
            yield return null;

            var figura = gestor.Movimiento;
            var camComp = gestor.Camara;
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            ControladorDeGramatica ctrl = gestor.Controlador;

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

            const int FotogramasGestoPropio = 60; // 2,5 s a 24 fps para completar el gesto propio

            IEnumerator EsperarGestoPropio()
            {
                for (int i = 0; i < FotogramasGestoPropio; i++) yield return null;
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

            // 01. Vista amplia al llegar: cartel de Mercancía, pizarra de «la que inspecciona», muelle y naves altas.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 18f), 0f, 8);
            GrabarPng("mundo2-01-llegada");

            // 02. Detalle del cartel de círculo cerrado (Mercancía) y la pizarra pintada por los habitantes,
            //     con la figura de círculo abierto en medio sin tapar ninguno de los dos.
            yield return ColocarYAsentar(new Vector3(-0.4f, 0.05f, 17.6f), 0f, 4);
            camComp.enabled = false;
            Vector3 posCam02 = new(0.0f, 2.3f, 12.2f);
            Vector3 mira02 = new(0.0f, 1.85f, 21.0f);
            cam.transform.SetPositionAndRotation(posCam02, Quaternion.LookRotation((mira02 - posCam02).normalized, Vector3.up));
            cam.fieldOfView = 54f;
            yield return null;
            GrabarPng("mundo2-02-cartel-y-pizarra");
            camComp.enabled = true;

            // 03. Umbral encuadrado: letrero recién repintado goteando hacia la huella 1 y quien repinta.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            Vector3 posUmbral = umbral.Encuadrable.CentroActivacionMundo;
            posUmbral.y = 0.05f;
            yield return ColocarYAsentar(posUmbral, 0f, 6);
            camComp.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo2-03-umbral-encuadre");

            // 04. Umbral en acuarela con tinta corrida tras seguir las huellas hasta los zapatos y soltar.
            Assert.That(ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-huellas", "quien-repinta"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("rastro-pintura"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(umbral.EstaRehecho, Is.True);
            yield return EsperarGestoPropio();
            umbral.ZonaActiva.Fijar(umbral.ZonaActiva.Duracion * 0.85f);
            yield return null;
            GrabarPng("mundo2-04-umbral-color");
            umbral.ZonaActiva.Fijar(umbral.ZonaActiva.Total);

            // 05. Desarrollo cajas: distingue el sello gemelo y sigue las manchas hasta la carga local.
            SignoEnEscena cajas = gestor.BuscarSignoEnEscena("desarrollo-cajas");
            Vector3 posCajas = cajas.Encuadrable.CentroActivacionMundo;
            posCajas.y = 0.05f;
            yield return ColocarYAsentar(posCajas, 0f, 6);
            camComp.IntentarEncuadrarSigno(cajas.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("desarrollo-cajas", "caja-sello-gemelo"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-cajas", "huella-melaza"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("huella-melaza", "huella-sal"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo2-05-cajas-rastro");

            // 06. Desarrollo cajas rehecho en color de estiba con tinta corrida.
            Assert.That(ctrl.TrazarPorId("huella-sal", "huella-tierra"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("desarrollo-cajas", "quien-estiba-cajas"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("carga-mar-sal"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(cajas.EstaRehecho, Is.True);
            yield return EsperarGestoPropio();
            cajas.ZonaActiva.Fijar(cajas.ZonaActiva.Duracion * 0.85f);
            yield return null;
            GrabarPng("mundo2-06-cajas-color");
            cajas.ZonaActiva.Fijar(cajas.ZonaActiva.Total);

            // 07. Signo clave (saco de café): absorción con Falta.Huella cuando se intenta soltar sin rastrear.
            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            Vector3 posCafe = cafe.Encuadrable.CentroActivacionMundo;
            posCafe.y = 0.05f;
            yield return ColocarYAsentar(posCafe, 0f, 6);
            camComp.IntentarEncuadrarSigno(cafe.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-cultiva"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("saco-mano"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo2-07-clave-absorcion");

            // 08. Signo clave: seguimiento dinámico del polvo de café hasta la báscula portuaria sobrecargada.
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo2-08-clave-rastro-bascula");

            // 09. Signo clave · Uso 1 (quien lo cultivó): verdes y tierra roja dentro del cuadro tras soltar.
            Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("saco-mano"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(cafe.PaletaElegida, Is.EqualTo("cultiva"));
            yield return EsperarGestoPropio();
            cafe.ZonaActiva.Fijar(cafe.ZonaActiva.Duracion * 0.85f);
            yield return null;
            GrabarPng("mundo2-09-clave-uso-cultiva");
            cafe.ZonaActiva.Fijar(cafe.ZonaActiva.Total);

            // 10. Signo clave · Uso 2 (quien lo carga en el puerto): relectura en añil, óxido y hueso.
            yield return ColocarYAsentar(posCafe, 0f, 4);
            camComp.IntentarEncuadrarSigno(cafe.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-carga"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("lona-muelle"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(cafe.PaletaElegida, Is.EqualTo("carga"));
            yield return EsperarGestoPropio();
            cafe.ZonaActiva.Fijar(cafe.ZonaActiva.Duracion * 0.85f);
            yield return null;
            GrabarPng("mundo2-10-clave-uso-carga");
            cafe.ZonaActiva.Fijar(cafe.ZonaActiva.Total);

            // 11. Relectura del letrero del hielo hasta la cámara frigorífica en color frío con tinta corrida.
            SignoEnEscena hielo = gestor.BuscarSignoEnEscena("relectura-hielo");
            Vector3 posHielo = hielo.Encuadrable.CentroActivacionMundo;
            posHielo.y = 0.05f;
            yield return ColocarYAsentar(posHielo, 0f, 6);
            camComp.IntentarEncuadrarSigno(hielo.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("relectura-hielo", "hielo-del-mercado"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-hielo", "huella-frio-1"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-frio-1", "huella-frio-2"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-frio-2", "huella-frio-3"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-hielo", "quien-cuida-frigorifico"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("hielo-frigorifico"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(hielo.EstaRehecho, Is.True);
            yield return EsperarGestoPropio();
            hielo.ZonaActiva.Fijar(hielo.ZonaActiva.Duracion * 0.85f);
            yield return null;
            GrabarPng("mundo2-11-relectura-hielo");
            hielo.ZonaActiva.Fijar(hielo.ZonaActiva.Total);

            // 12. Vista amplia final: terraza hacia la grúa portuaria y la salida abierta hacia El Pasaje.
            SalidaDeMundo salidaPasaje = gestor.SalidaActiva;
            Assert.That(salidaPasaje.EstaAbierta, Is.True);
            salidaPasaje.AplicarEstado(true, inmediato: true);
            yield return ColocarYAsentar(new Vector3(68.2f, 0.05f, 68.5f), 90f, 8);
            GrabarPng("mundo2-12-salida-abierta");

            // 13. La figura cruza caminando la salida abierta hacia El Pasaje.
            figura.Avanzar(Vector2.zero, 1f / 24f);
            Vector3 localEste = Quaternion.Euler(0f, -camComp.GiroBaseMovimiento, 0f) * Vector3.right;
            Vector2 dirSalida = new Vector2(localEste.x, localEste.z).normalized;
            for (int i = 0; i < 180 && !salidaPasaje.HaSidoCruzada; i++)
            {
                figura.Avanzar(dirSalida, 1f / 24f);
                yield return null;
            }
            Assert.That(salidaPasaje.HaSidoCruzada, Is.True, "La película debe cruzar caminando la salida abierta.");
            GrabarPng("mundo2-13-cruce-salida");

            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);
        }
    }
}
