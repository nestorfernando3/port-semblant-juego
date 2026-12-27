using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Película de una sola partida continua de principio a fin (12 capturas):
    /// dos capturas por cada uno de los cinco mundos, el regreso con los cinco signos reales elegidos
    /// en esta misma partida, y la imagen final con el hilo limpio y la otra figura acercándose.
    /// Solo se ejecuta con -testFilter PortSemblant.Pruebas.PeliculasJuegoEntero.
    /// </summary>
    [Explicit]
    public sealed class PeliculasJuegoEntero
    {
        string rutaProgreso;
        string rutaOpciones;

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;
            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MezcladorDeVolumen.Restablecer();

            foreach (Grisalla g in Object.FindObjectsByType<Grisalla>(FindObjectsSortMode.None))
            {
                if (g && g.gameObject.scene.name == "Base" && g.Variantes is { Length: > 0 })
                    g.Actual = 0;
            }

            if (!string.IsNullOrEmpty(rutaProgreso) && File.Exists(rutaProgreso)) File.Delete(rutaProgreso);
            if (!string.IsNullOrEmpty(rutaOpciones) && File.Exists(rutaOpciones)) File.Delete(rutaOpciones);
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator UnaSolaPartidaDelMuelleAlMuelle()
        {
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-pelicula-entero-prog-" + Guid.NewGuid().ToString("N") + ".json");
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-pelicula-entero-opt-" + Guid.NewGuid().ToString("N") + ".json");

            OpcionesDelJuego.Almacen.RutaPersonalizada = rutaOpciones;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            MovimientoFigura figura = gestor.Movimiento;
            CamaraCompuesta camComp = gestor.Camara;
            HiloDeTinta hilo = figura.GetComponentInChildren<HiloDeTinta>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.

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

            IEnumerator ResolverEnCuadro(SignoEnEscena signo, Action trazar)
            {
                Vector3 pos = signo.Encuadrable.CentroActivacionMundo;
                pos.y = signo.transform.position.y + 0.05f;
                yield return ColocarYAsentar(pos, 0f, 4);
                camComp.IntentarEncuadrarSigno(signo.Encuadrable, inmediato: true);
                yield return null;
                trazar();
                yield return null;
                yield return SoltarCaminando();
            }

            IEnumerator CruzarSalidaCaminando(Vector3 posInicio, Vector3 dirMundo, string idDestino)
            {
                Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
                gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
                yield return ColocarYAsentar(posInicio, Mathf.Atan2(dirMundo.x, dirMundo.z) * Mathf.Rad2Deg, 4);

                dirMundo.y = 0f;
                dirMundo.Normalize();
                Vector3 local = Quaternion.Euler(0f, -camComp.GiroBaseMovimiento, 0f) * dirMundo;
                Vector2 paso = new Vector2(local.x, local.z).normalized;

                for (int i = 0; i < 220 && !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo != idDestino; i++)
                {
                    figura.Avanzar(paso, 1f / 24f);
                    yield return null;
                }
                figura.Avanzar(Vector2.zero, 1f / 24f);
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == idDestino);
                yield return null;
            }

            // ---- MUNDO 1: El Mercado de Hierro (2 capturas) ----
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 16.5f), 0f, 8);
            GrabarPng("juego-entero-01-m1-mercado");

            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("umbral-cestas"), () =>
            {
                ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar");
                ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas");
                ctrl.ProponerFormaPorId("gaviota");
            });

            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            yield return ResolverEnCuadro(seco, () =>
            {
                Assert.That(ctrl.TrazarPorId("seco", "pescado-seco"), Is.True);
                Assert.That(ctrl.TrazarPorId("pescado-seco", "quien-seca"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
            });
            seco.ZonaActiva.Fijar(6.5f);
            yield return EsperarGestoPropio();
            GrabarPng("juego-entero-02-m1-clave-seco");

            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("vivo"), () =>
            {
                ctrl.TrazarPorId("vivo", "pescado-vivo");
                ctrl.TrazarPorId("pescado-vivo", "quien-lo-trae-vivo");
                ctrl.ProponerFormaPorId("cola");
            });
            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("frito"), () =>
            {
                ctrl.TrazarPorId("frito", "pescado-frito");
                ctrl.TrazarPorId("pescado-frito", "quien-frie");
                ctrl.ProponerFormaPorId("sarten");
            });
            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("hielo"), () =>
            {
                ctrl.TrazarPorId("hielo", "hielo-en-bloque");
                ctrl.TrazarPorId("hielo-en-bloque", "quien-vende-hielo");
                ctrl.ProponerFormaPorId("bloque");
            });
            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("toldos"), () =>
            {
                ctrl.TrazarPorId("toldos", "lona-de-sombra");
                ctrl.TrazarPorId("lona-de-sombra", "quien-tiende-toldo");
                ctrl.ProponerFormaPorId("franjas");
            });

            yield return CruzarSalidaCaminando(new Vector3(0f, 0.05f, 41.0f), Vector3.forward, "mundo-2");

            // ---- MUNDO 2: Los Almacenes del Muelle (2 capturas) ----
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 18.0f), 0f, 8);
            GrabarPng("juego-entero-03-m2-almacenes");

            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("umbral-huellas"), () =>
            {
                ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1");
                ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2");
                ctrl.TrazarPorId("umbral-huellas", "quien-repinta");
                ctrl.ProponerFormaPorId("trazo-fresco");
            });

            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("desarrollo-cajas"), () =>
            {
                ctrl.TrazarPorId("desarrollo-cajas", "huella-melaza");
                ctrl.TrazarPorId("huella-melaza", "huella-sal");
                ctrl.TrazarPorId("huella-sal", "huella-tierra");
                ctrl.TrazarPorId("desarrollo-cajas", "quien-estiba-cajas");
                ctrl.ProponerFormaPorId("carga-mar-sal");
            });

            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            yield return ResolverEnCuadro(cafe, () =>
            {
                ctrl.TrazarPorId("clave-saco-cafe", "huella-mano");
                ctrl.TrazarPorId("huella-mano", "huella-polvo-1");
                ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2");
                ctrl.TrazarPorId("clave-saco-cafe", "quien-cultiva");
                ctrl.ProponerFormaPorId("saco-mano");
            });
            cafe.ZonaActiva.Fijar(6.5f);
            yield return EsperarGestoPropio();
            GrabarPng("juego-entero-04-m2-clave-cafe");

            yield return CruzarSalidaCaminando(new Vector3(69.2f, 0.05f, 68.5f), Vector3.right, "mundo-3");

            // ---- MUNDO 3: El Pasaje (2 capturas) ----
            yield return ColocarYAsentar(new Vector3(0f, 0.05f, 16.2f), -12f, 8);
            GrabarPng("juego-entero-05-m3-pasaje");

            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("umbral-escaparate"), () =>
            {
                ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda");
                ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor");
                ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal");
                ctrl.ProponerFormaPorId("marco-ampliado");
            });

            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            yield return ResolverEnCuadro(postal, () =>
            {
                ctrl.TrazarPorId("postal-vendedora", "parte-fotografo");
                ctrl.TrazarPorId("postal-vendedora", "parte-carga");
                ctrl.TrazarPorId("postal-vendedora", "la-vendedora");
                ctrl.ProponerFormaPorId("marco-ampliado");
            });
            postal.ZonaActiva.Fijar(6.5f);
            yield return EsperarGestoPropio();
            GrabarPng("juego-entero-06-m3-clave-postal");

            yield return CruzarSalidaCaminando(new Vector3(0f, 0.05f, 129.0f), Vector3.forward, "mundo-4");

            // ---- MUNDO 4: Ciudad Alta (oficina con el primer cuadro real del jugador, clave y balcón) ----
            yield return ResolverEnCuadro(gestor.BuscarSignoEnEscena("umbral-banco"), () =>
            {
                ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial");
                ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco");
                ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos");
                ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco");
                ctrl.TrazarPorId("umbral-banco", "quien-usa-banco");
                ctrl.ProponerFormaPorId("dos-nombres");
            });

            SignoEnEscena nombreCiudad = gestor.BuscarSignoEnEscena("nombre-ciudad");
            yield return ResolverEnCuadro(nombreCiudad, () =>
            {
                ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant");
                ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant");
                ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla");
                ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla");
                ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca");
                ctrl.ProponerFormaPorId("dos-nombres");
            });
            nombreCiudad.ZonaActiva.Fijar(6.5f);
            yield return EsperarGestoPropio();
            GrabarPng("juego-entero-07-m4-clave-nombre");

            CuadroDelJugadorEnVenta cuadroOficina = Object.FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            Assert.That(cuadroOficina, Is.Not.Null);
            Assert.That(cuadroOficina.MuestraCuadroDelJugador, Is.True,
                "La oficina vacía debe mostrar el primer cuadro capturado en el Mundo 1.");
            yield return ColocarYAsentar(new Vector3(8.4f, 10.55f, 144.8f), -46f, 8);
            GrabarPng("juego-entero-07b-m4-oficina-cuadro");

            VistaCiudadTendida vista = Object.FindAnyObjectByType<VistaCiudadTendida>();
            if (vista) vista.ActualizarManchas(gestor);
            yield return ColocarYAsentar(new Vector3(26.0f, 10.55f, 152.5f), 0f, 8);
            GrabarPng("juego-entero-08-m4-balcon-ciudad");

            yield return CruzarSalidaCaminando(new Vector3(36.5f, 10.55f, 146.5f), Vector3.right, "mundo-5");

            // ---- MUNDO 5: Barrio Viejo (2 capturas) ----
            yield return ColocarYAsentar(new Vector3(0f, 2.05f, 6.0f), 0f, 8);
            GrabarPng("juego-entero-09-m5-barrio-noche");

            SignoEnEscena umbralM5 = gestor.BuscarSignoEnEscena("umbral-fachada");
            yield return ResolverEnCuadro(umbralM5, () =>
            {
                ctrl.TrazarPorId("umbral-fachada", "postal-copia-1");
                ctrl.TrazarPorId("postal-copia-1", "postal-copia-2");
                ctrl.DejarExtremoAbiertoPorId("muro-de-fachada");
                ctrl.ProponerFormaPorId("hilo-abierto");
            });
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            var ccU5 = figura.GetComponent<CharacterController>();
            ccU5.enabled = false;
            figura.transform.position += Vector3.right * 3.6f;
            ccU5.enabled = true;
            Physics.SyncTransforms();
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(umbralM5.EstaRehecho, Is.True);

            SignoEnEscena casaPostal = gestor.BuscarSignoEnEscena("casa-postal");
            yield return ResolverEnCuadro(casaPostal, () =>
            {
                ctrl.TrazarPorId("casa-postal", "casa-habitada");
                ctrl.DejarExtremoAbiertoPorId("casa-habitada");
                ctrl.ProponerFormaPorId("casa-abierta");
            });
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            var ccCasa = figura.GetComponent<CharacterController>();
            ccCasa.enabled = false;
            figura.transform.position += Vector3.left * 3.6f;
            ccCasa.enabled = true;
            Physics.SyncTransforms();
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(casaPostal.EstaRehecho, Is.True);
            casaPostal.ZonaActiva.Fijar(7.4f);
            yield return EsperarGestoPropio();
            GrabarPng("juego-entero-10-m5-clave-casa-postal");

            yield return CruzarSalidaCaminando(new Vector3(-4.0f, 0.05f, 144.6f), Vector3.forward, "regreso");

            // ---- REGRESO AL MUELLE (1 captura con los cinco signos reales elegidos) ----
            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso, Is.Not.Null);
            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(5));
            yield return ColocarYAsentar(new Vector3(0.4f, 0.05f, 17.5f), 180f, 8);
            GrabarPng("juego-entero-11-regreso");

            // ---- IMAGEN FINAL (1 captura con la línea tendida sobre el agua y la otra figura) ----
            ActoFinalMuelle actoFinal = regreso.ActoFinal;
            Assert.That(actoFinal, Is.Not.Null);
            yield return ColocarYAsentar(actoFinal.PosicionProtagonistaFinal, 200f, 6);
            camComp.IntentarEncuadrarSigno(actoFinal.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(actoFinal.EjecutarTrazoFinalPorCodigo(), Is.True);
            actoFinal.AvanzarSecuenciaFinal(8.5f);
            for (int i = 0; i < 4; i++) yield return null;
            GrabarPng("juego-entero-12-final");
        }
    }
}
