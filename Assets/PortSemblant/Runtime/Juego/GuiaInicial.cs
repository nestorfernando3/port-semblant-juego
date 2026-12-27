using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Enseña a jugar dentro de la partida con una tira de papel, un círculo de tinta que señala adónde ir
    /// y una línea de muestra sobre el primer letrero. Lee el estado real del juego en cada fotograma: si el jugador
    /// se adelanta o deshace algo, la guía cambia con él. Explica cada verbo hasta que se rehace un signo con ese verbo.
    /// </summary>
    public sealed class GuiaInicial : MonoBehaviour
    {
        public enum Paso
        {
            Ninguno, Caminar, Acercarse, Encuadrar, Cosa, Persona, Forma, Soltar,
            Rastro, Partes, Nombres, Dudar, Apartarse, Debil, Absorcion, Aviso,
        }

        const int PasosDelPrimerSigno = 7;
        const float EsperaSiHayAtasco = 25f;

        /// <summary>Las pruebas automatizadas la dejan apagada salvo cuando comprueban la propia guía.</summary>
        public static bool ActivarEnPruebas { get; set; }

        GestorDeMundo gestor;
        Canvas lienzo;
        CanvasGroup grupoTira;
        RectTransform tira;
        UnityEngine.UI.Image hojaTira;
        UnityEngine.UI.Text textoPrincipal;
        UnityEngine.UI.Text textoSecundario;
        RectTransform circulo;
        RectTransform lineaPapel;
        RectTransform lineaTinta;
        RectTransform punta;
        readonly List<RectTransform> aros = new();

        bool usaMando;
        bool tiraArriba;
        Vector3 origenCaminar;
        bool origenFijado;
        string claveAviso;
        float finAviso;
        int huellaDeEstado;
        float instanteCambio;
        SignoEnEscena signoPrevio;

        public Paso PasoActual { get; private set; }
        public bool Visible => lienzo && lienzo.gameObject.activeSelf;
        public string TextoVisible => Visible ? textoPrincipal.text : string.Empty;
        public UnityEngine.UI.Text TextoPrincipal => textoPrincipal;
        public UnityEngine.UI.Text TextoSecundario => textoSecundario;
        public RectTransform Tira => tira;

        public void Preparar(GestorDeMundo g)
        {
            Desconectar();
            gestor = g;
            gestor.AlSignoRehecho += AlRehacer;
            gestor.AlAbrirSalida += AlAbrirSalida;
            ConstruirInterfaz();
            lienzo.gameObject.SetActive(false);
        }

        void OnDestroy() => Desconectar();

        void Desconectar()
        {
            if (!gestor) return;
            gestor.AlSignoRehecho -= AlRehacer;
            gestor.AlAbrirSalida -= AlAbrirSalida;
        }

        void AlRehacer(SignoEnEscena signo, ResultadoDeSoltar _)
        {
            if (!signo || !signo.Datos) return;
            bool primero = (OpcionesDelJuego.GuiaAprendido & 1) == 0;
            // Si el archivo de opciones nace aquí, conserva el modo de trazar que ya tenía la partida.
            if (!OpcionesDelJuego.Almacen.ExisteArchivo)
                OpcionesDelJuego.FijarAlternarTrazado(gestor.Controlador.AlternarTrazado, guardar: false);
            OpcionesDelJuego.FijarGuiaAprendido(OpcionesDelJuego.GuiaAprendido | MascaraDeVerbos(signo.Datos));
            // Si este mismo signo abre la puerta, ese aviso llega antes y vale más que el del letrero.
            if (primero && Time.time >= finAviso) MostrarAviso("guia.rehecho", 10f);
        }

        void AlAbrirSalida() => MostrarAviso("guia.salida", 9f);

        void MostrarAviso(string clave, float segundos)
        {
            claveAviso = clave;
            finAviso = Time.time + segundos;
        }

        static int MascaraDeVerbos(DatosDeSigno datos)
        {
            int mascara = 0;
            for (int v = 0; v <= (int)VerboDelSigno.Dudar; v++)
                if (datos.PideVerbo((VerboDelSigno)v)) mascara |= 1 << v;
            return mascara;
        }

        void LateUpdate()
        {
            if (!gestor || !lienzo) return;
            DetectarDispositivo();
            PasoActual = PuedeMostrarse() ? CalcularPaso() : Paso.Ninguno;
            bool visible = PasoActual != Paso.Ninguno;
            if (lienzo.gameObject.activeSelf != visible) lienzo.gameObject.SetActive(visible);
            if (!visible) return;
            Pintar();
        }

        bool PuedeMostrarse()
        {
            if (!OpcionesDelJuego.Guia || !gestor.Listo || gestor.EnTransicionDeMundo) return false;
            if (MedirAplicacion.EstaActivo) return false;
            if (!ActivarEnPruebas && MenuDePartida.EsEjecucionDePruebasAutomatizadas()) return false;
            if (gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal))
            {
                origenFijado = false;
                return false;
            }
            return true;
        }

        void DetectarDispositivo()
        {
            Gamepad mando = Gamepad.current;
            if (mando == null) { usaMando = false; return; }
            if (mando.leftStick.ReadValue().sqrMagnitude > 0.15f || mando.rightStick.ReadValue().sqrMagnitude > 0.15f ||
                mando.buttonSouth.isPressed || mando.dpad.ReadValue().sqrMagnitude > 0.1f)
                usaMando = true;
            else if ((Keyboard.current != null && Keyboard.current.anyKey.isPressed) ||
                     (Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.delta.ReadValue().sqrMagnitude > 4f)))
                usaMando = false;
        }

        Paso CalcularPaso()
        {
            ControladorDeGramatica ctrl = gestor.Controlador;
            if (!ctrl || !gestor.Camara) return Paso.Ninguno;

            if (ctrl.EstaEsperandoApartarse) return Paso.Apartarse;
            if (gestor.Camara.EstaEncuadrando) return ctrl.SignoActivo ? PasoEnElCuadro(ctrl) : Paso.Ninguno;

            signoPrevio = null;
            if (Time.time < finAviso) return Paso.Aviso;
            if ((OpcionesDelJuego.GuiaAprendido & 1) != 0 || gestor.IndiceMundoActivo != 0) return Paso.Ninguno;

            SignoEnEscena destino = SignoDestino();
            if (!destino || !gestor.Figura) return Paso.Ninguno;
            Vector3 figura = gestor.Figura.transform.position;
            if (!origenFijado)
            {
                origenFijado = true;
                origenCaminar = figura;
            }
            if (gestor.Camara.SignoCercano &&
                gestor.Camara.SignoCercano.TryGetComponent(out SignoEnEscena cercano) && !cercano.EstaRehecho)
                return Paso.Encuadrar;
            return (figura - origenCaminar).sqrMagnitude < 9f && figura.z < -48f ? Paso.Caminar : Paso.Acercarse;
        }

        Paso PasoEnElCuadro(ControladorDeGramatica ctrl)
        {
            if (ctrl.AbsorcionVisible) return ctrl.UltimasFaltas == Falta.Ninguna ? Paso.Ninguno : Paso.Absorcion;

            SignoEnEscena signo = ctrl.SignoActivo;
            DatosDeSigno datos = signo.Datos;
            GramaticaDelSigno gramatica = gestor.Gramatica;

            // Los verbos ya aprendidos no se repiten, salvo que pase un rato sin que nada cambie en el cuadro.
            int estado = gramatica.Vinculos.Count * 31 + (int)gramatica.Paso * 7 + (gramatica.TieneExtremoAbierto ? 3 : 0);
            if (signo != signoPrevio || estado != huellaDeEstado)
            {
                signoPrevio = signo;
                huellaDeEstado = estado;
                instanteCambio = Time.time;
            }
            bool aprendido = (MascaraDeVerbos(datos) & ~OpcionesDelJuego.GuiaAprendido) == 0;
            if (aprendido && Time.time - instanteCambio < EsperaSiHayAtasco) return Paso.Ninguno;

            bool dudar = datos.PideVerbo(VerboDelSigno.Dudar);
            if (datos.PideVerbo(VerboDelSigno.Rastrear) && datos.ordenHuellas.Length > 0 && !gramatica.RastroCompleto)
                return Paso.Rastro;
            if (datos.PideVerbo(VerboDelSigno.Desmontar) && gramatica.PartesUnidasActuales().Count < datos.minimoPartes)
                return Paso.Partes;
            if (datos.PideVerbo(VerboDelSigno.Disputar) && gramatica.NombresRespaldadosActuales().Count < datos.minimoNombresRespaldados)
                return Paso.Nombres;

            gramatica.EvaluarVinculosActuales(out Cosa cosa, out Persona persona);
            bool soloDistinguir = MascaraDeVerbos(datos) == 1;
            if (cosa == null && (soloDistinguir || datos.requiereCosa)) return Paso.Cosa;
            if (dudar)
            {
                if (!gramatica.TieneExtremoAbierto || gramatica.TienePersonaAtadaEnDudarActual()) return Paso.Dudar;
            }
            else if (persona == null) return Paso.Persona;

            if (gramatica.Firmeza == FirmezaDelVinculo.Debil) return Paso.Debil;
            return gramatica.Paso == PasoDelSigno.Proponer ? Paso.Soltar : Paso.Forma;
        }

        /// <summary>El umbral del mundo es la primera lección; después, el letrero sin rehacer más cercano.</summary>
        SignoEnEscena SignoDestino()
        {
            SignoEnEscena mejor = null;
            float menor = float.PositiveInfinity;
            Vector3 figura = gestor.Figura ? gestor.Figura.transform.position : Vector3.zero;
            foreach (SignoEnEscena s in gestor.SignosEnEscena.Values)
            {
                if (!s || s.EstaRehecho || !s.Datos || !s.Encuadrable) continue;
                if (s.Datos.esUmbral) return s;
                float d = s.Encuadrable.DistanciaHorizontal(figura);
                if (d < menor) { menor = d; mejor = s; }
            }
            return mejor;
        }

        void Pintar()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            hojaTira.color = EstiloPapelTinta.PapelBase(alto);

            string mover = Tecla(EtiquetasDeGuia.Mover(usaMando));
            string encuadrar = Tecla(EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando));
            string trazar = Tecla(EtiquetasDeGuia.De(AccionControl.Trazar, true));
            textoPrincipal.text = PasoActual switch
            {
                Paso.Caminar => TextosDelJuego.Formatear("guia.caminar", mover),
                Paso.Acercarse => TextosDelJuego.Obtener("guia.acercarse"),
                Paso.Encuadrar => TextosDelJuego.Formatear(usaMando ? "guia.encuadrar.mando" : "guia.encuadrar", encuadrar),
                Paso.Cosa => usaMando
                    ? TextosDelJuego.Formatear("guia.cosa.mando", trazar)
                    : TextosDelJuego.Obtener("guia.cosa"),
                Paso.Persona => TextosDelJuego.Obtener("guia.persona"),
                Paso.Forma => TextosDelJuego.Obtener("guia.forma"),
                Paso.Soltar => TextosDelJuego.Formatear("guia.soltar", mover),
                Paso.Rastro => TextosDelJuego.Obtener("guia.rastro"),
                Paso.Partes => TextosDelJuego.Obtener("guia.partes"),
                Paso.Nombres => TextosDelJuego.Obtener("guia.nombres"),
                Paso.Dudar => TextosDelJuego.Obtener("guia.dudar"),
                Paso.Apartarse => TextosDelJuego.Formatear("guia.apartarse", mover),
                Paso.Debil => TextosDelJuego.Obtener("guia.debil"),
                Paso.Absorcion => TextosDelJuego.Obtener(ClaveDeFalta(gestor.Controlador.UltimasFaltas)),
                _ => TextosDelJuego.Obtener(claveAviso),
            };

            bool primeraVez = (OpcionesDelJuego.GuiaAprendido & 1) == 0 && gestor.IndiceMundoActivo == 0;
            int numero = (int)PasoActual;
            string pausa = EtiquetasDeGuia.De(AccionControl.Pausa, usaMando);
            textoSecundario.text = primeraVez && numero <= PasosDelPrimerSigno
                ? TextosDelJuego.Formatear("guia.paso", numero, PasosDelPrimerSigno, pausa)
                : TextosDelJuego.Formatear("guia.aviso", pausa);

            float altoTira = Mathf.Round(112f * Mathf.Lerp(1f, OpcionesDelJuego.EscalaTexto, 1f));
            tira.sizeDelta = new Vector2(980f, altoTira);
            ColocarTira();
            grupoTira.alpha = Mathf.MoveTowards(grupoTira.alpha, 1f, Time.unscaledDeltaTime * 4f);

            PintarCirculo();
            PintarMuestra(primeraVez);
        }

        static string Tecla(string etiqueta) => "<b><color=#8A2036>" + etiqueta + "</color></b>";

        public static string ClaveDeFalta(Falta faltas)
        {
            if ((faltas & Falta.Huella) != 0) return "guia.falta.huella";
            if ((faltas & Falta.Parte) != 0) return "guia.falta.parte";
            if ((faltas & Falta.Respaldo) != 0) return "guia.falta.respaldo";
            if ((faltas & Falta.ExtremoAtado) != 0) return "guia.falta.extremo";
            if ((faltas & Falta.Cosa) != 0) return "guia.falta.cosa";
            if ((faltas & Falta.QuienLaUsa) != 0) return "guia.falta.persona";
            return "guia.falta.forma";
        }

        /// <summary>La tira baja al pie y sube solo si allí taparía más puntos del cuadro que arriba.</summary>
        void ColocarTira()
        {
            SignoEnEscena signo = gestor.Camara.EstaEncuadrando ? gestor.Controlador.SignoActivo : null;
            int abajo = 0, arriba = 0;
            if (signo)
            {
                float franja = (tira.sizeDelta.y + 44f) * lienzo.scaleFactor;
                float altoPantalla = gestor.Camara.GetComponent<Camera>().pixelHeight;
                for (int i = 0; i < signo.Puntos.Count; i++)
                {
                    PuntoDeElemento p = signo.Puntos[i];
                    if (!p || !gestor.Controlador.ObtenerPosicionEnPantalla(p.IdElemento, false, out Vector2 pos)) continue;
                    if (pos.y < franja) abajo++;
                    else if (pos.y > altoPantalla - franja) arriba++;
                }
            }
            tiraArriba = tiraArriba ? arriba <= abajo && abajo > 0 : arriba < abajo;
            float y = tiraArriba ? 1f : 0f;
            tira.anchorMin = tira.anchorMax = tira.pivot = new Vector2(0.5f, y);
            tira.anchoredPosition = new Vector2(0f, tiraArriba ? -24f : 24f);
        }

        void PintarCirculo()
        {
            SignoEnEscena destino = PasoActual is Paso.Caminar or Paso.Acercarse or Paso.Encuadrar ? SignoDestino() : null;
            if (PasoActual == Paso.Encuadrar && gestor.Camara.SignoCercano)
                destino = gestor.Camara.SignoCercano.GetComponent<SignoEnEscena>();
            Camera cam = gestor.Camara.GetComponent<Camera>();
            PuntoDeElemento punto = destino ? destino.BuscarPunto(destino.Datos.idSigno) : null;
            bool visible = punto && cam;
            circulo.gameObject.SetActive(visible);
            if (!visible) return;

            Vector3 v = cam.WorldToViewportPoint(punto.PosicionAnclaMundo);
            if (v.z < 0f) v = new Vector3(1f - v.x, 0f, 0f);
            Vector2 centro = new(Mathf.Clamp(v.x, 0.05f, 0.95f), Mathf.Clamp(v.y, 0.22f, 0.92f));
            circulo.anchoredPosition = EnLienzo(new Vector2(centro.x * cam.pixelWidth, centro.y * cam.pixelHeight));
            float respira = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3f);
            circulo.sizeDelta = Vector2.one * (92f + 10f * respira);
        }

        void PintarMuestra(bool primeraVez)
        {
            ControladorDeGramatica ctrl = gestor.Controlador;
            Vector2 a = default, b = default;
            bool hayLinea = primeraVez && !ctrl.EstaTrazando && (PasoActual is Paso.Cosa or Paso.Persona) &&
                            ExtremosDeMuestra(ctrl, out a, out b);
            lineaPapel.gameObject.SetActive(hayLinea);
            lineaTinta.gameObject.SetActive(hayLinea);
            punta.gameObject.SetActive(hayLinea);
            if (hayLinea)
            {
                a = EnLienzo(a);
                b = EnLienzo(b);
                float t = OpcionesDelJuego.ReducirMovimiento
                    ? 1f
                    : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Time.unscaledTime % 2.4f / 1.5f));
                Vector2 fin = Vector2.Lerp(a, b, t);
                Tender(lineaPapel, a, fin, 13f);
                Tender(lineaTinta, a, fin, 6f);
                punta.anchoredPosition = fin;
            }

            // Un aro al pie de cada dibujo que se puede elegir, sin taparlo.
            int usados = 0;
            if (PasoActual == Paso.Forma && ctrl.SignoActivo.Datos.formas != null)
            {
                float respira = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3f);
                foreach (FormaDato f in ctrl.SignoActivo.Datos.formas)
                {
                    if (!ctrl.ObtenerPosicionEnPantalla(f.id, true, out Vector2 pos)) continue;
                    if (usados == aros.Count) aros.Add(CrearImagen("AroDeDibujo", SpriteAro()));
                    aros[usados].gameObject.SetActive(true);
                    aros[usados].anchoredPosition = EnLienzo(pos) + new Vector2(0f, -66f);
                    aros[usados].sizeDelta = Vector2.one * (50f + 6f * respira);
                    usados++;
                }
            }
            for (int i = usados; i < aros.Count; i++) aros[i].gameObject.SetActive(false);
        }

        /// <summary>Muestra un uso verdadero del primer signo; si ya hay una cosa unida, sigue desde ella.</summary>
        bool ExtremosDeMuestra(ControladorDeGramatica ctrl, out Vector2 a, out Vector2 b)
        {
            a = b = default;
            DatosDeSigno datos = ctrl.SignoActivo.Datos;
            if (datos.usos.Length == 0) return false;
            UsoDato uso = datos.usos[0];
            gestor.Gramatica.EvaluarVinculosActuales(out Cosa cosa, out _);
            if (cosa != null)
                foreach (UsoDato u in datos.usos)
                    if (u.idCosa == cosa.Id) { uso = u; break; }

            string desde = PasoActual == Paso.Cosa ? datos.idSigno : uso.idCosa;
            string hasta = PasoActual == Paso.Cosa ? uso.idCosa : uso.idPersona;
            return ctrl.ObtenerPosicionEnPantalla(desde, false, out a) && ctrl.ObtenerPosicionEnPantalla(hasta, false, out b);
        }

        Vector2 EnLienzo(Vector2 pixeles) => pixeles / Mathf.Max(0.01f, lienzo.scaleFactor);

        static void Tender(RectTransform rt, Vector2 a, Vector2 b, float grosor)
        {
            Vector2 d = b - a;
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(d.magnitude + grosor, grosor);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;
            var go = new GameObject("GuiaInicial");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 45;
            var escala = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            escala.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600f, 900f);
            escala.matchWidthOrHeight = 0.5f;

            lineaPapel = CrearImagen("MuestraPapel", null, new Color(0.96f, 0.95f, 0.92f, 0.92f));
            lineaTinta = CrearImagen("MuestraTinta", null, new Color(0.09f, 0.09f, 0.11f, 1f));
            punta = CrearImagen("MuestraPunta", SpriteAro());
            punta.sizeDelta = new Vector2(46f, 46f);
            circulo = CrearImagen("CirculoDeDestino", SpriteAro());

            GameObject hoja = EstiloPapelTinta.CrearHoja(go.transform, "TiraDeGuia", new Vector2(980f, 112f));
            tira = hoja.GetComponent<RectTransform>();
            hojaTira = hoja.GetComponent<UnityEngine.UI.Image>();
            hojaTira.raycastTarget = false;
            grupoTira = hoja.AddComponent<CanvasGroup>();
            grupoTira.blocksRaycasts = false;
            grupoTira.interactable = false;

            textoPrincipal = EstiloPapelTinta.CrearTexto(hoja.transform, "TextoGuia", string.Empty, 27, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 64f);
            Anclar(textoPrincipal.rectTransform, 0.36f, 0.95f);
            textoSecundario = EstiloPapelTinta.CrearTexto(hoja.transform, "PasoGuia", string.Empty, 20, RolTexto.Secundario, FontStyle.Normal, TextAnchor.MiddleCenter, 28f);
            Anclar(textoSecundario.rectTransform, 0.08f, 0.36f);
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
        }

        void OnDisable() => OpcionesDelJuego.AlCambiar -= RefrescarEstilo;

        void OnEnable()
        {
            if (lienzo) OpcionesDelJuego.AlCambiar += RefrescarEstilo;
        }

        void RefrescarEstilo()
        {
            if (lienzo) EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
        }

        static void Anclar(RectTransform rt, float abajo, float arriba)
        {
            rt.anchorMin = new Vector2(0f, abajo);
            rt.anchorMax = new Vector2(1f, arriba);
            rt.offsetMin = new Vector2(36f, 0f);
            rt.offsetMax = new Vector2(-36f, 0f);
        }

        RectTransform CrearImagen(string nombre, Sprite sprite, Color? color = null)
        {
            var img = new GameObject(nombre).AddComponent<UnityEngine.UI.Image>();
            img.transform.SetParent(lienzo.transform, false);
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            return rt;
        }

        static Sprite spriteAro;

        /// <summary>Círculo abierto de tinta con halo de papel: la marca de la figura, nunca el aro cerrado del simulacro.</summary>
        static Sprite SpriteAro()
        {
            if (spriteAro) return spriteAro;
            const int N = 256;
            var pix = new Color[N * N];
            Color tinta = new(0.09f, 0.09f, 0.11f, 1f);
            Color papel = new(0.96f, 0.95f, 0.92f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    Vector2 d = new Vector2(x - N * 0.5f + 0.5f, y - N * 0.5f + 0.5f) / (N * 0.5f);
                    float ang = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 28f, 360f);
                    float apertura = Mathf.Clamp01(Mathf.Min(ang - 8f, 352f - ang) / 10f);
                    // El pincel carga más tinta al empezar que al acabar.
                    float grosor = Mathf.Lerp(0.085f, 0.035f, ang / 360f) * apertura;
                    float dist = Mathf.Abs(d.magnitude - 0.80f + 0.012f * Mathf.Sin(ang * 0.07f));
                    float aTinta = apertura <= 0f ? 0f : Mathf.Clamp01((grosor - dist) * 90f);
                    float aPapel = apertura <= 0f ? 0f : Mathf.Clamp01((grosor + 0.055f - dist) * 60f) * 0.92f;
                    Color c = Color.Lerp(papel, tinta, aTinta);
                    c.a = Mathf.Max(aTinta, aPapel);
                    pix[y * N + x] = c;
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true)
            {
                name = "UI_AroDeGuia", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(pix);
            tex.Apply();
            spriteAro = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            spriteAro.hideFlags = HideFlags.HideAndDontSave;
            return spriteAro;
        }
    }
}
