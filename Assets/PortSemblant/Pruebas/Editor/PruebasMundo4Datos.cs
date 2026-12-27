using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de editor del Mundo 4 (Ciudad Alta): datos, luz de atardecer en DatosDeMundo,
    /// gramática de Disputar, 21 prefabs de Blender, placas legibles con texto pintado e impreso,
    /// escena aditiva sin luz direccional ni Grisalla propios, ausencia de sangrado de color,
    /// encuadres sin obstáculos y comprobación de que la figura nunca tapa signo, puntos ni personas.
    /// </summary>
    public sealed class PruebasMundo4Datos
    {
        static IEnumerable<ConstruirMundo4.FichaModeloMundo4> ModelosMundo4() => ConstruirMundo4.CatalogoModelosMundo4;

        [Test]
        public void DatosDelMundo4ReunenUmbralDesarrolloClaveConDosUsosYRelectura()
        {
            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ConstruirMundo4.CarpetaDatos + "Mundo4_CiudadAlta.asset");
            Assert.That(mundo, Is.Not.Null, "Falta Mundo4_CiudadAlta.asset.");
            Assert.That(mundo.idMundo, Is.EqualTo(ConstruirMundo4.IdMundo4));
            Assert.That(mundo.nombreEscena, Is.EqualTo(ConstruirMundo4.EscenaCiudadAlta));
            Assert.That(mundo.orden, Is.EqualTo(4));
            Assert.That(mundo.tecnica, Is.EqualTo(TecnicaDeColor.AcrilicoDenso));
            Assert.That(mundo.signos.Length, Is.EqualTo(4));
            Assert.That(mundo.signosClaveRequeridos, Is.EquivalentTo(new[] { "nombre-ciudad" }));
            Assert.That(mundo.idSignoPigmento, Is.EqualTo("nombre-ciudad"));
            Assert.That(mundo.nombreSiguienteMundo, Is.EqualTo("BarrioViejo"));
            Assert.That(mundo.posicionEntrada.z, Is.GreaterThanOrEqualTo(16f),
                "Ciudad Alta debe situarse en z >= 16.");

            // Luz de atardecer fijada en DatosDeMundo.luz (sol bajo a contraluz para sombras largas, variante Aguada).
            Assert.That(mundo.luz.activa, Is.True, "Ciudad Alta debe fijar su luz de atardecer mediante DatosDeMundo.luz.");
            Assert.That(mundo.luz.variante, Is.EqualTo(0), "La base de grisalla del Mundo 4 debe ser Aguada (variante 0).");
            Assert.That(mundo.luz.rotacion.x, Is.InRange(4f, 14f), "El sol de atardecer debe ir bajo y rasante para alargar las sombras.");
            Assert.That(mundo.luz.intensidad, Is.GreaterThan(1.45f));

            // Comprueba que las paletas de acrílico denso tienen cuerpo y saturación en sus pigmentos principales.
            foreach (DatosDeSigno ds in mundo.signos)
            {
                Assert.That(ds, Is.Not.Null);
                foreach (UsoDato u in ds.usos)
                {
                    Assert.That(u.paleta, Is.Not.Null.And.Length.EqualTo(4));
                    Color.RGBToHSV(u.paleta[0], out _, out float sat0, out float val0);
                    Assert.That(sat0, Is.GreaterThanOrEqualTo(0.60f),
                        $"La paleta '{u.idPaleta}' de {ds.idSigno} necesita más saturación en su color principal.");
                    Assert.That(val0, Is.GreaterThanOrEqualTo(0.55f),
                        $"La paleta '{u.idPaleta}' de {ds.idSigno} no debe quedar apagada.");
                }
            }

            DatosDeSigno umbral = mundo.BuscarSigno("umbral-banco");
            Assert.That(umbral, Is.Not.Null);
            Assert.That(umbral.esUmbral, Is.True);
            Assert.That(umbral.verbo, Is.EqualTo(VerboDelSigno.Disputar));
            Assert.That(umbral.tecnica, Is.EqualTo(TecnicaDeColor.AcrilicoDenso));

            DatosDeSigno grua = mundo.BuscarSigno("desarrollo-grua");
            Assert.That(grua, Is.Not.Null);
            Assert.That(grua.esDesarrollo, Is.True);
            Assert.That(grua.verbo, Is.EqualTo(VerboDelSigno.Disputar));
            Assert.That(grua.PideVerbo(VerboDelSigno.Distinguir), Is.True);
            Assert.That(grua.requiereCosa, Is.True);

            DatosDeSigno clave = mundo.BuscarSigno("nombre-ciudad");
            Assert.That(clave, Is.Not.Null);
            Assert.That(clave.esSignoClave, Is.True);
            Assert.That(clave.verbo, Is.EqualTo(VerboDelSigno.Disputar));
            Assert.That(clave.usos.Length, Is.EqualTo(2), "El signo clave debe tener dos usos (biblioteca y plaza).");
            Assert.That(clave.usos.Select(u => u.idPaleta).ToArray(), Is.EquivalentTo(new[] { "biblioteca", "plaza" }));
            Assert.That(clave.formas.Length, Is.InRange(2, 3));

            DatosDeSigno relectura = mundo.BuscarSigno("relectura-sello-caja");
            Assert.That(relectura, Is.Not.Null);
            Assert.That(relectura.verbo, Is.EqualTo(VerboDelSigno.Disputar));
            Assert.That(relectura.requiereCosa, Is.True);
            ElementoDato cajaOrigen = relectura.elementos.FirstOrDefault(e => e.id == "caja-sellada-puerto");
            Assert.That(cajaOrigen, Is.Not.Null);
            Assert.That(cajaOrigen.idMundoOrigen, Is.EqualTo("mundo-2"));
            Assert.That(cajaOrigen.idSignoOrigen, Is.EqualTo("desarrollo-cajas"));

            // Comprueba en la gramática construida desde datos: umbral, distinguir en grúa, dos usos del clave y relectura.
            GramaticaDelSigno gramatica = mundo.ConstruirGramatica(out var indice);

            // 1. Umbral: 1 respaldo falla con Falta.Respaldo; 2 respaldos + usuario resiste.
            var sUmbral = (Signo)indice["umbral-banco"];
            var nU1 = (Nombre)indice["nombre-placa-oficial"];
            var nU2 = (Nombre)indice["nombre-banco-vecinos"];
            var rU1 = (Persona)indice["respaldo-placa-banco"];
            var rU2 = (Persona)indice["respaldo-nombre-banco"];
            var pU = (Persona)indice["quien-usa-banco"];
            Assert.That(gramatica.Encuadrar(sUmbral), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sUmbral, nU1), Is.True);
            Assert.That(gramatica.Trazar(nU1, rU1), Is.True);
            Assert.That(gramatica.Trazar(sUmbral, pU), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(gramatica.Proponer("dos-nombres", null, pU), Is.True);
            Assert.That(gramatica.Soltar(out var resUmbFallo), Is.True);
            Assert.That(resUmbFallo.Resiste, Is.False);
            Assert.That(resUmbFallo.Faltantes, Is.EqualTo(Falta.Respaldo));

            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sUmbral, nU2), Is.True);
            Assert.That(gramatica.Trazar(nU2, rU2), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(gramatica.Proponer("dos-nombres", null, pU), Is.True);
            Assert.That(gramatica.Soltar(out var resUmbOk), Is.True);
            Assert.That(resUmbOk.Resiste, Is.True);
            Assert.That(resUmbOk.Paleta, Is.EqualTo("banco"));

            // 2. Desarrollo (grúa): combina Distinguir + Disputar + Cosa requerida.
            var sGrua = (Signo)indice["desarrollo-grua"];
            var sGemela = (Signo)indice["placa-inventario-gemela"];
            var cGrua = (Cosa)indice["brazo-de-grua"];
            var nG1 = (Nombre)indice["nombre-numero-grua"];
            var nG2 = (Nombre)indice["nombre-propio-grua"];
            var rG1 = (Persona)indice["trabajador-grua-a"];
            var rG2 = (Persona)indice["trabajador-grua-b"];
            var pG = (Persona)indice["quien-mantiene-grua"];
            Assert.That(gramatica.Encuadrar(sGrua), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Distinguir(sGemela, out var dif), Is.True);
            Assert.That(dif.Encuadrado, Is.Not.EqualTo(dif.Otro));
            Assert.That(gramatica.Trazar(sGrua, nG1), Is.True);
            Assert.That(gramatica.Trazar(nG1, rG1), Is.True);
            Assert.That(gramatica.Trazar(sGrua, nG2), Is.True);
            Assert.That(gramatica.Trazar(nG2, rG2), Is.True);
            Assert.That(gramatica.Trazar(sGrua, pG), Is.True);
            Assert.That(gramatica.Proponer("dos-nombres", null, pG), Is.True);
            Assert.That(gramatica.Soltar(out var resGruaSinCosa), Is.True);
            Assert.That(resGruaSinCosa.Resiste, Is.False);
            Assert.That(resGruaSinCosa.Faltantes, Is.EqualTo(Falta.Cosa));

            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sGrua, cGrua), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(gramatica.Proponer("dos-nombres", cGrua, pG), Is.True);
            Assert.That(gramatica.Soltar(out var resGruaOk), Is.True);
            Assert.That(resGruaOk.Resiste, Is.True);
            Assert.That(resGruaOk.Paleta, Is.EqualTo("grua"));

            // 3. Signo clave: Uso 1 (biblioteca) y relectura a Uso 2 (plaza).
            var sClave = (Signo)indice["nombre-ciudad"];
            var nC1 = (Nombre)indice["nombre-port-semblant"];
            var nC2 = (Nombre)indice["nombre-la-otra-orilla"];
            var rC1 = (Persona)indice["respaldo-port-semblant"];
            var rC2 = (Persona)indice["respaldo-la-otra-orilla"];
            var pBib = (Persona)indice["quien-cuida-biblioteca"];
            var pPlaza = (Persona)indice["quien-canta-plaza"];

            Assert.That(gramatica.Encuadrar(sClave), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sClave, nC1), Is.True);
            Assert.That(gramatica.Trazar(nC1, rC1), Is.True);
            Assert.That(gramatica.Trazar(sClave, nC2), Is.True);
            Assert.That(gramatica.Trazar(nC2, rC2), Is.True);
            Assert.That(gramatica.Trazar(sClave, pBib), Is.True);
            Assert.That(gramatica.Proponer("dos-nombres", null, pBib), Is.True);
            Assert.That(gramatica.Soltar(out var resBib), Is.True);
            Assert.That(resBib.Resiste, Is.True);
            Assert.That(resBib.Paleta, Is.EqualTo("biblioteca"));

            Assert.That(gramatica.Releer(sClave), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sClave, nC1), Is.True);
            Assert.That(gramatica.Trazar(nC1, rC1), Is.True);
            Assert.That(gramatica.Trazar(sClave, nC2), Is.True);
            Assert.That(gramatica.Trazar(nC2, rC2), Is.True);
            Assert.That(gramatica.Trazar(sClave, pPlaza), Is.True);
            Assert.That(gramatica.Proponer("plaza-canto", null, pPlaza), Is.True);
            Assert.That(gramatica.Soltar(out var resPlaza), Is.True);
            Assert.That(resPlaza.Resiste, Is.True);
            Assert.That(resPlaza.Paleta, Is.EqualTo("plaza"));

            // 4. Relectura de la caja (elemento de mundo 2).
            var sCaja = (Signo)indice["relectura-sello-caja"];
            var cCaja = (Cosa)indice["caja-sellada-puerto"];
            var nR1 = (Nombre)indice["nombre-sello-francia"];
            var nR2 = (Nombre)indice["nombre-origen-isla"];
            var rR1 = (Persona)indice["respaldo-sello-aduana"];
            var rR2 = (Persona)indice["respaldo-sello-carga"];
            var pCaja = (Persona)indice["quien-anota-caja"];

            Assert.That(gramatica.Encuadrar(sCaja), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(sCaja, cCaja), Is.True);
            Assert.That(gramatica.Trazar(sCaja, nR1), Is.True);
            Assert.That(gramatica.Trazar(nR1, rR1), Is.True);
            Assert.That(gramatica.Trazar(sCaja, nR2), Is.True);
            Assert.That(gramatica.Trazar(nR2, rR2), Is.True);
            Assert.That(gramatica.Trazar(sCaja, pCaja), Is.True);
            Assert.That(gramatica.Proponer("saco", cCaja, pCaja), Is.True);
            Assert.That(gramatica.Soltar(out var resCaja), Is.True);
            Assert.That(resCaja.Resiste, Is.True);
            Assert.That(resCaja.Paleta, Is.EqualTo("caja-releida"));
        }

        [TestCaseSource(nameof(ModelosMundo4))]
        public void TodosLosPrefabsDelMundo4CumplenEscalaPresupuestoMaterialesYNormales(ConstruirMundo4.FichaModeloMundo4 ficha)
        {
            Assert.That(File.Exists(ficha.RutaFbx), Is.True, $"Falta el FBX {ficha.RutaFbx}.");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            Assert.That(prefab, Is.Not.Null, $"Falta el prefab {ficha.RutaPrefab}.");

            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                Assert.That(Vector3.Distance(t.localScale, Vector3.one), Is.LessThan(0.001f),
                    $"{ficha.NombrePrefab}/{t.name} no tiene escala 1.");

            MeshFilter[] filtros = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filtros.Length, Is.GreaterThan(0), $"{ficha.NombrePrefab} no tiene mallas.");

            int totalTris = 0;
            foreach (MeshFilter mf in filtros)
            {
                Mesh malla = mf.sharedMesh;
                Assert.That(malla, Is.Not.Null);
                Assert.That(malla.vertexCount, Is.GreaterThan(0));
                Assert.That(malla.normals.Length, Is.EqualTo(malla.vertexCount), $"{ficha.NombrePrefab} sin normales.");
                Assert.That(malla.normals.All(n => n.sqrMagnitude > 0.5f), Is.True, $"{ficha.NombrePrefab} con normales degeneradas.");
                Assert.That(malla.bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{ficha.NombrePrefab} se hunde bajo el suelo.");
                totalTris += malla.triangles.Length / 3;
            }

            Assert.That(totalTris, Is.GreaterThan(0).And.LessThanOrEqualTo(ficha.MaxTriangulos),
                $"{ficha.NombrePrefab} tiene {totalTris} triángulos (presupuesto: {ficha.MaxTriangulos}).");

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0));
            foreach (Renderer r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                foreach (Material mat in r.sharedMaterials)
                {
                    Assert.That(mat, Is.Not.Null, $"{ficha.NombrePrefab} tiene material nulo.");
                    Assert.That(mat.shader.name, Is.EqualTo(ConstruirModelos.ShaderGrisalla),
                        $"{ficha.NombrePrefab} usa {mat.shader.name} en lugar de {ConstruirModelos.ShaderGrisalla}.");
                }
            }

            Assert.That(prefab.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                $"{ficha.NombrePrefab} no debe usar MeshCollider.");
        }

        [Test]
        public void EscenaCiudadAltaTieneArquitecturaGiroBalconCartelSalidaYSinMeshColliders()
        {
            AbrirBaseYCiudadAlta();

            string rutaCiudadAlta = ConstruirEscenas.Carpeta + ConstruirMundo4.EscenaCiudadAlta + ".unity";
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == rutaCiudadAlta && s.enabled), Is.True,
                "CiudadAlta.unity debe figurar habilitada en EditorBuildSettings.");

            Scene escena = SceneManager.GetSceneByName(ConstruirMundo4.EscenaCiudadAlta);
            Assert.That(escena.isLoaded, Is.True);

            // Sin luz direccional propia ni componente Grisalla en la escena aditiva (la luz entra por DatosDeMundo.luz).
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (Light luz in raiz.GetComponentsInChildren<Light>(true))
                    Assert.That(luz.type, Is.Not.EqualTo(LightType.Directional),
                        $"CiudadAlta.unity no debe contener luz direccional propia ({luz.name}); usa DatosDeMundo.luz.");
                Assert.That(raiz.GetComponentsInChildren<Grisalla>(true), Is.Empty,
                    $"CiudadAlta.unity no debe contener componente Grisalla propio ({raiz.name}).");
            }

            // Hitos narrativos, arquitectónicos y urbanos de Ciudad Alta.
            Assert.That(GameObject.Find("Fachadas y Balcones de Ciudad Alta"), Is.Not.Null, "Faltan las fachadas con balcones y toldos.");
            Assert.That(GameObject.Find("Cartel: Figura estatua"), Is.Not.Null, "Falta el cartel de la figura en pose de estatua.");
            Assert.That(GameObject.Find("Dibujo: La que manda"), Is.Not.Null, "Falta el dibujo y gesto de «la que manda».");
            Assert.That(GameObject.Find("Biblioteca de Hierro"), Is.Not.Null, "Falta la Biblioteca de Hierro.");
            Assert.That(GameObject.Find("Quiosco de Música"), Is.Not.Null, "Falta el quiosco de música en la plaza.");
            Assert.That(GameObject.Find("Oficina vacía de Le Catalogue"), Is.Not.Null, "Falta la Oficina vacía de Le Catalogue.");
            Assert.That(GameObject.Find("CatalogoAbiertoOficina"), Is.Not.Null, "Falta el catálogo abierto mostrando la propia oficina.");
            Assert.That(GameObject.Find("PrimerCuadroEnVenta"), Is.Not.Null, "Falta el primer cuadro del jugador a la venta.");
            Assert.That(GameObject.Find("PrensaAutomaticaCatalogo"), Is.Not.Null, "Falta la prensa que imprime sola en la oficina vacía.");
            Assert.That(GameObject.Find("PrensaAutomaticaCatalogo").GetComponent<PrensaCatalogoAnimada>(), Is.Not.Null,
                "La prensa automática necesita el componente PrensaCatalogoAnimada.");
            Assert.That(GameObject.Find("MoldeCartelPrologo"), Is.Not.Null, "Falta el molde del cartel del prólogo.");
            Assert.That(GameObject.Find("CaminoDePisadasOficina"), Is.Not.Null, "Falta el único camino de pisadas en el polvo de la oficina.");
            Assert.That(GameObject.Find("PilaDePlacasSinColocar"), Is.Not.Null, "Falta la pila de placas sin colocar junto a las urnas.");
            Assert.That(GameObject.Find("Balcón sobre la ciudad tendida"), Is.Not.Null, "Falta el balcón sobre la ciudad tendida.");
            Assert.That(GameObject.Find("Ciudad: Cuerpo tendido"), Is.Not.Null, "Falta la ciudad vista como cuerpo tendido.");
            Assert.That(GameObject.Find("ZepelinAtardecer_0"), Is.Not.Null, "Falta el primer zepelín con barquilla, aletas y cabos.");
            Assert.That(GameObject.Find("ZepelinAtardecer_1"), Is.Not.Null, "Falta el segundo zepelín en el horizonte.");

            var vistaCiudad = Object.FindAnyObjectByType<VistaCiudadTendida>();
            Assert.That(vistaCiudad, Is.Not.Null, "Falta VistaCiudadTendida en el Balcón sobre la ciudad tendida.");
            Assert.That(vistaCiudad.MallaCasa, Is.Not.Null, "VistaCiudadTendida debe referenciar la malla compacta Mini_Casa_Ciudad.");
            Assert.That(vistaCiudad.CantidadCasasInstanciadas, Is.GreaterThanOrEqualTo(150),
                "La ciudad tendida debe instanciar cientos de casas sobre las colinas.");
            Assert.That(vistaCiudad.CantidadDistritos, Is.EqualTo(5),
                "La ciudad tendida debe enlazar los cinco mundos del juego.");

            var salida = Object.FindAnyObjectByType<SalidaDeMundo>();
            Assert.That(salida, Is.Not.Null, "Falta la salida hacia el Barrio Viejo.");
            Assert.That(salida.IdMundo, Is.EqualTo(ConstruirMundo4.IdMundo4));
            Assert.That(salida.IdMundoDestino, Is.EqualTo("BarrioViejo"));
            Assert.That(salida.EstaAbierta, Is.False);

            // Todos los 21 prefabs del Mundo 4 deben estar instanciados y sin MeshColliders.
            var rutasInstanciadas = new HashSet<string>(StringComparer.Ordinal);
            int carasImpresas = 0, carasPintadas = 0;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                Assert.That(raiz.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"Hay un MeshCollider en CiudadAlta/{raiz.name}.");
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    if (!string.IsNullOrEmpty(ruta)) rutasInstanciadas.Add(ruta);
                }
                foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    Material mat = r.sharedMaterial;
                    if (!mat || !mat.shader) continue;
                    if (mat.shader.name == ConstruirMundo4.ShaderImpresoTexturaMundo4)
                    {
                        Assert.That(mat.GetTexture("_MainTex"), Is.Not.Null, $"Material impreso sin textura en {r.name}.");
                        carasImpresas++;
                    }
                    else if (mat.shader.name == ConstruirMundo4.ShaderPintadoTexturaMundo4)
                    {
                        Assert.That(mat.GetTexture("_MainTex"), Is.Not.Null, $"Material pintado sin textura en {r.name}.");
                        carasPintadas++;
                    }
                }
            }
            Assert.That(carasImpresas, Is.GreaterThanOrEqualTo(8), "Faltan placas y carteles impresos con texto legible.");
            Assert.That(carasPintadas, Is.GreaterThanOrEqualTo(12), "Faltan nombres y dibujos pintados a pincel.");

            foreach (ConstruirMundo4.FichaModeloMundo4 ficha in ConstruirMundo4.CatalogoModelosMundo4)
                Assert.That(rutasInstanciadas.Contains(ficha.RutaPrefab), Is.True,
                    $"El prefab '{ficha.RutaPrefab}' no está conectado en CiudadAlta.unity.");

            // Comprueba los 4 signos de Disputar y que ninguno incluye su placa base impresa en impresos de ZonaDeColor.
            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4), "Ciudad Alta debe tener exactamente 4 signos (umbral, desarrollo, clave y relectura).");
            foreach (SignoEnEscena s in signos)
            {
                Assert.That(s.Datos, Is.Not.Null);
                Assert.That(s.Datos.verbo, Is.EqualTo(VerboDelSigno.Disputar));
                Assert.That(s.Datos.tecnica, Is.EqualTo(TecnicaDeColor.AcrilicoDenso));
                Assert.That(s.Nombres.Count, Is.EqualTo(2));
                Assert.That(s.ImpresoBaseDisputarVisible, Is.True,
                    $"La placa impresa base de {s.name} debe ser visible.");
                foreach (VarianteVisualDeUso v in s.Variantes)
                {
                    Assert.That(v?.zona, Is.Not.Null);
                    Assert.That(v.zona.Tecnica, Is.EqualTo(TecnicaDeColor.AcrilicoDenso));
                    Assert.That(v.zona.Impresos, Is.Empty,
                        $"En Disputar la placa base de {s.name} no debe desaparecer al volver el color.");
                }
            }
        }

        [Test]
        public void NingunSignoDelMundo4TineElementosDeOtroSigno()
        {
            AbrirBaseYCiudadAlta();

            const float margenDeformacion = 1.85f;
            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4));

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
                            if (!r || !r.sharedMaterial) continue;
                            string sh = r.sharedMaterial.shader.name;
                            if (sh != ConstruirModelos.ShaderGrisalla && sh != ConstruirMundo4.ShaderPintadoTexturaMundo4)
                                continue;
                            float distancia = Mathf.Sqrt(r.bounds.SqrDistance(origen));
                            Assert.That(distancia, Is.GreaterThan(alcance + margenDeformacion),
                                $"La mancha de {origenSigno.name}/{variante.zona.name} (alcance {alcance:F2} m) " +
                                $"alcanza {otroSigno.name}/{r.name} a {distancia:F2} m.");
                        }
                    }
                }
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void EncuadresYSignosDeCiudadAltaCabenEnPantallaSinObstaculos(float aspecto)
        {
            AbrirBaseYCiudadAlta();
            Physics.SyncTransforms();

            var encuadres = new List<Encuadre>();
            Encuadre.Recoger(encuadres);
            Assert.That(encuadres.Count, Is.GreaterThanOrEqualTo(11), "Faltan encuadres compuestos a lo largo de Ciudad Alta.");
            foreach (Encuadre e in encuadres)
            {
                Assert.That(e.Volumen, Is.Not.Null, $"El encuadre {e.name} no tiene volumen.");
                Assert.That(e.Volumen.isTrigger, Is.True, $"El volumen de {e.name} debe ser trigger.");
                Assert.That(e.Volumen.size.x * e.Volumen.size.y * e.Volumen.size.z, Is.GreaterThan(1f));
                Assert.That(Vector3.Distance(e.PosicionMundo, e.MiradaMundo), Is.GreaterThan(0.5f));
                Assert.That(e.CampoDeVision, Is.InRange(20f, 75f));
                Assert.That(e.MargenGiro.x, Is.GreaterThan(0f));
                Assert.That(e.MargenGiro.y, Is.GreaterThan(0f));
            }

            // En la aproximación a la salida (x = 36,5) debe mandar el encuadre de Paso a Barrio Viejo, no el del balcón.
            Vector3 posAproxSalida = new(36.5f, 10.55f, 146.5f);
            Encuadre encBalcon = encuadres.FirstOrDefault(e => e.name.Contains("Balcón"));
            Encuadre encSalida = encuadres.FirstOrDefault(e => e.name.Contains("Barrio Viejo"));
            Assert.That(encBalcon, Is.Not.Null);
            Assert.That(encSalida, Is.Not.Null);
            Assert.That(encSalida.Contiene(posAproxSalida), Is.True, "El encuadre de salida debe cubrir x = 36,5.");
            Assert.That(encBalcon.Contiene(posAproxSalida), Is.False, "El encuadre del balcón debe ceder antes de x = 36,5.");

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);
            var signos = new List<SignoEncuadrable>();
            SignoEncuadrable.Recoger(signos);
            Assert.That(signos.Count, Is.EqualTo(4));

            Renderer[] todosRenderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    signo.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion rot, out float fov, OclusionCamara.MascaraPorDefecto);
                    Assert.That(signo.ElementosSinObstaculoExterno(camPos, OclusionCamara.MascaraPorDefecto), Is.True,
                        $"Un colisionador externo tapa los elementos de {signo.name} (aspecto {aspecto:0.00}).");

                    cam.transform.SetPositionAndRotation(camPos, rot);
                    cam.fieldOfView = fov;

                    foreach (Transform elemento in signo.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elemento);
                        foreach (Vector3 esq in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esq);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                                $"{signo.name}/{elemento.name} quedó detrás de la cámara (aspecto {aspecto:0.00}).");
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elemento.name} se cortó en horizontal (x={vp.x:0.000}, aspecto {aspecto:0.00}).");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elemento.name} se cortó en vertical (y={vp.y:0.000}, aspecto {aspecto:0.00}).");
                        }
                    }

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);
                    Transform sop = enEscena.SoporteFormas;
                    Assert.That(sop, Is.Not.Null);
                    Assert.That(sop.GetComponent<VolumenDeEncuadre>(), Is.Not.Null);
                    Assert.That(signo.Elementos.Contains(sop), Is.True,
                        $"{signo.name} debe incluir SoporteFormas en SignoEncuadrable.Elementos.");

                    PuntoDeElemento puntoSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                    Assert.That(puntoSigno, Is.Not.Null);

                    var objetivos = new (string etiqueta, Vector3 punto, Transform raizPropia)[]
                    {
                        ("placa base", SignoEncuadrable.LimitesDeElemento(puntoSigno.transform).center, puntoSigno.transform),
                        ("formas propuestas", SignoEncuadrable.LimitesDeElemento(sop).center, sop),
                    };

                    foreach (var (etiqueta, destino, raizPropia) in objetivos)
                    {
                        Vector3 vec = destino - camPos;
                        float dist = vec.magnitude;
                        Assert.That(dist, Is.GreaterThan(0.5f));
                        Ray rayo = new(camPos, vec / dist);

                        RaycastHit[] impactos = Physics.RaycastAll(rayo, dist - 0.08f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
                        foreach (RaycastHit hit in impactos)
                        {
                            if (!hit.collider) continue;
                            if (hit.collider.transform == raizPropia || hit.collider.transform.IsChildOf(raizPropia)) continue;
                            Assert.Fail($"El colisionador '{hit.collider.name}' tapa {etiqueta} de '{signo.name}' (aspecto {aspecto:0.00}, d={hit.distance:F2} m).");
                        }

                        foreach (Renderer r in todosRenderers)
                        {
                            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                            if (r.transform == raizPropia || r.transform.IsChildOf(raizPropia)) continue;
                            if (EsParteDeFigura(r.transform) || EsSoloConColor(r)) continue;
                            if (!r.bounds.IntersectRay(rayo, out float tHit)) continue;
                            if (tHit > 0.05f && tHit < dist - 0.12f)
                            {
                                Assert.Fail($"El modelo '{r.name}' interfiere delante de {etiqueta} de '{signo.name}' (aspecto {aspecto:0.00}, t={tHit:F2}/{dist:F2} m).");
                            }
                        }
                    }
                }
            }
            finally
            {
                cam.ResetAspect();
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void LaFiguraNoTapaElSignoLosPuntosNiLasPersonasEnNingunCuadro(float aspecto)
        {
            AbrirBaseYCiudadAlta();

            Camera cam = Camera.main;
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            Assert.That(cam, Is.Not.Null);
            Assert.That(figura, Is.Not.Null, "Falta la figura en Base.unity.");

            var signos = new List<SignoEncuadrable>();
            SignoEncuadrable.Recoger(signos);
            Assert.That(signos.Count, Is.EqualTo(4));

            var cc = figura.GetComponent<CharacterController>();

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    Assert.That(signo.EstaAlAlcance(signo.transform.position), Is.True,
                        $"El centro del signo {signo.name} debe quedar dentro de su radioActivacion.");

                    Vector3 posFig = signo.CentroActivacionMundo;
                    posFig.y = signo.transform.position.y + 0.05f;
                    if (cc) cc.enabled = false;
                    figura.transform.position = posFig;
                    if (cc) cc.enabled = true;
                    Physics.SyncTransforms();

                    signo.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion rot, out float fov,
                        OclusionCamara.MascaraPorDefecto, ignorar: figura.transform);
                    cam.transform.SetPositionAndRotation(camPos, rot);
                    cam.fieldOfView = fov;

                    // Silueta envolvente generosa de la figura (cubre velo, núcleo, manga y trazo abierto).
                    Bounds limitesFig = LimitesSiluetaFigura(figura.transform, posFig);
                    if (!ProyectarCajaEnPantalla(cam, limitesFig, out Rect rectFig))
                        continue;

                    // Si la figura queda completamente fuera del encuadre [0..1] x [0..1], no tapa nada.
                    Rect pantalla = new(0f, 0f, 1f, 1f);
                    if (!rectFig.Overlaps(pantalla))
                        continue;

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);

                    // 1. Ningún punto de vínculo puede caer dentro de la silueta de la figura.
                    foreach (PuntoDeElemento p in enEscena.Puntos)
                    {
                        if (!p) continue;
                        Vector3 vp = cam.WorldToViewportPoint(p.PosicionAnclaMundo);
                        Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                        Rect zonaFig = Expandir(rectFig, 0.02f);
                        Assert.That(zonaFig.Contains(new Vector2(vp.x, vp.y)), Is.False,
                            $"La figura tapa el punto '{p.IdElemento}' en '{signo.name}' (aspecto {aspecto:0.00}).");

                        // 2. El letrero/placa del signo, los nombres y las cosas quedan fuera de la silueta.
                        if (p.Tipo == TipoElementoSigno.Signo || p.Tipo == TipoElementoSigno.Nombre || p.Tipo == TipoElementoSigno.Cosa)
                        {
                            Bounds bElem = SignoEncuadrable.LimitesDeElemento(p.transform);
                            if (ProyectarCajaEnPantalla(cam, bElem, out Rect rElem))
                                Assert.That(Expandir(rectFig, 0.01f).Overlaps(rElem), Is.False,
                                    $"La figura solapa '{p.IdElemento}' en '{signo.name}' (aspecto {aspecto:0.00}).");
                        }
                    }

                    // 3. Ningún habitante del signo queda tapado por la figura.
                    foreach (HabitanteEnEscena hab in signo.GetComponentsInChildren<HabitanteEnEscena>(false))
                    {
                        Bounds bHab = SignoEncuadrable.LimitesDeElemento(hab.transform);
                        if (ProyectarCajaEnPantalla(cam, bHab, out Rect rHab))
                            Assert.That(Expandir(rectFig, 0.01f).Overlaps(rHab), Is.False,
                                $"La figura tapa al habitante '{hab.name}' en '{signo.name}' (aspecto {aspecto:0.00}).");
                    }

                    // 4. Las formas propuestas quedan fuera de la silueta de la figura.
                    Bounds bFormas = SignoEncuadrable.LimitesDeElemento(enEscena.SoporteFormas);
                    if (ProyectarCajaEnPantalla(cam, bFormas, out Rect rFormas))
                        Assert.That(Expandir(rectFig, 0.01f).Overlaps(rFormas), Is.False,
                            $"La figura tapa SoporteFormas en '{signo.name}' (aspecto {aspecto:0.00}).");
                }
            }
            finally
            {
                cam.ResetAspect();
            }
        }

        static Bounds LimitesSiluetaFigura(Transform figura, Vector3 posBase)
        {
            Bounds b = new(posBase + Vector3.up * 1.0f, new Vector3(0.92f, 2.02f, 0.86f));
            foreach (Renderer r in figura.GetComponentsInChildren<Renderer>(false))
            {
                if (!r || !r.enabled || r is TrailRenderer || r is LineRenderer) continue;
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        static bool ProyectarCajaEnPantalla(Camera cam, Bounds b, out Rect rect)
        {
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool algunoDelante = false;
            foreach (Vector3 esq in Esquinas(b))
            {
                Vector3 vp = cam.WorldToViewportPoint(esq);
                if (vp.z <= cam.nearClipPlane) continue;
                algunoDelante = true;
                if (vp.x < minX) minX = vp.x;
                if (vp.x > maxX) maxX = vp.x;
                if (vp.y < minY) minY = vp.y;
                if (vp.y > maxY) maxY = vp.y;
            }
            if (!algunoDelante)
            {
                rect = default;
                return false;
            }
            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        static Rect Expandir(Rect r, float margen) =>
            Rect.MinMaxRect(r.xMin - margen, r.yMin - margen, r.xMax + margen, r.yMax + margen);

        static void AbrirBaseYCiudadAlta()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + ConstruirMundo4.EscenaCiudadAlta + ".unity", OpenSceneMode.Additive);
        }

        static bool EsParteDeFigura(Transform t)
        {
            for (Transform cur = t; cur != null; cur = cur.parent)
                if (cur.GetComponent<FiguraEterea>() != null || cur.GetComponent<MovimientoFigura>() != null)
                    return true;
            return false;
        }

        static bool EsSoloConColor(Renderer r)
        {
            Material[] mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) return false;
            bool tiene = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                tiene = true;
                if (!mats[i].HasProperty("_SoloConColor") || mats[i].GetFloat("_SoloConColor") <= 0.5f)
                    return false;
            }
            return tiene;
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
