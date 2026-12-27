using System;
using System.Collections.Generic;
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
    /// Pruebas de editor del Mundo 5 (Barrio Viejo): datos y luz declarativa, gramática de Dudar y combinaciones,
    /// escena aditiva sin luz direccional ni Grisalla propias, prefabs propios, separación de zonas al óleo,
    /// encuadres limpios en 16:9 y 16:10 y comprobación de que la figura nunca tapa signos, puntos ni personas.
    /// </summary>
    public sealed class PruebasMundo5Datos
    {
        [TearDown]
        public void RestaurarAguada()
        {
            var aguada = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            if (aguada) aguada.Aplicar();
        }

        [Test]
        public void DatosDelMundo5ReunenUmbralCarnavalRelecturaYClaveConDosUsosAlOleo()
        {
            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ConstruirMundo5.CarpetaDatos + "Mundo5_BarrioViejo.asset");
            Assert.That(mundo, Is.Not.Null, "Falta el activo DatosDeMundo del Mundo 5.");
            Assert.That(mundo.idMundo, Is.EqualTo(ConstruirMundo5.IdMundo5));
            Assert.That(mundo.nombreEscena, Is.EqualTo(ConstruirMundo5.EscenaMundo5));
            Assert.That(mundo.orden, Is.EqualTo(5));
            Assert.That(mundo.tecnica, Is.EqualTo(TecnicaDeColor.Oleo));
            Assert.That(mundo.signos.Length, Is.EqualTo(4));
            Assert.That(mundo.signosClaveRequeridos, Is.EquivalentTo(new[] { "casa-postal" }));
            Assert.That(mundo.idSignoPigmento, Is.EqualTo("casa-postal"));
            Assert.That(mundo.nombreSiguienteMundo, Is.EqualTo("Regreso"));
            Assert.That(Vector3.Distance(mundo.posicionEntrada, ConstruirMundo5.PosicionEntradaBarrio), Is.LessThan(0.01f));

            // Luz nocturna propia y variante Empaste declaradas en DatosDeMundo.luz.
            Assert.That(mundo.luz, Is.Not.Null);
            Assert.That(mundo.luz.activa, Is.True, "Barrio Viejo debe configurar su luz nocturna en DatosDeMundo.luz.");
            Assert.That(mundo.luz.variante, Is.EqualTo(1), "Barrio Viejo debe activar Grisalla_Empaste (variante 1).");
            Assert.That(mundo.luz.intensidad, Is.GreaterThan(0.8f));
            Assert.That(mundo.luz.niebla, Is.InRange(0.25f, 0.55f));

            DatosDeSigno umbral = mundo.BuscarSigno("umbral-fachada");
            Assert.That(umbral, Is.Not.Null);
            Assert.That(umbral.esUmbral, Is.True);
            Assert.That(umbral.verbo, Is.EqualTo(VerboDelSigno.Dudar));
            Assert.That(umbral.PideVerbo(VerboDelSigno.Rastrear), Is.True);
            Assert.That(umbral.tecnica, Is.EqualTo(TecnicaDeColor.Oleo));

            DatosDeSigno carnaval = mundo.BuscarSigno("desarrollo-carnaval");
            Assert.That(carnaval, Is.Not.Null);
            Assert.That(carnaval.esDesarrollo, Is.True);
            Assert.That(carnaval.verbo, Is.EqualTo(VerboDelSigno.Dudar));
            Assert.That(carnaval.PideVerbo(VerboDelSigno.Desmontar), Is.True);
            Assert.That(carnaval.minimoPartes, Is.EqualTo(2));
            Assert.That(carnaval.tecnica, Is.EqualTo(TecnicaDeColor.Oleo));

            DatosDeSigno relectura = mundo.BuscarSigno("relectura-postal");
            Assert.That(relectura, Is.Not.Null);
            Assert.That(relectura.permiteRelectura, Is.True);
            Assert.That(relectura.verbo, Is.EqualTo(VerboDelSigno.Dudar));
            ElementoDato elemOrigen = relectura.elementos.FirstOrDefault(e => e.id == "postal-del-pasaje");
            Assert.That(elemOrigen, Is.Not.Null);
            Assert.That(elemOrigen.idMundoOrigen, Is.EqualTo("mundo-3"));
            Assert.That(elemOrigen.idSignoOrigen, Is.EqualTo("postal-vendedora"));

            DatosDeSigno clave = mundo.BuscarSigno("casa-postal");
            Assert.That(clave, Is.Not.Null);
            Assert.That(clave.esSignoClave, Is.True);
            Assert.That(clave.permiteRelectura, Is.True);
            Assert.That(clave.verbo, Is.EqualTo(VerboDelSigno.Dudar));
            Assert.That(clave.usos.Length, Is.EqualTo(2), "La casa de la postal debe tener dos usos y dos paletas.");
            Assert.That(clave.formas.Length, Is.InRange(2, 3));

            GramaticaDelSigno g = mundo.ConstruirGramatica(out var idx);

            // 1. Umbral (Dudar + Rastrear): seguir el rastro devuelve al muro real y el extremo queda abierto.
            var sUmbral = (Signo)idx["umbral-fachada"];
            var h1 = (Huella)idx["postal-copia-1"];
            var h2 = (Huella)idx["postal-copia-2"];
            var cMuro = (Cosa)idx["muro-de-fachada"];
            var pVec = (Persona)idx["vecina-fachada"];

            Assert.That(g.Encuadrar(sUmbral), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.EsElementoVisible(h1), Is.True);
            Assert.That(g.EsElementoVisible(h2), Is.False, "La segunda postal no aparece hasta seguir la primera.");
            Assert.That(g.Trazar(sUmbral, h1), Is.True);
            Assert.That(g.EsElementoVisible(h2), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.RastroCompleto, Is.True);

            Assert.That(g.Trazar(cMuro, pVec), Is.True);
            Assert.That(g.Proponer("hilo-abierto", cMuro, pVec), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar falloAtado), Is.True);
            Assert.That(falloAtado.Resiste, Is.False);
            Assert.That(falloAtado.Faltantes.HasFlag(Falta.ExtremoAtado), Is.True);

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(cMuro, pVec), Is.True);
            Assert.That(g.DejarExtremoAbierto(cMuro), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("hilo-abierto", cMuro, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.EstaEsperandoApartarse, Is.True);
            Assert.That(g.RegistrarApartarse(3.2f, -1, out ResultadoDeSoltar resUmbral), Is.True);
            Assert.That(resUmbral.Resiste, Is.True);
            Assert.That(resUmbral.Paleta, Is.EqualTo("fachada-noche"));

            // 2. Desarrollo (Dudar + Desmontar): con una sola parte falta Falta.Parte; con las dos resiste al apartarse.
            var sCarn = (Signo)idx["desarrollo-carnaval"];
            var ptTambor = (Parte)idx["parte-tambor"];
            var ptMasc = (Parte)idx["parte-mascaras"];
            var cPista = (Cosa)idx["pista-carnaval"];

            Assert.That(g.Encuadrar(sCarn), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sCarn, ptTambor), Is.True);
            Assert.That(g.Trazar(sCarn, cPista), Is.True);
            Assert.That(g.DejarExtremoAbierto(cPista), Is.True);
            Assert.That(g.Proponer("plaza-canto", cPista, null), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar falloParte), Is.True);
            Assert.That(falloParte.Resiste, Is.False);
            Assert.That(falloParte.Faltantes.HasFlag(Falta.Parte), Is.True);

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sCarn, ptMasc), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("plaza-canto", cPista, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.EstaEsperandoApartarse, Is.True);
            Assert.That(g.RegistrarApartarse(3.2f, -1, out ResultadoDeSoltar resCarn), Is.True);
            Assert.That(resCarn.Resiste, Is.True);
            Assert.That(resCarn.Paleta, Is.EqualTo("carnaval-libre"));

            // 3. Clave (Dudar): dos usos y dos paletas, con relectura permitida.
            var sClave = (Signo)idx["casa-postal"];
            var cCasa = (Cosa)idx["casa-habitada"];
            var pHab = (Persona)idx["quienes-habitan"];

            Assert.That(g.Encuadrar(sClave), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sClave, cCasa), Is.True);
            Assert.That(g.Trazar(cCasa, pHab), Is.True);
            Assert.That(g.Proponer("casa-abierta", cCasa, pHab), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar falloClave), Is.True);
            Assert.That(falloClave.Faltantes.HasFlag(Falta.ExtremoAtado), Is.True);

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(cCasa, pHab), Is.True);
            Assert.That(g.DejarExtremoAbierto(cCasa), Is.True);
            Assert.That(g.Proponer("casa-abierta", cCasa, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.RegistrarApartarse(1.5f, -1, out _), Is.False, "Quedarse cerca no debe resolver ni castigar.");
            Assert.That(g.EstaEsperandoApartarse, Is.True);
            Assert.That(g.RegistrarApartarse(3.2f, -1, out ResultadoDeSoltar resHab), Is.True);
            Assert.That(resHab.Resiste, Is.True);
            Assert.That(resHab.Paleta, Is.EqualTo("habitantes"));

            Assert.That(g.Releer(sClave), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sClave, cCasa), Is.True);
            Assert.That(g.DejarExtremoAbierto(cCasa), Is.True);
            Assert.That(g.Proponer("plaza-canto", cCasa, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.RegistrarApartarse(3.2f, 1, out ResultadoDeSoltar resFiesta), Is.True);
            Assert.That(resFiesta.Resiste, Is.True);
            Assert.That(resFiesta.Paleta, Is.EqualTo("fiesta"));
        }

        [Test]
        public void EscenaBarrioViejoCumpleLuzDeclarativaHitosCasaTransitableEncuadresYFormasDistintas()
        {
            string rutaBarrio = ConstruirEscenas.Carpeta + ConstruirMundo5.EscenaMundo5 + ".unity";
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == rutaBarrio && s.enabled), Is.True,
                "BarrioViejo.unity debe estar registrado y activo en EditorBuildSettings.");

            AbrirBaseYBarrioViejo();
            Physics.SyncTransforms();

            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            Assert.That(gestor, Is.Not.Null);
            Assert.That(gestor.Mundos.Any(dm => dm && dm.idMundo == ConstruirMundo5.IdMundo5), Is.True,
                "GestorDeMundo en Base.unity debe incluir Mundo5_BarrioViejo.");

            Scene barrio = SceneManager.GetSceneByName(ConstruirMundo5.EscenaMundo5);
            Assert.That(barrio.isLoaded, Is.True);

            // Sin componente Grisalla ni luz direccional propios en BarrioViejo (se declaran en DatosDeMundo.luz).
            Grisalla[] grisallasBarrio = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Grisalla>(true))
                .ToArray();
            Assert.That(grisallasBarrio, Is.Empty,
                "BarrioViejo no debe montar su propio componente Grisalla; usa DatosDeMundo.luz.variante.");

            Light[] lucesBarrio = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Light>(true))
                .ToArray();
            Assert.That(lucesBarrio.Where(l => l.type == LightType.Directional), Is.Empty,
                "BarrioViejo no debe contener una luz direccional propia.");
            Assert.That(lucesBarrio.Count(l => l.type == LightType.Point), Is.GreaterThanOrEqualTo(10),
                "BarrioViejo debe llevar faroles y lámparas puntuales cálidas.");

            var empaste = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset");
            Assert.That(empaste, Is.Not.Null);
            Grisalla grisallaBase = Object.FindAnyObjectByType<Grisalla>();
            Assert.That(grisallaBase, Is.Not.Null);
            Assert.That(grisallaBase.Variantes.Length, Is.GreaterThan(1));
            Assert.That(grisallaBase.Variantes[1], Is.EqualTo(empaste),
                "La variante 1 de Base debe corresponder a Grisalla_Empaste.");

            // Hitos narrativos obligatorios.
            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (fachada)"), Is.Not.Null);
            Assert.That(GameObject.Find("Nombrar: La que ya vivía aquí"), Is.Not.Null);
            Assert.That(GameObject.Find("Casa de la Postal (exterior)"), Is.Not.Null);
            Assert.That(GameObject.Find("Casa de la Postal (interior)"), Is.Not.Null);

            // Puerta abierta y salón interior transitables de la Casa de la Postal (en (8, 0, 126), rotY = 180°).
            Assert.That(Physics.CheckSphere(new Vector3(8.0f, 0.9f, 126.0f), 0.35f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                "El vano de entrada a la Casa de la Postal no puede estar bloqueado.");
            Assert.That(Physics.CheckSphere(new Vector3(8.0f, 0.9f, 127.5f), 0.35f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                "El suelo interior junto a la entrada de la Casa de la Postal debe ser transitable.");
            Assert.That(Physics.CheckSphere(new Vector3(9.6f, 0.9f, 128.4f), 0.35f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                "El pasillo interior este de la Casa de la Postal debe ser transitable.");

            // Salida hacia el regreso al muelle.
            SalidaDeMundo salida = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SalidaDeMundo>(true))
                .FirstOrDefault(s => s.IdMundo == ConstruirMundo5.IdMundo5);
            Assert.That(salida, Is.Not.Null, "Falta SalidaDeMundo del Mundo 5.");
            Assert.That(salida.EstaAbierta, Is.False);
            Assert.That(salida.IdMundoDestino, Is.EqualTo("Regreso"));

            // Cuatro signos en escena, todos en óleo, todos con soporte colgante y formas opcionales sin compartir visual.
            SignoEnEscena[] signos = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SignoEnEscena>(true))
                .ToArray();
            Assert.That(signos.Length, Is.EqualTo(4), "BarrioViejo debe contener umbral, desarrollo, relectura y clave.");

            foreach (SignoEnEscena s in signos)
            {
                Assert.That(s.Datos, Is.Not.Null);
                Assert.That(s.Puntos.Count, Is.GreaterThanOrEqualTo(3));
                Assert.That(s.Variantes.Count, Is.GreaterThanOrEqualTo(1));
                bool tieneSoporteColgante = s.GetComponentsInChildren<Transform>(true)
                    .Any(t => t.name.StartsWith("SoporteColgante", StringComparison.Ordinal));
                Assert.That(tieneSoporteColgante, Is.True, $"El letrero de {s.name} debe colgar de tirantes físicos.");

                foreach (VarianteVisualDeUso v in s.Variantes)
                {
                    Assert.That(v.zona, Is.Not.Null);
                    Assert.That(v.zona.Tecnica, Is.EqualTo(TecnicaDeColor.Oleo),
                        $"La zona de {s.name} debe usar TecnicaDeColor.Oleo.");
                    if (v.formasOpcionales is { Length: > 1 })
                    {
                        var vistos = new HashSet<GameObject>();
                        foreach (FormaVisualOpcional fo in v.formasOpcionales)
                        {
                            Assert.That(fo.visual, Is.Not.Null, $"Forma '{fo.idForma}' sin visual en {s.name}.");
                            Assert.That(vistos.Add(fo.visual), Is.True,
                                $"Forma '{fo.idForma}' en {s.name} reutiliza el mismo GameObject que otra forma.");
                        }
                    }
                }
            }

            SignoEnEscena relectura = signos.FirstOrDefault(s => s.Datos.idSigno == "relectura-postal");
            Assert.That(relectura, Is.Not.Null);
            PuntoDeElemento pPasaje = relectura.BuscarPunto("postal-del-pasaje");
            Assert.That(pPasaje, Is.Not.Null);
            Assert.That(pPasaje.VieneDeOtroMundo, Is.True);
            Assert.That(pPasaje.IdMundoOrigen, Is.EqualTo("mundo-3"));

            // Encuadres: incluye el costado del decorado del Umbral (prioridad >= 1) y el interior de la Casa (prioridad >= 2).
            Encuadre[] encuadres = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Encuadre>(true))
                .ToArray();
            Assert.That(encuadres.Length, Is.GreaterThanOrEqualTo(11));
            Assert.That(encuadres.Any(e => e.name.Contains("Costado del decorado") && e.Prioridad >= 1), Is.True,
                "Debe existir un encuadre prioritario al costado del Umbral que revele los puntales al apartarse.");
            Assert.That(encuadres.Any(e => e.Prioridad >= 2), Is.True,
                "El interior de la Casa de la Postal debe tener un encuadre con prioridad superior a la plaza.");

            foreach (Encuadre e in encuadres)
            {
                Assert.That(e.Volumen, Is.Not.Null);
                Assert.That(e.Volumen.isTrigger, Is.True);
                Assert.That(Vector3.Distance(e.PosicionMundo, e.MiradaMundo), Is.GreaterThan(0.5f));
                Assert.That(e.CampoDeVision, Is.InRange(20f, 75f));
            }
        }

        static IEnumerable<ConstruirMundo5.FichaModeloM5> PiezasM5() => ConstruirMundo5.CatalogoModelosM5;

        [TestCaseSource(nameof(PiezasM5))]
        public void PrefabsDeMundo5CumplenEscalaPresupuestoMaterialesInstanciadoYColisionesSimples(ConstruirMundo5.FichaModeloM5 ficha)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            Assert.That(prefab, Is.Not.Null, $"Falta el prefab propio de Mundo 5: {ficha.RutaPrefab}.");

            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                Assert.That(Vector3.Distance(t.localScale, Vector3.one), Is.LessThan(0.001f),
                    $"{ficha.Nombre}/{t.name} no tiene escala 1.");

            MeshFilter[] filtros = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filtros.Length, Is.GreaterThan(0), $"{ficha.Nombre} no tiene mallas.");

            int totalTris = 0;
            foreach (MeshFilter mf in filtros)
            {
                Mesh malla = mf.sharedMesh;
                Assert.That(malla, Is.Not.Null);
                Assert.That(malla.vertexCount, Is.GreaterThan(0));
                Assert.That(malla.normals.Length, Is.EqualTo(malla.vertexCount));
                Assert.That(malla.normals.All(n => n.sqrMagnitude > 0.5f), Is.True, $"{ficha.Nombre} tiene normales degeneradas.");
                Assert.That(malla.bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{ficha.Nombre} se hunde bajo y = 0.");
                totalTris += malla.triangles.Length / 3;
            }

            Assert.That(totalTris, Is.GreaterThan(0).And.LessThanOrEqualTo(ficha.MaxTriangulos),
                $"{ficha.Nombre} tiene {totalTris} triángulos (límite: {ficha.MaxTriangulos}).");

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0));
            foreach (Renderer r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.That(m, Is.Not.Null);
                    Assert.That(m.shader.name, Is.EqualTo(ConstruirModelos.ShaderGrisalla),
                        $"{ficha.Nombre} usa {m.shader.name} en vez de {ConstruirModelos.ShaderGrisalla}.");
                    Assert.That(m.enableInstancing, Is.True, $"{m.name} debe llevar instanciado GPU activo.");
                }
            }

            Assert.That(prefab.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                $"{ficha.Nombre} no debe llevar MeshCollider.");
        }

        [Test]
        public void BarrioViejoInstanciaTodosLosPrefabsPropiosSinMeshColliders()
        {
            AbrirBaseYBarrioViejo();
            Scene barrio = SceneManager.GetSceneByName(ConstruirMundo5.EscenaMundo5);
            Assert.That(barrio.isLoaded, Is.True);

            var instanciados = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject raiz in barrio.GetRootGameObjects())
            {
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    if (!string.IsNullOrEmpty(ruta)) instanciados.Add(ruta);
                }
                Assert.That(raiz.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"Hay un MeshCollider en BarrioViejo/{raiz.name}.");
            }

            foreach (ConstruirMundo5.FichaModeloM5 ficha in ConstruirMundo5.CatalogoModelosM5)
            {
                Assert.That(instanciados.Contains(ficha.RutaPrefab), Is.True,
                    $"El prefab propio '{ficha.RutaPrefab}' no está instanciado en BarrioViejo.unity.");
            }
        }

        [Test]
        public void NingunSignoDelMundo5TineElementosDeOtroSigno()
        {
            AbrirBaseYBarrioViejo();
            const float margenDeformacion = 1.85f;

            Scene barrio = SceneManager.GetSceneByName(ConstruirMundo5.EscenaMundo5);
            SignoEnEscena[] signos = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SignoEnEscena>(true))
                .ToArray();
            Assert.That(signos.Length, Is.EqualTo(4));

            foreach (SignoEnEscena origenSigno in signos)
            {
                foreach (VarianteVisualDeUso variante in origenSigno.Variantes)
                {
                    if (variante?.zona == null) continue;
                    float alcance = variante.zona.Alcance;
                    Vector3 origen = variante.zona.transform.position;

                    foreach (SignoEnEscena otroSigno in signos)
                    {
                        if (otroSigno == origenSigno) continue;
                        foreach (Renderer r in otroSigno.GetComponentsInChildren<Renderer>(false))
                        {
                            if (!r || !r.sharedMaterial || r.sharedMaterial.shader.name != ConstruirModelos.ShaderGrisalla)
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
        public void EncuadresYSignosDelMundo5CabenEnPantallaSinObstaculos(float aspecto)
        {
            AbrirBaseYBarrioViejo();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);

            Scene barrio = SceneManager.GetSceneByName(ConstruirMundo5.EscenaMundo5);
            SignoEncuadrable[] signos = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SignoEncuadrable>(true))
                .ToArray();
            Assert.That(signos.Length, Is.EqualTo(4));

            Renderer[] todosRenderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    signo.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion camRot, out float fov, OclusionCamara.MascaraPorDefecto);
                    Assert.That(signo.ElementosSinObstaculoExterno(camPos, OclusionCamara.MascaraPorDefecto), Is.True,
                        $"Un obstáculo externo tapa los elementos de {signo.name} (aspecto {aspecto:0.00}).");

                    cam.transform.SetPositionAndRotation(camPos, camRot);
                    cam.fieldOfView = fov;

                    foreach (Transform elem in signo.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elem);
                        foreach (Vector3 esq in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esq);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                                $"{signo.name}/{elem.name} quedó detrás de la cámara (aspecto {aspecto:0.00}).");
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elem.name} salió horizontalmente (x={vp.x:0.000}, aspecto {aspecto:0.00}).");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elem.name} salió verticalmente (y={vp.y:0.000}, aspecto {aspecto:0.00}).");
                        }
                    }

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);
                    Transform sop = enEscena.SoporteFormas;
                    Assert.That(sop, Is.Not.Null);
                    Assert.That(sop.GetComponent<VolumenDeEncuadre>(), Is.Not.Null,
                        $"{signo.name}/SoporteFormas debe declarar VolumenDeEncuadre.");
                    Assert.That(signo.Elementos.Contains(sop), Is.True);

                    PuntoDeElemento pSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                    Assert.That(pSigno, Is.Not.Null);

                    var objetivos = new (string etiqueta, Vector3 destino, Transform raizPropia)[]
                    {
                        ("letrero", SignoEncuadrable.LimitesDeElemento(pSigno.transform).center, pSigno.transform),
                        ("formas propuestas", SignoEncuadrable.LimitesDeElemento(sop).center, sop),
                    };

                    foreach (var (etiqueta, destino, raizPropia) in objetivos)
                    {
                        Vector3 vec = destino - camPos;
                        float dist = vec.magnitude;
                        Assert.That(dist, Is.GreaterThan(0.5f));
                        Ray rayo = new(camPos, vec / dist);

                        foreach (RaycastHit hit in Physics.RaycastAll(rayo, dist - 0.08f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore))
                        {
                            if (!hit.collider) continue;
                            if (hit.collider.transform == raizPropia || hit.collider.transform.IsChildOf(raizPropia)) continue;
                            Assert.Fail($"El colisionador '{hit.collider.name}' tapa {etiqueta} de '{signo.name}' (aspecto {aspecto:0.00}).");
                        }

                        foreach (Renderer r in todosRenderers)
                        {
                            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                            if (r.transform == raizPropia || r.transform.IsChildOf(raizPropia)) continue;
                            if (EsParteDeFigura(r.transform) || EsSoloConColor(r)) continue;
                            if (!r.bounds.IntersectRay(rayo, out float tHit)) continue;
                            if (tHit > 0.05f && tHit < dist - 0.12f)
                            {
                                Assert.Fail($"El modelo '{r.name}' interfiere delante de {etiqueta} de '{signo.name}' (aspecto {aspecto:0.00}).");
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
        public void LaFiguraNoTapaSignoPuntosNiPersonasEnNingunCuadro(float aspecto)
        {
            AbrirBaseYBarrioViejo();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            var movFigura = Object.FindAnyObjectByType<MovimientoFigura>();
            Assert.That(cam, Is.Not.Null);
            Assert.That(movFigura, Is.Not.Null);

            Scene barrio = SceneManager.GetSceneByName(ConstruirMundo5.EscenaMundo5);
            SignoEncuadrable[] signos = barrio.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SignoEncuadrable>(true))
                .ToArray();
            Assert.That(signos.Length, Is.EqualTo(4));

            Vector3 posOriginalFigura = movFigura.transform.position;
            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    Vector3 posFig = signo.CentroActivacionMundo;
                    posFig.y = 0.05f;
                    movFigura.transform.position = posFig;
                    Physics.SyncTransforms();

                    signo.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion camRot, out float fov,
                        OclusionCamara.MascaraPorDefecto, ignorar: movFigura.transform);
                    cam.transform.SetPositionAndRotation(camPos, camRot);
                    cam.fieldOfView = fov;

                    // Silueta proyectada de la figura en pantalla (altura total 1,92 m y anchura 0,72 m).
                    Bounds cajaFigura = new(posFig + new Vector3(0f, 0.96f, 0f), new Vector3(0.72f, 1.92f, 0.72f));
                    if (!ProyectarRectPantalla(cam, cajaFigura, out Rect rectFigura)) continue;
                    if (!RectVisibleEnPantalla(rectFigura)) continue;

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);

                    // 1. Letrero y soporte de formas fuera de la silueta de la figura.
                    PuntoDeElemento pSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                    Assert.That(pSigno, Is.Not.Null);
                    if (ProyectarRectPantalla(cam, SignoEncuadrable.LimitesDeElemento(pSigno.transform), out Rect rectLetrero))
                        Assert.That(RectsSeSolapan(rectFigura, rectLetrero, 0.01f), Is.False,
                            $"La figura tapa el letrero de '{signo.name}' (aspecto {aspecto:0.00}).");

                    if (enEscena.SoporteFormas && ProyectarRectPantalla(cam, SignoEncuadrable.LimitesDeElemento(enEscena.SoporteFormas), out Rect rectFormas))
                        Assert.That(RectsSeSolapan(rectFigura, rectFormas, 0.01f), Is.False,
                            $"La figura tapa las formas propuestas de '{signo.name}' (aspecto {aspecto:0.00}).");

                    // 2. Todos los puntos de vínculo fuera de la silueta de la figura.
                    foreach (PuntoDeElemento pt in enEscena.Puntos)
                    {
                        if (!pt) continue;
                        Vector3 vp = cam.WorldToViewportPoint(pt.PosicionAnclaMundo);
                        if (vp.z <= cam.nearClipPlane) continue;
                        Rect rectPt = new(vp.x - 0.02f, vp.y - 0.02f, 0.04f, 0.04f);
                        Assert.That(RectsSeSolapan(rectFigura, rectPt, 0f), Is.False,
                            $"La figura tapa el punto '{pt.IdElemento}' de '{signo.name}' (aspecto {aspecto:0.00}).");
                    }

                    // 3. Todas las personas del signo fuera de la silueta de la figura.
                    foreach (HabitanteEnEscena hab in signo.GetComponentsInChildren<HabitanteEnEscena>(true))
                    {
                        if (!hab) continue;
                        if (ProyectarRectPantalla(cam, SignoEncuadrable.LimitesDeElemento(hab.transform), out Rect rectHab))
                            Assert.That(RectsSeSolapan(rectFigura, rectHab, 0.01f), Is.False,
                                $"La figura tapa a '{hab.name}' en '{signo.name}' (aspecto {aspecto:0.00}).");
                    }
                }
            }
            finally
            {
                movFigura.transform.position = posOriginalFigura;
                cam.ResetAspect();
            }
        }

        static void AbrirBaseYBarrioViejo()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + ConstruirMundo5.EscenaMundo5 + ".unity", OpenSceneMode.Additive);
        }

        static bool ProyectarRectPantalla(Camera cam, Bounds b, out Rect rect)
        {
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            bool algunoDelante = false;
            foreach (Vector3 esq in Esquinas(b))
            {
                Vector3 vp = cam.WorldToViewportPoint(esq);
                if (vp.z <= cam.nearClipPlane) continue;
                algunoDelante = true;
                minX = Mathf.Min(minX, vp.x);
                minY = Mathf.Min(minY, vp.y);
                maxX = Mathf.Max(maxX, vp.x);
                maxY = Mathf.Max(maxY, vp.y);
            }
            rect = algunoDelante ? Rect.MinMaxRect(minX, minY, maxX, maxY) : default;
            return algunoDelante;
        }

        static bool RectVisibleEnPantalla(Rect r) => r.xMax > 0f && r.xMin < 1f && r.yMax > 0f && r.yMin < 1f;

        static bool RectsSeSolapan(Rect a, Rect b, float margen) =>
            !(a.xMax + margen < b.xMin || b.xMax + margen < a.xMin || a.yMax + margen < b.yMin || b.yMax + margen < a.yMin);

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
