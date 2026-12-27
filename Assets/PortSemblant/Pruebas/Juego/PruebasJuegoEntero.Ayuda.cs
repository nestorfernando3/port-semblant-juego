using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    public sealed partial class PruebasJuegoEntero
    {
        IEnumerator CargarJuegoConProgreso()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaProgreso;
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        IEnumerator CerrarYContinuarPartida(Keyboard desdeTituloConTeclado = null, Gamepad desdeTituloConMando = null)
        {
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True, "Debe existir guardado en disco antes de continuar.");

            if (desdeTituloConTeclado != null || desdeTituloConMando != null)
            {
                gestor.Menu.MostrarTitulo();
                yield return null;
                Assert.That(gestor.Menu.BotonContinuarVisible, Is.True, "Continuar debe aparecer en el título con guardado.");
                if (desdeTituloConTeclado != null)
                    entrada.PressAndRelease(desdeTituloConTeclado.enterKey);
                else
                    entrada.PressAndRelease(desdeTituloConMando.buttonSouth);
                yield return null;
                yield return new WaitUntil(() => !gestor.Menu.Abierto && !gestor.EnTransicionDeMundo);
                yield return null;
            }
            else
            {
                yield return gestor.ContinuarYEsperar();
                yield return null;
            }
        }

        static void MoverFiguraA(MovimientoFigura figura, Vector3 destino)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            figura.transform.position = destino;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo)
        {
            Vector3 destino = signo.Encuadrable.CentroActivacionMundo;
            destino.y = signo.transform.position.y + 0.05f;
            MoverFiguraA(figura, destino);
        }

        // ---- Entradas de ratón y teclado ----

        IEnumerator AcercarYEncuadrarConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, SignoEnEscena signo)
        {
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, signo);
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return null;
            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, $"No encuadró {signo.name} con teclado.");
        }

        IEnumerator ArrastrarConRaton(ControladorDeGramatica ctrl, Mouse raton, string idA, string idB)
        {
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idA, false, out Vector2 posA), Is.True, $"No se halló {idA} en pantalla.");
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idB, false, out Vector2 posB), Is.True, $"No se halló {idB} en pantalla.");
            yield return ArrastrarPantallaConRaton(raton, posA, posB);
        }

        IEnumerator ArrastrarAlVacioConRaton(ControladorDeGramatica ctrl, Mouse raton, string idOrigen)
        {
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idOrigen, false, out Vector2 posA), Is.True, $"No se halló {idOrigen}.");
            Assert.That(ctrl.ObtenerPosicionEnPantalla(ControladorDeGramatica.IdExtremoAbierto, false, out Vector2 posLibre), Is.True,
                "No se halló el extremo abierto en pantalla.");
            yield return ArrastrarPantallaConRaton(raton, posA, posLibre);
        }

        IEnumerator ArrastrarPantallaConRaton(Mouse raton, Vector2 posA, Vector2 posB)
        {
            entrada.Set(raton.position, posA);
            entrada.Set(raton.delta, new Vector2(2f, 0f));
            yield return null;
            entrada.Press(raton.leftButton);
            yield return null;

            Vector2 medio = Vector2.Lerp(posA, posB, 0.5f);
            entrada.Set(raton.position, medio);
            entrada.Set(raton.delta, medio - posA);
            yield return null;

            entrada.Set(raton.position, posB);
            entrada.Set(raton.delta, posB - medio);
            yield return null;

            entrada.Release(raton.leftButton);
            yield return null;
        }

        IEnumerator PulsarFormaConRaton(ControladorDeGramatica ctrl, Mouse raton, string idForma)
        {
            yield return null;
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idForma, true, out Vector2 pos), Is.True, $"No se halló la forma {idForma}.");
            entrada.Set(raton.position, pos);
            entrada.Set(raton.delta, new Vector2(1f, 0f));
            yield return null;
            entrada.PressAndRelease(raton.leftButton);
            yield return null;
        }

        IEnumerator SoltarConTeclado(Keyboard teclado, CamaraCompuesta cam)
        {
            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;
        }

        IEnumerator CaminarEnDireccionConTeclado(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Vector3 dirMundo, float metros)
        {
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 inicio = figura.transform.position;

            for (int tramo = 0; tramo < 12; tramo++)
            {
                Vector3 recorrido = figura.transform.position - inicio;
                recorrido.y = 0f;
                if (recorrido.magnitude >= metros) yield break;

                cam.Actualizar(0f, inmediato: true);
                Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
                var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
                var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
                if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

                if (teclaX != null) entrada.Press(teclaX);
                if (teclaZ != null) entrada.Press(teclaZ);
                for (int f = 0; f < 16; f++)
                {
                    yield return null;
                    Vector3 d = figura.transform.position - inicio;
                    d.y = 0f;
                    if (d.magnitude >= metros) break;
                }
                if (teclaX != null) entrada.Release(teclaX);
                if (teclaZ != null) entrada.Release(teclaZ);
                yield return null;
            }
        }

        IEnumerator CruzarSalidaConTeclado(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor,
            Vector3 posInicio, Vector3 dirMundo, string idMundoDestino)
        {
            cam.CancelarCelebracion();
            MoverFiguraA(figura, posInicio);
            cam.Actualizar(0f, inmediato: true);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
            var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
            var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
            if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

            if (teclaX != null) entrada.Press(teclaX);
            if (teclaZ != null) entrada.Press(teclaZ);
            for (int i = 0; i < 180 && !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo != idMundoDestino; i++)
                yield return null;
            if (teclaX != null) entrada.Release(teclaX);
            if (teclaZ != null) entrada.Release(teclaZ);

            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == idMundoDestino);
            yield return null;
        }

        // ---- Entradas de mando ----

        IEnumerator AcercarYEncuadrarConMando(MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, SignoEnEscena signo)
        {
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, signo);
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return null;
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, $"No encuadró {signo.name} con mando.");
        }

        IEnumerator NavegarMandoHasta(ControladorDeGramatica ctrl, Gamepad mando, string idDestino, bool esForma)
        {
            for (int intento = 0; intento < 24; intento++)
            {
                if (ctrl.CandidatoEnfocadoId == idDestino && ctrl.CandidatoEnfocadoEsForma == esForma)
                    yield break;

                Assert.That(ctrl.ObtenerPosicionEnPantalla(idDestino, esForma, out Vector2 dest), Is.True,
                    $"No se halló {idDestino} (forma={esForma}) en pantalla.");
                ctrl.ObtenerPosicionEnPantalla(ctrl.CandidatoEnfocadoId, ctrl.CandidatoEnfocadoEsForma, out Vector2 orig);
                Vector2 dir = (dest - orig).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;

                bool cardinal = Mathf.Abs(dir.x) > 0.85f || Mathf.Abs(dir.y) > 0.85f;
                if (cardinal)
                {
                    var boton = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)
                        ? (dir.x >= 0f ? mando.dpad.right : mando.dpad.left)
                        : (dir.y >= 0f ? mando.dpad.up : mando.dpad.down);
                    entrada.Press(boton);
                    yield return null;
                    entrada.Release(boton);
                }
                else
                {
                    entrada.Set(mando.rightStick, dir);
                    yield return null;
                    entrada.Set(mando.rightStick, Vector2.zero);
                }
                yield return null;
            }
            Assert.Fail($"El mando no alcanzó {idDestino} (actual: {ctrl.CandidatoEnfocadoId}).");
        }

        IEnumerator VincularConMando(ControladorDeGramatica ctrl, Gamepad mando, string idA, string idB)
        {
            yield return NavegarMandoHasta(ctrl, mando, idA, false);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            yield return NavegarMandoHasta(ctrl, mando, idB, false);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
        }

        IEnumerator ElegirFormaConMando(ControladorDeGramatica ctrl, Gamepad mando, string idForma)
        {
            yield return null;
            yield return NavegarMandoHasta(ctrl, mando, idForma, true);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
        }

        IEnumerator SoltarConMando(Gamepad mando, CamaraCompuesta cam)
        {
            entrada.Set(mando.leftStick, Vector2.up);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Set(mando.leftStick, Vector2.zero);
            yield return null;
        }

        IEnumerator CaminarEnDireccionConMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, Vector3 dirMundo, float metros)
        {
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 inicio = figura.transform.position;

            for (int tramo = 0; tramo < 12; tramo++)
            {
                Vector3 recorrido = figura.transform.position - inicio;
                recorrido.y = 0f;
                if (recorrido.magnitude >= metros) yield break;

                cam.Actualizar(0f, inmediato: true);
                Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
                Vector2 palanca = new Vector2(local.x, local.z).normalized;

                entrada.Set(mando.leftStick, palanca);
                for (int f = 0; f < 16; f++)
                {
                    yield return null;
                    Vector3 d = figura.transform.position - inicio;
                    d.y = 0f;
                    if (d.magnitude >= metros) break;
                }
                entrada.Set(mando.leftStick, Vector2.zero);
                yield return null;
            }
        }

        IEnumerator CruzarSalidaConMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor,
            Vector3 posInicio, Vector3 dirMundo, string idMundoDestino)
        {
            cam.CancelarCelebracion();
            MoverFiguraA(figura, posInicio);
            cam.Actualizar(0f, inmediato: true);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
            Vector2 palanca = new Vector2(local.x, local.z).normalized;

            entrada.Set(mando.leftStick, palanca);
            for (int i = 0; i < 180 && !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo != idMundoDestino; i++)
                yield return null;
            entrada.Set(mando.leftStick, Vector2.zero);

            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == idMundoDestino);
            yield return null;
        }

        // ---- Secuencias de signos reales por mundo ----

        IEnumerator CompletarSignoDistinguirRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string idSigno, string idCosa, string idPersona, string idForma)
        {
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, signo);
            yield return ArrastrarConRaton(gestor.Controlador, raton, idSigno, idCosa);
            yield return ArrastrarConRaton(gestor.Controlador, raton, idCosa, idPersona);
            yield return PulsarFormaConRaton(gestor.Controlador, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(signo.EstaRehecho, Is.True, $"No se rehízo {idSigno} con ratón.");
        }

        IEnumerator CompletarSignoDistinguirMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string idSigno, string idCosa, string idPersona, string idForma)
        {
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            yield return AcercarYEncuadrarConMando(figura, cam, mando, signo);
            yield return VincularConMando(gestor.Controlador, mando, idSigno, idCosa);
            yield return VincularConMando(gestor.Controlador, mando, idCosa, idPersona);
            yield return ElegirFormaConMando(gestor.Controlador, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(signo.EstaRehecho, Is.True, $"No se rehízo {idSigno} con mando.");
        }

        IEnumerator CompletarUmbralHuellasRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-huellas", "huella-pintura-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-pintura-1", "huella-pintura-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "umbral-huellas", "quien-repinta");
            yield return PulsarFormaConRaton(ctrl, raton, "trazo-fresco");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralHuellasMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-huellas", "huella-pintura-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "huella-pintura-1", "huella-pintura-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "umbral-huellas", "quien-repinta");
            yield return ElegirFormaConMando(ctrl, mando, "trazo-fresco");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralEscaparateRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-escaparate");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "parte-reflejo-trastienda");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "parte-reflejo-bastidor");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "quien-limpia-cristal");
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralEscaparateMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-escaparate");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-escaparate", "parte-reflejo-trastienda");
            yield return VincularConMando(ctrl, mando, "umbral-escaparate", "parte-reflejo-bastidor");
            yield return VincularConMando(ctrl, mando, "umbral-escaparate", "quien-limpia-cristal");
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralBancoRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "nombre-placa-oficial");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-placa-oficial", "respaldo-placa-banco");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "nombre-banco-vecinos");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-banco-vecinos", "respaldo-nombre-banco");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "quien-usa-banco");
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralBancoMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-banco", "nombre-placa-oficial");
            yield return VincularConMando(ctrl, mando, "nombre-placa-oficial", "respaldo-placa-banco");
            yield return VincularConMando(ctrl, mando, "umbral-banco", "nombre-banco-vecinos");
            yield return VincularConMando(ctrl, mando, "nombre-banco-vecinos", "respaldo-nombre-banco");
            yield return VincularConMando(ctrl, mando, "umbral-banco", "quien-usa-banco");
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralFachadaRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-fachada", "postal-copia-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "postal-copia-1", "postal-copia-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "muro-de-fachada");
            yield return PulsarFormaConRaton(ctrl, raton, "hilo-abierto");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return CaminarEnDireccionConTeclado(figura, cam, teclado, Vector3.right, 3.6f);
            yield return null;
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarUmbralFachadaMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-fachada", "postal-copia-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "postal-copia-1", "postal-copia-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "muro-de-fachada", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "casa-abierta");
            yield return SoltarConMando(mando, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return CaminarEnDireccionConMando(figura, cam, mando, Vector3.right, 3.6f);
            yield return null;
            Assert.That(umbral.EstaRehecho, Is.True);
        }

        IEnumerator CompletarDesarrolloCajasRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton, GestorDeMundo gestor)
        {
            SignoEnEscena cajas = gestor.BuscarSignoEnEscena("desarrollo-cajas");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, cajas);
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-cajas", "huella-melaza");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-melaza", "huella-sal");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-sal", "huella-tierra");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-cajas", "quien-estiba-cajas");
            yield return PulsarFormaConRaton(ctrl, raton, "carga-mar-sal");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(cajas.EstaRehecho, Is.True);
        }

        IEnumerator CompletarDesarrolloCajasMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            SignoEnEscena cajas = gestor.BuscarSignoEnEscena("desarrollo-cajas");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, cajas);
            yield return VincularConMando(ctrl, mando, "desarrollo-cajas", "huella-melaza");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "huella-melaza", "huella-sal");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "huella-sal", "huella-tierra");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "desarrollo-cajas", "quien-estiba-cajas");
            yield return ElegirFormaConMando(ctrl, mando, "carga-mar-sal");
            yield return SoltarConMando(mando, cam);
            Assert.That(cajas.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveCafeRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string idPersona, string idForma)
        {
            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, cafe);
            yield return ArrastrarConRaton(ctrl, raton, "clave-saco-cafe", "huella-mano");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-mano", "huella-polvo-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-polvo-1", "huella-polvo-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "clave-saco-cafe", idPersona);
            yield return PulsarFormaConRaton(ctrl, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(cafe.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveCafeMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string idPersona, string idForma)
        {
            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, cafe);
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", "huella-mano");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "huella-mano", "huella-polvo-1");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "huella-polvo-1", "huella-polvo-2");
            cam.Actualizar(0f, inmediato: true); yield return null;
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", idPersona);
            yield return ElegirFormaConMando(ctrl, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(cafe.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClavePostalRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string parteA, string parteB, string idPersona, string idForma)
        {
            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, postal);
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", parteA);
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", parteB);
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", idPersona);
            yield return PulsarFormaConRaton(ctrl, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(postal.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClavePostalMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string parteA, string parteB, string idPersona, string idForma)
        {
            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, postal);
            yield return VincularConMando(ctrl, mando, "postal-vendedora", parteA);
            yield return VincularConMando(ctrl, mando, "postal-vendedora", parteB);
            yield return VincularConMando(ctrl, mando, "postal-vendedora", idPersona);
            yield return ElegirFormaConMando(ctrl, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(postal.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveNombreCiudadRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string idPersona, string idForma)
        {
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, clave);
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-port-semblant", "respaldo-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", idPersona);
            yield return PulsarFormaConRaton(ctrl, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(clave.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveNombreCiudadMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string idPersona, string idForma)
        {
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, clave);
            yield return VincularConMando(ctrl, mando, "nombre-ciudad", "nombre-port-semblant");
            yield return VincularConMando(ctrl, mando, "nombre-port-semblant", "respaldo-port-semblant");
            yield return VincularConMando(ctrl, mando, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return VincularConMando(ctrl, mando, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return VincularConMando(ctrl, mando, "nombre-ciudad", idPersona);
            yield return ElegirFormaConMando(ctrl, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(clave.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveCasaPostalRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string idForma, Vector3 dirApartarse)
        {
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, clave);
            yield return ArrastrarConRaton(ctrl, raton, "casa-postal", "casa-habitada");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "casa-habitada");
            yield return PulsarFormaConRaton(ctrl, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return CaminarEnDireccionConTeclado(figura, cam, teclado, dirApartarse, 3.6f);
            yield return null;
            Assert.That(clave.EstaRehecho, Is.True);
        }

        IEnumerator CompletarClaveCasaPostalMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string idForma, Vector3 dirApartarse)
        {
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return AcercarYEncuadrarConMando(figura, cam, mando, clave);
            yield return VincularConMando(ctrl, mando, "casa-postal", "casa-habitada");
            yield return VincularConMando(ctrl, mando, "casa-habitada", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return CaminarEnDireccionConMando(figura, cam, mando, dirApartarse, 3.6f);
            yield return null;
            Assert.That(clave.EstaRehecho, Is.True);
        }

        IEnumerator ResolverSignoRapido(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor,
            string idSigno, Action trazar)
        {
            SignoEnEscena s = gestor.BuscarSignoEnEscena(idSigno);
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, s);
            cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
            yield return null;
            trazar();
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(s.EstaRehecho, Is.True, $"No se pudo resolver {idSigno} en orden alternativo.");
        }

        IEnumerator ResolverSignoDudarRapido(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor,
            string idSigno, Vector3 dirApartarse, Action trazar)
        {
            SignoEnEscena s = gestor.BuscarSignoEnEscena(idSigno);
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, s);
            cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
            yield return null;
            trazar();
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(gestor.Controlador.EstaEsperandoApartarse, Is.True);
            yield return CaminarEnDireccionConTeclado(figura, cam, teclado, dirApartarse, 3.6f);
            yield return null;
            Assert.That(s.EstaRehecho, Is.True, $"No se pudo resolver {idSigno} en Dudar.");
        }

        // ---- Comprobaciones comunes ----

        static void VerificarEscenasActivas(string[] cargadas, string[] descargadas)
        {
            for (int i = 0; i < cargadas.Length; i++)
                Assert.That(SceneManager.GetSceneByName(cargadas[i]).isLoaded, Is.True,
                    $"La escena '{cargadas[i]}' debería estar cargada.");
            for (int i = 0; i < descargadas.Length; i++)
                Assert.That(SceneManager.GetSceneByName(descargadas[i]).isLoaded, Is.False,
                    $"La escena '{descargadas[i]}' debería haberse descargado.");
        }

        static void VerificarProgresoYFigura(GestorDeMundo gestor, int mundosCompletados, string idUltimoMundo, Color pigmentoEsperado)
        {
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True, "Debe existir guardado automático tras cada mundo.");
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(mundosCompletados * 0.2f).Within(0.001f),
                $"La definición tras {mundosCompletados} mundo(s) debe ser {mundosCompletados * 0.2f:F1}.");
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(mundosCompletados),
                $"La figura debe llevar {mundosCompletados} mancha(s).");
            Assert.That(gestor.Figura.CirculoCabezaAbierto, Is.True);
            Assert.That(gestor.Figura.TryObtenerManchaDeMundo(idUltimoMundo, out Color mancha), Is.True,
                $"Falta la mancha de '{idUltimoMundo}' en la figura.");
            Assert.That(Vector4.Distance(mancha, pigmentoEsperado), Is.LessThan(0.08f),
                $"La mancha de '{idUltimoMundo}' no coincide con el uso elegido.");
        }

        static Color ObtenerPigmentoUso(GestorDeMundo gestor, string idMundo, string idSigno, string idPersona)
        {
            DatosDeMundo dm = gestor.BuscarDatosDeMundoPorId(idMundo);
            UsoDato uso = dm ? dm.BuscarSigno(idSigno)?.BuscarUso(idPersona) : null;
            Assert.That(uso, Is.Not.Null, $"No se encontró uso '{idPersona}' en '{idMundo}/{idSigno}'.");
            return uso.pigmentoFigura;
        }

        static Color[] ObtenerPaletaUso(GestorDeMundo gestor, string idMundo, string idSigno, string idPersona)
        {
            DatosDeMundo dm = gestor.BuscarDatosDeMundoPorId(idMundo);
            UsoDato uso = dm ? dm.BuscarSigno(idSigno)?.BuscarUso(idPersona) : null;
            Assert.That(uso, Is.Not.Null);
            return uso.paleta;
        }

        static void VerificarPaletaCercana(Color[] actual, Color[] esperada, string contexto)
        {
            Assert.That(actual, Is.Not.Null, $"Paleta nula en {contexto}.");
            Assert.That(actual.Length, Is.GreaterThanOrEqualTo(4), $"Paleta incompleta en {contexto}.");
            Assert.That(Vector4.Distance(actual[0], esperada[0]), Is.LessThan(0.08f),
                $"El pigmento principal en {contexto} no coincide con la paleta elegida.");
        }

        static void VerificarTramosDeRegreso(ControladorDeRegreso regreso, GestorDeMundo gestor, bool usoB, string[] formasEsperadas)
        {
            TecnicaDeColor[] tecnicas =
            {
                TecnicaDeColor.Acuarela,
                TecnicaDeColor.AcuarelaConTintaCorrida,
                TecnicaDeColor.Acrilico,
                TecnicaDeColor.AcrilicoDenso,
                TecnicaDeColor.Oleo,
            };
            string[] signosClave = { "seco", "clave-saco-cafe", "postal-vendedora", "nombre-ciudad", "casa-postal" };
            string[] personasA = { "quien-seca", "quien-cultiva", "la-vendedora", "quien-cuida-biblioteca", "quienes-habitan" };
            string[] personasB = { "quien-pesca", "quien-carga", "taller-telon", "quien-canta-plaza", "fiesta-calle" };

            for (int orden = 1; orden <= 5; orden++)
            {
                TramoDeRegreso tramo = regreso.BuscarTramo(orden);
                Assert.That(tramo, Is.Not.Null, $"Falta TramoDeRegreso del mundo {orden}.");
                Assert.That(tramo.TieneColor, Is.True);
                Assert.That(tramo.IndiceUsoAplicado, Is.EqualTo(usoB ? 1 : 0),
                    $"El tramo {orden} del regreso no refleja el uso elegido.");
                Assert.That(tramo.TecnicaAplicada, Is.EqualTo(tecnicas[orden - 1]),
                    $"El tramo {orden} del regreso no usa la técnica de su mundo.");
                Assert.That(tramo.FormaAplicada, Is.EqualTo(formasEsperadas[orden - 1]),
                    $"El tramo {orden} del regreso no refleja la forma elegida.");

                string persona = usoB ? personasB[orden - 1] : personasA[orden - 1];
                VerificarPaletaCercana(tramo.PaletaAplicada,
                    ObtenerPaletaUso(gestor, $"mundo-{orden}", signosClave[orden - 1], persona),
                    $"Tramo regreso mundo {orden}");

                if (tramo.HabitantesUsoA.Count > 0 || tramo.HabitantesUsoB.Count > 0)
                {
                    var activos = usoB ? tramo.HabitantesUsoB : tramo.HabitantesUsoA;
                    var inactivos = usoB ? tramo.HabitantesUsoA : tramo.HabitantesUsoB;
                    for (int i = 0; i < activos.Count; i++)
                        if (activos[i]) Assert.That(activos[i].EnGestoPropio, Is.True);
                    for (int i = 0; i < inactivos.Count; i++)
                        if (inactivos[i]) Assert.That(inactivos[i].EnGestoPropio, Is.False);
                }
            }
        }

        static void VerificarHiloLimpioSinCruzarTorso(FiguraEterea figura)
        {
            HiloDeTinta hilo = figura ? figura.GetComponentInChildren<HiloDeTinta>() : null;
            Assert.That(hilo, Is.Not.Null);
            LineRenderer lr = hilo.GetComponent<LineRenderer>();
            Assert.That(lr, Is.Not.Null);
            Assert.That(lr.positionCount, GreaterThanOrEqual(8));

            Vector3 centro = figura.transform.position;
            Vector3 derecha = figura.transform.right;
            derecha.y = 0f;
            derecha.Normalize();

            var puntos = new Vector3[lr.positionCount];
            lr.GetPositions(puntos);
            for (int i = 2; i < puntos.Length; i++)
            {
                Vector3 d = puntos[i] - centro;
                float distHoriz = new Vector2(d.x, d.z).magnitude;
                if (puntos[i].y >= centro.y + 0.05f && puntos[i].y <= centro.y + 1.65f)
                {
                    Assert.That(distHoriz, Is.GreaterThanOrEqualTo(0.36f),
                        $"El punto {i} del hilo final invade el torso de la protagonista.");
                }
                Assert.That(Vector3.Dot(new Vector3(d.x, 0f, d.z), derecha), Is.GreaterThan(-0.18f),
                    $"El punto {i} del hilo final cruza hacia el lado opuesto del torso.");
            }
        }

        static NUnit.Framework.Constraints.GreaterThanOrEqualConstraint GreaterThanOrEqual(int n) =>
            Is.GreaterThanOrEqualTo(n);

        static IEnumerator AvanzarFinalHastaCreditos(ActoFinalMuelle actoFinal, MenuDePartida menu)
        {
            for (int i = 0; i < 40 && actoFinal.Estado != EstadoActoFinal.Completado; i++)
            {
                actoFinal.AvanzarSecuenciaFinal(0.5f);
                yield return null;
            }
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Completado));
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));
        }

        static void VerificarAutorEnCreditos(MenuDePartida menu)
        {
            bool tieneAutor = menu.CreditosUi.Columna.GetComponentsInChildren<UnityEngine.UI.Text>(true)
                .Any(t => t && t.text.Contains("Néstor De León Llanos"));
            Assert.That(tieneAutor, Is.True, "Los créditos deben nombrar a Néstor De León Llanos como autor.");
        }

        static IEnumerator ComprobarTramoSinCaidaNiEncierro(
            MovimientoFigura figura, CamaraCompuesta cam, string etiqueta,
            Vector3 puntoInicio, Vector3[] direccionesBorde, Vector3 dirRegreso, float sueloMinimo)
        {
            cam.CancelarCelebracion();
            MoverFiguraA(figura, puntoInicio);
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            Vector3[] ochoDirecciones =
            {
                dirRegreso.normalized,
                Vector3.forward,
                Vector3.back,
                Vector3.right,
                Vector3.left,
                new Vector3(1f, 0f, 1f).normalized,
                new Vector3(-1f, 0f, 1f).normalized,
                new Vector3(1f, 0f, -1f).normalized,
                new Vector3(-1f, 0f, -1f).normalized,
            };

            for (int d = 0; d < direccionesBorde.Length; d++)
            {
                Vector3 dir = direccionesBorde[d];
                dir.y = 0f;
                dir.Normalize();

                for (int paso = 0; paso < 45; paso++)
                {
                    Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dir;
                    figura.Avanzar(new Vector2(local.x, local.z).normalized, 1f / 30f);
                    Assert.That(figura.transform.position.y, Is.GreaterThanOrEqualTo(sueloMinimo),
                        $"La figura cayó fuera del suelo en {etiqueta} al avanzar hacia {dir}.");
                }

                Vector3 trasBorde = figura.transform.position;
                bool logroSalir = false;
                float mejorDistancia = 0f;

                for (int e = 0; e < ochoDirecciones.Length; e++)
                {
                    MoverFiguraA(figura, trasBorde);
                    cam.Actualizar(0f, inmediato: true);
                    Vector3 escape = ochoDirecciones[e];
                    escape.y = 0f;
                    if (escape.sqrMagnitude < 0.01f) continue;
                    escape.Normalize();

                    for (int paso = 0; paso < 36; paso++)
                    {
                        Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * escape;
                        figura.Avanzar(new Vector2(local.x, local.z).normalized, 1f / 30f);
                        Assert.That(figura.transform.position.y, Is.GreaterThanOrEqualTo(sueloMinimo),
                            $"La figura cayó al salir del borde en {etiqueta} hacia {escape}.");
                    }

                    float mov = Vector3.Distance(
                        new Vector3(trasBorde.x, 0f, trasBorde.z),
                        new Vector3(figura.transform.position.x, 0f, figura.transform.position.z));
                    if (mov > mejorDistancia) mejorDistancia = mov;
                    if (mov > 0.6f)
                    {
                        logroSalir = true;
                        break;
                    }
                }

                Assert.That(logroSalir, Is.True,
                    $"La figura quedó encerrada en {etiqueta} en {trasBorde} tras empujar hacia {dir} (máximo avance en 8 direcciones: {mejorDistancia:F2} m).");

                MoverFiguraA(figura, puntoInicio);
                cam.Actualizar(0f, inmediato: true);
                yield return null;
            }
        }

        // ---- Recorrido completo a pie (sin recolocar nunca la figura) ----

        static IEnumerator CaminarAPiePorRuta(
            MovimientoFigura figura, CamaraCompuesta cam, string etiqueta,
            Vector3[] puntos, Func<bool> detenerSi = null)
        {
            for (int i = 0; i < puntos.Length; i++)
            {
                if (detenerSi != null && detenerSi()) yield break;
                yield return CaminarAPieHasta(figura, cam, puntos[i], etiqueta, detenerSi);
            }
        }

        static IEnumerator CaminarAPieHasta(
            MovimientoFigura figura, CamaraCompuesta cam, Vector3 objetivo, string etiqueta,
            Func<bool> detenerSi = null)
        {
            const float dt = 1f / 30f;
            const float limiteParadaSegundos = 2.0f;
            float tiempoParada = 0f;
            float giroPrevio = cam.GiroBaseMovimiento;

            for (int paso = 0; paso < 1600; paso++)
            {
                if (detenerSi != null && detenerSi()) break;

                Vector3 pos = figura.transform.position;
                Vector3 delta = objetivo - pos;
                delta.y = 0f;
                if (delta.magnitude <= 0.55f) break;

                // Tras un corte de encuadre, suelta la referencia anclada de MovimientoFigura para alinear la dirección.
                float giroActual = cam.GiroBaseMovimiento;
                if (Mathf.Abs(Mathf.DeltaAngle(giroPrevio, giroActual)) > 8f)
                {
                    figura.Avanzar(Vector2.zero, dt);
                    giroPrevio = giroActual;
                }

                Vector3 local = Quaternion.Euler(0f, -giroActual, 0f) * delta.normalized;
                figura.Avanzar(new Vector2(local.x, local.z).normalized, dt);
                cam.Actualizar(dt, inmediato: false);

                Vector3 despues = figura.transform.position;
                float avanzado = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(despues.x, despues.z));
                tiempoParada = avanzado < 0.015f ? tiempoParada + dt : 0f;
                Assert.That(tiempoParada, Is.LessThanOrEqualTo(limiteParadaSegundos),
                    $"La figura se quedó parada más de 2 s simulados en {etiqueta} en {despues} rumbo a {objetivo}.");

                if ((paso & 3) == 3) yield return null;
            }

            figura.Avanzar(Vector2.zero, dt);
            yield return null;
        }

        static IEnumerator CaminarAPieYEncuadrarSigno(
            MovimientoFigura figura, CamaraCompuesta cam, GestorDeMundo gestor,
            string idSigno, string etiqueta, Vector3[] pasosIntermedios)
        {
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            Assert.That(signo, Is.Not.Null, $"Falta el signo '{idSigno}' en {etiqueta}.");
            cam.CancelarCelebracion();

            if (pasosIntermedios is { Length: > 0 })
                yield return CaminarAPiePorRuta(figura, cam, $"{etiqueta}/{idSigno}", pasosIntermedios);
            yield return CaminarAPieHasta(figura, cam, signo.Encuadrable.CentroActivacionMundo, $"{etiqueta}/{idSigno}");

            cam.Actualizar(0f, inmediato: true);
            yield return null;
            bool encuadro = cam.IntentarEncuadrarSigno(null, inmediato: true);
            Assert.That(encuadro, Is.True, $"Al llegar a pie a '{idSigno}' ({etiqueta}) no se pudo encuadrar el signo.");
            Assert.That(cam.SignoActual, Is.EqualTo(signo.Encuadrable),
                $"Al llegar a pie a '{idSigno}' ({etiqueta}) se encuadró '{cam.SignoActual?.name}' en su lugar.");
        }

        static IEnumerator CaminarAPieYResolverSigno(
            MovimientoFigura figura, CamaraCompuesta cam, GestorDeMundo gestor,
            string idSigno, string etiqueta, Vector3[] pasosIntermedios, Action trazar)
        {
            yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, idSigno, etiqueta, pasosIntermedios);
            trazar();
            yield return null;
            yield return SoltarCaminandoConAvanzar(figura, cam, gestor.Controlador);
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            Assert.That(signo.EstaRehecho, Is.True, $"El signo '{idSigno}' ({etiqueta}) no quedó rehecho tras caminar a él.");
        }

        static IEnumerator CaminarAPieYResolverSignoDudar(
            MovimientoFigura figura, CamaraCompuesta cam, GestorDeMundo gestor,
            string idSigno, string etiqueta, Vector3[] pasosIntermedios, Vector3 puntoApartarse, Action trazar)
        {
            yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, idSigno, etiqueta, pasosIntermedios);
            trazar();
            yield return null;
            yield return SoltarCaminandoConAvanzar(figura, cam, gestor.Controlador);
            Assert.That(gestor.Controlador.EstaEsperandoApartarse, Is.True);
            yield return CaminarAPieHasta(figura, cam, puntoApartarse, $"{etiqueta}/{idSigno}/apartarse");
            yield return null;
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            Assert.That(signo.EstaRehecho, Is.True, $"El signo '{idSigno}' ({etiqueta}) no se resolvió al apartarse a pie.");
        }

        static IEnumerator SoltarCaminandoConAvanzar(MovimientoFigura figura, CamaraCompuesta cam, ControladorDeGramatica ctrl)
        {
            const float dt = 1f / 30f;
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++)
            {
                figura.Avanzar(Vector2.up, dt);
                yield return null;
                if (ctrl.AbsorcionVisible) break;
            }
            figura.Avanzar(Vector2.zero, dt);
            yield return null;
        }

        static IEnumerator CaminarAPieYCruzarSalida(
            MovimientoFigura figura, CamaraCompuesta cam, GestorDeMundo gestor,
            string etiqueta, Vector3[] rutaSalida, string idMundoDestino)
        {
            Assert.That(gestor.SalidaActiva, Is.Not.Null, $"Falta salida activa en {etiqueta}.");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, $"La salida de {etiqueta} debe estar abierta antes de cruzarla.");
            cam.CancelarCelebracion();
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            yield return CaminarAPiePorRuta(figura, cam, $"{etiqueta}/salida", rutaSalida,
                detenerSi: () => gestor.EnTransicionDeMundo || (gestor.MundoActivo && gestor.MundoActivo.idMundo == idMundoDestino));

            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == idMundoDestino);
            yield return null;
        }

        static void RegistrarSignoDePrueba(
            GestorDeMundo gestor, string idMundo, string idSigno, string forma,
            string idCosa, string idPersona, string idPaleta)
        {
            Color[] paleta = ObtenerPaletaUso(gestor, idMundo, idSigno, idPersona);
            var copia = new Color[4];
            for (int i = 0; i < 4; i++) copia[i] = paleta[i];
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = idMundo,
                idSigno = idSigno,
                forma = forma,
                idCosa = idCosa,
                idPersona = idPersona,
                paleta = idPaleta,
                esSignoClave = true,
                paletaColores = copia,
            });
        }
    }
}
