using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Película del marco del juego (13 capturas): título sobre el muelle vivo con rótulo a pincel,
    /// confirmación, mundos visitados, opciones (general, sonido en francés y controles con scroll y conflicto),
    /// pausa sin aviso visual, aviso visual impreso en el borde durante juego, regreso a lo largo del camino
    /// con cinco signos y con tramos grises, imagen final (trazo y otra figura) y créditos.
    /// Solo se ejecuta con -testFilter PortSemblant.Pruebas.PeliculasMarco.
    /// </summary>
    [Explicit]
    public sealed class PeliculasMarco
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
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            if (!string.IsNullOrEmpty(rutaProgreso) && File.Exists(rutaProgreso)) File.Delete(rutaProgreso);
            if (!string.IsNullOrEmpty(rutaOpciones) && File.Exists(rutaOpciones)) File.Delete(rutaOpciones);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator CapturasMarcoCompleto()
        {
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-pelicula-marco-prog-" + Guid.NewGuid().ToString("N") + ".json");
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-pelicula-marco-opt-" + Guid.NewGuid().ToString("N") + ".json");

            OpcionesDelJuego.Almacen.RutaPersonalizada = rutaOpciones;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            Camera cam = Camera.main;
            if (cam) cam.aspect = 16f / 9f; // Encuadra con la misma proporción con que se graba.
            MenuDePartida menu = gestor.Menu;

            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 24;
            Directory.CreateDirectory("Capturas");

            // Guarda una partida con los cinco signos y los mundos visitados disponibles para Continuar y Mundos visitados.
            DatosDeProgreso progresoCompleto = ConstruirProgreso(1, 2, 3, 4, 5);
            progresoCompleto.RegistrarMundoVisitado("mundo-1");
            progresoCompleto.RegistrarMundoVisitado("regreso");
            gestor.Progreso.Guardar(progresoCompleto);

            ColocarYAsentar(figura, camComp, gestor, hilo, new Vector3(0f, 0.05f, -55.5f), 0f);
            for (int i = 0; i < 4; i++) yield return null;

            // 01. Título sobre la imagen viva del muelle antes del amanecer (hoja irregular y rótulo a pincel).
            menu.MostrarTitulo();
            yield return GrabarConInterfaz(cam, "marco-01-titulo");

            // 02. Confirmación de Empezar de nuevo.
            menu.AbrirConfirmacionNuevo();
            yield return GrabarConInterfaz(cam, "marco-02-confirmar-nuevo");

            // 03. Mundos visitados (todos los mundos recorridos activos y elegibles).
            menu.AbrirMundos();
            yield return GrabarConInterfaz(cam, "marco-03-mundos-visitados");

            // 04. Opciones: pestaña General (español, pestaña activa marcada).
            menu.AbrirOpciones(PestanaOpciones.General);
            yield return GrabarConInterfaz(cam, "marco-04-opciones-general");

            // 05. Opciones: pestaña Sonido en francés y con contraste de tinta alto.
            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Frances, guardar: false);
            OpcionesDelJuego.FijarContrasteDeTinta(ContrasteDeTinta.Alto, guardar: false);
            OpcionesDelJuego.FijarAvisoVisualSimulacro(true, guardar: false);
            OpcionesDelJuego.FijarVolumenes(0.9f, 0.7f, 0.8f, 0.4f, guardar: false);
            menu.OpcionesUi.AbrirPestana(PestanaOpciones.Sonido);
            yield return GrabarConInterfaz(cam, "marco-05-opciones-sonido-fr");

            // 06. Opciones: pestaña Controles con cabecera fija, scroll limpio y aviso de conflicto visible.
            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Espanol, guardar: false);
            OpcionesDelJuego.FijarContrasteDeTinta(ContrasteDeTinta.Normal, guardar: false);
            menu.OpcionesUi.AbrirPestana(PestanaOpciones.Controles);
            menu.OpcionesUi.AplicarReasignacionDirecta(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/w");
            yield return GrabarConInterfaz(cam, "marco-06-opciones-controles");
            OpcionesDelJuego.RestablecerControles(guardar: false);

            // 07. Pausa en el Mercado de Hierro (el aviso visual del simulacro NO aparece en pausa).
            menu.Cerrar();
            OpcionesDelJuego.FijarAvisoVisualSimulacro(true, guardar: false);
            gestor.AvisoSimulacro.FijarInmediato(0.9f);
            ColocarYAsentar(figura, camComp, gestor, hilo, new Vector3(0f, 0.05f, 19.5f), 0f);
            for (int i = 0; i < 4; i++) yield return null;
            menu.AbrirPausa();
            yield return GrabarConInterfaz(cam, "marco-07-pausa");

            // 08. Aviso visual de la melodía del simulacro (barras impresas temblando en el borde del lado del simulacro, sin texto).
            menu.Cerrar();
            ColocarYAsentar(figura, camComp, gestor, hilo, new Vector3(-3.8f, 0.05f, 19.5f), 0f);
            gestor.AvisoSimulacro.FijarInmediato(0.9f);
            gestor.AvisoVisual.RefrescarAhora();
            for (int i = 0; i < 3; i++) yield return null;
            yield return GrabarConInterfaz(cam, "marco-08-aviso-visual-simulacro");
            gestor.AvisoSimulacro.FijarInmediato(0f);
            OpcionesDelJuego.FijarAvisoVisualSimulacro(false, guardar: false);
            gestor.AvisoVisual.RefrescarAhora();

            // 09. Regreso a lo largo del camino con los cinco signos en uso y paleta elegidos y la figura con sus manchas a la vista.
            yield return gestor.IrAMundo("regreso");
            yield return null;
            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso, Is.Not.Null);
            regreso.ReaplicarDesdeProgreso(progresoCompleto);
            ColocarYAsentar(figura, camComp, gestor, hilo, new Vector3(0.4f, 0.05f, 17.5f), 180f);
            for (int i = 0; i < 5; i++) yield return null;
            yield return GrabarConInterfaz(cam, "marco-09-regreso-cinco-signos");

            // 10. Regreso parcial caminando entre tramos grises y tramos en color.
            DatosDeProgreso progresoParcial = ConstruirProgreso(1, 3, 5);
            regreso.ReaplicarDesdeProgreso(progresoParcial);
            ColocarYAsentar(figura, camComp, gestor, hilo, new Vector3(-0.3f, 0.05f, 3.0f), 180f);
            for (int i = 0; i < 5; i++) yield return null;
            yield return GrabarConInterfaz(cam, "marco-10-regreso-parcial-gris");

            // 11. Imagen final: cartel en blanco luminoso a un lado, agua abierta al otro, protagonista de espaldas en el borde y bolardo.
            regreso.ReaplicarDesdeProgreso(progresoCompleto);
            ActoFinalMuelle actoFinal = regreso.ActoFinal;
            ColocarYAsentar(figura, camComp, gestor, hilo, actoFinal.PosicionProtagonistaFinal, 200f);
            camComp.IntentarEncuadrarSigno(actoFinal.Encuadrable, inmediato: true);
            for (int i = 0; i < 4; i++) yield return null;
            yield return GrabarConInterfaz(cam, "marco-11-imagen-final-trazo");

            // 12. Imagen final tras atar la línea larga al muelle y soltarla sobre el agua: otra figura acercándose (8,5 s de 12 s).
            Assert.That(actoFinal.EjecutarTrazoFinalPorCodigo(), Is.True);
            actoFinal.AvanzarSecuenciaFinal(8.5f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return GrabarConInterfaz(cam, "marco-12-imagen-final-otra-figura");

            // 13. Créditos sobre papel con rótulo a pincel y declaración de IA tras el fundido final.
            for (int i = 0; i < 16 && actoFinal.Estado != EstadoActoFinal.Completado; i++)
            {
                actoFinal.AvanzarSecuenciaFinal(0.5f);
                yield return null;
            }
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));
            yield return GrabarConInterfaz(cam, "marco-13-creditos");
        }

        static void ColocarYAsentar(
            MovimientoFigura figura, CamaraCompuesta camComp, GestorDeMundo gestor,
            HiloDeTinta hilo, Vector3 pos, float giroY)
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
        }

        internal static IEnumerator GrabarConInterfaz(Camera cam, string nombre)
        {
            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            var estadosCanvas = new List<(Canvas c, RenderMode modo, Camera camPrev, float distPrev)>();
            float nearPrev = cam.nearClipPlane;
            try
            {
                cam.nearClipPlane = 0.1f;
                cam.targetTexture = rt;

                Canvas[] lienzos = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                for (int i = 0; i < lienzos.Length; i++)
                {
                    Canvas c = lienzos[i];
                    if (!c || !c.isRootCanvas || !c.isActiveAndEnabled) continue;
                    estadosCanvas.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 0.25f + Mathf.Clamp(100 - c.sortingOrder, 0, 100) * 0.001f;
                }

                Canvas.ForceUpdateCanvases();
                yield return null;
                Canvas.ForceUpdateCanvases();

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"Capturas/{nombre}.png", tex.EncodeToPNG());
            }
            finally
            {
                for (int i = 0; i < estadosCanvas.Count; i++)
                {
                    var st = estadosCanvas[i];
                    if (!st.c) continue;
                    st.c.renderMode = st.modo;
                    st.c.worldCamera = st.camPrev;
                    st.c.planeDistance = st.distPrev;
                }
                cam.targetTexture = null;
                cam.nearClipPlane = nearPrev;
                Canvas.ForceUpdateCanvases();
                Object.Destroy(tex);
                Object.Destroy(rt);
            }
        }

        static DatosDeProgreso ConstruirProgreso(params int[] ordenes)
        {
            var datos = new DatosDeProgreso { mundoActual = "regreso", definicionFigura = 1f };
            for (int i = 0; i < ordenes.Length; i++)
            {
                int o = ordenes[i];
                var def = PaletasDeRegreso.ObtenerDefinicion(o);
                bool usarB = o is 1 or 3;
                Color[] paleta = usarB ? def.PaletaUsoB : def.PaletaUsoA;
                datos.RegistrarMundoCompletado(def.IdMundo);
                datos.RegistrarManchaDeMundo(def.IdMundo, o, paleta[0]);
                datos.RegistrarSignoRehecho(new SignoGuardado
                {
                    idMundo = def.IdMundo,
                    idSigno = def.AliasSignoClave[0],
                    forma = "forma-" + o,
                    idCosa = "cosa-" + o,
                    idPersona = usarB ? def.PalabrasUsoB[0] : "uso-a-" + o,
                    paleta = usarB ? def.PalabrasUsoB[0] : "paleta-a-" + o,
                    esSignoClave = true,
                    paletaColores = (Color[])paleta.Clone(),
                });
            }
            return datos;
        }
    }
}