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
    /// Pruebas de edición del Mundo 2 (Almacenes del muelle): datos, luz en DatosDeMundo.luz, gramática de Rastrear
    /// y dos usos, los 19 prefabs Blender, dibujos rehechos a pincel, ausencia de sangrado con tinta corrida,
    /// encuadres 16:9 / 16:10 y comprobación de que la figura nunca tapa signos, puntos ni personas.
    /// </summary>
    public sealed class PruebasMundo2Datos
    {
        static IEnumerable<ConstruirMundo2.FichaModeloM2> PiezasMundo2() => ConstruirMundo2.CatalogoModelosM2;

        [Test]
        public void DatosDelMundo2ReunenUmbralDesarrolloClaveConDosUsosYRelectura()
        {
            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ConstruirMundo2.CarpetaDatos + "Mundo2_Almacenes.asset");
            Assert.That(mundo, Is.Not.Null, "Falta el activo DatosDeMundo del Mundo 2.");
            Assert.That(mundo.idMundo, Is.EqualTo(ConstruirMundo2.IdMundo));
            Assert.That(mundo.nombreEscena, Is.EqualTo(ConstruirMundo2.NombreEscenaMundo2));
            Assert.That(mundo.orden, Is.EqualTo(2));
            Assert.That(mundo.tecnica, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));
            Assert.That(mundo.signos.Length, Is.EqualTo(4));
            Assert.That(mundo.signosClaveRequeridos, Is.EquivalentTo(new[] { "clave-saco-cafe" }));
            Assert.That(mundo.idSignoPigmento, Is.EqualTo("clave-saco-cafe"));
            Assert.That(mundo.nombreSiguienteMundo, Is.EqualTo("Pasaje"));
            Assert.That(mundo.luz, Is.Not.Null, "El Mundo 2 debe definir su luz de media mañana en DatosDeMundo.luz.");
            Assert.That(mundo.luz.activa, Is.True, "DatosDeMundo.luz debe estar activa para el Mundo 2.");
            Assert.That(mundo.luz.variante, Is.EqualTo(0), "El Mundo 2 mantiene la variante aguada (0).");
            Assert.That(mundo.luz.intensidad, Is.GreaterThan(1.48f), "La luz de media mañana debe superar al amanecer.");
            Assert.That(mundo.luz.rotacion.x, Is.GreaterThan(25f), "La altura solar debe corresponder a media mañana.");

            DatosDeSigno umbral = mundo.BuscarSigno("umbral-huellas");
            Assert.That(umbral, Is.Not.Null);
            Assert.That(umbral.esUmbral, Is.True);
            Assert.That(umbral.verbo, Is.EqualTo(VerboDelSigno.Rastrear));
            Assert.That(umbral.tecnica, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));
            Assert.That(umbral.ordenHuellas, Is.EqualTo(new[] { "huella-pintura-1", "huella-pintura-2" }));

            DatosDeSigno cajas = mundo.BuscarSigno("desarrollo-cajas");
            Assert.That(cajas, Is.Not.Null);
            Assert.That(cajas.esDesarrollo, Is.True);
            Assert.That(cajas.PideVerbo(VerboDelSigno.Rastrear), Is.True);
            Assert.That(cajas.PideVerbo(VerboDelSigno.Distinguir), Is.True);
            Assert.That(cajas.ordenHuellas.Length, Is.EqualTo(3));

            DatosDeSigno cafe = mundo.BuscarSigno("clave-saco-cafe");
            Assert.That(cafe, Is.Not.Null);
            Assert.That(cafe.esSignoClave, Is.True);
            Assert.That(cafe.permiteRelectura, Is.True);
            Assert.That(cafe.verbo, Is.EqualTo(VerboDelSigno.Rastrear));
            Assert.That(cafe.ordenHuellas, Is.EqualTo(new[] { "huella-mano", "huella-polvo-1", "huella-polvo-2" }));
            Assert.That(cafe.usos.Length, Is.EqualTo(2), "El signo clave del saco de café debe tener dos usos y dos paletas.");
            Assert.That(cafe.usos.Select(u => u.idPaleta).ToArray(), Is.EquivalentTo(new[] { "cultiva", "carga" }));
            Assert.That(cafe.formas.Length, Is.InRange(2, 3));

            DatosDeSigno hielo = mundo.BuscarSigno("relectura-hielo");
            Assert.That(hielo, Is.Not.Null);
            Assert.That(hielo.permiteRelectura, Is.True);
            Assert.That(hielo.PideVerbo(VerboDelSigno.Rastrear), Is.True);
            Assert.That(hielo.PideVerbo(VerboDelSigno.Distinguir), Is.True);
            ElementoDato refMercado = hielo.elementos.FirstOrDefault(e => e.id == "hielo-del-mercado");
            Assert.That(refMercado, Is.Not.Null);
            Assert.That(refMercado.idMundoOrigen, Is.EqualTo("mundo-1"));
            Assert.That(refMercado.idSignoOrigen, Is.EqualTo("hielo"));

            // Comprueba la gramática completa construida desde datos (sin duplicar reglas).
            GramaticaDelSigno g = mundo.ConstruirGramatica(out var idx);

            // 1. Clave: sin huellas falla con Falta.Huella; saltar huella 1 es imposible; ambos usos resisten.
            var sCafe = (Signo)idx["clave-saco-cafe"];
            var hMano = (Huella)idx["huella-mano"];
            var hPolvo1 = (Huella)idx["huella-polvo-1"];
            var hPolvo2 = (Huella)idx["huella-polvo-2"];
            var cBascula = (Cosa)idx["bascula-cafe"];
            var pCultiva = (Persona)idx["quien-cultiva"];
            var pCarga = (Persona)idx["quien-carga"];

            Assert.That(g.Encuadrar(sCafe), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sCafe, hPolvo1), Is.False, "No debe poderse saltar la primera huella.");
            Assert.That(g.Trazar(sCafe, pCultiva), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("saco-mano", null, pCultiva), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resFalta), Is.True);
            Assert.That(resFalta.Resiste, Is.False);
            Assert.That(resFalta.Faltantes, Is.EqualTo(Falta.Huella));

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sCafe, hMano), Is.True);
            Assert.That(g.Trazar(hMano, hPolvo1), Is.True);
            Assert.That(g.Trazar(hPolvo1, hPolvo2), Is.True);
            Assert.That(g.RastroCompleto, Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("saco-mano", cBascula, pCultiva), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resCultiva), Is.True);
            Assert.That(resCultiva.Resiste, Is.True);
            Assert.That(resCultiva.Paleta, Is.EqualTo("cultiva"));

            // Relectura del signo clave hacia el segundo uso (quien-carga).
            Assert.That(g.Releer(sCafe), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sCafe, hMano), Is.True);
            Assert.That(g.Trazar(hMano, hPolvo1), Is.True);
            Assert.That(g.Trazar(hPolvo1, hPolvo2), Is.True);
            Assert.That(g.Trazar(sCafe, pCarga), Is.True);
            Assert.That(g.Proponer("lona-muelle", cBascula, pCarga), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resCarga), Is.True);
            Assert.That(resCarga.Resiste, Is.True);
            Assert.That(resCarga.Paleta, Is.EqualTo("carga"));

            // 2. Umbral resiste con las dos huellas de pintura y quien repinta.
            var sUmbral = (Signo)idx["umbral-huellas"];
            Assert.That(g.Encuadrar(sUmbral), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sUmbral, idx["huella-pintura-1"]), Is.True);
            Assert.That(g.Trazar(idx["huella-pintura-1"], idx["huella-pintura-2"]), Is.True);
            Assert.That(g.Trazar(sUmbral, idx["quien-repinta"]), Is.True);
            Assert.That(g.Proponer("rastro-pintura", (Cosa)idx["zapatos-con-pintura"], (Persona)idx["quien-repinta"]), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resUmbral), Is.True);
            Assert.That(resUmbral.Resiste, Is.True);
            Assert.That(resUmbral.Paleta, Is.EqualTo("pintura"));

            // 3. Desarrollo cajas combina Distinguir + Rastrear.
            var sCajas = (Signo)idx["desarrollo-cajas"];
            Assert.That(g.Encuadrar(sCajas), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Distinguir((Signo)idx["caja-sello-gemelo"], out _), Is.True);
            Assert.That(g.Trazar(sCajas, idx["huella-melaza"]), Is.True);
            Assert.That(g.Trazar(idx["huella-melaza"], idx["huella-sal"]), Is.True);
            Assert.That(g.Trazar(idx["huella-sal"], idx["huella-tierra"]), Is.True);
            Assert.That(g.Trazar(sCajas, idx["quien-estiba-cajas"]), Is.True);
            Assert.That(g.Proponer("carga-mar-sal", (Cosa)idx["carga-local-cajas"], (Persona)idx["quien-estiba-cajas"]), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resCajas), Is.True);
            Assert.That(resCajas.Resiste, Is.True);
            Assert.That(resCajas.Paleta, Is.EqualTo("estiba"));

            // 4. Relectura del hielo combina Distinguir con hielo-del-mercado + Rastrear hasta cámara frigorífica.
            var sHielo = (Signo)idx["relectura-hielo"];
            Assert.That(g.Encuadrar(sHielo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Distinguir((Signo)idx["hielo-del-mercado"], out _), Is.True);
            Assert.That(g.Trazar(sHielo, idx["huella-frio-1"]), Is.True);
            Assert.That(g.Trazar(idx["huella-frio-1"], idx["huella-frio-2"]), Is.True);
            Assert.That(g.Trazar(idx["huella-frio-2"], idx["huella-frio-3"]), Is.True);
            Assert.That(g.Trazar(sHielo, idx["quien-cuida-frigorifico"]), Is.True);
            Assert.That(g.Proponer("hielo-frigorifico", (Cosa)idx["camara-frigorifica"], (Persona)idx["quien-cuida-frigorifico"]), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar resHielo), Is.True);
            Assert.That(resHielo.Resiste, Is.True);
            Assert.That(resHielo.Paleta, Is.EqualTo("frigorifico"));
        }

        [TestCaseSource(nameof(PiezasMundo2))]
        public void CadaPrefabDelMundo2CumpleEscalaPresupuestoMaterialesYNormales(ConstruirMundo2.FichaModeloM2 ficha)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            Assert.That(prefab, Is.Not.Null, $"Falta el prefab del Mundo 2: {ficha.RutaPrefab}.");

            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                Assert.That(Vector3.Distance(t.localScale, Vector3.one), Is.LessThan(0.001f),
                    $"{ficha.Nombre}/{t.name} no tiene escala 1.");

            MeshFilter[] filtros = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filtros.Length, Is.GreaterThan(0), $"{ficha.Nombre} no contiene mallas.");

            int totalTriangulos = 0;
            foreach (MeshFilter mf in filtros)
            {
                Mesh malla = mf.sharedMesh;
                Assert.That(malla, Is.Not.Null, $"{ficha.Nombre}/{mf.name} tiene malla nula.");
                Assert.That(malla.vertexCount, Is.GreaterThan(0));
                Assert.That(malla.normals.Length, Is.EqualTo(malla.vertexCount));
                Assert.That(malla.normals.All(n => n.sqrMagnitude > 0.5f), Is.True, $"{ficha.Nombre} tiene normales degeneradas.");
                Assert.That(malla.bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{ficha.Nombre} se hunde por debajo de y=0.");
                totalTriangulos += malla.triangles.Length / 3;
            }

            Assert.That(totalTriangulos, Is.GreaterThan(0).And.LessThanOrEqualTo(ficha.MaxTriangulos),
                $"{ficha.Nombre} tiene {totalTriangulos} triángulos (presupuesto: {ficha.MaxTriangulos}).");

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0));
            foreach (Renderer r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                foreach (Material mat in r.sharedMaterials)
                {
                    Assert.That(mat, Is.Not.Null, $"{ficha.Nombre} tiene una ranura de material vacía.");
                    Assert.That(mat.shader.name, Is.EqualTo(ConstruirModelos.ShaderGrisalla),
                        $"{ficha.Nombre} usa {mat.shader.name} en lugar de {ConstruirModelos.ShaderGrisalla}.");
                    Assert.That(mat.enableInstancing, Is.True, $"{ficha.Nombre}/{mat.name} debe activar instanciado GPU.");
                }
            }

            Assert.That(prefab.GetComponentsInChildren<MeshCollider>(true), Is.Empty, $"{ficha.Nombre} no debe usar MeshCollider.");
        }

        [Test]
        public void EscenaAlmacenesTieneCartelPizarraSalidasPasajeDibujosYPrefabsSinLuzDuplicada()
        {
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == ConstruirEscenas.Carpeta + "Almacenes.unity" && s.enabled),
                Is.True, "Almacenes.unity debe estar registrada en EditorBuildSettings.");

            AbrirBaseYAlmacenes();

            Scene almacenes = SceneManager.GetSceneByName(ConstruirMundo2.NombreEscenaMundo2);
            Assert.That(almacenes.isLoaded, Is.True);

            // La luz direccional y Grisalla viven en Base + DatosDeMundo.luz; Almacenes no debe duplicarlos.
            foreach (GameObject raiz in almacenes.GetRootGameObjects())
            {
                foreach (Light l in raiz.GetComponentsInChildren<Light>(true))
                    Assert.That(l.type, Is.Not.EqualTo(LightType.Directional),
                        $"Almacenes no debe contener luz direccional propia ({l.name}); la luz vive en DatosDeMundo.luz.");
                Assert.That(raiz.GetComponentsInChildren<Grisalla>(true), Is.Empty,
                    $"Almacenes no debe añadir su propio componente Grisalla ({raiz.name}).");
            }

            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (Mercancía)"), Is.Not.Null,
                "Falta el cartel de la figura de círculo cerrado en pose de mercancía.");
            Assert.That(GameObject.Find("Dibujo de habitantes: La que inspecciona"), Is.Not.Null,
                "Falta el dibujo de los habitantes nombrándola.");
            Assert.That(GameObject.Find("Silueta de El Pasaje"), Is.Not.Null,
                "Falta la silueta de vidrio y hierro de El Pasaje al otro lado de la salida.");

            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4), "Almacenes debe tener exactamente 4 signos (umbral, cajas, café y relectura hielo).");
            foreach (SignoEnEscena s in signos)
            {
                Assert.That(s.Datos, Is.Not.Null);
                Assert.That(s.Datos.tecnica, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));
                Assert.That(s.Huellas.Count, Is.GreaterThanOrEqualTo(2));
                Assert.That(s.Variantes.Count, Is.GreaterThanOrEqualTo(1));
                foreach (VarianteVisualDeUso v in s.Variantes)
                {
                    Assert.That(v.zona, Is.Not.Null);
                    Assert.That(v.zona.Tecnica, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));
                    Assert.That(v.visualRehecho, Is.Not.Null);

                    MeshFilter[] mallasRehecho = v.visualRehecho.GetComponentsInChildren<MeshFilter>(true);
                    Assert.That(mallasRehecho.Length, Is.GreaterThanOrEqualTo(3),
                        $"El dibujo rehecho de {s.name}/{v.idPersona} debe componerse de trazos a pincel.");
                    foreach (MeshFilter mf in mallasRehecho)
                    {
                        Assert.That(mf.sharedMesh, Is.Not.Null);
                        string rutaMalla = AssetDatabase.GetAssetPath(mf.sharedMesh);
                        Assert.That(rutaMalla, Does.StartWith(ConstruirMundo2.CarpetaMallasM2),
                            $"El dibujo rehecho {s.name}/{mf.name} debe usar mallas de trazo propio y no primitivas ({rutaMalla}).");
                        Renderer r = mf.GetComponent<Renderer>();
                        Assert.That(r, Is.Not.Null);
                        Assert.That(EsSoloConColor(r), Is.True,
                            $"El dibujo rehecho {s.name}/{mf.name} debe usar material _SoloConColor = 1.");
                    }
                }
            }

            SalidaDeMundo[] salidas = Object.FindObjectsByType<SalidaDeMundo>(FindObjectsSortMode.None);
            Assert.That(salidas.Length, Is.EqualTo(2), "Almacenes debe tener regreso abierto al Mercado y salida bloqueada a El Pasaje.");
            Assert.That(salidas.Any(s => s.SiempreAbierta && s.IdMundoDestino == "Mercado"), Is.True);
            Assert.That(salidas.Any(s => !s.SiempreAbierta && !s.EstaAbierta && s.IdMundoDestino == "Pasaje"), Is.True);

            Assert.That(Object.FindObjectsByType<Encuadre>(FindObjectsSortMode.None).Length, Is.GreaterThanOrEqualTo(7));
            HabitanteEnEscena[] habitantes = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            Assert.That(habitantes.Length, Is.GreaterThanOrEqualTo(8));
            Assert.That(habitantes.Select(h => Mathf.RoundToInt(h.transform.localEulerAngles.y)).Distinct().Count(),
                Is.GreaterThanOrEqualTo(4), "Los habitantes deben variar su orientación y postura, sin filas mirando al frente.");

            // Todos los prefabs propios del Mundo 2 deben estar instanciados en Almacenes sin ningún MeshCollider.
            var rutasInstanciadas = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject raiz in almacenes.GetRootGameObjects())
            {
                Assert.That(raiz.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"Hay un MeshCollider en Almacenes/{raiz.name}.");
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    if (!string.IsNullOrEmpty(ruta)) rutasInstanciadas.Add(ruta);
                }
            }

            foreach (ConstruirMundo2.FichaModeloM2 ficha in ConstruirMundo2.CatalogoModelosM2)
            {
                Assert.That(rutasInstanciadas.Contains(ficha.RutaPrefab), Is.True,
                    $"El prefab del Mundo 2 '{ficha.RutaPrefab}' no está colocado en Almacenes.");
            }
        }

        [Test]
        public void NingunSignoDelMundo2TineOtroSignoConTintaCorrida()
        {
            AbrirBaseYAlmacenes();

            // En Zonas.hlsl, AcuarelaConTintaCorrida suma hasta 1,12 * 2,05 + 1,45 = 3,75 m de deformación y chorro.
            const float margenTintaCorrida = 3.80f;

            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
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
                        foreach (Renderer r in otroSigno.GetComponentsInChildren<Renderer>(true))
                        {
                            if (!r || !r.sharedMaterial || r.sharedMaterial.shader.name != ConstruirModelos.ShaderGrisalla)
                                continue;
                            float distancia = Mathf.Sqrt(r.bounds.SqrDistance(origen));
                            Assert.That(distancia, Is.GreaterThan(alcance + margenTintaCorrida),
                                $"La mancha de tinta corrida de {origenSigno.name}/{variante.zona.name} (alcance {alcance:F2} m) " +
                                $"alcanza {otroSigno.name}/{r.name} a {distancia:F2} m (mínimo seguro: {alcance + margenTintaCorrida:F2} m).");
                        }
                    }
                }
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void EncuadresDeLosCuatroSignosCabenEnterosSinObstaculosYConHuella2Fuera(float aspecto)
        {
            AbrirBaseYAlmacenes();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);

            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4));
            Renderer[] todosRenderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEnEscena enEscena in signos)
                {
                    SignoEncuadrable enc = enEscena.Encuadrable;
                    enc.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion camRot, out float fov, OclusionCamara.MascaraPorDefecto);
                    cam.transform.SetPositionAndRotation(camPos, camRot);
                    cam.fieldOfView = fov;

                    Assert.That(enc.ElementosSinObstaculoExterno(camPos, OclusionCamara.MascaraPorDefecto), Is.True,
                        $"Un obstáculo externo tapa elementos de {enEscena.name} (aspecto {aspecto:0.00}).");

                    foreach (Transform elem in enc.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elem);
                        foreach (Vector3 esq in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esq);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f), $"{enEscena.name}/{elem.name} recortado horizontalmente.");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f), $"{enEscena.name}/{elem.name} recortado verticalmente.");
                        }
                    }

                    // Letrero y volumen reservado de formas libres de colisionadores y de modelos ajenos.
                    PuntoDeElemento puntoSigno = enEscena.BuscarPunto(enEscena.Datos.idSigno);
                    Assert.That(puntoSigno, Is.Not.Null);
                    var objetivos = new (string etiqueta, Vector3 destino, Transform raizPropia)[]
                    {
                        ("letrero", SignoEncuadrable.LimitesDeElemento(puntoSigno.transform).center, puntoSigno.transform),
                        ("formas propuestas", SignoEncuadrable.LimitesDeElemento(enEscena.SoporteFormas).center, enEscena.SoporteFormas),
                    };

                    foreach (var (etiqueta, destino, raizPropia) in objetivos)
                    {
                        Vector3 vec = destino - camPos;
                        float dist = vec.magnitude;
                        Ray rayo = new(camPos, vec / dist);

                        foreach (RaycastHit hit in Physics.RaycastAll(rayo, dist - 0.08f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore))
                        {
                            if (!hit.collider) continue;
                            if (hit.collider.transform == raizPropia || hit.collider.transform.IsChildOf(raizPropia)) continue;
                            Assert.Fail($"El colisionador '{hit.collider.name}' tapa {etiqueta} de '{enEscena.name}' (aspecto {aspecto:0.00}).");
                        }

                        foreach (Renderer r in todosRenderers)
                        {
                            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                            if (r.transform == raizPropia || r.transform.IsChildOf(raizPropia)) continue;
                            if (EsParteDeFigura(r.transform) || EsSoloConColor(r)) continue;
                            if (!r.bounds.IntersectRay(rayo, out float tHit)) continue;
                            if (tHit > 0.05f && tHit < dist - 0.12f)
                                Assert.Fail($"El modelo '{r.name}' interfiere delante de {etiqueta} de '{enEscena.name}' (aspecto {aspecto:0.00}, t={tHit:F2}/{dist:F2} m).");
                        }
                    }

                    // La segunda huella queda fuera del primer cuadro para que Rastrear mueva el encuadre al seguirla.
                    HuellaEnEscena segunda = enEscena.Huellas[1];
                    Vector3 vpH2 = cam.WorldToViewportPoint(segunda.punto.PosicionAnclaMundo);
                    Assert.That(vpH2.x < 0f || vpH2.x > 1f, Is.True,
                        $"{enEscena.name}/{segunda.idHuella} debería quedar fuera del primer cuadro (vp.x={vpH2.x:F2}, aspecto={aspecto:0.00}).");
                }
            }
            finally
            {
                cam.ResetAspect();
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void LaFiguraNoTapaSignosPuntosNiPersonasEnNingunCuadro(float aspecto)
        {
            AbrirBaseYAlmacenes();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);
            FiguraEterea figura = Object.FindAnyObjectByType<FiguraEterea>();
            Assert.That(figura, Is.Not.Null, "Falta la figura en Base.");
            Vector3 posOriginalFigura = figura.transform.position;

            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4));

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEnEscena enEscena in signos)
                {
                    SignoEncuadrable enc = enEscena.Encuadrable;
                    Vector3 posAct = enc.CentroActivacionMundo;
                    posAct.y = 0.05f;
                    figura.transform.position = posAct;
                    Physics.SyncTransforms();

                    enc.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion camRot, out float fov,
                        OclusionCamara.MascaraPorDefecto, figura.transform);
                    cam.transform.SetPositionAndRotation(camPos, camRot);
                    cam.fieldOfView = fov;

                    // La figura no debe quedar pegada a la lente ni en el cuadro base ni en el seguimiento del rastro.
                    Assert.That(Vector3.Distance(camPos, posAct + Vector3.up * 1.0f), Is.GreaterThan(1.4f),
                        $"La figura queda pegada a la cámara en '{enEscena.name}' (aspecto {aspecto:0.00}).");

                    // Silueta visual real de la figura (velo, cola, manga y círculo abierto de la cabeza).
                    var limitesFigura = new Bounds(posAct + new Vector3(0f, 1.05f, 0f), new Vector3(1.16f, 2.10f, 1.16f));
                    if (TryRectanguloEnPantalla(cam, limitesFigura, out Rect rectFigura) &&
                        rectFigura.Overlaps(new Rect(0f, 0f, 1f, 1f)))
                    {
                        // 1. No tapa el letrero del signo.
                        PuntoDeElemento puntoSigno = enEscena.BuscarPunto(enEscena.Datos.idSigno);
                        Assert.That(puntoSigno, Is.Not.Null);
                        if (TryRectanguloEnPantalla(cam, SignoEncuadrable.LimitesDeElemento(puntoSigno.transform), out Rect rectLetrero))
                            Assert.That(rectFigura.Overlaps(ExpandirRect(rectLetrero, 0.01f)), Is.False,
                                $"La silueta de la figura tapa el letrero de '{enEscena.name}' (aspecto {aspecto:0.00}).");

                        // 2. No tapa la primera huella ni ningún punto de vínculo visible en el primer cuadro.
                        if (enEscena.Huellas.Count > 0 && enEscena.Huellas[0]?.objetivoCuadro &&
                            TryRectanguloEnPantalla(cam, SignoEncuadrable.LimitesDeElemento(enEscena.Huellas[0].objetivoCuadro), out Rect rectH1))
                        {
                            Assert.That(rectFigura.Overlaps(ExpandirRect(rectH1, 0.01f)), Is.False,
                                $"La silueta de la figura tapa la primera huella de '{enEscena.name}' (aspecto {aspecto:0.00}).");
                        }

                        Rect rectFiguraConMargen = ExpandirRect(rectFigura, 0.02f);
                        foreach (PuntoDeElemento p in enEscena.Puntos)
                        {
                            if (!p || !p.gameObject.activeInHierarchy) continue;
                            Vector3 vp = cam.WorldToViewportPoint(p.PosicionAnclaMundo);
                            if (vp.z <= cam.nearClipPlane || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;
                            Assert.That(rectFiguraConMargen.Contains(new Vector2(vp.x, vp.y)), Is.False,
                                $"La silueta de la figura tapa el punto '{p.IdElemento}' de '{enEscena.name}' (aspecto {aspecto:0.00}).");
                        }

                        // 3. No tapa a ninguna persona vinculada al signo.
                        foreach (VarianteVisualDeUso v in enEscena.Variantes)
                        {
                            if (v?.habitante == null) continue;
                            if (TryRectanguloEnPantalla(cam, SignoEncuadrable.LimitesDeElemento(v.habitante.transform), out Rect rectPersona))
                                Assert.That(rectFigura.Overlaps(ExpandirRect(rectPersona, 0.01f)), Is.False,
                                    $"La silueta de la figura tapa a '{v.idPersona}' en '{enEscena.name}' (aspecto {aspecto:0.00}).");
                        }
                    }

                    // Comprueba también que la figura queda despejada de la cámara en el primer tramo de Rastrear.
                    if (enEscena.Huellas.Count >= 2 && enEscena.Huellas[0]?.objetivoCuadro && enEscena.Huellas[1]?.objetivoCuadro)
                    {
                        enc.FijarElementosDinamicos(new[] { enEscena.Huellas[0].objetivoCuadro, enEscena.Huellas[1].objetivoCuadro });
                        enc.CalcularCuadro(aspecto, out Vector3 camRastro, out _, out _, OclusionCamara.MascaraPorDefecto, figura.transform);
                        enc.RestaurarCuadroBase();
                        Assert.That(Vector3.Distance(camRastro, posAct + Vector3.up * 1.0f), Is.GreaterThan(1.4f),
                            $"La figura queda pegada a la cámara al seguir el rastro de '{enEscena.name}' (aspecto {aspecto:0.00}).");
                    }
                }
            }
            finally
            {
                figura.transform.position = posOriginalFigura;
                cam.ResetAspect();
            }
        }

        static bool TryRectanguloEnPantalla(Camera cam, Bounds limites, out Rect rect)
        {
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            bool algunoDelante = false;

            foreach (Vector3 esq in Esquinas(limites))
            {
                Vector3 vp = cam.WorldToViewportPoint(esq);
                if (vp.z <= cam.nearClipPlane) continue;
                algunoDelante = true;
                if (vp.x < minX) minX = vp.x;
                if (vp.y < minY) minY = vp.y;
                if (vp.x > maxX) maxX = vp.x;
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

        static Rect ExpandirRect(Rect r, float margen) =>
            Rect.MinMaxRect(r.xMin - margen, r.yMin - margen, r.xMax + margen, r.yMax + margen);

        static void AbrirBaseYAlmacenes()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + ConstruirMundo2.NombreEscenaMundo2 + ".unity", OpenSceneMode.Additive);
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
    }
}
