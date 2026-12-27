using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasSonidoMundos
    {
        static readonly (int Orden, string Escena)[] CincoMundos =
        {
            (1, "Mercado"),
            (2, "Almacenes"),
            (3, "Pasaje"),
            (4, "CiudadAlta"),
            (5, "BarrioViejo"),
        };

        [TearDown]
        public void LimpiarZonas()
        {
            foreach (ZonaDeColor z in Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None))
                if (z) z.Retirar();
        }

        [Test]
        public void TodosLosIdPersonaDeMundos2A5TienenSonidoVivoDesdeDatos()
        {
            List<string> rutasMundos = CargarRutasMundos2A5();
            Assert.That(rutasMundos.Count, Is.EqualTo(4), "Deben existir DatosDeMundo para los mundos 2 a 5.");

            int usosVerificados = 0;
            try
            {
                foreach (string rutaMundo in rutasMundos)
                {
                    DatosDeMundo mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);
                    Assert.That((bool)mundo, Is.True, $"No se pudo cargar {rutaMundo}.");
                    string nombreEscena = mundo.nombreEscena;
                    int orden = mundo.orden;

                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
                    // Recarga tras OpenScene(Single) para evitar referencias descargadas por Unity.
                    mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);
                    Dictionary<string, BancoSonidoVivo> bancos = ConstruirSonidoMundos.CargarBancosDeMundo(orden);
                    SignoEnEscena[] signosEscena = BuscarEnEscena<SignoEnEscena>(escena);
                    Assert.That(signosEscena.Length, Is.GreaterThanOrEqualTo(mundo.signos.Length),
                        $"Faltan signos montados en {nombreEscena}.");

                    foreach (DatosDeSigno datoSigno in mundo.signos)
                    {
                        Assert.That((bool)datoSigno, Is.True, $"Signo nulo en {rutaMundo}.");
                        SignoEnEscena enEscena = signosEscena.FirstOrDefault(s => s.Datos && s.Datos.idSigno == datoSigno.idSigno);
                        Assert.That(enEscena, Is.Not.Null, $"Falta SignoEnEscena '{datoSigno.idSigno}' en {nombreEscena}.");

                        SonidoPuesto puesto = enEscena.GetComponentInChildren<SonidoPuesto>(true);
                        Assert.That(puesto, Is.Not.Null, $"Falta SonidoPuesto en '{datoSigno.idSigno}' ({nombreEscena}).");
                        Assert.That(puesto.Simulacro, Is.Not.Null, $"Falta SonidoSimulacro en '{datoSigno.idSigno}'.");

                        foreach (UsoDato uso in datoSigno.usos)
                        {
                            Assert.That(uso, Is.Not.Null);
                            Assert.That(string.IsNullOrWhiteSpace(uso.idPersona), Is.False);
                            Assert.That(bancos.TryGetValue(uso.idPersona, out BancoSonidoVivo banco), Is.True,
                                $"Falta BancoSonidoVivo para idPersona '{uso.idPersona}' en mundo {orden}.");
                            Assert.That(banco.EsValido, Is.True, $"Banco inválido para '{uso.idPersona}'.");
                            Assert.That(banco.piezas.Length, Is.GreaterThanOrEqualTo(9),
                                $"El banco '{uso.idPersona}' tiene demasiadas pocas piezas ({banco.piezas.Length}).");
                            Assert.That(banco.familias.Length, Is.EqualTo(banco.piezas.Length),
                                $"El banco '{uso.idPersona}' debe asignar familia a cada pieza.");
                            Assert.That(banco.piezas.All(c => c != null), Is.True,
                                $"Hay un AudioClip nulo en el banco '{uso.idPersona}'.");

                            SonidoPuesto.EnlaceZona enlace = puesto.Enlaces.FirstOrDefault(e => e.Vivo && e.Vivo.IdPersona == uso.idPersona);
                            Assert.That(enlace.Vivo, Is.Not.Null,
                                $"Falta SonidoVivoPuesto para '{uso.idPersona}' en '{datoSigno.idSigno}' ({nombreEscena}).");
                            Assert.That(enlace.Zona, Is.Not.Null,
                                $"Falta ZonaDeColor enlazada para '{uso.idPersona}' en '{datoSigno.idSigno}'.");
                            Assert.That(enlace.Vivo.Banco, Is.EqualTo(banco));
                            Assert.That(enlace.Vivo.Piezas.Count, Is.EqualTo(banco.piezas.Length));
                            usosVerificados++;
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Assert.That(usosVerificados, Is.GreaterThanOrEqualTo(20),
                $"Se esperaban al menos 20 usos en mundos 2 a 5 y se comprobaron {usosVerificados}.");
        }

        [Test]
        public void LosDosUsosDeCadaSignoClaveUsanBancosDistintos()
        {
            List<string> rutasMundos = CargarRutasMundos2A5();
            int clavesVerificadas = 0;

            try
            {
                foreach (string rutaMundo in rutasMundos)
                {
                    DatosDeMundo mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);
                    Assert.That((bool)mundo, Is.True, $"No se pudo cargar {rutaMundo}.");
                    string nombreEscena = mundo.nombreEscena;
                    int orden = mundo.orden;

                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
                    // Recarga tras OpenScene(Single) para que todos los DatosDeSigno permanezcan vivos.
                    mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);
                    Dictionary<string, BancoSonidoVivo> bancos = ConstruirSonidoMundos.CargarBancosDeMundo(orden);
                    SignoEnEscena[] signosEscena = BuscarEnEscena<SignoEnEscena>(escena);

                    foreach (DatosDeSigno clave in mundo.signos.Where(s => s && s.esSignoClave))
                    {
                        Assert.That(clave.usos.Length, Is.EqualTo(2),
                            $"El signo clave '{clave.idSigno}' debe tener dos usos.");
                        string idA = clave.usos[0].idPersona;
                        string idB = clave.usos[1].idPersona;
                        Assert.That(idA, Is.Not.EqualTo(idB));

                        BancoSonidoVivo bancoA = bancos[idA];
                        BancoSonidoVivo bancoB = bancos[idB];
                        Assert.That(bancoA, Is.Not.EqualTo(bancoB));

                        var clipsA = new HashSet<AudioClip>(bancoA.piezas);
                        int solapados = bancoB.piezas.Count(c => clipsA.Contains(c));
                        Assert.That(solapados, Is.EqualTo(0),
                            $"Los dos usos de '{clave.idSigno}' ({idA} y {idB}) comparten clips.");

                        SignoEnEscena enEscena = signosEscena.First(s => s.Datos && s.Datos.idSigno == clave.idSigno);
                        SonidoPuesto puesto = enEscena.GetComponentInChildren<SonidoPuesto>(true);
                        SonidoVivoPuesto vivoA = puesto.Enlaces.First(e => e.Vivo.IdPersona == idA).Vivo;
                        SonidoVivoPuesto vivoB = puesto.Enlaces.First(e => e.Vivo.IdPersona == idB).Vivo;
                        Assert.That(vivoA, Is.Not.EqualTo(vivoB));
                        Assert.That(vivoA.Banco, Is.Not.EqualTo(vivoB.Banco));
                        clavesVerificadas++;
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Assert.That(clavesVerificadas, Is.EqualTo(4), "Deben verificarse los cuatro signos clave de mundos 2 a 5.");
        }

        [Test]
        public void CambiarLaUnicaCandidataCambiaLosCincoMundosYAviso()
        {
            var seleccion = AssetDatabase.LoadAssetAtPath<SeleccionSimulacro>(ConstruirSonidoMundos.RutaSeleccion);
            Assert.That(seleccion, Is.Not.Null, $"Falta {ConstruirSonidoMundos.RutaSeleccion}.");
            CandidataSimulacro original = seleccion.Candidata;
            Assert.That(original, Is.EqualTo(CandidataSimulacro.Altavoz), "La candidata por defecto debe ser Altavoz.");

            try
            {
                foreach ((int orden, string escenaNombre) in CincoMundos)
                {
                    AudioClip[] esperados = ConstruirSonidoMundos.CargarSimulacrosDeMundo(orden);
                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + escenaNombre + ".unity", OpenSceneMode.Single);
                    SonidoSimulacro[] simulacros = BuscarEnEscena<SonidoSimulacro>(escena);
                    Assert.That(simulacros.Length, Is.EqualTo(4), $"Debe haber 4 SonidoSimulacro en {escenaNombre}.");

                    foreach (SonidoSimulacro sim in simulacros)
                        Assert.That(sim.Seleccion, Is.EqualTo(seleccion), $"Un simulacro de {escenaNombre} no apunta a SeleccionSimulacro.");

                    var clipsVistos = new HashSet<AudioClip>();
                    foreach (CandidataSimulacro cand in new[] { CandidataSimulacro.Vitrina, CandidataSimulacro.Altavoz, CandidataSimulacro.Espejo })
                    {
                        seleccion.Candidata = cand;
                        foreach (SonidoSimulacro sim in simulacros)
                        {
                            Assert.That(sim.Candidata, Is.EqualTo(cand));
                            Assert.That(sim.ClipActual, Is.EqualTo(esperados[(int)cand]),
                                $"Mundo {orden} ({escenaNombre}) no cambió al clip {cand}.");
                        }
                        clipsVistos.Add(simulacros[0].ClipActual);
                    }
                    Assert.That(clipsVistos.Count, Is.EqualTo(3), $"Las tres candidatas del mundo {orden} deben ser clips distintos.");
                }

                Scene baseEscena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
                AvisoSimulacro aviso = BuscarEnEscena<AvisoSimulacro>(baseEscena).FirstOrDefault();
                Assert.That(aviso, Is.Not.Null, "Falta AvisoSimulacro en Base.");
                Assert.That(aviso.Seleccion, Is.EqualTo(seleccion));

                foreach (CandidataSimulacro cand in new[] { CandidataSimulacro.Vitrina, CandidataSimulacro.Altavoz, CandidataSimulacro.Espejo })
                {
                    seleccion.Candidata = cand;
                    var clipsPorMundo = new HashSet<AudioClip>();
                    for (int orden = 1; orden <= 5; orden++)
                    {
                        aviso.FijarMundo(orden);
                        AudioClip esperado = ConstruirSonidoMundos.CargarSimulacrosDeMundo(orden)[(int)cand];
                        Assert.That(aviso.MundoActual, Is.EqualTo(orden));
                        Assert.That(aviso.ClipActual, Is.EqualTo(esperado),
                            $"AvisoSimulacro no devolvió la melodía de mundo {orden} para {cand}.");
                        clipsPorMundo.Add(aviso.ClipActual);
                    }
                    Assert.That(clipsPorMundo.Count, Is.EqualTo(5),
                        $"Cada uno de los cinco mundos debe tener su propia variante de {cand}.");
                }
            }
            finally
            {
                seleccion.Candidata = original;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void WavsDeMundos2A5CabenEn60MbNoSaturanYBuclesCierranSinSalto()
        {
            long bytesTotales = 0;
            int cantidad = 0;

            for (int orden = 2; orden <= 5; orden++)
            {
                string carpeta = ConstruirSonidoMundos.CarpetaMundo(orden).TrimEnd('/');
                string[] archivos = Directory.GetFiles(carpeta, "*.wav", SearchOption.TopDirectoryOnly);
                Assert.That(archivos.Length, Is.GreaterThanOrEqualTo(50), $"Faltan WAV en {carpeta}.");

                foreach (string ruta in archivos)
                {
                    bytesTotales += new FileInfo(ruta).Length;
                    cantidad++;
                    string rutaAsset = ruta.Replace('\\', '/');
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(rutaAsset);
                    Assert.That(clip, Is.Not.Null, $"No se pudo cargar {rutaAsset}.");
                    Assert.That(clip.channels, Is.EqualTo(1), $"{rutaAsset} debe ser mono.");
                    Assert.That(clip.frequency, Is.EqualTo(48000), $"{rutaAsset} debe estar a 48 kHz.");

                    var datos = new float[clip.samples];
                    Assert.That(clip.GetData(datos, 0), Is.True, $"No se pudieron leer muestras de {rutaAsset}.");

                    float pico = 0f;
                    double suma = 0.0;
                    for (int i = 0; i < datos.Length; i++)
                    {
                        float a = Mathf.Abs(datos[i]);
                        if (a > pico) pico = a;
                        suma += datos[i];
                    }
                    Assert.That(pico, Is.LessThan(0.92f), $"{rutaAsset} satura ({pico:F4}).");
                    Assert.That(pico, Is.GreaterThan(0.05f), $"{rutaAsset} suena demasiado bajo ({pico:F4}).");
                    Assert.That(Math.Abs(suma / datos.Length), Is.LessThan(0.005), $"{rutaAsset} tiene desplazamiento DC.");

                    string nombre = Path.GetFileName(rutaAsset);
                    if (nombre.StartsWith("simulacro_", StringComparison.Ordinal))
                    {
                        float salto = Mathf.Abs(datos[0] - datos[^1]);
                        Assert.That(salto, Is.LessThan(0.005f), $"{nombre} presenta salto en el corte ({salto:F5}).");
                    }
                    else if (nombre.StartsWith("ambiente_", StringComparison.Ordinal))
                    {
                        float salto = Mathf.Abs(datos[0] - datos[^1]);
                        Assert.That(salto, Is.LessThan(0.025f), $"{nombre} presenta salto en el corte ({salto:F5}).");
                        Assert.That(clip.length, Is.EqualTo(12f).Within(0.05f), $"{nombre} debe durar 12 s.");
                    }
                }
            }

            double mb = bytesTotales / (1024.0 * 1024.0);
            Assert.That(cantidad, Is.GreaterThanOrEqualTo(230));
            Assert.That(mb, Is.LessThan(60.0), $"Los WAV nuevos ocupan {mb:F2} MiB y superan 60 MiB.");

            string[] estudiosEsperados =
            {
                "estudio_mundo2_almacenes",
                "estudio_mundo3_pasaje",
                "estudio_mundo4_ciudad_alta",
                "estudio_mundo5_barrio_viejo",
            };
            foreach (string est in estudiosEsperados)
            {
                Assert.That(File.Exists($"Estudios/sonido/mundos/{est}.wav"), Is.True, $"Falta {est}.wav.");
                Assert.That(File.Exists($"Estudios/sonido/mundos/{est}.png"), Is.True, $"Falta {est}.png.");
            }
        }

        [Test]
        public void SecuenciaVivaNoRepiteYEnMundo5LosPasosNoSonRegulares()
        {
            for (int orden = 2; orden <= 5; orden++)
            {
                Dictionary<string, BancoSonidoVivo> bancos = ConstruirSonidoMundos.CargarBancosDeMundo(orden);
                Assert.That(bancos.Count, Is.EqualTo(5), $"Mundo {orden} debe tener 5 bancos vivos.");

                foreach (BancoSonidoVivo banco in bancos.Values)
                {
                    var secA = new SecuenciadorVivo(
                        banco.piezas.Length, banco.familias, banco.semillaPorDefecto,
                        banco.esperaMinima, banco.esperaMaxima,
                        banco.alturaMinima, banco.alturaMaxima,
                        banco.intensidadMinima, banco.intensidadMaxima,
                        banco.sinPulsoRegular);
                    var secB = new SecuenciadorVivo(
                        banco.piezas.Length, banco.familias, banco.semillaPorDefecto + 97,
                        banco.esperaMinima, banco.esperaMaxima,
                        banco.alturaMinima, banco.alturaMaxima,
                        banco.intensidadMinima, banco.intensidadMaxima,
                        banco.sinPulsoRegular);

                    var evA = Recolectar(secA, 72);
                    var evB = Recolectar(secB, 72);

                    VerificarSinRepeticion(evA, banco.idPersona);
                    int distintos = 0;
                    for (int i = 0; i < evA.Count; i++)
                        if (evA[i].Indice != evB[i].Indice) distintos++;
                    Assert.That(distintos, Is.GreaterThan(45), $"Dos semillas de '{banco.idPersona}' resultaron demasiado iguales.");

                    if (banco.idPersona == "fiesta-calle" || banco.idPersona == "comparsa-improvisa")
                    {
                        Assert.That(banco.sinPulsoRegular, Is.True, $"'{banco.idPersona}' debe evitar compás regular.");
                        float cv = CoeficienteDeVariacion(evA.Select(e => e.Espera).ToArray());
                        Assert.That(cv, Is.GreaterThan(0.25f),
                            $"Los intervalos de '{banco.idPersona}' resultaron demasiado regulares (CV={cv:F3}).");
                    }
                }
            }

            // En la propia figura, caminar sobre tierra (Mundo 5) produce zancadas irregulares sin compás.
            var go = new GameObject("Prueba Pasos Mundo 5");
            try
            {
                var pasos = go.AddComponent<PasosFigura>();
                pasos.Reiniciar(505);
                var zancadasTierra = new float[60];
                var zancadasMadera = new float[60];
                for (int i = 0; i < 60; i++)
                {
                    zancadasTierra[i] = pasos.SiguienteDistanciaPara(SuperficiePaso.Tierra);
                    zancadasMadera[i] = pasos.SiguienteDistanciaPara(SuperficiePaso.Madera);
                }

                float cvTierra = CoeficienteDeVariacion(zancadasTierra);
                float cvMadera = CoeficienteDeVariacion(zancadasMadera);
                Assert.That(cvTierra, Is.GreaterThan(0.25f),
                    $"Los intervalos entre pasos del mundo 5 son demasiado regulares (CV={cvTierra:F3}).");
                Assert.That(cvTierra, Is.GreaterThan(cvMadera * 4f),
                    "Los pasos en tierra del mundo 5 deben ser claramente más irregulares que en madera.");
                Assert.That(zancadasTierra.Max() / zancadasTierra.Min(), Is.GreaterThan(1.8f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AlCompletarUnSignoEnMundos2A5CallaSoloSuSimulacroYNoLosDemas()
        {
            try
            {
                foreach ((int _, string escenaNombre) in CincoMundos.Skip(1))
                {
                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + escenaNombre + ".unity", OpenSceneMode.Single);
                    SonidoPuesto[] puestos = BuscarEnEscena<SonidoPuesto>(escena);
                    Assert.That(puestos.Length, Is.EqualTo(4), $"Debe haber 4 SonidoPuesto en {escenaNombre}.");

                    for (int i = 0; i < puestos.Length; i++)
                    {
                        puestos[i].Simulacro.Restaurar();
                        puestos[i].Sincronizar();
                        Assert.That(puestos[i].Simulacro.EstaSonando, Is.True,
                            $"El simulacro {i} de {escenaNombre} debe sonar al inicio.");
                    }

                    SonidoPuesto objetivo = puestos[0];
                    SonidoPuesto.EnlaceZona enlace = objetivo.Enlaces[0];
                    enlace.Zona.Fijar(enlace.Zona.Total);
                    for (int i = 0; i < puestos.Length; i++) puestos[i].Sincronizar();

                    Assert.That(objetivo.Simulacro.EstaSonando, Is.False,
                        $"El simulacro del signo completado en {escenaNombre} siguió sonando.");
                    Assert.That(objetivo.Simulacro.VolumenActual, Is.EqualTo(0f));
                    Assert.That(enlace.Vivo.Presencia, Is.EqualTo(1f).Within(0.001f));

                    for (int i = 1; i < puestos.Length; i++)
                    {
                        Assert.That(puestos[i].Simulacro.EstaSonando, Is.True,
                            $"Completar un signo en {escenaNombre} silenció indebidamente el signo {i}.");
                        Assert.That(puestos[i].Simulacro.VolumenActual, Is.GreaterThan(0.1f));
                    }

                    enlace.Zona.Retirar();
                    objetivo.Sincronizar();
                    Assert.That(objetivo.Simulacro.EstaSonando, Is.True);
                    Assert.That(enlace.Vivo.Presencia, Is.EqualTo(0f));
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void AmbienteCruzaSuavementeYPasosDetectanLasCuatroSuperficiesNuevas()
        {
            Assert.That(PasosFigura.ClasificarSuperficie("Explanada de llegada", "Almacenes"), Is.EqualTo(SuperficiePaso.Sal));
            Assert.That(PasosFigura.ClasificarSuperficie("Muelle de carga (madera)", "Almacenes"), Is.EqualTo(SuperficiePaso.Madera));
            Assert.That(PasosFigura.ClasificarSuperficie("Terraza de salida", "Mercado"), Is.EqualTo(SuperficiePaso.Piedra));
            Assert.That(PasosFigura.ClasificarSuperficie("Suelo galería sur", "Pasaje"), Is.EqualTo(SuperficiePaso.Baldosa));
            Assert.That(PasosFigura.ClasificarSuperficie("Escalinata_1_RampaPiedra", "CiudadAlta"), Is.EqualTo(SuperficiePaso.PiedraEscalera));
            Assert.That(PasosFigura.ClasificarSuperficie("Descansillo_2", "CiudadAlta"), Is.EqualTo(SuperficiePaso.PiedraEscalera));
            Assert.That(PasosFigura.ClasificarSuperficie("Suelo Barrio Viejo", "BarrioViejo"), Is.EqualTo(SuperficiePaso.Tierra));

            try
            {
                Scene baseEscena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
                AmbienteCiudad amb = BuscarEnEscena<AmbienteCiudad>(baseEscena).FirstOrDefault();
                Assert.That(amb, Is.Not.Null);

                // Mundo 1 conserva el comportamiento por Z sin cambios.
                amb.CambiarAMundo(1, inmediato: true);
                amb.ActualizarConPosicion(-40f);
                Assert.That(amb.PesoMuelle, Is.EqualTo(1f).Within(0.001f));
                Assert.That(amb.PesoMercado, Is.EqualTo(0f).Within(0.001f));
                amb.ActualizarConPosicion(25f);
                Assert.That(amb.PesoMuelle, Is.EqualTo(0f).Within(0.001f));
                Assert.That(amb.PesoMercado, Is.EqualTo(1f).Within(0.001f));

                // Cruce suave entre mundos 1, 2, 3, 4 y 5.
                for (int destino = 2; destino <= 5; destino++)
                {
                    int origen = destino - 1;
                    amb.CambiarAMundo(destino, inmediato: false);
                    amb.AvanzarCruce(1.1f);
                    Assert.That(amb.PesoMundo(origen), Is.GreaterThan(0.2f).And.LessThan(0.8f),
                        $"El ambiente de mundo {origen} debe salir de forma gradual.");
                    Assert.That(amb.PesoMundo(destino), Is.GreaterThan(0.2f).And.LessThan(0.8f),
                        $"El ambiente de mundo {destino} debe entrar de forma gradual.");

                    amb.AvanzarCruce(2.0f);
                    Assert.That(amb.PesoMundo(origen), Is.EqualTo(0f).Within(0.001f));
                    Assert.That(amb.PesoMundo(destino), Is.EqualTo(1f).Within(0.001f));
                }

                // Detección real sobre la geometría guardada de las cuatro escenas nuevas (incluyendo escalinata en Ignore Raycast).
                VerificarSuperficieEnEscena("Almacenes", new Vector3(0f, 0.05f, 18.5f), SuperficiePaso.Sal);
                VerificarSuperficieEnEscena("Almacenes", new Vector3(21f, 0.05f, 29f), SuperficiePaso.Madera);
                VerificarSuperficieEnEscena("Pasaje", new Vector3(0f, 0.05f, 54f), SuperficiePaso.Baldosa);
                VerificarSuperficieEnEscena("CiudadAlta", new Vector3(0f, 0.85f, 32.4f), SuperficiePaso.PiedraEscalera);
                VerificarSuperficieEnEscena("CiudadAlta", new Vector3(0f, 0.05f, 23f), SuperficiePaso.Piedra);
                VerificarSuperficieEnEscena("BarrioViejo", new Vector3(0f, 0.05f, 50f), SuperficiePaso.Tierra);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void RegresoUsaBancosDeLosDosUsosSinSimulacroYSilenciaTramosSinRehacer()
        {
            try
            {
                Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Regreso.unity", OpenSceneMode.Single);
                SonidoSimulacro[] simulacros = BuscarEnEscena<SonidoSimulacro>(escena);
                Assert.That(simulacros, Is.Empty, "El Regreso no debe llevar ningún SonidoSimulacro.");

                ControladorDeRegreso ctrl = BuscarEnEscena<ControladorDeRegreso>(escena).FirstOrDefault();
                Assert.That(ctrl, Is.Not.Null, "Falta ControladorDeRegreso en Regreso.unity.");
                Assert.That(ctrl.Tramos.Count, Is.EqualTo(5));

                for (int i = 0; i < ctrl.Tramos.Count; i++)
                {
                    TramoDeRegreso tramo = ctrl.Tramos[i];
                    (string idA, string idB) = ConstruirSonidoMundos.ObtenerIdPersonasClaveDeMundo(tramo.OrdenMundo);
                    BancoSonidoVivo bancoA = ConstruirSonidoMundos.CargarBancoDeMundo(tramo.OrdenMundo, idA);
                    BancoSonidoVivo bancoB = ConstruirSonidoMundos.CargarBancoDeMundo(tramo.OrdenMundo, idB);

                    Assert.That(tramo.SonidoUsoA, Is.Not.Null, $"Falta SonidoUsoA en {tramo.name}.");
                    Assert.That(tramo.SonidoUsoB, Is.Not.Null, $"Falta SonidoUsoB en {tramo.name}.");
                    Assert.That(tramo.SonidoUsoA.Banco, Is.EqualTo(bancoA));
                    Assert.That(tramo.SonidoUsoB.Banco, Is.EqualTo(bancoB));
                    Assert.That(tramo.SonidoUsoA.IdPersona, Is.EqualTo(idA));
                    Assert.That(tramo.SonidoUsoB.IdPersona, Is.EqualTo(idB));
                    Assert.That(tramo.SonidoUsoA.Banco, Is.Not.EqualTo(tramo.SonidoUsoB.Banco));
                }

                // Aplica tres signos clave (mezclando uso A y uso B) y deja dos sin rehacer.
                var progreso = new DatosDeProgreso();
                progreso.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-1", idSigno = "seco", idPersona = "quien-pesca", paleta = "pesca", esSignoClave = true });
                progreso.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-3", idSigno = "postal-vendedora", idPersona = "la-vendedora", paleta = "vendedora", esSignoClave = true });
                progreso.RegistrarSignoRehecho(new SignoGuardado { idMundo = "mundo-5", idSigno = "casa-postal", idPersona = "fiesta-calle", paleta = "fiesta", esSignoClave = true });

                for (int i = 0; i < ctrl.Tramos.Count; i++)
                    ctrl.Tramos[i].AplicarDesdeProgreso(progreso);

                // Tramo 1 (rehecho, uso B): lejos calla, al acercarse sube, cerca con color pleno llega a 1 y el uso A queda en 0.
                TramoDeRegreso t1 = ctrl.BuscarTramo(1);
                Vector3 centro1 = t1.Zona.transform.position;
                t1.SincronizarSonido(centro1 + new Vector3(0f, 0f, 30f));
                Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(0f));
                Assert.That(t1.SonidoUsoA.Presencia, Is.EqualTo(0f));

                t1.SincronizarSonido(centro1 + new Vector3(0f, 0f, 10f));
                Assert.That(t1.SonidoUsoB.Presencia, Is.GreaterThan(0.1f).And.LessThan(0.95f));
                Assert.That(t1.SonidoUsoA.Presencia, Is.EqualTo(0f));

                t1.SincronizarSonido(centro1 + new Vector3(0f, 0f, 2f));
                Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(1f).Within(0.001f));
                Assert.That(t1.SonidoUsoA.Presencia, Is.EqualTo(0f));

                // Al llegar el color progresivamente, la presencia sigue la curva de llegada del color.
                t1.Zona.Fijar(1f);
                t1.SincronizarSonido(centro1);
                Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(0f));
                t1.Zona.Fijar(6f);
                t1.SincronizarSonido(centro1);
                Assert.That(t1.SonidoUsoB.Presencia, Is.GreaterThan(0.1f).And.LessThan(0.9f));
                t1.Zona.Fijar(t1.Zona.Total);
                t1.SincronizarSonido(centro1);
                Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(1f).Within(0.001f));

                // Tramo 3 (rehecho, uso A): suena uso A, calla uso B.
                TramoDeRegreso t3 = ctrl.BuscarTramo(3);
                t3.SincronizarSonido(t3.Zona.transform.position);
                Assert.That(t3.SonidoUsoA.Presencia, Is.EqualTo(1f).Within(0.001f));
                Assert.That(t3.SonidoUsoB.Presencia, Is.EqualTo(0f));

                // Tramos 2 y 4 (sin rehacer): silencio absoluto incluso junto al puesto.
                foreach (int ordenSinRehacer in new[] { 2, 4 })
                {
                    TramoDeRegreso sin = ctrl.BuscarTramo(ordenSinRehacer);
                    Assert.That(sin.TieneColor, Is.False);
                    sin.SincronizarSonido(sin.Zona.transform.position);
                    Assert.That(sin.SonidoUsoA.Presencia, Is.EqualTo(0f));
                    Assert.That(sin.SonidoUsoB.Presencia, Is.EqualTo(0f));
                }
            }
            finally
            {
                LimpiarZonas();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        static void VerificarSuperficieEnEscena(string nombreEscena, Vector3 posicion, SuperficiePaso esperada)
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
            var sonda = new GameObject("Sonda Pasos");
            try
            {
                sonda.transform.position = posicion;
                var pasos = sonda.AddComponent<PasosFigura>();
                Physics.SyncTransforms();
                Assert.That(pasos.DetectarSuperficie(posicion), Is.EqualTo(esperada),
                    $"Superficie inesperada en {nombreEscena} en {posicion}.");
            }
            finally
            {
                Object.DestroyImmediate(sonda);
            }
        }

        static List<string> CargarRutasMundos2A5()
        {
            string[] guids = AssetDatabase.FindAssets("t:DatosDeMundo", new[] { "Assets/PortSemblant/Datos" });
            return guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(ruta => (ruta, mundo: AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ruta)))
                .Where(par => par.mundo && par.mundo.orden >= 2 && par.mundo.orden <= 5)
                .OrderBy(par => par.mundo.orden)
                .Select(par => par.ruta)
                .ToList();
        }

        static T[] BuscarEnEscena<T>(Scene escena) where T : Component
        {
            var lista = new List<T>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
                lista.AddRange(raiz.GetComponentsInChildren<T>(true));
            return lista.ToArray();
        }

        static List<EventoVivo> Recolectar(SecuenciadorVivo sec, int n)
        {
            var lista = new List<EventoVivo>(n);
            for (int i = 0; i < n; i++) lista.Add(sec.Siguiente());
            return lista;
        }

        static void VerificarSinRepeticion(List<EventoVivo> eventos, string idPersona)
        {
            var trigramas = new HashSet<(int, int, int)>();
            for (int i = 1; i < eventos.Count; i++)
                Assert.That(eventos[i].Indice, Is.Not.EqualTo(eventos[i - 1].Indice),
                    $"Repetición inmediata en '{idPersona}' paso {i}.");
            for (int i = 2; i < eventos.Count; i++)
            {
                var tri = (eventos[i - 2].Indice, eventos[i - 1].Indice, eventos[i].Indice);
                Assert.That(trigramas.Add(tri), Is.True,
                    $"Trigrama repetido {tri} en '{idPersona}' paso {i}.");
            }
        }

        static float CoeficienteDeVariacion(float[] valores)
        {
            double media = valores.Average();
            double var = valores.Average(v => (v - media) * (v - media));
            return (float)(Math.Sqrt(var) / Math.Max(media, 1e-6));
        }
    }
}
