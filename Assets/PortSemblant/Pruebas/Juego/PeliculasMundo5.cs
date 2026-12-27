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
    /// Graba en Capturas/mundo5-*.png la serie ordenada de 14 capturas del Mundo 5 (Barrio Viejo),
    /// incluida la vista lateral al dar tres pasos en Dudar que descubre los puntales del decorado,
    /// y cruza la salida abierta caminando. Solo se ejecuta cuando se pide con -testFilter.
    /// </summary>
    [Explicit]
    public sealed class PeliculasMundo5
    {
        string rutaGuardado;

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;

            foreach (Grisalla g in Object.FindObjectsByType<Grisalla>(FindObjectsSortMode.None))
            {
                if (g && g.gameObject.scene.name == "Base" && g.Variantes is { Length: > 0 })
                    g.Actual = 0;
            }

            if (!string.IsNullOrEmpty(rutaGuardado) && File.Exists(rutaGuardado))
                File.Delete(rutaGuardado);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator Mundo5()
        {
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-capturas-mundo5.json");
            if (File.Exists(rutaGuardado)) File.Delete(rutaGuardado);

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.IrAMundo("mundo-5");
            yield return null;
            yield return null;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));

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
                if (hilo) { hilo.Reiniciar(); hilo.Simular(70); }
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
                for (int i = 0; i < 18 && camComp.EstaEncuadrando; i++)
                {
                    figura.Avanzar(Vector2.up, 1f / 24f);
                    yield return null;
                    if (ctrl.AbsorcionVisible) break;
                }
                figura.Avanzar(Vector2.zero, 1f / 24f);
                yield return null;
            }

            IEnumerator ApartarseDudar(Vector3 desplazamiento, int pasos = 8)
            {
                var cc = figura.GetComponent<CharacterController>();
                cc.enabled = false;
                figura.transform.position += desplazamiento;
                cc.enabled = true;
                Physics.SyncTransforms();
                for (int i = 0; i < pasos; i++) yield return null;
            }

            // 01. Llegada: calle que baja, fachadas de tramoya con puntales vistos desde atrás, ropa tendida, ventanas encendidas y mar al fondo.
            yield return ColocarYAsentar(new Vector3(0f, 2.05f, 6.0f), 0f, 8);
            GrabarPng("mundo5-01-llegada-mirador");

            // 02. Pie de la bajada: cartel de círculo cerrado en pose de fachada a la izquierda y umbral de «la que ya vivía aquí» a la derecha.
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 26.0f), 0f, 8);
            GrabarPng("mundo5-02-cartel-fachada-y-nombrar");

            // 03. Umbral (Dudar + Rastrear): dos postales trazadas y extremo abierto ondeando (figura fuera de toda silueta).
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            Vector3 posUmbral = umbral.Encuadrable.CentroActivacionMundo;
            posUmbral.y = 0.05f;
            yield return ColocarYAsentar(posUmbral, 0f, 6);
            camComp.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;

            Assert.That(ctrl.TrazarPorId("umbral-fachada", "postal-copia-1"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("postal-copia-1", "postal-copia-2"), Is.True);
            camComp.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.DejarExtremoAbiertoPorId("muro-de-fachada"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("hilo-abierto"), Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo5-03-umbral-rastro");

            // 04. Umbral al óleo tras apartarse 3 pasos al este: dibujo a pincel de casa con hilo y óleo naranja y azul.
            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return ApartarseDudar(Vector3.right * 3.5f);
            Assert.That(umbral.EstaRehecho, Is.True);
            umbral.ZonaActiva.Fijar(5.6f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo5-04-umbral-oleo");

            // 05. Revelación lateral al apartarse: la cámara gira al costado del Umbral y descubre la fachada delgada con sus puntales y lastres.
            Vector3 posTrasApartarse = figura.transform.position;
            yield return ColocarYAsentar(posTrasApartarse, -56f, 8);
            Assert.That(camComp.EncuadreActual, Is.Not.Null);
            Assert.That(camComp.EncuadreActual.name, Does.Contain("Costado del decorado"),
                "La captura 05 debe grabar el encuadre lateral del decorado.");
            GrabarPng("mundo5-05-umbral-decorado-de-lado");

            // 06. Desarrollo (Dudar + Desmontar): tarima con banderines, tambores, gente a medio vestir y alas pintadas.
            SignoEnEscena carnaval = gestor.BuscarSignoEnEscena("desarrollo-carnaval");
            Vector3 posCarn = carnaval.Encuadrable.CentroActivacionMundo;
            posCarn.y = 0.05f;
            yield return ColocarYAsentar(posCarn, 0f, 6);
            camComp.IntentarEncuadrarSigno(carnaval.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;

            Assert.That(ctrl.TrazarPorId("desarrollo-carnaval", "parte-tambor"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-carnaval", "parte-mascaras"), Is.True);
            Assert.That(ctrl.TrazarPorId("desarrollo-carnaval", "pista-carnaval"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("pista-carnaval"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("plaza-canto"), Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo5-06-carnaval-trazo");

            // 07. Desarrollo al óleo luminoso tras apartarse: cada participante suelta el folleto e improvisa.
            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return ApartarseDudar(Vector3.left * 3.6f);
            Assert.That(carnaval.EstaRehecho, Is.True);
            carnaval.ZonaActiva.Fijar(6.2f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo5-07-carnaval-oleo");

            // 08. Relectura opcional: taller nocturno habitado con la postal del Pasaje, vendedora en su mesa y cartel a pincel.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-postal");
            Vector3 posRel = relectura.Encuadrable.CentroActivacionMundo;
            posRel.y = 0.05f;
            yield return ColocarYAsentar(posRel, 0f, 6);
            camComp.IntentarEncuadrarSigno(relectura.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("relectura-postal", "postal-del-pasaje"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("postal-del-pasaje"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return ApartarseDudar(Vector3.right * 3.6f);
            Assert.That(relectura.EstaRehecho, Is.True);
            relectura.ZonaActiva.Fijar(5.6f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo5-08-relectura-postal");

            // 09. Clave (Casa de la Postal): absorción al atar el hilo a una persona (Falta.ExtremoAtado).
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            Vector3 posClave = clave.Encuadrable.CentroActivacionMundo;
            posClave.y = 0.05f;
            yield return ColocarYAsentar(posClave, 0f, 6);
            camComp.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;

            Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
            Assert.That(ctrl.TrazarPorId("casa-habitada", "quienes-habitan"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            GrabarPng("mundo5-09-clave-absorcion");

            // 10. Clave: se retira la atadura y queda el extremo abierto ondeando con ambos lados mirando.
            Assert.That(ctrl.TrazarPorId("casa-habitada", "quienes-habitan"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
            for (int i = 0; i < 8; i++) yield return null;
            GrabarPng("mundo5-10-clave-extremo-abierto");

            // 11. Clave Uso 1 (quienes la habitan ahora: ámbar luminoso, azul petróleo y rosa sucio al óleo + dibujo pintado).
            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return ApartarseDudar(Vector3.left * 3.6f);
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("habitantes"));
            clave.ZonaActiva.Fijar(7.4f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo5-11-clave-uso-habitantes");

            // 12. Casa de la Postal por dentro: sala habitada con mesa, lámpara cálida y óleo envolviendo el interior.
            clave.ZonaActiva.Fijar(clave.ZonaActiva.Total);
            yield return ColocarYAsentar(new Vector3(8.0f, 0.05f, 127.5f), 20f, 8);
            GrabarPng("mundo5-12-casa-postal-interior");

            // 13. Clave Uso 2 (relectura: la fiesta que la cruza — rojo, turquesa y blanco cálido luminosos al óleo).
            yield return ColocarYAsentar(posClave, 0f, 6);
            camComp.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
            yield return null;
            Assert.That(ctrl.ProponerFormaPorId("plaza-canto"), Is.True);
            yield return null;
            yield return SoltarCaminando();
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return ApartarseDudar(Vector3.right * 3.6f);
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("fiesta"));
            clave.ZonaActiva.Fijar(7.6f);
            yield return EsperarGestoPropio();
            GrabarPng("mundo5-13-clave-uso-fiesta");

            // 14. Vista amplia al final hacia el mar nocturno y el espigón lejano, con figura íntegra sin recortar; cruza la salida caminando.
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return ColocarYAsentar(new Vector3(-4.0f, 0.05f, 144.6f), 0f, 8);
            GrabarPng("mundo5-14-salida-mirador-mar");

            Vector3 dirLocal = Quaternion.Euler(0f, -camComp.GiroBaseMovimiento, 0f) * Vector3.forward;
            Vector2 pasoSalida = new Vector2(dirLocal.x, dirLocal.z).normalized;
            for (int i = 0; i < 240 && !gestor.SalidaActiva.HaSidoCruzada; i++)
            {
                figura.Avanzar(pasoSalida, 1f / 24f);
                yield return null;
            }
            figura.Avanzar(Vector2.zero, 1f / 24f);
            Assert.That(gestor.SalidaActiva.HaSidoCruzada, Is.True,
                "La película del Mundo 5 debe cruzar la salida abierta caminando.");
        }
    }
}
