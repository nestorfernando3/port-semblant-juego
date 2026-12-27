using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de editor del marco del juego: textos completos en español, francés e inglés,
    /// opciones guardadas aparte de la partida, reasignación con conflictos, fábricas por signo,
    /// camino del regreso sin sangrado, cartel en blanco iluminado sin sombra y duración del acercamiento.
    /// </summary>
    public sealed class PruebasMarcoDatos
    {
        static readonly string[] FlechasProhibidas = { "→", "←", "↑", "↓", "->", "<-", "=>", "▸", "◂", "▶", "◀" };
        static readonly string[] DatosPersonalesProhibidos = { "@", "/Users/", "http://", "https://" };

        string rutaOpciones;
        string rutaProgreso;

        [SetUp]
        public void Preparar()
        {
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-ed-opciones-" + Guid.NewGuid().ToString("N") + ".json");
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-ed-progreso-" + Guid.NewGuid().ToString("N") + ".json");
            OpcionesDelJuego.Almacen.RutaPersonalizada = rutaOpciones;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            TextosDelJuego.LimpiarCache();
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
        }

        [TearDown]
        public void Limpiar()
        {
            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MezcladorDeVolumen.Restablecer();
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            if (!string.IsNullOrEmpty(rutaOpciones) && File.Exists(rutaOpciones)) File.Delete(rutaOpciones);
            if (!string.IsNullOrEmpty(rutaProgreso) && File.Exists(rutaProgreso)) File.Delete(rutaProgreso);
        }

        [Test]
        public void TextosCompletosEnLosTresIdiomasSinFlechasNiDatosPersonales()
        {
            IdiomaJuego[] idiomas = { IdiomaJuego.Espanol, IdiomaJuego.Frances, IdiomaJuego.Ingles };
            var tablas = new Dictionary<IdiomaJuego, IReadOnlyDictionary<string, string>>();

            foreach (IdiomaJuego idioma in idiomas)
            {
                ArchivoDeIdioma archivo = TextosDelJuego.CargarArchivo(idioma);
                Assert.That(archivo, Is.Not.Null, $"Falta el archivo JSON de idioma {idioma}.");
                Assert.That(archivo.entradas, Is.Not.Null);
                Assert.That(archivo.entradas.Length, Is.GreaterThanOrEqualTo(50));

                var claves = new HashSet<string>(StringComparer.Ordinal);
                foreach (EntradaTexto e in archivo.entradas)
                {
                    Assert.That(string.IsNullOrWhiteSpace(e.clave), Is.False, $"Clave vacía en {idioma}.");
                    Assert.That(claves.Add(e.clave), Is.True, $"Clave duplicada '{e.clave}' en {idioma}.");
                    Assert.That(string.IsNullOrWhiteSpace(e.valor), Is.False, $"Valor vacío para '{e.clave}' en {idioma}.");

                    foreach (string flecha in FlechasProhibidas)
                        Assert.That(e.valor.Contains(flecha), Is.False, $"'{e.clave}' en {idioma} contiene flecha '{flecha}'.");

                    foreach (string prohibido in DatosPersonalesProhibidos)
                        Assert.That(e.valor.Contains(prohibido), Is.False, $"'{e.clave}' en {idioma} contiene dato prohibido '{prohibido}'.");
                }

                tablas[idioma] = TextosDelJuego.ObtenerTabla(idioma);

                Assert.That(tablas[idioma]["creditos.autor"], Is.EqualTo("Néstor De León Llanos"));
                Assert.That(tablas[idioma]["creditos.herramientas"], Does.Contain("matplotlib"));
                Assert.That(tablas[idioma]["creditos.herramientas"], Does.Contain("Lato"));
                Assert.That(tablas[idioma]["creditos.ia_codigo"], Does.Contain("Antigravity"));
                Assert.That(tablas[idioma]["creditos.ia_imagen"], Does.Contain("Nano Banana"));
                Assert.That(tablas[idioma]["titulo.nombre"], Is.EqualTo("Port-Semblant"));
            }

            var clavesEs = tablas[IdiomaJuego.Espanol].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            var clavesFr = tablas[IdiomaJuego.Frances].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            var clavesEn = tablas[IdiomaJuego.Ingles].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Assert.That(clavesFr, Is.EqualTo(clavesEs), "Las claves de francés no coinciden con español.");
            Assert.That(clavesEn, Is.EqualTo(clavesEs), "Las claves de inglés no coinciden con español.");

            ArchivoDeIdioma archivoFr = TextosDelJuego.CargarArchivo(IdiomaJuego.Frances);
            Assert.That(string.IsNullOrWhiteSpace(archivoFr.notaInterna), Is.False,
                "El archivo francés debe llevar nota interna de revisión pendiente.");
            foreach (string valor in tablas[IdiomaJuego.Frances].Values)
                Assert.That(valor.Contains(archivoFr.notaInterna), Is.False,
                    "La nota interna del francés no debe aparecer en textos visibles del juego.");
        }

        [Test]
        public void OpcionesSeGuardanAparteDeLaPartidaYSeAplican()
        {
            var progreso = new ProgresoDePartida { RutaPersonalizada = rutaProgreso };
            progreso.Guardar(new DatosDeProgreso { mundoActual = "mundo-1", definicionFigura = 0.2f });
            Assert.That(progreso.ExisteGuardado, Is.True);

            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Frances);
            OpcionesDelJuego.FijarAlternarTrazado(true);
            OpcionesDelJuego.FijarReducirMovimiento(true);
            OpcionesDelJuego.FijarVolumenes(0.8f, 0.6f, 0.5f, 0.3f);
            OpcionesDelJuego.FijarAvisoVisualSimulacro(true);
            OpcionesDelJuego.FijarTamanoLetra(TamanoLetra.MuyGrande);
            OpcionesDelJuego.FijarContrasteDeTinta(ContrasteDeTinta.Alto);
            OpcionesDelJuego.FijarPantalla(true, 1920, 1080);
            OpcionesDelJuego.ReasignarControl(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/f");

            Assert.That(OpcionesDelJuego.Almacen.ExisteArchivo, Is.True);
            Assert.That(OpcionesDelJuego.Almacen.RutaArchivo, Is.Not.EqualTo(progreso.RutaArchivo));

            progreso.Borrar();
            Assert.That(progreso.ExisteGuardado, Is.False);
            Assert.That(OpcionesDelJuego.Almacen.ExisteArchivo, Is.True);

            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            Assert.That(OpcionesDelJuego.Idioma, Is.EqualTo(IdiomaJuego.Espanol));

            Assert.That(OpcionesDelJuego.CargarDesdeDisco(), Is.True);
            Assert.That(OpcionesDelJuego.Idioma, Is.EqualTo(IdiomaJuego.Frances));
            Assert.That(OpcionesDelJuego.AlternarTrazado, Is.True);
            Assert.That(OpcionesDelJuego.ReducirMovimiento, Is.True);
            Assert.That(OpcionesDelJuego.VolumenGeneral, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(OpcionesDelJuego.VolumenAmbiente, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(OpcionesDelJuego.VolumenVoces, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(OpcionesDelJuego.VolumenSimulacro, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(OpcionesDelJuego.AvisoVisualSimulacro, Is.True);
            Assert.That(OpcionesDelJuego.TamanoDeLetra, Is.EqualTo(TamanoLetra.MuyGrande));
            Assert.That(OpcionesDelJuego.Contraste, Is.EqualTo(ContrasteDeTinta.Alto));
            Assert.That(OpcionesDelJuego.PantallaCompleta, Is.True);
            Assert.That(OpcionesDelJuego.AnchoResolucion, Is.EqualTo(1920));
            Assert.That(OpcionesDelJuego.AltoResolucion, Is.EqualTo(1080));
            Assert.That(OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado), Is.EqualTo("<Keyboard>/f"));

            Assert.That(MezcladorDeVolumen.General, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(MezcladorDeVolumen.Ambiente, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(MezcladorDeVolumen.Voces, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(MezcladorDeVolumen.Simulacro, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(Shader.GetGlobalFloat("_PSReducirMovimiento"), Is.EqualTo(1f));
            Assert.That(Shader.GetGlobalVector("_PSLinea2").x, Is.EqualTo(0f));
            Assert.That(Shader.GetGlobalVector("_PSLinea").w, Is.EqualTo(1f));
        }

        [Test]
        public void ReasignacionDetectaConflictosYRestableceTecladoYMando()
        {
            Assert.That(OpcionesDelJuego.Controles.TieneAlgunConflicto(out _, out _, out _), Is.False,
                "Los controles iniciales no deben presentar conflictos.");

            ResultadoReasignacion resTec = OpcionesDelJuego.ReasignarControl(
                AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/w");
            Assert.That(resTec.TieneConflicto, Is.True);
            Assert.That(resTec.AccionEnConflicto, Is.EqualTo(AccionControl.MoverArriba));
            Assert.That(OpcionesDelJuego.Controles.TieneAlgunConflicto(out _, out _, out _), Is.True);

            ResultadoReasignacion resMan = OpcionesDelJuego.ReasignarControl(
                AccionControl.Trazar, DispositivoControl.Mando, "<Gamepad>/buttonEast");
            Assert.That(resMan.TieneConflicto, Is.True);
            Assert.That(resMan.AccionEnConflicto, Is.EqualTo(AccionControl.SalirCuadro));

            OpcionesDelJuego.RestablecerControles();
            Assert.That(OpcionesDelJuego.Controles.TieneAlgunConflicto(out _, out _, out _), Is.False);
            Assert.That(OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado), Is.EqualTo("<Keyboard>/e"));
            Assert.That(OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Mando), Is.EqualTo("<Gamepad>/buttonSouth"));

            // Las etiquetas de teclas y botones salen de los tres JSON, sin cadenas fijas en C#.
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            Assert.That(MapaDeControles.EtiquetaControl("<Keyboard>/space"), Is.EqualTo(TextosDelJuego.Obtener("controles.tecla.space")));
            Assert.That(MapaDeControles.EtiquetaControl("<Gamepad>/leftStick/up"), Is.EqualTo(TextosDelJuego.Obtener("controles.tecla.leftStick")));
            TextosDelJuego.IdiomaActual = IdiomaJuego.Frances;
            Assert.That(MapaDeControles.EtiquetaControl("<Keyboard>/escape"), Is.EqualTo(TextosDelJuego.Obtener("controles.tecla.escape")));
            Assert.That(MapaDeControles.EtiquetaControl("<Keyboard>/upArrow"), Is.EqualTo(TextosDelJuego.Obtener("controles.tecla.upArrow")));
            TextosDelJuego.IdiomaActual = IdiomaJuego.Ingles;
            Assert.That(MapaDeControles.EtiquetaControl("<Keyboard>/backspace"), Is.EqualTo(TextosDelJuego.Obtener("controles.tecla.backspace")));
        }

        [Test]
        public void MedirAplicacionSoloActivaConArgumentoYCalculaPercentiles()
        {
            Assert.That(MedirAplicacion.EstaActivo, Is.False);
            Assert.That(MedirAplicacion.IntentarLeerCarpeta(new[] { "Port-Semblant" }, out _), Is.False);
            Assert.That(MedirAplicacion.IntentarLeerCarpeta(new[] { "Port-Semblant", "-ps-medir" }, out _), Is.False);
            Assert.That(MedirAplicacion.IntentarLeerCarpeta(new[] { "Port-Semblant", "-ps-medir", "-otra" }, out _), Is.False);

            Assert.That(MedirAplicacion.IntentarLeerCarpeta(new[] { "Port-Semblant", "-ps-medir", "/tmp/medidas" }, out string c1), Is.True);
            Assert.That(c1, Is.EqualTo("/tmp/medidas"));
            Assert.That(MedirAplicacion.IntentarLeerCarpeta(new[] { "Port-Semblant", "-ps-medir=/tmp/medidas2" }, out string c2), Is.True);
            Assert.That(c2, Is.EqualTo("/tmp/medidas2"));

            // 100 muestras de 1.0 a 100.0 ms: mediana = 50.5, p95 = 95.0, max = 100.0, media = 50.5.
            var muestras = Enumerable.Range(1, 100).Select(i => (double)i).ToArray();
            MedirAplicacion.CalcularEstadisticas(muestras, out double mediana, out double p95, out double maximo, out double media);
            Assert.That(mediana, Is.EqualTo(50.5).Within(0.001));
            Assert.That(p95, Is.EqualTo(95.0).Within(0.001));
            Assert.That(maximo, Is.EqualTo(100.0).Within(0.001));
            Assert.That(media, Is.EqualTo(50.5).Within(0.001));

            // 300 muestras simulando ráfagas (9 fotogramas de 1 ms + 1 pico de 51 ms => cada ventana de 10 promedia 6 ms).
            var rafagas = new double[300];
            for (int i = 0; i < 300; i++) rafagas[i] = (i % 10 == 9) ? 51.0 : 1.0;
            MedirAplicacion.CalcularEstadisticasPorVentanas(
                rafagas, 10, out double mediaTotal, out double mediaV, out double medianaV, out double p95V, out double maxV);
            Assert.That(mediaTotal, Is.EqualTo(6.0).Within(0.001));
            Assert.That(mediaV, Is.EqualTo(6.0).Within(0.001));
            Assert.That(medianaV, Is.EqualTo(6.0).Within(0.001));
            Assert.That(p95V, Is.EqualTo(6.0).Within(0.001));
            Assert.That(maxV, Is.EqualTo(6.0).Within(0.001));
        }

        [Test]
        public void PaletasDeRegresoResuelveCincoTresYNingunSigno()
        {
            var cinco = new DatosDeProgreso();
            Color[] paletaPersonalizada =
            {
                new(0.20f, 0.50f, 0.30f), new(0.70f, 0.30f, 0.20f), new(0.40f, 0.65f, 0.25f), new(0.85f, 0.75f, 0.60f),
            };
            cinco.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-1", idSigno = "seco", idPersona = "quien-pesca", paleta = "pesca", esSignoClave = true });
            cinco.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-2", idSigno = "saco-cafe", idPersona = "cultivador", paleta = "cultivo", esSignoClave = true, paletaColores = paletaPersonalizada });
            cinco.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-3", idSigno = "postal-vendedora", idPersona = "taller", paleta = "taller", esSignoClave = true });
            cinco.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-4", idSigno = "nombre-ciudad", idPersona = "plaza", paleta = "plaza", esSignoClave = true });
            cinco.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-5", idSigno = "casa-postal", idPersona = "habitantes", paleta = "habitantes", esSignoClave = true });

            for (int i = 1; i <= 5; i++)
            {
                Assert.That(PaletasDeRegreso.ResolverSignoClave(cinco, i, null, out _, out int uso, out Color[] pal, out _), Is.True, $"Faltó resolver mundo-{i}.");
                Assert.That(pal.Length, Is.EqualTo(4));
                if (i == 1) Assert.That(uso, Is.EqualTo(1));
                if (i == 2) Assert.That(pal[0].g, Is.EqualTo(0.50f).Within(0.001f));
                if (i == 3) Assert.That(uso, Is.EqualTo(1));
                if (i == 4) Assert.That(uso, Is.EqualTo(1));
                if (i == 5) Assert.That(uso, Is.EqualTo(0));
            }

            var tres = new DatosDeProgreso();
            tres.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-1", idSigno = "seco", idPersona = "quien-seca", paleta = "seco", esSignoClave = true });
            tres.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-3", idSigno = "postal-vendedora", idPersona = "vendedora", paleta = "vendedora", esSignoClave = true });
            tres.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-5", idSigno = "casa-postal", idPersona = "fiesta", paleta = "fiesta", esSignoClave = true });

            int encontradosTres = 0;
            for (int i = 1; i <= 5; i++)
                if (PaletasDeRegreso.ResolverSignoClave(tres, i, null, out _, out _, out _, out _))
                    encontradosTres++;
            Assert.That(encontradosTres, Is.EqualTo(3));

            var ninguno = new DatosDeProgreso();
            for (int i = 1; i <= 5; i++)
                Assert.That(PaletasDeRegreso.ResolverSignoClave(ninguno, i, null, out _, out _, out _, out _), Is.False);
        }

        [Test]
        public void RotuloYTipografiaLibreSeCarganCorrectamente()
        {
            Font fuente = EstiloPapelTinta.Fuente;
            Assert.That(fuente, Is.Not.Null);
            Assert.That(fuente.name, Does.Contain("Lato"),
                "Debe cargarse la tipografía libre Lato (SIL OFL 1.1) desde Resources/Fuentes.");

            Sprite rotulo = EstiloPapelTinta.SpriteRotuloPortSemblant(false);
            Sprite rotuloAlto = EstiloPapelTinta.SpriteRotuloPortSemblant(true);
            Assert.That(rotulo, Is.Not.Null);
            Assert.That(rotuloAlto, Is.Not.Null);
            Assert.That(rotulo.texture.width, Is.GreaterThanOrEqualTo(512));
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void EscenaDeRegresoTieneCincoTramosSinSangradoImagenFinalYFabricasPorSigno(float aspecto)
        {
            var datos = AssetDatabase.LoadAssetAtPath<DatosDeMundo>("Assets/PortSemblant/Datos/Regreso/Mundo6_Regreso.asset");
            Assert.That(datos, Is.Not.Null, "Falta Mundo6_Regreso.asset.");
            Assert.That(datos.orden, Is.EqualTo(6));
            Assert.That(datos.nombreEscena, Is.EqualTo("Regreso"));
            Assert.That(datos.idMundo, Is.EqualTo("regreso"));

            string rutaEscena = ConstruirEscenas.Carpeta + "Regreso.unity";
            Assert.That(File.Exists(rutaEscena), Is.True, "Falta la escena Regreso.unity.");
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == rutaEscena && s.enabled), Is.True,
                "Regreso.unity debe estar registrada en EditorBuildSettings.");

            try
            {
                for (int orden = 1; orden <= 5; orden++)
                {
                    bool invocada = false;
                    FabricaDeSignosDeRegreso.Registrar(orden, (padre, _) =>
                    {
                        invocada = true;
                        var a = new GameObject("PruebaA");
                        var b = new GameObject("PruebaB");
                        a.transform.SetParent(padre, false);
                        b.transform.SetParent(padre, false);
                        return (a, b);
                    });
                    Assert.That(FabricaDeSignosDeRegreso.Obtener(orden), Is.Not.Null);
                    var raizTemp = new GameObject("TempFabrica_" + orden);
                    try
                    {
                        var (a, b) = FabricaDeSignosDeRegreso.Construir(orden, raizTemp.transform, null);
                        Assert.That(invocada, Is.True);
                        Assert.That(a, Is.Not.Null);
                        Assert.That(b, Is.Not.Null);
                    }
                    finally
                    {
                        Object.DestroyImmediate(raizTemp);
                    }
                }
            }
            finally
            {
                for (int orden = 1; orden <= 5; orden++)
                    FabricaDeSignosDeRegreso.Registrar(orden, null);
            }

            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(rutaEscena, OpenSceneMode.Additive);
            Physics.SyncTransforms();

            ControladorDeRegreso ctrl = Object.FindAnyObjectByType<ControladorDeRegreso>();
            Assert.That(ctrl, Is.Not.Null, "Falta ControladorDeRegreso en Regreso.unity.");
            Assert.That(ctrl.Tramos.Count, Is.EqualTo(5), "Regreso debe reunir los cinco tramos de signos clave.");

            // Los cinco signos van ordenados a lo largo del camino hacia el embarcadero, cada uno con su habitante, sin sangrado.
            const float margenDeformacion = 1.85f;
            for (int i = 0; i < ctrl.Tramos.Count; i++)
            {
                TramoDeRegreso a = ctrl.Tramos[i];
                Assert.That(a.Zona, Is.Not.Null);
                Assert.That(a.Habitante, Is.Not.Null, $"El tramo {a.name} debe tener su habitante.");
                Assert.That(Mathf.Abs(a.transform.position.x), Is.LessThanOrEqualTo(5.6f),
                    $"El tramo {a.name} queda demasiado lejos del camino central.");
                if (i > 0)
                    Assert.That(a.transform.position.z, Is.LessThan(ctrl.Tramos[i - 1].transform.position.z - 6f),
                        "Los cinco signos del regreso deben sucederse uno a uno camino del embarcadero.");

                for (int j = i + 1; j < ctrl.Tramos.Count; j++)
                {
                    TramoDeRegreso b = ctrl.Tramos[j];
                    float dist = Vector3.Distance(a.Zona.transform.position, b.Zona.transform.position);
                    Assert.That(dist, Is.GreaterThan(a.Zona.Alcance + b.Zona.Alcance + margenDeformacion),
                        $"Los tramos {a.name} y {b.name} están demasiado cerca ({dist:F2} m).");
                }
            }

            // Imagen final: cartel en blanco luminoso (material claro de grisalla, luz directa del prólogo y sin sombra encima),
            // otra figura con círculo abierto sin hilo vertical encima y duración de acercamiento ~12 s.
            ActoFinalMuelle final = ctrl.ActoFinal;
            Assert.That(final, Is.Not.Null, "Falta ActoFinalMuelle en Regreso.unity.");
            Assert.That(final.CartelEnBlanco, Is.Not.Null);
            Assert.That(final.HojaCartelEnBlanco, Is.Not.Null, "Falta la referencia a la hoja en blanco del cartel.");
            Assert.That(final.DuracionAcercamiento, Is.InRange(10f, 14f),
                "El acercamiento de la otra figura debe durar unos 12 segundos.");

            Material matHoja = final.HojaCartelEnBlanco.sharedMaterial;
            Assert.That(matHoja, Is.Not.Null);
            Assert.That(matHoja.shader.name, Is.EqualTo("PortSemblant/Grisalla"),
                "La hoja en blanco debe usar Grisalla, nunca Impreso.");
            Assert.That(matHoja.GetFloat("_Valor"), Is.GreaterThanOrEqualTo(0.96f),
                "La hoja en blanco debe tener un material claro de papel (_Valor >= 0,96).");

            Renderer[] impresosCartel = final.CartelEnBlanco.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.sharedMaterial && r.sharedMaterial.shader.name == "PortSemblant/Impreso")
                .ToArray();
            Assert.That(impresosCartel, Is.Empty, "El cartel final del muelle debe estar en blanco, nunca impreso.");

            // Comprueba que ni el alero ni los marcos proyectan sombra sobre el cartel y que recibe el sol del prólogo de frente.
            foreach (Renderer r in final.CartelEnBlanco.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Pared") || r.name.Contains("Marco") || r.name.Contains("Alero") || r.name.Contains("Farol") || r.name.Contains("Hoja"))
                    Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off),
                        $"La pieza '{r.name}' no debe proyectar sombra sobre el cartel en blanco.");
            }
            Vector3 solPrologo = -(Quaternion.Euler(12.5f, -62f, 0f) * Vector3.forward);
            Vector3 normalHoja = -final.HojaCartelEnBlanco.transform.forward;
            Assert.That(Vector3.Dot(normalHoja, solPrologo), Is.GreaterThanOrEqualTo(0.82f),
                "El cartel en blanco debe recibir de frente la luz previa al amanecer para salir claro como en el prólogo.");
            Vector3 origenRayo = final.HojaCartelEnBlanco.bounds.center + normalHoja * 0.12f;
            RaycastHit[] sombras = Physics.RaycastAll(origenRayo, solPrologo, 40f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in sombras)
            {
                Renderer rHit = hit.collider ? hit.collider.GetComponentInParent<Renderer>() : null;
                if (rHit)
                    Assert.That(rHit.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off),
                        $"El objeto '{hit.collider.name}' proyecta sombra sobre el cartel en blanco.");
            }

            // Otra figura: círculo abierto y sin HiloDeTinta vertical encima de la cabeza.
            Assert.That(final.OtraFiguraEterea, Is.Not.Null);
            Assert.That(final.OtraFiguraEterea.CirculoCabezaAbierto, Is.True);
            Assert.That(final.OtraFigura.GetComponentInChildren<HiloDeTinta>(true), Is.Null,
                "La otra figura no debe llevar un hilo vertical por encima de la cabeza.");

            Camera cam = Camera.main;
            try
            {
                cam.aspect = aspecto;
                SignoEncuadrable enc = final.Encuadrable;
                enc.CalcularCuadro(aspecto, out Vector3 pos, out Quaternion rot, out float fov, OclusionCamara.MascaraPorDefecto);
                Assert.That(enc.ElementosSinObstaculoExterno(pos, OclusionCamara.MascaraPorDefecto), Is.True,
                    $"Un obstáculo tapa la imagen final (aspecto {aspecto:0.00}).");
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = fov;

                foreach (Transform elem in enc.Elementos)
                {
                    Bounds b = SignoEncuadrable.LimitesDeElemento(elem);
                    foreach (Vector3 esq in Esquinas(b))
                    {
                        Vector3 vp = cam.WorldToViewportPoint(esq);
                        Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                        Assert.That(vp.x, Is.InRange(0.01f, 0.99f), $"Imagen final/{elem.name} fuera horizontalmente.");
                        Assert.That(vp.y, Is.InRange(0.01f, 0.99f), $"Imagen final/{elem.name} fuera verticalmente.");
                    }
                }
            }
            finally
            {
                cam.ResetAspect();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void LosShadersBuscadosPorNombreViajanEnLaCompilacion()
        {
            string[] nombres = Compilar.ShadersBuscadosPorNombre();
            Assert.That(nombres, Does.Contain("PortSemblant/LineaDeVinculo"));
            foreach (string nombre in nombres)
            {
                Shader shader = Shader.Find(nombre);
                Assert.That(shader, Is.Not.Null, $"No existe el shader '{nombre}'.");
                Assert.That(Compilar.EstaSiempreIncluido(shader), Is.True,
                    $"'{nombre}' solo se busca por nombre: en la aplicación compilada faltaría.");
            }
        }

        static IEnumerable<Vector3> Esquinas(Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            yield return new Vector3(c.x - e.x, c.y - e.y, c.z - e.z);
            yield return new Vector3(c.x - e.x, c.y - e.y, c.z + e.z);
            yield return new Vector3(c.x - e.x, c.y + e.y, c.z - e.z);
            yield return new Vector3(c.x - e.x, c.y + e.y, c.z + e.z);
            yield return new Vector3(c.x + e.x, c.y - e.y, c.z - e.z);
            yield return new Vector3(c.x + e.x, c.y - e.y, c.z + e.z);
            yield return new Vector3(c.x + e.x, c.y + e.y, c.z - e.z);
            yield return new Vector3(c.x + e.x, c.y + e.y, c.z + e.z);
        }
    }
}