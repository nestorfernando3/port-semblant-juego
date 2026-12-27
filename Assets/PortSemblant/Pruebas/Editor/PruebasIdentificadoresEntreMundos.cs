using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de editor de integridad entre los cinco mundos y el regreso:
    /// comprueba que todo <c>idSignoOrigen</c> (en activos y escenas), todo signo clave de
    /// <see cref="VistaCiudadTendida"/> y toda referencia de cadena existen en el <see cref="DatosDeMundo"/> que nombran.
    /// </summary>
    public sealed class PruebasIdentificadoresEntreMundos
    {
        static readonly string[] RutasMundosJuego =
        {
            "Assets/PortSemblant/Datos/Mundo1/Mundo1_Mercado.asset",
            "Assets/PortSemblant/Datos/Mundo2/Mundo2_Almacenes.asset",
            "Assets/PortSemblant/Datos/Mundo3/Mundo3_Pasaje.asset",
            "Assets/PortSemblant/Datos/Mundo4/Mundo4_CiudadAlta.asset",
            "Assets/PortSemblant/Datos/Mundo5/Mundo5_BarrioViejo.asset",
            "Assets/PortSemblant/Datos/Regreso/Mundo6_Regreso.asset",
        };

        [Test]
        public void TodoIdSignoOrigenEnDatosDeSignoExisteEnElMundoQueNombra()
        {
            Dictionary<string, DatosDeMundo> mundos = CargarMundosPorId();
            string[] guids = AssetDatabase.FindAssets("t:DatosDeSigno", new[] { "Assets/PortSemblant/Datos" });
            Assert.That(guids.Length, Is.GreaterThanOrEqualTo(20), "Faltan activos DatosDeSigno.");

            int referenciasEncontradas = 0;
            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                DatosDeSigno signo = AssetDatabase.LoadAssetAtPath<DatosDeSigno>(ruta);
                Assert.That(signo, Is.Not.Null, $"No se pudo cargar '{ruta}'.");
                if (signo.elementos == null) continue;

                foreach (ElementoDato elem in signo.elementos)
                {
                    if (elem == null) continue;
                    bool tieneMundo = !string.IsNullOrWhiteSpace(elem.idMundoOrigen);
                    bool tieneSigno = !string.IsNullOrWhiteSpace(elem.idSignoOrigen);
                    if (!tieneMundo && !tieneSigno) continue;

                    referenciasEncontradas++;
                    Assert.That(tieneMundo && tieneSigno, Is.True,
                        $"Referencia incompleta en '{ruta}' (elemento '{elem.id}'): mundo='{elem.idMundoOrigen}', signo='{elem.idSignoOrigen}'.");
                    Assert.That(mundos.TryGetValue(elem.idMundoOrigen, out DatosDeMundo mundoOrigen), Is.True,
                        $"'{ruta}' (elemento '{elem.id}') nombra el mundo inexistente '{elem.idMundoOrigen}'.");
                    Assert.That(mundoOrigen.BuscarSigno(elem.idSignoOrigen), Is.Not.Null,
                        $"'{ruta}' (elemento '{elem.id}') nombra el signo inexistente '{elem.idSignoOrigen}' en '{elem.idMundoOrigen}'.");
                }
            }

            Assert.That(referenciasEncontradas, Is.GreaterThanOrEqualTo(4),
                "Deben existir al menos los cuatro enlaces entre mundos declarados (hielo, saco, caja y postal).");
        }

        [Test]
        public void TodoPuntoDeElementoDeOtroMundoEnEscenasExisteEnSuMundoOrigen()
        {
            string[] escenas = { "Mercado", "Almacenes", "Pasaje", "CiudadAlta", "BarrioViejo" };
            int puntosEntreMundos = 0;

            try
            {
                foreach (string nombreEscena in escenas)
                {
                    string ruta = ConstruirEscenas.Carpeta + nombreEscena + ".unity";
                    Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                    // OpenScene(..., Single) descarga activos no referenciados por la escena anterior.
                    Dictionary<string, DatosDeMundo> mundos = CargarMundosPorId();
                    PuntoDeElemento[] puntos = escena.GetRootGameObjects()
                        .SelectMany(go => go.GetComponentsInChildren<PuntoDeElemento>(true))
                        .ToArray();

                    foreach (PuntoDeElemento p in puntos)
                    {
                        bool tieneMundo = !string.IsNullOrWhiteSpace(p.IdMundoOrigen);
                        bool tieneSigno = !string.IsNullOrWhiteSpace(p.IdSignoOrigen);
                        if (!tieneMundo && !tieneSigno) continue;

                        puntosEntreMundos++;
                        Assert.That(tieneMundo && tieneSigno, Is.True,
                            $"PuntoDeElemento '{p.IdElemento}' en '{nombreEscena}' tiene origen incompleto.");
                        Assert.That(mundos.TryGetValue(p.IdMundoOrigen, out DatosDeMundo mundoOrigen), Is.True,
                            $"PuntoDeElemento '{p.IdElemento}' en '{nombreEscena}' nombra el mundo inexistente '{p.IdMundoOrigen}'.");
                        Assert.That(mundoOrigen.BuscarSigno(p.IdSignoOrigen), Is.Not.Null,
                            $"PuntoDeElemento '{p.IdElemento}' en '{nombreEscena}' nombra el signo inexistente '{p.IdSignoOrigen}' en '{p.IdMundoOrigen}'.");
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Assert.That(puntosEntreMundos, Is.GreaterThanOrEqualTo(5),
                "Deben encontrarse los cinco puntos entre mundos (hielo, saco, toldo, caja y postal).");
        }

        [Test]
        public void TodoSignoClaveDeVistaCiudadTendidaExisteEnLosDatosDelMundoQueNombra()
        {
            try
            {
                EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "CiudadAlta.unity", OpenSceneMode.Single);
                Dictionary<string, DatosDeMundo> mundos = CargarMundosPorId();
                VistaCiudadTendida vista = Object.FindAnyObjectByType<VistaCiudadTendida>();
                Assert.That(vista, Is.Not.Null, "Falta VistaCiudadTendida en CiudadAlta.unity.");
                Assert.That(vista.Distritos, Is.Not.Null);
                Assert.That(vista.Distritos.Count, Is.EqualTo(5),
                    "VistaCiudadTendida debe declarar exactamente los cinco distritos de los mundos 1 a 5.");

                var mundosVistos = new HashSet<string>(StringComparer.Ordinal);
                foreach (DistritoCiudadTendida distrito in vista.Distritos)
                {
                    Assert.That(distrito, Is.Not.Null);
                    Assert.That(string.IsNullOrWhiteSpace(distrito.idMundo), Is.False,
                        "Un distrito de VistaCiudadTendida tiene idMundo vacío.");
                    Assert.That(mundosVistos.Add(distrito.idMundo), Is.True,
                        $"Distrito duplicado '{distrito.idMundo}' en VistaCiudadTendida.");
                    Assert.That(mundos.TryGetValue(distrito.idMundo, out DatosDeMundo dm), Is.True,
                        $"VistaCiudadTendida nombra el mundo inexistente '{distrito.idMundo}'.");
                    Assert.That(distrito.zona, Is.Not.Null,
                        $"El distrito '{distrito.idMundo}' de VistaCiudadTendida no tiene ZonaDeColor.");
                    Assert.That(distrito.signosClave, Is.Not.Null.And.Not.Empty,
                        $"El distrito '{distrito.idMundo}' de VistaCiudadTendida no lista signos clave.");

                    foreach (string idSigno in distrito.signosClave)
                    {
                        Assert.That(string.IsNullOrWhiteSpace(idSigno), Is.False,
                            $"Signo clave vacío en distrito '{distrito.idMundo}' de VistaCiudadTendida.");
                        Assert.That(dm.BuscarSigno(idSigno), Is.Not.Null,
                            $"VistaCiudadTendida nombra el signo '{idSigno}' en '{distrito.idMundo}', pero no existe en {dm.name}.");
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void CadenaDeMundosSignosClaveYPigmentosSonCoherentesYResuelvenEnRegreso()
        {
            Dictionary<string, DatosDeMundo> mundos = CargarMundosPorId();
            Assert.That(mundos.Count, Is.EqualTo(6), "Deben existir los cinco mundos más el Regreso.");

            for (int orden = 1; orden <= 5; orden++)
            {
                string id = "mundo-" + orden;
                Assert.That(mundos.TryGetValue(id, out DatosDeMundo dm), Is.True, $"Falta DatosDeMundo '{id}'.");
                Assert.That(dm.orden, Is.EqualTo(orden));
                Assert.That(dm.signosClaveRequeridos, Is.Not.Null.And.Not.Empty, $"Faltan signosClaveRequeridos en '{id}'.");
                foreach (string idClave in dm.signosClaveRequeridos)
                    Assert.That(dm.BuscarSigno(idClave), Is.Not.Null,
                        $"signosClaveRequeridos de '{id}' nombra '{idClave}', inexistente en {dm.name}.");

                Assert.That(string.IsNullOrWhiteSpace(dm.idSignoPigmento), Is.False, $"Falta idSignoPigmento en '{id}'.");
                DatosDeSigno clave = dm.BuscarSigno(dm.idSignoPigmento);
                Assert.That(clave, Is.Not.Null, $"idSignoPigmento '{dm.idSignoPigmento}' no existe en '{id}'.");
                Assert.That(clave.usos, Is.Not.Null.And.Length.EqualTo(2),
                    $"El signo clave '{clave.idSigno}' de '{id}' debe tener exactamente dos usos.");

                // El siguiente mundo existe en la cadena.
                Assert.That(string.IsNullOrWhiteSpace(dm.nombreSiguienteMundo), Is.False);
                bool existeSiguiente = mundos.Values.Any(o =>
                    string.Equals(o.nombreEscena, dm.nombreSiguienteMundo, StringComparison.Ordinal) ||
                    string.Equals(o.idMundo, dm.nombreSiguienteMundo, StringComparison.Ordinal));
                Assert.That(existeSiguiente, Is.True,
                    $"nombreSiguienteMundo '{dm.nombreSiguienteMundo}' en '{id}' no coincide con ningún DatosDeMundo.");

                // PaletasDeRegreso resuelve ambos usos reales del signo clave de cada mundo.
                for (int u = 0; u < 2; u++)
                {
                    UsoDato uso = clave.usos[u];
                    var prog = new DatosDeProgreso();
                    prog.RegistrarSignoRehecho(new SignoGuardado
                    {
                        idMundo = dm.idMundo,
                        idSigno = clave.idSigno,
                        idPersona = uso.idPersona,
                        paleta = uso.idPaleta,
                        esSignoClave = true,
                        paletaColores = (Color[])uso.paleta.Clone(),
                    });
                    Assert.That(PaletasDeRegreso.ResolverSignoClave(prog, orden, dm, out SignoGuardado sg, out int idxUso, out Color[] pal, out _),
                        Is.True, $"PaletasDeRegreso no resolvió '{clave.idSigno}' (uso {u}) de '{id}'.");
                    Assert.That(sg.idSigno, Is.EqualTo(clave.idSigno));
                    Assert.That(idxUso, Is.EqualTo(u), $"Índice de uso incorrecto para '{uso.idPersona}' en '{id}'.");
                    Assert.That(pal, Is.Not.Null.And.Length.EqualTo(4));
                }
            }
        }

        static Dictionary<string, DatosDeMundo> CargarMundosPorId()
        {
            var mapa = new Dictionary<string, DatosDeMundo>(StringComparer.Ordinal);
            foreach (string ruta in RutasMundosJuego)
            {
                DatosDeMundo dm = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ruta);
                Assert.That(dm, Is.Not.Null, $"Falta el activo DatosDeMundo en '{ruta}'.");
                Assert.That(string.IsNullOrWhiteSpace(dm.idMundo), Is.False, $"idMundo vacío en '{ruta}'.");
                mapa[dm.idMundo] = dm;
            }
            return mapa;
        }
    }
}
