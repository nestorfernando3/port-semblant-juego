using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasMundo1Datos
    {
        [Test]
        public void DatosDelMundo1ReunenUmbralCuatroLetrerosToldosYClaveConDosUsos()
        {
            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>("Assets/PortSemblant/Datos/Mundo1/Mundo1_Mercado.asset");
            Assert.That(mundo, Is.Not.Null, "Falta el activo DatosDeMundo del Mundo 1.");
            Assert.That(mundo.idMundo, Is.EqualTo("mundo-1"));
            Assert.That(mundo.tecnica, Is.EqualTo(TecnicaDeColor.Acuarela));
            Assert.That(mundo.signos.Length, Is.EqualTo(6));
            Assert.That(mundo.signosClaveRequeridos, Is.EquivalentTo(new[] { "seco", "vivo", "frito", "hielo" }));

            DatosDeSigno umbral = mundo.BuscarSigno("umbral-cestas");
            Assert.That(umbral, Is.Not.Null);
            Assert.That(umbral.esUmbral, Is.True);

            DatosDeSigno clave = mundo.BuscarSigno("seco");
            Assert.That(clave, Is.Not.Null);
            Assert.That(clave.esSignoClave, Is.True);
            Assert.That(clave.permiteRelectura, Is.True, "El signo clave seco debe permitir relectura como en los demás mundos.");
            Assert.That(clave.usos.Length, Is.EqualTo(2), "El puesto de quien seca debe tener dos usos.");
            Assert.That(clave.formas.Length, Is.InRange(2, 3));

            DatosDeSigno toldos = mundo.BuscarSigno("toldos");
            Assert.That(toldos, Is.Not.Null);
            Assert.That(toldos.esDesarrollo, Is.True);

            GramaticaDelSigno gramatica = mundo.ConstruirGramatica(out var indice);
            Assert.That(indice.ContainsKey("seco"), Is.True);
            Assert.That(indice.ContainsKey("quien-seca"), Is.True);
            Assert.That(indice.ContainsKey("quien-pesca"), Is.True);
            Assert.That(indice.ContainsKey("umbral-cestas"), Is.True);
            Assert.That(indice.ContainsKey("umbral-cesta-vacia"), Is.True);
            Assert.That(indice.ContainsKey("toldos"), Is.True);

            // Comprueba que ambos usos del signo clave resisten en la gramática construida desde datos.
            var sSeco = (Signo)indice["seco"];
            var cSeco = (Cosa)indice["pescado-seco"];
            var pPesca = (Persona)indice["quien-pesca"];
            Assert.That(gramatica.Encuadrar(sSeco), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sSeco, cSeco), Is.True);
            Assert.That(gramatica.Trazar(cSeco, pPesca), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(gramatica.Proponer("pez-salto", cSeco, pPesca), Is.True);
            Assert.That(gramatica.Soltar(out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.Paleta, Is.EqualTo("pesca"));
        }

        [Test]
        public void EscenasDelMundo1TienenPrologoSalidaYSeisSignosSinPrototiposViejos()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);

            Assert.That(GameObject.Find("Prólogo: Cartel de círculo cerrado"), Is.Not.Null, "Falta el cartel del prólogo en el muelle.");
            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (vendedora)"), Is.Not.Null,
                "Falta el cartel de la figura en pose de vendedora en el mercado.");
            Assert.That(GameObject.Find("Nombrar: La que vende"), Is.Not.Null,
                "Falta el gesto y dibujo «la que vende» en el mercado.");
            var salida = Object.FindAnyObjectByType<SalidaDeMundo>();
            Assert.That(salida, Is.Not.Null, "Falta la salida hacia los almacenes en el mercado.");
            Assert.That(salida.EstaAbierta, Is.False);
            Assert.That(salida.BuscarMedallon("umbral-cestas"), Is.Not.Null,
                "La salida del Mundo 1 debe mostrar también el medallón del umbral.");

            var signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(6), "El mundo 1 debe tener umbral, cuatro letreros y toldos.");
            foreach (SignoEnEscena s in signos)
            {
                Assert.That(s.Datos, Is.Not.Null);
                Assert.That(s.Puntos.Count, Is.GreaterThanOrEqualTo(3));
                Assert.That(s.Variantes.Count, Is.GreaterThanOrEqualTo(1));
            }

            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            Assert.That(gestor, Is.Not.Null);
            var cam = Object.FindAnyObjectByType<CamaraCompuesta>();
            Assert.That(cam.Modo, Is.EqualTo(ModoCamara.ConMargen));
            Assert.That(Object.FindAnyObjectByType<HoraDelDia>(), Is.Not.Null, "Falta HoraDelDia en Base.");
            Assert.That(Object.FindAnyObjectByType<AvisoSimulacro>(), Is.Not.Null, "ConstruirEscenas debe montar AvisoSimulacro en Base.");
            Assert.That(Object.FindObjectsByType<SonidoPuesto>(FindObjectsSortMode.None).Length, Is.EqualTo(4),
                "ConstruirEscenas debe montar SonidoPuesto en los cuatro puestos de pescado.");
        }

        [Test]
        public void NingunSignoTineElementosDeOtroSigno()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);

            // Margen máximo de deformación hacia fuera en Zonas.hlsl (a.r * 3.0 + b.r * 0.8 + b.a * 0.3 con ruido en [-0.5, 0.5]).
            const float margenDeformacionAcuarela = 1.85f;

            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(6));

            foreach (SignoEnEscena origenSigno in signos)
            {
                foreach (VarianteVisualDeUso variante in origenSigno.Variantes)
                {
                    if (variante?.zona == null) continue;
                    var so = new SerializedObject(variante.zona);
                    float alcance = so.FindProperty("alcance").floatValue;
                    Vector3 origen = variante.zona.transform.position;

                    foreach (SignoEnEscena otroSigno in signos)
                    {
                        if (otroSigno == origenSigno) continue;
                        Renderer[] renderersOtros = otroSigno.GetComponentsInChildren<Renderer>(false);
                        foreach (Renderer r in renderersOtros)
                        {
                            if (!r || !r.sharedMaterial || r.sharedMaterial.shader.name != "PortSemblant/Grisalla")
                                continue;
                            float distancia = Mathf.Sqrt(r.bounds.SqrDistance(origen));
                            Assert.That(distancia, Is.GreaterThan(alcance + margenDeformacionAcuarela),
                                $"La mancha de {origenSigno.name}/{variante.zona.name} (alcance {alcance:F2} m) " +
                                $"alcanza {otroSigno.name}/{r.name} a {distancia:F2} m (mínimo seguro: {alcance + margenDeformacionAcuarela:F2} m).");
                        }
                    }
                }
            }
        }

        [Test]
        public void ProgresoDePartidaGuardaCargaYBorraEnDisco()
        {
            string ruta = Path.Combine(Path.GetTempPath(), "ps-prueba-progreso-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var progreso = new ProgresoDePartida { RutaPersonalizada = ruta };
                Assert.That(progreso.ExisteGuardado, Is.False);

                var datos = new DatosDeProgreso
                {
                    mundoActual = "mundo-1",
                    definicionFigura = 0.2f,
                    tienePigmentoFigura = true,
                    pigmentoFigura = new Color(0.87f, 0.25f, 0.17f, 1f),
                    alternarTrazado = true,
                    salidaAbierta = true,
                };
                datos.signosRehechos.Add(new SignoGuardado
                {
                    idMundo = "mundo-1",
                    idSigno = "seco",
                    forma = "pescado-tendido",
                    idCosa = "pescado-seco",
                    idPersona = "quien-seca",
                    paleta = "seco",
                });

                progreso.Guardar(datos);
                Assert.That(progreso.ExisteGuardado, Is.True);
                Assert.That(progreso.IntentarCargar(out DatosDeProgreso cargado), Is.True);
                Assert.That(cargado.definicionFigura, Is.EqualTo(0.2f).Within(0.001f));
                Assert.That(cargado.alternarTrazado, Is.True);
                Assert.That(cargado.signosRehechos.Count, Is.EqualTo(1));
                Assert.That(cargado.signosRehechos[0].paleta, Is.EqualTo("seco"));

                progreso.Borrar();
                Assert.That(progreso.ExisteGuardado, Is.False);
            }
            finally
            {
                if (File.Exists(ruta)) File.Delete(ruta);
            }
        }
    }
}
