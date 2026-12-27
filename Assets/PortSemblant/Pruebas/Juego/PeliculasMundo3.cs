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
    /// Película del Mundo 3 (El Pasaje): captura 13 láminas ordenadas en Capturas/mundo3-*.png
    /// recorriendo la llegada, el cartel de postal de frente y la mirada «la que posa», los cuatro signos,
    /// el antes y el después desde el mismo punto de vista en la postal clave (con ambos usos y paletas)
    /// y el cruce caminando por la salida hacia Ciudad Alta.
    /// Solo se ejecuta cuando se solicita explícitamente con -testFilter.
    /// </summary>
    [Explicit]
    public sealed class PeliculasMundo3
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(360000)]
        public IEnumerator Mundo3()
        {
            string rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-mundo3.json");
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.IrAMundo("Pasaje");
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

            // 01. Vista amplia al llegar: primer término de bancos y macetas, pórtico acristalado y fuga de la galería.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 6.0f), 0f, 8);
            GrabarPng("mundo3-01-llegada");

            // 02. Pórtico: cartel de la figura de círculo cerrado de frente y gesto «la que posa» con caballete.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 16.2f), -12f, 8);
            GrabarPng("mundo3-02-cartel-y-mirada");

            // 03. Umbral del escaparate con reflejo encuadrado, partes enlazadas y forma elegida.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-escaparate");
            Vector3 posUmbral = umbral.Encuadrable.CentroActivacionMundo;
            posUmbral.y = 0.05f;
            yield return ColocarYAsentar(posUmbral, -75f, 6);
            camComp.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("mundo3-03-umbral-encuadre");

            // 04. Umbral desmontado en acrílico vivo: dibujo pintado a brocha con recorte impreso subordinado.
            yield return SoltarCaminando();
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.ImagenOriginalDesmontarVisible, Is.True);
            umbral.ZonaActiva.Fijar(5.6f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo3-04-umbral-desmontado");

            // 05. Desarrollo («Exotique»): rastro del café desde los granos al molino y al saco del Mundo 2.
            SignoEnEscena taza = gestor.BuscarSignoEnEscena("taza-exotique");
            Vector3 posTaza = taza.Encuadrable.CentroActivacionMundo;
            posTaza.y = 0.05f;
            yield return ColocarYAsentar(posTaza, 75f, 6);
            camComp.IntentarEncuadrarSigno(taza.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(ctrl.TrazarPorId("taza-exotique", "huella-grano"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo3-05-taza-rastro");

            // 06. Desarrollo completado (Rastrear y Desmontar) en acrílico vivo dentro del cuadro.
            Assert.That(ctrl.TrazarPorId("huella-grano", "huella-molino"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("taza-exotique", "parte-lavado"), Is.True);
            Assert.That(ctrl.TrazarPorId("taza-exotique", "parte-rotulista"), Is.True);
            Assert.That(ctrl.TrazarPorId("taza-exotique", "quien-lava-tazas"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("saco"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(taza.EstaRehecho, Is.True);
            taza.ZonaActiva.Fijar(5.8f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo3-06-taza-color");

            // 07. Rotonda central acristalada: estudio, telón, cámara, carga, ventanales altos y respuesta clara.
            yield return ColocarYAsentar(new Vector3(0.4f, 0.05f, 85.5f), -22f, 8);
            GrabarPng("mundo3-07-rotonda-clave");

            // 08. Clave ANTES de desmontar: postal impresa grande y reconocible desde el punto fijo de comparación.
            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            Vector3 posPostal = postal.Encuadrable.CentroActivacionMundo;
            posPostal.y = 0.05f;
            yield return ColocarYAsentar(posPostal, -80f, 6);
            camComp.IntentarEncuadrarSigno(postal.Encuadrable, inmediato: true);
            for (int i = 0; i < 6; i++) yield return null;
            Vector3 camAntesPos = cam.transform.position;
            Quaternion camAntesRot = cam.transform.rotation;
            float camAntesFov = cam.fieldOfView;
            GrabarPng("mundo3-08-clave-antes");

            // 09. Clave absorción por Falta.Parte al unir solo una parte fuera de cuadro.
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-fotografo"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "la-vendedora"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo3-09-clave-absorcion");

            // 10. Clave DESPUÉS desde el MISMO punto (uso 1, la vendedora): panorama en acrílico vivo y recorte ladeado.
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-telon"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-carga"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("vendedora"));
            Assert.That(postal.ImagenOriginalDesmontarVisible, Is.True);
            postal.ZonaActiva.Fijar(6.2f);
            yield return EsperarGestoPropio();
            cam.transform.SetPositionAndRotation(camAntesPos, camAntesRot);
            cam.fieldOfView = camAntesFov;
            GrabarPng("mundo3-10-clave-uso-vendedora");

            // 11. Clave DESPUÉS desde el MISMO punto (uso 2, taller del telón): violeta, amarillo cadmio y cerúleo.
            camComp.CancelarCelebracion();
            camComp.IntentarEncuadrarSigno(postal.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-fotografo"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-telon"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "taller-telon"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("telon"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("taller"));
            postal.ZonaActiva.Fijar(6.2f);
            yield return EsperarGestoPropio();
            cam.transform.SetPositionAndRotation(camAntesPos, camAntesRot);
            cam.fieldOfView = camAntesFov;
            GrabarPng("mundo3-11-clave-uso-taller");

            // 12. Relectura opcional: el toldo del mercado visto desde el mirador este en acrílico vivo.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-toldo");
            Vector3 posRel = relectura.Encuadrable.CentroActivacionMundo;
            posRel.y = 0.05f;
            yield return ColocarYAsentar(posRel, 75f, 6);
            camComp.IntentarEncuadrarSigno(relectura.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("relectura-toldo", "toldo-adorno-pasaje"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-toldo", "parte-costura-lona"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-toldo", "parte-brazo-hierro"), Is.True);
            Assert.That(ctrl.TrazarPorId("relectura-toldo", "quien-cose-toldo"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("franjas"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(relectura.EstaRehecho, Is.True);
            relectura.ZonaActiva.Fijar(5.6f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo3-12-relectura-toldo");

            // 13. Salida abierta hacia la Ciudad Alta con primer término, escalinata y Biblioteca de Hierro al fondo.
            SalidaDeMundo salida = gestor.SalidaActiva;
            Assert.That(salida.EstaAbierta, Is.True);
            salida.AplicarEstado(true, inmediato: true);
            bool cruzo = false;
            gestor.AlCompletarMundo += () => cruzo = true;

            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 130.0f), 0f, 8);
            GrabarPng("mundo3-13-salida-y-vista-final");

            for (int i = 0; i < 240 && !cruzo && (salida && !salida.HaSidoCruzada); i++)
            {
                figura.Avanzar(Vector2.up, 1f / 24f);
                yield return null;
            }
            if (gestor.EnTransicionDeMundo)
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            Assert.That(cruzo || (salida && salida.HaSidoCruzada), Is.True, "La película debe cruzar caminando la salida del Mundo 3.");

            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);
        }
    }
}
