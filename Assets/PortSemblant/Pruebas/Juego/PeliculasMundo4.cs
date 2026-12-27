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
    /// Película paso a paso del Mundo 4 (Ciudad Alta): graba 13 láminas PNG en orden en Capturas/
    /// cubriendo llegada, umbral, cartel de estatua y dibujo «la que manda», grúa, signo clave
    /// (encuadre, absorción y ambos usos), relectura, oficina vacía de Le Catalogue (el giro),
    /// balcón sobre la ciudad tendida y cruce caminando de la salida abierta hacia Barrio Viejo.
    /// </summary>
    [Explicit]
    public sealed class PeliculasMundo4
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(360000)]
        public IEnumerator Mundo4()
        {
            string rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-mundo4.json");
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.IrAMundo("mundo-4");
            yield return null;
            yield return null;

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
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

            // 01. Llegada amplia al pie de la gran escalinata en luz de atardecer.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 20.0f), 0f, 8);
            GrabarPng("mundo4-01-llegada-escalinata");

            // 02. Umbral de la placa pequeña y el banco encuadrado con trazos firmes y formas reconocibles.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            Vector3 posUmbral = umbral.Encuadrable.CentroActivacionMundo;
            posUmbral.y = umbral.transform.position.y + 0.05f;
            yield return ColocarYAsentar(posUmbral, 90f, 6);
            camComp.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-banco", "quien-usa-banco"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("mundo4-02-umbral-encuadre");

            // 03. Umbral rehecho en acrílico denso dentro del cuadro de celebración (placa oficial intacta abajo).
            yield return SoltarCaminando();
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.ImpresoBaseDisputarVisible, Is.True);
            umbral.ZonaActiva.Fijar(umbral.ZonaActiva.Total);
            yield return EsperarGestoPropio();
            GrabarPng("mundo4-03-umbral-color");

            // 04. Cartel de la figura en pose de estatua (círculo cerrado) + dibujo y gesto «la que manda».
            yield return ColocarYAsentar(new Vector3(6.2f, 4.55f, 72.5f), 70f, 8);
            GrabarPng("mundo4-04-cartel-estatua-y-la-que-manda");

            // 05. Desarrollo: la grúa portuaria con número de inventario (Distinguir + Disputar) en acrílico denso.
            SignoEnEscena grua = gestor.BuscarSignoEnEscena("desarrollo-grua");
            Vector3 posGrua = grua.Encuadrable.CentroActivacionMundo;
            posGrua.y = grua.transform.position.y + 0.05f;
            yield return ColocarYAsentar(posGrua, -90f, 6);
            camComp.IntentarEncuadrarSigno(grua.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("desarrollo-grua", "placa-inventario-gemela"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-grua", "brazo-de-grua"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-grua", "nombre-numero-grua"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-numero-grua", "trabajador-grua-a"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-grua", "nombre-propio-grua"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-propio-grua", "trabajador-grua-b"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-grua", "quien-mantiene-grua"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(grua.EstaRehecho, Is.True);
            grua.ZonaActiva.Fijar(grua.ZonaActiva.Total);
            yield return EsperarGestoPropio();
            GrabarPng("mundo4-05-grua-desarrollo");

            // 06. Signo clave («Port-Semblant» / «La Otra Orilla») encuadrado en grisalla pura ante la Biblioteca de Hierro.
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            Vector3 posClave = clave.Encuadrable.CentroActivacionMundo;
            posClave.y = clave.transform.position.y + 0.05f;
            yield return ColocarYAsentar(posClave, 0f, 6);
            camComp.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo4-06-clave-encuadre");

            // 07. Absorción del signo clave con un solo respaldo (Falta.Respaldo).
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo4-07-clave-absorcion");

            // 08. Signo clave rehecho con Uso 1 (la biblioteca escribe los dos nombres: granate, oro viejo, azul noche).
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("biblioteca"));
            clave.ZonaActiva.Fijar(clave.ZonaActiva.Total);
            yield return EsperarGestoPropio();
            GrabarPng("mundo4-08-clave-uso-biblioteca");

            // 09. Relectura del signo clave con Uso 2 (la plaza lo canta y lo pinta en el suelo: naranja, magenta, verde agua).
            yield return ColocarYAsentar(posClave, 0f, 4);
            camComp.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-canta-plaza"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("plaza-canto"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(clave.PaletaElegida, Is.EqualTo("plaza"));
            clave.ZonaActiva.Fijar(clave.ZonaActiva.Total);
            yield return EsperarGestoPropio();
            GrabarPng("mundo4-09-clave-uso-plaza");

            // 10. Relectura de la caja del Mundo 2 en el mirador este.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-sello-caja");
            Vector3 posCaja = relectura.Encuadrable.CentroActivacionMundo;
            posCaja.y = relectura.transform.position.y + 0.05f;
            yield return ColocarYAsentar(posCaja, 90f, 6);
            camComp.IntentarEncuadrarSigno(relectura.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("relectura-sello-caja", "caja-sellada-puerto"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-sello-caja", "nombre-sello-francia"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-sello-francia", "respaldo-sello-aduana"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-sello-caja", "nombre-origen-isla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-origen-isla", "respaldo-sello-carga"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-sello-caja", "quien-anota-caja"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("saco"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(relectura.EstaRehecho, Is.True);
            relectura.ZonaActiva.Fijar(relectura.ZonaActiva.Total);
            yield return EsperarGestoPropio();
            GrabarPng("mundo4-10-relectura-caja");

            // 11. El Giro: Oficina vacía de Le Catalogue (prensa automática, molde del prólogo, pisadas, sillas con polvo, catálogo y cuadro).
            // La figura se aparta al borde derecho de la entrada para no tapar la prensa, las pisadas ni el escritorio vacío.
            yield return ColocarYAsentar(new Vector3(8.4f, 10.55f, 144.8f), -46f, 8);
            GrabarPng("mundo4-11-oficina-vacia-giro");

            // 12. Vista amplia final: El Balcón sobre la ciudad tendida como cuerpo (mancha viva en Mundo 4, resto en grisalla).
            var vistaCiudad = Object.FindAnyObjectByType<VistaCiudadTendida>();
            if (vistaCiudad) vistaCiudad.ActualizarManchas(gestor);
            yield return ColocarYAsentar(new Vector3(26.0f, 10.55f, 152.5f), 0f, 8);
            GrabarPng("mundo4-12-balcon-ciudad-tendida");

            // 13. Salida hacia Barrio Viejo abierta y cruce real caminando hacia el este (+X).
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            bool cruzoSalida = false;
            gestor.SalidaActiva.AlCruzarSalida += () => cruzoSalida = true;

            yield return ColocarYAsentar(new Vector3(36.5f, 10.55f, 146.5f), 90f, 8);
            Assert.That(camComp.EncuadreActual, Is.Not.Null);
            Assert.That(camComp.EncuadreActual.name, Does.Contain("Barrio Viejo"),
                "Al acercarse a la salida abierta debe activarse el encuadre compuesto de Paso a Barrio Viejo.");
            GrabarPng("mundo4-13-salida-barrio-viejo");

            Vector3 localEste = Quaternion.Euler(0f, -camComp.GiroBaseMovimiento, 0f) * Vector3.right;
            Vector2 entradaEste = new Vector2(localEste.x, localEste.z).normalized;
            for (int i = 0; i < 240 && !cruzoSalida; i++)
            {
                figura.Avanzar(entradaEste, 1f / 24f);
                yield return null;
            }
            figura.Avanzar(Vector2.zero, 1f / 24f);
            Assert.That(cruzoSalida, Is.True, "La película del Mundo 4 debe cruzar caminando la salida abierta.");

            if (gestor.EnTransicionDeMundo)
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);
        }
    }
}
