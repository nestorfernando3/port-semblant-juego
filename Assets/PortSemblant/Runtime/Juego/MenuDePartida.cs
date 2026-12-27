using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace PortSemblant.Juego
{
    public enum PantallaMenu
    {
        Ninguna = 0,
        Titulo = 1,
        ConfirmarNuevo = 2,
        Pausa = 3,
        Mundos = 4,
        Opciones = 5,
        Creditos = 6,
        Ayuda = 7,
    }

    /// <summary>
    /// Marco completo de Port-Semblant: título sobre el muelle vivo antes del amanecer (hoja irregular a la derecha
    /// con rótulo a pincel), pausa con Esc y mando, confirmación al empezar de nuevo, mundos visitados,
    /// opciones independientes y créditos sobre papel. Sin recuadros rígidos; foco siempre visible en tinta.
    /// </summary>
    public sealed class MenuDePartida : MonoBehaviour
    {
        public static bool AbrirTituloAlIniciarEnPruebas { get; set; }

        GestorDeMundo gestor;
        Canvas lienzo;
        UnityEngine.UI.Image veloFondo;

        // Pantalla Título
        GameObject panelTitulo;
        UnityEngine.UI.Image hojaTitulo;
        UnityEngine.UI.Image rotuloTitulo;
        UnityEngine.UI.Button btnTituloContinuar;
        UnityEngine.UI.Text lblTituloContinuar;
        UnityEngine.UI.Button btnTituloNuevo;
        UnityEngine.UI.Text lblTituloNuevo;
        UnityEngine.UI.Button btnTituloMundos;
        UnityEngine.UI.Text lblTituloMundos;
        UnityEngine.UI.Button btnTituloAyuda;
        UnityEngine.UI.Text lblTituloAyuda;
        UnityEngine.UI.Button btnTituloOpciones;
        UnityEngine.UI.Text lblTituloOpciones;
        UnityEngine.UI.Button btnTituloCreditos;
        UnityEngine.UI.Text lblTituloCreditos;
        UnityEngine.UI.Button btnTituloSalir;
        UnityEngine.UI.Text lblTituloSalir;

        // Confirmación de empezar de nuevo
        GameObject panelConfirmar;
        UnityEngine.UI.Image hojaConfirmar;
        UnityEngine.UI.Text textoConfirmarTitulo;
        UnityEngine.UI.Text textoConfirmarCuerpo;
        UnityEngine.UI.Button btnConfirmarSi;
        UnityEngine.UI.Text lblConfirmarSi;
        UnityEngine.UI.Button btnConfirmarNo;
        UnityEngine.UI.Text lblConfirmarNo;

        // Pantalla Pausa
        GameObject panelPausa;
        UnityEngine.UI.Image hojaPausa;
        UnityEngine.UI.Text textoPausaTitulo;
        UnityEngine.UI.Button btnPausaReanudar;
        UnityEngine.UI.Text lblPausaReanudar;
        UnityEngine.UI.Button btnPausaMundos;
        UnityEngine.UI.Text lblPausaMundos;
        UnityEngine.UI.Button btnPausaOpciones;
        UnityEngine.UI.Text lblPausaOpciones;
        UnityEngine.UI.Button btnPausaAyuda;
        UnityEngine.UI.Text lblPausaAyuda;
        UnityEngine.UI.Button btnPausaTitulo;
        UnityEngine.UI.Text lblPausaTitulo;
        UnityEngine.UI.Button btnPausaSalir;
        UnityEngine.UI.Text lblPausaSalir;

        PantallaOpciones pantallaOpciones;
        PantallaMundos pantallaMundos;
        PantallaCreditos pantallaCreditos;
        PantallaAyuda pantallaAyuda;

        PantallaMenu pantallaActual = PantallaMenu.Ninguna;
        PantallaMenu origenSubmenu = PantallaMenu.Titulo;
        bool bloqueoSecuenciaFinal;
        bool salidaSolicitada;

        InputAction accionPausa;
        InputAction accionNavegar;
        InputAction accionAceptar;
        InputAction accionAtras;
        bool navegacionNeutral = true;
        float enfriamientoNavegacion;
        MoveDirection? direccionPendiente;
        int fotogramaCambioPantalla = -1;

        public event Action<PantallaMenu> AlCambiarPantalla;
        public event Action AlSolicitarSalir;

        public bool Abierto => pantallaActual != PantallaMenu.Ninguna;
        public PantallaMenu PantallaActual => pantallaActual;
        public bool EscuchandoReasignacion => pantallaOpciones != null && pantallaOpciones.EscuchandoReasignacion;
        public bool SalidaSolicitada => salidaSolicitada;
        public PantallaOpciones OpcionesUi => pantallaOpciones;
        public PantallaMundos MundosUi => pantallaMundos;
        public PantallaCreditos CreditosUi => pantallaCreditos;
        public Canvas Lienzo => lienzo;
        public bool BotonContinuarVisible => btnTituloContinuar && btnTituloContinuar.gameObject.activeSelf;
        public RectTransform HojaActiva => pantallaActual switch
        {
            PantallaMenu.Titulo => panelTitulo ? panelTitulo.GetComponent<RectTransform>() : null,
            PantallaMenu.ConfirmarNuevo => panelConfirmar ? panelConfirmar.GetComponent<RectTransform>() : null,
            PantallaMenu.Pausa => panelPausa ? panelPausa.GetComponent<RectTransform>() : null,
            PantallaMenu.Mundos => pantallaMundos?.Hoja,
            PantallaMenu.Opciones => pantallaOpciones?.Hoja,
            PantallaMenu.Creditos => pantallaCreditos?.Columna,
            PantallaMenu.Ayuda => pantallaAyuda?.Hoja,
            _ => null,
        };
        public bool EnSecuenciaFinal
        {
            get => bloqueoSecuenciaFinal;
            set => bloqueoSecuenciaFinal = value;
        }

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            OpcionesDelJuego.AsegurarInicializado();
            ConstruirInterfaz();

            bool mostrarTitulo = DebeMostrarTituloAlInicio();
            if (mostrarTitulo)
                MostrarTitulo();
            else
                Cerrar();
        }

        void Awake()
        {
            ReconstruirAccionPausa();

            accionNavegar = new InputAction("NavegarMenu", InputActionType.Value, expectedControlType: "Vector2");
            accionNavegar.AddBinding("<Gamepad>/dpad");
            accionNavegar.AddBinding("<Gamepad>/leftStick");
            accionNavegar.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            accionNavegar.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            accionNavegar.performed += AlRecibirNavegacion;

            accionAceptar = new InputAction("AceptarMenu", InputActionType.Button);
            accionAceptar.AddBinding("<Keyboard>/enter");
            accionAceptar.AddBinding("<Keyboard>/numpadEnter");
            accionAceptar.AddBinding("<Keyboard>/space");
            accionAceptar.AddBinding("<Gamepad>/buttonSouth");

            accionAtras = new InputAction("AtrasMenu", InputActionType.Button);
            accionAtras.AddBinding("<Gamepad>/buttonEast");
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += AlCambiarOpciones;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionPausa;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAccionPausa();
            accionPausa?.Enable();
            accionNavegar?.Enable();
            accionAceptar?.Enable();
            accionAtras?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionPausa;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            accionPausa?.Disable();
            accionNavegar?.Disable();
            accionAceptar?.Disable();
            accionAtras?.Disable();
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;

            if (pantallaActual == PantallaMenu.Opciones && pantallaOpciones != null && pantallaOpciones.EscuchandoReasignacion)
            {
                pantallaOpciones.CancelarEscucha();
                return;
            }

            if (Abierto || bloqueoSecuenciaFinal || gestor == null || !gestor.Listo || gestor.EnTransicionDeMundo)
                return;

            // Si era el último mando conectado, pausa la partida para no dejar a la figura sin control.
            bool quedaOtroMando = false;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (Gamepad.all[i] != null && Gamepad.all[i] != dispositivo)
                {
                    quedaOtroMando = true;
                    break;
                }
            }
            if (!quedaOtroMando)
                AbrirPausa();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionPausa;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            accionPausa?.Dispose();
            if (accionNavegar != null) accionNavegar.performed -= AlRecibirNavegacion;
            accionNavegar?.Dispose();
            accionAceptar?.Dispose();
            accionAtras?.Dispose();
        }

        void Update()
        {
            if (gestor == null) return;

            if (pantallaActual == PantallaMenu.Opciones && pantallaOpciones != null && pantallaOpciones.EscuchandoReasignacion)
            {
                pantallaOpciones.ActualizarEscucha();
                return;
            }

            if (pantallaActual == PantallaMenu.Creditos && pantallaCreditos != null)
            {
                pantallaCreditos.Actualizar(Time.unscaledDeltaTime);
                if (Time.frameCount > fotogramaCambioPantalla &&
                    (accionPausa.WasPressedThisFrame() || accionAtras.WasPressedThisFrame() || accionAceptar.WasPressedThisFrame()))
                {
                    VolverAlTituloDesdeCreditos();
                    return;
                }
                return;
            }

            if (accionPausa.WasPressedThisFrame())
            {
                ProcesarBotonPausa();
                return;
            }

            if (!Abierto) return;

            if (accionAtras.WasPressedThisFrame())
            {
                Retroceder();
                return;
            }

            ProcesarNavegacionTecladoYMando();
        }

        void LateUpdate()
        {
            if (Abierto && !EscuchandoReasignacion)
                AsegurarFocoVisible();
        }

        public void Abrir() => AbrirPausa();

        public void MostrarTitulo()
        {
            if (!lienzo) ConstruirInterfaz();
            origenSubmenu = PantallaMenu.Titulo;
            CambiarPantalla(PantallaMenu.Titulo);
        }

        public void AbrirPausa()
        {
            if (!lienzo) ConstruirInterfaz();
            origenSubmenu = PantallaMenu.Pausa;
            CambiarPantalla(PantallaMenu.Pausa);
        }

        public void AbrirOpciones(PestanaOpciones pestana = PestanaOpciones.General)
        {
            if (!lienzo) ConstruirInterfaz();
            if (pantallaActual is PantallaMenu.Titulo or PantallaMenu.Pausa)
                origenSubmenu = pantallaActual;
            CambiarPantalla(PantallaMenu.Opciones);
            pantallaOpciones.Mostrar(pestana);
        }

        public void AbrirMundos()
        {
            if (!lienzo) ConstruirInterfaz();
            if (pantallaActual is PantallaMenu.Titulo or PantallaMenu.Pausa)
                origenSubmenu = pantallaActual;
            CambiarPantalla(PantallaMenu.Mundos);
            pantallaMundos.Mostrar(origenSubmenu == PantallaMenu.Titulo);
        }

        public void AbrirAyuda()
        {
            if (!lienzo) ConstruirInterfaz();
            if (pantallaActual is PantallaMenu.Titulo or PantallaMenu.Pausa)
                origenSubmenu = pantallaActual;
            CambiarPantalla(PantallaMenu.Ayuda);
            pantallaAyuda.Mostrar();
        }

        public void AbrirCreditos()
        {
            if (!lienzo) ConstruirInterfaz();
            CambiarPantalla(PantallaMenu.Creditos);
            pantallaCreditos.Mostrar();
        }

        public void AbrirConfirmacionNuevo()
        {
            if (!lienzo) ConstruirInterfaz();
            CambiarPantalla(PantallaMenu.ConfirmarNuevo);
        }

        public void Cerrar()
        {
            CambiarPantalla(PantallaMenu.Ninguna);
        }

        public void RefrescarTextosYEstilo()
        {
            if (!lienzo) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;

            if (veloFondo) veloFondo.color = EstiloPapelTinta.VeloFondo(alto);
            if (hojaTitulo) hojaTitulo.color = EstiloPapelTinta.PapelIrregularTitulo(alto);
            if (rotuloTitulo) rotuloTitulo.sprite = EstiloPapelTinta.SpriteRotuloPortSemblant(alto);
            if (hojaConfirmar) hojaConfirmar.color = EstiloPapelTinta.PapelBase(alto);
            if (hojaPausa) hojaPausa.color = EstiloPapelTinta.PapelBase(alto);

            bool hayPartida = gestor && gestor.Progreso.ExisteGuardado;
            btnTituloContinuar.gameObject.SetActive(hayPartida);
            // Sin partida no hay mundos que visitar: la opción solo llevaría a una lista vacía.
            btnTituloMundos.gameObject.SetActive(hayPartida);

            lblTituloContinuar.text = TextosDelJuego.Obtener("titulo.continuar");
            lblTituloNuevo.text = TextosDelJuego.Obtener(hayPartida ? "titulo.empezar_nuevo" : "titulo.empezar");
            lblTituloMundos.text = TextosDelJuego.Obtener("titulo.mundos");
            lblTituloAyuda.text = TextosDelJuego.Obtener("ayuda.titulo");
            lblTituloOpciones.text = TextosDelJuego.Obtener("titulo.opciones");
            lblTituloCreditos.text = TextosDelJuego.Obtener("titulo.creditos");
            lblTituloSalir.text = TextosDelJuego.Obtener("titulo.salir");

            textoConfirmarTitulo.text = TextosDelJuego.Obtener("confirmar.nuevo.titulo");
            textoConfirmarCuerpo.text = TextosDelJuego.Obtener("confirmar.nuevo.cuerpo");
            lblConfirmarSi.text = TextosDelJuego.Obtener("comun.confirmar");
            lblConfirmarNo.text = TextosDelJuego.Obtener("comun.cancelar");

            textoPausaTitulo.text = TextosDelJuego.Obtener("pausa.titulo");
            lblPausaReanudar.text = TextosDelJuego.Obtener("pausa.reanudar");
            lblPausaMundos.text = TextosDelJuego.Obtener("titulo.mundos");
            lblPausaOpciones.text = TextosDelJuego.Obtener("titulo.opciones");
            lblPausaAyuda.text = TextosDelJuego.Obtener("ayuda.titulo");
            lblPausaTitulo.text = TextosDelJuego.Obtener("pausa.volver_titulo");
            lblPausaSalir.text = TextosDelJuego.Obtener("titulo.salir");

            EstiloPapelTinta.CablearNavegacionVertical(new UnityEngine.UI.Selectable[]
            {
                btnTituloContinuar, btnTituloNuevo, btnTituloMundos, btnTituloAyuda, btnTituloOpciones, btnTituloCreditos, btnTituloSalir,
            });
            EstiloPapelTinta.CablearNavegacionVertical(new UnityEngine.UI.Selectable[]
            {
                btnConfirmarNo, btnConfirmarSi,
            });
            EstiloPapelTinta.CablearNavegacionVertical(new UnityEngine.UI.Selectable[]
            {
                btnPausaReanudar, btnPausaMundos, btnPausaOpciones, btnPausaAyuda, btnPausaTitulo, btnPausaSalir,
            });

            if (pantallaActual == PantallaMenu.Opciones) pantallaOpciones?.Refrescar();
            if (pantallaActual == PantallaMenu.Mundos) pantallaMundos?.Refrescar(origenSubmenu == PantallaMenu.Titulo);
            if (pantallaActual == PantallaMenu.Creditos) pantallaCreditos?.Refrescar();
            if (pantallaActual == PantallaMenu.Ayuda) pantallaAyuda?.Refrescar();

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            Canvas.ForceUpdateCanvases();
        }

        void ProcesarBotonPausa()
        {
            if (bloqueoSecuenciaFinal || (gestor && gestor.EnTransicionDeMundo)) return;

            if (!Abierto)
            {
                if (gestor.Camara && (gestor.Camara.EstaEncuadrando || gestor.Camara.SalioDeSignoEnEsteFotograma))
                    return;
                AbrirPausa();
                return;
            }

            if (pantallaActual == PantallaMenu.Pausa)
            {
                Cerrar();
                return;
            }

            if (pantallaActual != PantallaMenu.Titulo)
                Retroceder();
        }

        void Retroceder()
        {
            switch (pantallaActual)
            {
                case PantallaMenu.Pausa:
                    Cerrar();
                    break;
                case PantallaMenu.ConfirmarNuevo:
                    MostrarTitulo();
                    break;
                case PantallaMenu.Opciones:
                case PantallaMenu.Mundos:
                case PantallaMenu.Ayuda:
                    if (origenSubmenu == PantallaMenu.Pausa) AbrirPausa();
                    else MostrarTitulo();
                    break;
                case PantallaMenu.Creditos:
                    VolverAlTituloDesdeCreditos();
                    break;
            }
        }

        void AlRecibirNavegacion(InputAction.CallbackContext ctx)
        {
            if (!Abierto || EscuchandoReasignacion || !navegacionNeutral || direccionPendiente.HasValue) return;
            Vector2 nav = ctx.ReadValue<Vector2>();
            if (nav.sqrMagnitude <= 0.25f) return;
            direccionPendiente = DireccionDesdeVector(nav);
        }

        static MoveDirection DireccionDesdeVector(Vector2 nav) =>
            Mathf.Abs(nav.x) > Mathf.Abs(nav.y)
                ? (nav.x > 0f ? MoveDirection.Right : MoveDirection.Left)
                : (nav.y > 0f ? MoveDirection.Up : MoveDirection.Down);

        void ProcesarNavegacionTecladoYMando()
        {
            AsegurarFocoVisible();
            EventSystem es = EventSystem.current;
            GameObject actual = es ? es.currentSelectedGameObject : null;

            Vector2 nav = accionNavegar.ReadValue<Vector2>();
            if (direccionPendiente.HasValue)
            {
                MoveDirection dir = direccionPendiente.Value;
                direccionPendiente = null;
                MoverFoco(actual, dir);
                if (nav.sqrMagnitude > 0.25f)
                {
                    enfriamientoNavegacion = 0.30f;
                    navegacionNeutral = false;
                }
                else
                {
                    navegacionNeutral = true;
                    enfriamientoNavegacion = 0f;
                }
            }
            else if (nav.sqrMagnitude > 0.25f)
            {
                enfriamientoNavegacion -= Time.unscaledDeltaTime;
                if (navegacionNeutral || enfriamientoNavegacion <= 0f)
                {
                    MoverFoco(actual, DireccionDesdeVector(nav));
                    enfriamientoNavegacion = navegacionNeutral ? 0.30f : 0.14f;
                    navegacionNeutral = false;
                }
            }
            else
            {
                navegacionNeutral = true;
                enfriamientoNavegacion = 0f;
            }

            if (actual && Time.frameCount > fotogramaCambioPantalla && accionAceptar.WasPressedThisFrame())
            {
                var datos = new BaseEventData(es);
                ExecuteEvents.Execute(actual, datos, ExecuteEvents.submitHandler);
                RefrescarFocos();
            }
        }

        void MoverFoco(GameObject actual, MoveDirection dir)
        {
            EventSystem es = EventSystem.current;
            if (!es || !actual) return;

            var axis = new AxisEventData(es) { moveDir = dir };
            ExecuteEvents.Execute(actual, axis, ExecuteEvents.moveHandler);
            if (axis.used)
            {
                RefrescarFocos();
                return;
            }

            var sel = actual.GetComponent<UnityEngine.UI.Selectable>();
            if (!sel) return;
            UnityEngine.UI.Selectable siguiente = dir switch
            {
                MoveDirection.Up => sel.FindSelectableOnUp(),
                MoveDirection.Down => sel.FindSelectableOnDown(),
                MoveDirection.Left => sel.FindSelectableOnLeft(),
                MoveDirection.Right => sel.FindSelectableOnRight(),
                _ => null,
            };
            if (siguiente && siguiente.gameObject.activeInHierarchy && siguiente.IsInteractable())
            {
                es.SetSelectedGameObject(siguiente.gameObject);
                RefrescarFocos();
            }
        }

        void CambiarPantalla(PantallaMenu nueva)
        {
            pantallaActual = nueva;
            fotogramaCambioPantalla = Time.frameCount;
            direccionPendiente = null;
            enfriamientoNavegacion = 0f;
            navegacionNeutral = accionNavegar == null || accionNavegar.ReadValue<Vector2>().sqrMagnitude <= 0.25f;

            bool mostrarLienzo = nueva != PantallaMenu.Ninguna;
            if (lienzo) lienzo.gameObject.SetActive(mostrarLienzo);
            if (veloFondo) veloFondo.gameObject.SetActive(nueva is PantallaMenu.Pausa or PantallaMenu.ConfirmarNuevo or PantallaMenu.Mundos or PantallaMenu.Opciones or PantallaMenu.Ayuda);

            if (panelTitulo) panelTitulo.SetActive(nueva == PantallaMenu.Titulo);
            if (panelConfirmar) panelConfirmar.SetActive(nueva == PantallaMenu.ConfirmarNuevo);
            if (panelPausa) panelPausa.SetActive(nueva == PantallaMenu.Pausa);
            if (nueva != PantallaMenu.Opciones) pantallaOpciones?.Ocultar();
            if (nueva != PantallaMenu.Mundos) pantallaMundos?.Ocultar();
            if (nueva != PantallaMenu.Creditos) pantallaCreditos?.Ocultar();
            if (nueva != PantallaMenu.Ayuda) pantallaAyuda?.Ocultar();

            bool bloquear = mostrarLienzo;
            if (gestor?.Camara)
            {
                gestor.Camara.BloquearInteraccionExterna = bloquear;
                if (!bloquear) gestor.Camara.IgnorarEntradaEnEsteFotograma();
            }
            if (gestor?.Movimiento)
            {
                if (bloquear) gestor.Movimiento.Bloqueado = true;
                else if (gestor.Camara && !gestor.Camara.EstaEncuadrando && !bloqueoSecuenciaFinal && !gestor.EnTransicionDeMundo)
                    gestor.Movimiento.Bloqueado = false;
            }

            // Al abrir o cerrar el menú, oculta o refresca al instante el aviso visual del simulacro.
            gestor?.AvisoVisual?.RefrescarAhora();

            if (mostrarLienzo)
            {
                RefrescarTextosYEstilo();
                SeleccionarControlPorDefecto(nueva);
                RefrescarFocos();
            }

            AlCambiarPantalla?.Invoke(pantallaActual);
        }

        void SeleccionarControlPorDefecto(PantallaMenu pantalla)
        {
            EventSystem es = EventSystem.current;
            if (!es) return;

            UnityEngine.UI.Selectable objetivo = pantalla switch
            {
                PantallaMenu.Titulo => btnTituloContinuar.gameObject.activeSelf ? btnTituloContinuar : btnTituloNuevo,
                PantallaMenu.ConfirmarNuevo => btnConfirmarNo,
                PantallaMenu.Pausa => btnPausaReanudar,
                PantallaMenu.Mundos => pantallaMundos?.ObtenerControlInicial(),
                PantallaMenu.Opciones => pantallaOpciones?.ObtenerControlInicial(),
                PantallaMenu.Creditos => pantallaCreditos?.BotonSaltar,
                PantallaMenu.Ayuda => pantallaAyuda?.ObtenerControlInicial(),
                _ => null,
            };

            if (objetivo && objetivo.gameObject.activeInHierarchy && objetivo.IsInteractable())
                es.SetSelectedGameObject(objetivo.gameObject);
        }

        void AsegurarFocoVisible()
        {
            EventSystem es = EventSystem.current;
            if (!es) return;
            GameObject sel = es.currentSelectedGameObject;
            var control = sel ? sel.GetComponent<UnityEngine.UI.Selectable>() : null;
            if (!sel || !sel.activeInHierarchy || !control || !control.IsInteractable() || !sel.transform.IsChildOf(lienzo.transform))
            {
                SeleccionarControlPorDefecto(pantallaActual);
                RefrescarFocos();
            }
        }

        void RefrescarFocos()
        {
            if (!lienzo) return;
            foreach (FocoDeTinta f in lienzo.GetComponentsInChildren<FocoDeTinta>(true))
                f.RefrescarDesdeSeleccion();
        }

        void PulsarEmpezarDeNuevo()
        {
            if (gestor && gestor.Progreso.ExisteGuardado)
            {
                AbrirConfirmacionNuevo();
                return;
            }
            EjecutarEmpezarDeNuevo();
        }

        void EjecutarEmpezarDeNuevo()
        {
            gestor?.EmpezarDeNuevo();
            OpcionesDelJuego.FijarGuiaAprendido(0);
            Cerrar();
        }

        void VolverAlTituloDesdePausa()
        {
            if (gestor) gestor.VolverAlTitulo();
            else MostrarTitulo();
        }

        void VolverAlTituloDesdeCreditos()
        {
            if (gestor) gestor.VolverAlTitulo();
            else MostrarTitulo();
        }

        void SolicitarSalida()
        {
            salidaSolicitada = true;
            AlSolicitarSalir?.Invoke();
            if (!Application.isEditor && !Application.isBatchMode && !EsEjecucionDePruebasAutomatizadas())
                Application.Quit();
        }

        void AlCambiarOpciones()
        {
            if (gestor?.Controlador)
                gestor.Controlador.AlternarTrazado = OpcionesDelJuego.AlternarTrazado;
            if (gestor?.EstadoPartida != null)
                gestor.EstadoPartida.alternarTrazado = OpcionesDelJuego.AlternarTrazado;
            RefrescarTextosYEstilo();
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarTextosYEstilo();

        void ReconstruirAccionPausa()
        {
            bool activar = isActiveAndEnabled || (accionPausa != null && accionPausa.enabled);
            accionPausa?.Disable();
            accionPausa?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Pausa, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Pausa, DispositivoControl.Mando);
            string rutaTec = string.IsNullOrEmpty(tec) ? "<Keyboard>/escape" : tec;

            accionPausa = new InputAction("PausaMenu", InputActionType.Button);
            accionPausa.AddBinding(rutaTec);
            accionPausa.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/start" : man);
            if (activar) accionPausa.Enable();

            bool activarAtras = isActiveAndEnabled || (accionAtras != null && accionAtras.enabled);
            accionAtras?.Disable();
            accionAtras?.Dispose();
            accionAtras = new InputAction("AtrasMenu", InputActionType.Button);
            accionAtras.AddBinding("<Gamepad>/buttonEast");
            if (!string.Equals(rutaTec, "<Keyboard>/escape", StringComparison.OrdinalIgnoreCase))
                accionAtras.AddBinding("<Keyboard>/escape");
            if (activarAtras) accionAtras.Enable();
        }

        bool DebeMostrarTituloAlInicio()
        {
            if (!SceneManager.GetSceneByName("Muelle").isLoaded) return false;
            if (EsEjecucionDePruebasAutomatizadas()) return AbrirTituloAlIniciarEnPruebas;
            return true;
        }

        internal static bool EsEjecucionDePruebasAutomatizadas() =>
            GameObject.Find("Code-based tests runner") != null;

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            EventSystem es = FindAnyObjectByType<EventSystem>();
            if (!es)
            {
                var esGo = new GameObject("SistemaDeEventos");
                esGo.transform.SetParent(transform, false);
                es = esGo.AddComponent<EventSystem>();
                var modulo = esGo.AddComponent<InputSystemUIInputModule>();
                ConfigurarModuloUi(modulo);
            }
            else
            {
                var modulo = es.GetComponent<InputSystemUIInputModule>();
                if (modulo) ConfigurarModuloUi(modulo);
            }

            var goCanvas = new GameObject("MenuPortSemblant");
            goCanvas.transform.SetParent(transform, false);
            lienzo = goCanvas.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 60;
            var scaler = goCanvas.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            goCanvas.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var veloGo = new GameObject("VeloPapel");
            veloGo.transform.SetParent(goCanvas.transform, false);
            var rtVelo = veloGo.AddComponent<RectTransform>();
            rtVelo.anchorMin = Vector2.zero;
            rtVelo.anchorMax = Vector2.one;
            rtVelo.offsetMin = Vector2.zero;
            rtVelo.offsetMax = Vector2.zero;
            veloFondo = veloGo.AddComponent<UnityEngine.UI.Image>();
            veloFondo.raycastTarget = true;

            ConstruirPanelTitulo(goCanvas.transform);
            ConstruirPanelConfirmar(goCanvas.transform);
            ConstruirPanelPausa(goCanvas.transform);

            pantallaOpciones = new PantallaOpciones(goCanvas.transform, Retroceder);
            pantallaMundos = new PantallaMundos(goCanvas.transform, gestor, idMundo =>
            {
                bool desdeTitulo = origenSubmenu == PantallaMenu.Titulo;
                Cerrar();
                if (gestor) gestor.EntrarEnMundoVisitado(idMundo, desdeTitulo);
            }, Retroceder);
            pantallaAyuda = new PantallaAyuda(goCanvas.transform, Retroceder);
            pantallaCreditos = new PantallaCreditos(goCanvas.transform, VolverAlTituloDesdeCreditos);

            RefrescarTextosYEstilo();
        }

        static void ConfigurarModuloUi(InputSystemUIInputModule modulo)
        {
            modulo.deselectOnBackgroundClick = false;
            modulo.move = null;
            modulo.submit = null;
            modulo.cancel = null;
        }

        void ConstruirPanelTitulo(Transform padre)
        {
            // Hoja irregular de aguada en el flanco derecho: se funde con el cielo sin parecer una ventana.
            panelTitulo = EstiloPapelTinta.CrearHoja(padre, "PanelTitulo", new Vector2(560f, 900f), esIrregularTitulo: true);
            hojaTitulo = panelTitulo.GetComponent<UnityEngine.UI.Image>();
            var rt = panelTitulo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(560f, 0f);

            var vl = panelTitulo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(104, 48, 86, 68);
            vl.spacing = 14f;
            vl.childAlignment = TextAnchor.MiddleLeft;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            rotuloTitulo = EstiloPapelTinta.CrearRotuloPortSemblant(panelTitulo.transform, "RotuloPortSemblant", alto: 108f);

            btnTituloContinuar = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonContinuar", string.Empty, out lblTituloContinuar, () =>
            {
                if (gestor && gestor.Continuar()) Cerrar();
            }, alto: 56f, tamanoBase: 26);

            btnTituloNuevo = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonEmpezarNuevo", string.Empty, out lblTituloNuevo, PulsarEmpezarDeNuevo, alto: 56f, tamanoBase: 26);
            btnTituloMundos = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonMundosVisitados", string.Empty, out lblTituloMundos, AbrirMundos, alto: 56f, tamanoBase: 26);
            btnTituloAyuda = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonAyuda", string.Empty, out lblTituloAyuda, AbrirAyuda, alto: 56f, tamanoBase: 26);
            btnTituloOpciones = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonOpciones", string.Empty, out lblTituloOpciones, () => AbrirOpciones(), alto: 56f, tamanoBase: 26);
            btnTituloCreditos = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonCreditos", string.Empty, out lblTituloCreditos, AbrirCreditos, alto: 56f, tamanoBase: 26);
            btnTituloSalir = EstiloPapelTinta.CrearBoton(panelTitulo.transform, "BotonSalir", string.Empty, out lblTituloSalir, SolicitarSalida, alto: 56f, tamanoBase: 26);
        }

        void ConstruirPanelConfirmar(Transform padre)
        {
            panelConfirmar = EstiloPapelTinta.CrearHoja(padre, "PanelConfirmarNuevo", new Vector2(680f, 470f));
            hojaConfirmar = panelConfirmar.GetComponent<UnityEngine.UI.Image>();
            var rt = panelConfirmar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            var vl = panelConfirmar.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 44, 40);
            vl.spacing = 16f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            textoConfirmarTitulo = EstiloPapelTinta.CrearTexto(panelConfirmar.transform, "TituloConfirmar", string.Empty, 34, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 48f);
            EstiloPapelTinta.CrearSeparador(panelConfirmar.transform);
            textoConfirmarCuerpo = EstiloPapelTinta.CrearTexto(panelConfirmar.transform, "CuerpoConfirmar", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleLeft, 68f);

            btnConfirmarNo = EstiloPapelTinta.CrearBoton(panelConfirmar.transform, "BotonCancelarNuevo", string.Empty, out lblConfirmarNo, MostrarTitulo, alto: 56f, tamanoBase: 26);
            btnConfirmarSi = EstiloPapelTinta.CrearBoton(panelConfirmar.transform, "BotonConfirmarNuevo", string.Empty, out lblConfirmarSi, EjecutarEmpezarDeNuevo, alto: 56f, tamanoBase: 26);
        }

        void ConstruirPanelPausa(Transform padre)
        {
            panelPausa = EstiloPapelTinta.CrearHoja(padre, "PanelPausa", new Vector2(580f, 690f));
            hojaPausa = panelPausa.GetComponent<UnityEngine.UI.Image>();
            var rt = panelPausa.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            var vl = panelPausa.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 46, 40);
            vl.spacing = 14f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            textoPausaTitulo = EstiloPapelTinta.CrearTexto(panelPausa.transform, "TituloPausa", string.Empty, 36, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 50f);
            EstiloPapelTinta.CrearSeparador(panelPausa.transform);

            btnPausaReanudar = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonReanudar", string.Empty, out lblPausaReanudar, Cerrar, alto: 56f, tamanoBase: 26);
            btnPausaMundos = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonPausaMundos", string.Empty, out lblPausaMundos, AbrirMundos, alto: 56f, tamanoBase: 26);
            btnPausaOpciones = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonPausaOpciones", string.Empty, out lblPausaOpciones, () => AbrirOpciones(), alto: 56f, tamanoBase: 26);
            btnPausaAyuda = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonPausaAyuda", string.Empty, out lblPausaAyuda, AbrirAyuda, alto: 56f, tamanoBase: 26);
            btnPausaTitulo = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonVolverTitulo", string.Empty, out lblPausaTitulo, VolverAlTituloDesdePausa, alto: 56f, tamanoBase: 26);
            btnPausaSalir = EstiloPapelTinta.CrearBoton(panelPausa.transform, "BotonPausaSalir", string.Empty, out lblPausaSalir, SolicitarSalida, alto: 56f, tamanoBase: 26);
        }
    }
}