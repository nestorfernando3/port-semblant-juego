using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de editor del diseño de partida: ida y vuelta del archivo del primer cuadro, respaldo si falta o está dañado,
    /// borrado al empezar de nuevo, columna despejada en la oficina del Mundo 4, Mundo 1 completo y medallones de umbral.
    /// </summary>
    public sealed class PruebasDiseno30gDatos
    {
        [Test]
        public void PrimerCuadroGuardaCargaBorraYToleraFaltaOArchivoDanado()
        {
            string ruta = Path.Combine(Path.GetTempPath(), "ps-30g-cuadro-" + Guid.NewGuid().ToString("N") + ".json");
            var progreso = new ProgresoDePartida { RutaPersonalizada = ruta };
            Texture2D texOrigen = null;
            Texture2D texCargada = null;

            try
            {
                // 1. Si el archivo falta, devuelve falso sin lanzar excepción.
                Assert.That(progreso.ExistePrimerCuadro, Is.False);
                Assert.That(progreso.IntentarCargarPrimerCuadro(out texCargada), Is.False);
                Assert.That(texCargada, Is.Null);

                // 2. Ida y vuelta con una imagen JPG real.
                texOrigen = new Texture2D(64, 36, TextureFormat.RGBA32, false);
                var pix = new Color[64 * 36];
                for (int i = 0; i < pix.Length; i++) pix[i] = new Color(0.86f, 0.28f, 0.20f, 1f);
                texOrigen.SetPixels(pix);
                texOrigen.Apply();
                byte[] jpg = texOrigen.EncodeToJPG(80);

                int genInicial = progreso.GeneracionReinicio;
                Assert.That(progreso.GuardarPrimerCuadro(jpg, genInicial), Is.True);
                Assert.That(progreso.ExistePrimerCuadro, Is.True);
                Assert.That(new FileInfo(progreso.RutaPrimerCuadro).Length, Is.LessThan(64 * 1024));

                Assert.That(progreso.IntentarCargarPrimerCuadro(out texCargada), Is.True);
                Assert.That(texCargada, Is.Not.Null);
                Assert.That(texCargada.width, Is.EqualTo(64));
                Assert.That(texCargada.height, Is.EqualTo(36));

                // 3. Archivo dañado o basura -> devuelve falso limpiamente.
                File.WriteAllBytes(progreso.RutaPrimerCuadro, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
                Assert.That(progreso.IntentarCargarPrimerCuadro(out Texture2D texRota), Is.False);
                Assert.That(texRota, Is.Null);

                byte[] jpgCorrupto = new byte[256];
                jpgCorrupto[0] = 0xFF;
                jpgCorrupto[1] = 0xD8;
                jpgCorrupto[2] = 0xFF;
                for (int i = 3; i < jpgCorrupto.Length; i++) jpgCorrupto[i] = 0xAB;
                File.WriteAllBytes(progreso.RutaPrimerCuadro, jpgCorrupto);
                Assert.That(progreso.IntentarCargarPrimerCuadro(out Texture2D texCorrupta), Is.False);
                Assert.That(texCorrupta, Is.Null);

                // 4. Borrar() elimina partida y primer cuadro e invalida escrituras atrasadas de la generación previa.
                Assert.That(progreso.GuardarPrimerCuadro(jpg, genInicial), Is.True);
                progreso.Guardar(new DatosDeProgreso());
                Assert.That(progreso.ExisteGuardado, Is.True);
                Assert.That(progreso.ExistePrimerCuadro, Is.True);

                progreso.Borrar();
                Assert.That(progreso.ExisteGuardado, Is.False);
                Assert.That(progreso.ExistePrimerCuadro, Is.False);
                Assert.That(progreso.GuardarPrimerCuadro(jpg, genInicial), Is.False,
                    "Una captura en curso de antes de Empezar de nuevo no debe recrear el archivo.");
            }
            finally
            {
                if (texOrigen) Object.DestroyImmediate(texOrigen);
                if (texCargada) Object.DestroyImmediate(texCargada);
                progreso.Borrar();
            }
        }

        [Test]
        public void CuadroDelJugadorEnVentaUsaShaderImpresoYRespaldaEnLaminaFija()
        {
            string ruta = Path.Combine(Path.GetTempPath(), "ps-30g-caballete-" + Guid.NewGuid().ToString("N") + ".json");
            var progreso = new ProgresoDePartida { RutaPersonalizada = ruta };
            var go = new GameObject("PruebaPrimerCuadroEnVenta");
            var visor = go.AddComponent<CuadroDelJugadorEnVenta>();
            Texture2D texOrigen = null;

            try
            {
                // Sin archivo -> lámina fija.
                Assert.That(visor.ActualizarDesde(progreso), Is.False);
                Assert.That(visor.UsaLaminaFija, Is.True);
                Assert.That(visor.MuestraCuadroDelJugador, Is.False);

                // Con archivo válido -> foto impresa con shader Impreso (nunca pintado).
                texOrigen = new Texture2D(64, 36, TextureFormat.RGBA32, false);
                texOrigen.Apply();
                Assert.That(progreso.GuardarPrimerCuadro(texOrigen.EncodeToJPG(80)), Is.True);

                Assert.That(visor.ActualizarDesde(progreso), Is.True);
                Assert.That(visor.MuestraCuadroDelJugador, Is.True);
                Assert.That(visor.UsaLaminaFija, Is.False);
                Assert.That(visor.MaterialCuadroJugador, Is.Not.Null);
                Assert.That(visor.MaterialCuadroJugador.shader.name, Does.Contain("Impreso"),
                    "El primer cuadro en venta debe verse como impreso del simulacro, no pintado.");
                Assert.That(visor.MaterialCuadroJugador.GetFloat("_EstiloImpreso"), Is.EqualTo(1f).Within(0.01f));

                // Si el archivo se daña -> vuelve a la lámina fija.
                File.WriteAllText(progreso.RutaPrimerCuadro, "archivo-dañado-no-es-imagen");
                Assert.That(visor.ActualizarDesde(progreso), Is.False);
                Assert.That(visor.UsaLaminaFija, Is.True);
                Assert.That(visor.MuestraCuadroDelJugador, Is.False);
            }
            finally
            {
                if (texOrigen) Object.DestroyImmediate(texOrigen);
                Object.DestroyImmediate(go);
                progreso.Borrar();
            }
        }

        [Test]
        public void OficinaDelMundo4DespejaElCaballeteDeColumnasYMontaVisor()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "CiudadAlta.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();

            try
            {
                GameObject cuadro = GameObject.Find("PrimerCuadroEnVenta");
                Assert.That(cuadro, Is.Not.Null, "Falta PrimerCuadroEnVenta en CiudadAlta.");
                Assert.That(cuadro.GetComponent<CuadroDelJugadorEnVenta>(), Is.Not.Null,
                    "PrimerCuadroEnVenta debe llevar CuadroDelJugadorEnVenta.");

                Transform lienzo = cuadro.transform.Find("LienzoCuadroVenta");
                Assert.That(lienzo, Is.Not.Null);

                GameObject encGo = GameObject.Find("Encuadre: Oficina vacía de Le Catalogue");
                Assert.That(encGo, Is.Not.Null);
                Encuadre enc = encGo.GetComponent<Encuadre>();
                Assert.That(enc, Is.Not.Null);

                Vector3 desde = enc.PosicionMundo;
                Bounds b = lienzo.GetComponent<Renderer>().bounds;
                Vector3[] puntos =
                {
                    b.center,
                    b.center + new Vector3(-b.extents.x * 0.7f, 0f, 0f),
                    b.center + new Vector3(b.extents.x * 0.7f, 0f, 0f),
                    b.center + new Vector3(0f, b.extents.y * 0.6f, 0f),
                    b.center + new Vector3(0f, -b.extents.y * 0.6f, 0f),
                };

                foreach (Vector3 destino in puntos)
                {
                    Vector3 vec = destino - desde;
                    float dist = vec.magnitude;
                    RaycastHit[] impactos = Physics.RaycastAll(desde, vec / dist, dist - 0.15f,
                        OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
                    foreach (RaycastHit hit in impactos)
                    {
                        if (!hit.collider || hit.collider.transform.IsChildOf(cuadro.transform)) continue;
                        // La caja de colisión del escritorio es más alta que su dibujo: por encima del tablero no tapa la vista.
                        if (hit.collider.name == "EscritorioCatalogo"
                            && hit.point.y > 1.0f) continue;
                        Assert.Fail($"El objeto '{hit.collider.name}' tapa el caballete PrimerCuadroEnVenta desde la cámara de la oficina (a {hit.distance:F2} m).");
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void Mundo1CompletoTieneCartelVendedoraLaQueVendeYRelecturaDeSeco()
        {
            var datos = AssetDatabase.LoadAssetAtPath<DatosDeMundo>("Assets/PortSemblant/Datos/Mundo1/Mundo1_Mercado.asset");
            Assert.That(datos, Is.Not.Null);
            DatosDeSigno seco = datos.BuscarSigno("seco");
            Assert.That(seco, Is.Not.Null);
            Assert.That(seco.permiteRelectura, Is.True, "El signo seco del Mundo 1 debe permitir relectura.");

            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Single);
            try
            {
                GameObject cartel = GameObject.Find("Cartel: Figura de círculo cerrado (vendedora)");
                Assert.That(cartel, Is.Not.Null, "Falta el cartel de la figura en pose de vendedora en Mercado.");
                Assert.That(cartel.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Lamina_cartel_marchande"), Is.True,
                    "El cartel de vendedora debe llevar la lámina con el círculo cerrado.");

                GameObject nombrar = GameObject.Find("Nombrar: La que vende");
                Assert.That(nombrar, Is.Not.Null, "Falta «Nombrar: La que vende» en Mercado.");
                HabitanteEnEscena hab = nombrar.GetComponentInChildren<HabitanteEnEscena>(true);
                Assert.That(hab, Is.Not.Null, "«Nombrar: La que vende» debe incluir un habitante montado por MontarPersonajes.");
                Assert.That(hab.IdPersona, Is.EqualTo("vecina-la-que-vende"));
                Assert.That(hab.GetComponentInChildren<SkinnedMeshRenderer>(false), Is.Not.Null);
                Assert.That(hab.GetComponentInChildren<IComportamientoHabitante>(true), Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void TodosLosMundosDeclaranUmbralYMedallonDeUmbralEnSalida()
        {
            (string datosRuta, string escena, string idUmbral, string idClave)[] mundos =
            {
                ("Assets/PortSemblant/Datos/Mundo1/Mundo1_Mercado.asset", "Mercado.unity", "umbral-cestas", "seco"),
                ("Assets/PortSemblant/Datos/Mundo2/Mundo2_Almacenes.asset", "Almacenes.unity", "umbral-huellas", "clave-saco-cafe"),
                ("Assets/PortSemblant/Datos/Mundo3/Mundo3_Pasaje.asset", "Pasaje.unity", "umbral-escaparate", "postal-vendedora"),
                ("Assets/PortSemblant/Datos/Mundo4/Mundo4_CiudadAlta.asset", "CiudadAlta.unity", "umbral-banco", "nombre-ciudad"),
                ("Assets/PortSemblant/Datos/Mundo5/Mundo5_BarrioViejo.asset", "BarrioViejo.unity", "umbral-fachada", "casa-postal"),
            };

            try
            {
                foreach (var m in mundos)
                {
                    var dm = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(m.datosRuta);
                    Assert.That(dm, Is.Not.Null, $"Falta {m.datosRuta}");
                    string[] requeridos = dm.ObtenerIdsSignosDeSalida();
                    Assert.That(requeridos, Does.Contain(m.idUmbral), $"{dm.idMundo} debe exigir su umbral '{m.idUmbral}'.");
                    Assert.That(requeridos, Does.Contain(m.idClave), $"{dm.idMundo} debe exigir su clave '{m.idClave}'.");

                    EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + m.escena, OpenSceneMode.Single);
                    SalidaDeMundo salida = Object.FindObjectsByType<SalidaDeMundo>(FindObjectsSortMode.None)
                        .FirstOrDefault(s => !s.SiempreAbierta);
                    Assert.That(salida, Is.Not.Null, $"Falta salida principal en {m.escena}.");
                    Assert.That(salida.BuscarMedallon(m.idUmbral), Is.Not.Null,
                        $"La salida de {m.escena} debe mostrar medallón del umbral '{m.idUmbral}'.");
                    Assert.That(salida.BuscarMedallon(m.idClave), Is.Not.Null,
                        $"La salida de {m.escena} debe mostrar medallón del signo clave '{m.idClave}'.");
                    foreach (MedallonDeSalida med in salida.Medallones)
                        Assert.That(med.pintado.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(2),
                            $"El medallón pintado de '{med.idSigno}' en {m.escena} es un óvalo sin dibujo.");
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
