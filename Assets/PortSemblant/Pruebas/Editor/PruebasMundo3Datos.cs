using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de edición del Mundo 3 (El Pasaje · Desmontar · Mediodía · Acrílico):
    /// datos, luz en DatosDeMundo, gramática de los cuatro signos, 21 prefabs propios sin MeshCollider,
    /// cartel de llegada con círculo cerrado de cara a la cámara, encuadres sin obstáculos ni solape
    /// de la figura en 16:9 y 16:10 y ausencia de sangrado entre signos.
    /// </summary>
    public sealed class PruebasMundo3Datos
    {
        [Test]
        public void DatosDelMundo3ReunenUmbralDesarrolloClaveConDosUsosYRelectura()
        {
            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ConstruirMundo3.CarpetaDatos + "Mundo3_Pasaje.asset");
            Assert.That(mundo, Is.Not.Null, "Falta el activo DatosDeMundo del Mundo 3.");
            Assert.That(mundo.idMundo, Is.EqualTo(ConstruirMundo3.IdMundo));
            Assert.That(mundo.nombreEscena, Is.EqualTo(ConstruirMundo3.NombreEscenaMundo3));
            Assert.That(mundo.orden, Is.EqualTo(3));
            Assert.That(mundo.tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));
            Assert.That(mundo.signos.Length, Is.EqualTo(4));
            Assert.That(mundo.signosClaveRequeridos, Is.EquivalentTo(new[] { "postal-vendedora" }));
            Assert.That(mundo.idSignoPigmento, Is.EqualTo("postal-vendedora"));
            Assert.That(mundo.nombreSiguienteMundo, Is.EqualTo(ConstruirMundo3.NombreSiguiente));

            // Luz cenital de mediodía declarada en DatosDeMundo.luz (calibrada para acrílico plano y saturado).
            Assert.That(mundo.luz, Is.Not.Null);
            Assert.That(mundo.luz.activa, Is.True, "El Mundo 3 debe declarar su luz de mediodía en DatosDeMundo.luz.");
            Assert.That(mundo.luz.rotacion.x, Is.InRange(55f, 88f), "La luz de El Pasaje debe caer cenital de mediodía.");
            Assert.That(mundo.luz.intensidad, Is.GreaterThan(1.5f));
            Assert.That(mundo.luz.bandas.y, Is.LessThan(0.35f), "Las bandas de mediodía deben admitir acrílico vivo en ambos flancos.");

            DatosDeSigno umbral = mundo.BuscarSigno("umbral-escaparate");
            Assert.That(umbral, Is.Not.Null);
            Assert.That(umbral.esUmbral, Is.True);
            Assert.That(umbral.verbo, Is.EqualTo(VerboDelSigno.Desmontar));
            Assert.That(umbral.tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));

            DatosDeSigno taza = mundo.BuscarSigno("taza-exotique");
            Assert.That(taza, Is.Not.Null);
            Assert.That(taza.esDesarrollo, Is.True);
            Assert.That(taza.PideVerbo(VerboDelSigno.Desmontar), Is.True);
            Assert.That(taza.PideVerbo(VerboDelSigno.Rastrear), Is.True);
            Assert.That(taza.requiereCosa, Is.True);
            Assert.That(taza.idCosaDelRastro, Is.EqualTo("saco-cafe-almacenes"));
            ElementoDato elemSaco = taza.elementos.FirstOrDefault(e => e.id == "saco-cafe-almacenes");
            Assert.That(elemSaco, Is.Not.Null);
            Assert.That(elemSaco.idMundoOrigen, Is.EqualTo("mundo-2"));
            Assert.That(elemSaco.idSignoOrigen, Is.EqualTo("clave-saco-cafe"));

            DatosDeSigno postal = mundo.BuscarSigno("postal-vendedora");
            Assert.That(postal, Is.Not.Null);
            Assert.That(postal.esSignoClave, Is.True);
            Assert.That(postal.verbo, Is.EqualTo(VerboDelSigno.Desmontar));
            Assert.That(postal.usos.Length, Is.EqualTo(2), "La postal clave debe ofrecer dos usos y dos paletas.");
            Assert.That(postal.formas.Length, Is.InRange(2, 3));
            Assert.That(postal.partesOmitidas.Length, Is.EqualTo(3));

            DatosDeSigno relectura = mundo.BuscarSigno("relectura-toldo");
            Assert.That(relectura, Is.Not.Null);
            Assert.That(relectura.permiteRelectura, Is.True);
            Assert.That(relectura.vecinosDistinguibles, Is.EquivalentTo(new[] { "toldo-adorno-pasaje" }));

            // Comprueba la gramática real construida desde los ScriptableObjects del Mundo 3.
            GramaticaDelSigno g = mundo.ConstruirGramatica(out Dictionary<string, ElementoDelCuadro> idx);

            // 1. Clave: con 1 parte falla por Falta.Parte; con 2 partes y la vendedora resiste con paleta «vendedora».
            var sPostal = (Signo)idx["postal-vendedora"];
            var pFoto = (Parte)idx["parte-fotografo"];
            var pTelon = (Parte)idx["parte-telon"];
            var pCarga = (Parte)idx["parte-carga"];
            var uVend = (Persona)idx["la-vendedora"];
            var uTaller = (Persona)idx["taller-telon"];

            Assert.That(g.Encuadrar(sPostal), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sPostal, pFoto), Is.True);
            Assert.That(g.Trazar(sPostal, uVend), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("marco-ampliado", null, uVend), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rFaltaParte), Is.True);
            Assert.That(rFaltaParte.Resiste, Is.False);
            Assert.That(rFaltaParte.Faltantes, Is.EqualTo(Falta.Parte));

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sPostal, pCarga), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("marco-ampliado", null, uVend), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rVend), Is.True);
            Assert.That(rVend.Resiste, Is.True);
            Assert.That(rVend.Paleta, Is.EqualTo("vendedora"));

            // Relectura del signo clave con el segundo uso: taller del telón (paleta «taller»).
            Assert.That(g.Releer(sPostal), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sPostal, pFoto), Is.True);
            Assert.That(g.Trazar(sPostal, pTelon), Is.True);
            Assert.That(g.Trazar(sPostal, uTaller), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("telon", null, uTaller), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rTaller), Is.True);
            Assert.That(rTaller.Resiste, Is.True);
            Assert.That(rTaller.Paleta, Is.EqualTo("taller"));

            // 2. Desarrollo (taza-exotique): combina Desmontar y Rastrear; exige huellas en orden y 2 partes.
            var sTaza = (Signo)idx["taza-exotique"];
            var hGrano = (Huella)idx["huella-grano"];
            var hMolino = (Huella)idx["huella-molino"];
            var cSaco = (Cosa)idx["saco-cafe-almacenes"];
            var pLavado = (Parte)idx["parte-lavado"];
            var pRotulista = (Parte)idx["parte-rotulista"];
            var uLava = (Persona)idx["quien-lava-tazas"];

            Assert.That(g.Encuadrar(sTaza), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sTaza, pLavado), Is.True);
            Assert.That(g.Trazar(sTaza, pRotulista), Is.True);
            Assert.That(g.Trazar(sTaza, uLava), Is.True);
            Assert.That(g.Proponer("saco", null, uLava), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rSinHuella), Is.True);
            Assert.That(rSinHuella.Resiste, Is.False);
            Assert.That(rSinHuella.Faltantes.HasFlag(Falta.Huella), Is.True);

            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sTaza, hGrano), Is.True);
            Assert.That(g.Trazar(hGrano, hMolino), Is.True);
            Assert.That(g.RastroCompleto, Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("saco", cSaco, uLava), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rTaza), Is.True);
            Assert.That(rTaza.Resiste, Is.True);
            Assert.That(rTaza.Paleta, Is.EqualTo("taza-cafe"));

            // 3. Umbral y relectura también resisten con sus paletas.
            var sUmbral = (Signo)idx["umbral-escaparate"];
            Assert.That(g.Encuadrar(sUmbral), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(sUmbral, idx["parte-reflejo-trastienda"]), Is.True);
            Assert.That(g.Trazar(sUmbral, idx["parte-reflejo-bastidor"]), Is.True);
            Assert.That(g.Trazar(sUmbral, idx["quien-limpia-cristal"]), Is.True);
            Assert.That(g.Proponer("marco-ampliado", null, (Persona)idx["quien-limpia-cristal"]), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rUmbral), Is.True);
            Assert.That(rUmbral.Resiste, Is.True);
            Assert.That(rUmbral.Paleta, Is.EqualTo("escaparate"));

            var sRelectura = (Signo)idx["relectura-toldo"];
            Assert.That(g.Encuadrar(sRelectura), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Distinguir((Signo)idx["toldo-adorno-pasaje"], out _), Is.True);
            Assert.That(g.Trazar(sRelectura, idx["parte-costura-lona"]), Is.True);
            Assert.That(g.Trazar(sRelectura, idx["parte-brazo-hierro"]), Is.True);
            Assert.That(g.Trazar(sRelectura, idx["quien-cose-toldo"]), Is.True);
            Assert.That(g.Proponer("franjas", null, (Persona)idx["quien-cose-toldo"]), Is.True);
            Assert.That(g.Soltar(out ResultadoDeSoltar rRelectura), Is.True);
            Assert.That(rRelectura.Resiste, Is.True);
            Assert.That(rRelectura.Paleta, Is.EqualTo("relectura-toldo"));
        }

        [Test]
        public void PrefabsDelMundo3CumplenEscalaPresupuestoNormalesMaterialesYColisionesSimples()
        {
            Assert.That(ConstruirMundo3.CatalogoModelos3.Length, Is.EqualTo(21));

            foreach (ConstruirMundo3.FichaModelo3 ficha in ConstruirMundo3.CatalogoModelos3)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
                Assert.That(prefab, Is.Not.Null, $"Falta el prefab {ficha.RutaPrefab}.");

                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                    Assert.That(Vector3.Distance(t.localScale, Vector3.one), Is.LessThan(0.001f),
                        $"{ficha.Nombre}/{t.name} no tiene escala 1.");

                MeshFilter[] filtros = prefab.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(filtros.Length, Is.GreaterThan(0), $"{ficha.Nombre} no contiene mallas.");

                int totalTris = 0;
                foreach (MeshFilter mf in filtros)
                {
                    Mesh malla = mf.sharedMesh;
                    Assert.That(malla, Is.Not.Null, $"{ficha.Nombre}/{mf.name} tiene malla nula.");
                    Assert.That(malla.vertexCount, Is.GreaterThan(0));
                    Assert.That(malla.normals.Length, Is.EqualTo(malla.vertexCount), $"{ficha.Nombre} tiene mallas sin normales.");
                    Assert.That(malla.normals.All(n => n.sqrMagnitude > 0.5f), Is.True, $"{ficha.Nombre} tiene normales degeneradas.");
                    Assert.That(malla.bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{ficha.Nombre}/{mf.name} se hunde bajo el suelo.");
                    totalTris += malla.triangles.Length / 3;
                }

                Assert.That(totalTris, Is.GreaterThan(0).And.LessThanOrEqualTo(ficha.MaxTriangulos),
                    $"{ficha.Nombre} tiene {totalTris} triángulos (presupuesto: {ficha.MaxTriangulos}).");

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers.Length, Is.GreaterThan(0));
                foreach (Renderer r in renderers)
                {
                    Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                    foreach (Material mat in r.sharedMaterials)
                    {
                        Assert.That(mat, Is.Not.Null, $"{ficha.Nombre} tiene ranura de material vacía.");
                        Assert.That(mat.shader.name, Is.EqualTo(ConstruirModelos.ShaderGrisalla),
                            $"{ficha.Nombre} usa {mat.shader.name} en lugar de {ConstruirModelos.ShaderGrisalla}.");
                        Assert.That(mat.enableInstancing, Is.True, $"{mat.name} debe tener instanciado GPU activo.");
                    }
                }

                Assert.That(prefab.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"{ficha.Nombre} no debe usar MeshCollider.");
            }
        }

        [Test]
        public void EscenaPasajeTieneLuzEnDatosCartelPostalMiradaRespuestaClaraPrefabsSoportesYSalida()
        {
            AbrirBaseYPasaje();

            Scene pasaje = SceneManager.GetSceneByName(ConstruirMundo3.NombreEscenaMundo3);
            Assert.That(pasaje.isLoaded, Is.True);

            // Sin luz direccional ni componente Grisalla propios en Pasaje: la luz cenital viene de DatosDeMundo.luz.
            foreach (GameObject raiz in pasaje.GetRootGameObjects())
            {
                foreach (Light l in raiz.GetComponentsInChildren<Light>(true))
                    Assert.That(l.type, Is.Not.EqualTo(LightType.Directional),
                        $"Pasaje no debe contener luz direccional propia ({l.name}); la hora se fija en DatosDeMundo.luz.");
                Assert.That(raiz.GetComponentsInChildren<Grisalla>(true), Is.Empty,
                    $"Pasaje no debe incluir componente Grisalla propio ({raiz.name}).");
            }

            // Cartel de círculo cerrado en pose de postal, gesto «la que posa» y respuesta clara sin texto.
            GameObject cartel = GameObject.Find("Cartel: Figura de círculo cerrado (postal)");
            Assert.That(cartel, Is.Not.Null, "Falta el cartel de círculo cerrado en pose de postal.");
            Assert.That(cartel.transform.Find("CartelImpresoPostal/BordePostal/Lamina_cartel_carte"), Is.Not.Null);

            GameObject mirada = GameObject.Find("Mirada: La que posa");
            Assert.That(mirada, Is.Not.Null, "Falta el grupo de habitantes que nombran «la que posa».");
            Assert.That(mirada.GetComponentsInChildren<HabitanteEnEscena>(true).Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(mirada.transform.Find("DibujoLaQuePosa"), Is.Not.Null);

            Assert.That(GameObject.Find("Respuesta clara: Encargo unico y pilas repetidas"), Is.Not.Null,
                "Falta el expositor de la respuesta clara junto al signo clave.");

            // Ningún letrero ni placa flota: todos cuelgan o apoyan en un soporte visible.
            foreach (string soporte in new[]
            {
                "SoporteColganteEscaparate",
                "SoporteColganteExotique",
                "CordelMarbeteSaco",
                "CaballetePostal",
                "SoporteColganteToldo",
                "EscuadraAdornoToldo",
            })
            {
                Assert.That(GameObject.Find(soporte), Is.Not.Null, $"Falta el soporte visible '{soporte}'.");
            }

            // Salida hacia Ciudad Alta.
            SalidaDeMundo salida = Object.FindObjectsByType<SalidaDeMundo>(FindObjectsSortMode.None)
                .FirstOrDefault(s => s.IdMundo == ConstruirMundo3.IdMundo);
            Assert.That(salida, Is.Not.Null, "Falta SalidaDeMundo del Mundo 3.");
            Assert.That(salida.EstaAbierta, Is.False);
            Assert.That(salida.IdMundoDestino, Is.EqualTo(ConstruirMundo3.NombreSiguiente));

            // Cuatro signos en escena en Acrílico: el impreso grande cede al acrílico y queda un recorte menor subordinado.
            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(4));
            foreach (SignoEnEscena s in signos)
            {
                Assert.That(s.Datos, Is.Not.Null);
                Assert.That(s.Datos.tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));
                Assert.That(s.ImagenOriginalDesmontarVisible, Is.True, $"{s.name} debe conservar visible el recorte original.");

                var so = new SerializedObject(s);
                Transform origRaiz = so.FindProperty("imagenOriginalDesmontar").objectReferenceValue as Transform;
                Assert.That(origRaiz, Is.Not.Null, $"{s.name} debe enlazar imagenOriginalDesmontar.");
                Renderer[] todosOrig = origRaiz.GetComponentsInChildren<Renderer>(true);

                foreach (VarianteVisualDeUso v in s.Variantes)
                {
                    Assert.That(v.zona, Is.Not.Null);
                    Assert.That(v.zona.Tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));
                    Assert.That(v.zona.Impresos, Is.Not.Null.And.Not.Empty,
                        $"{s.name} debe disolver el impreso grande para que mande lo pintado.");
                    var ceden = new HashSet<Renderer>(v.zona.Impresos);
                    int permanentes = todosOrig.Count(r => r && !ceden.Contains(r));
                    Assert.That(permanentes, Is.GreaterThan(0),
                        $"{s.name} debe conservar el recorte subordinado fuera de zona.Impresos.");
                }
            }

            // Todos los 21 prefabs propios están instanciados en Pasaje y no existe ningún MeshCollider.
            var prefabsInstanciados = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject raiz in pasaje.GetRootGameObjects())
            {
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    if (!string.IsNullOrEmpty(ruta))
                        prefabsInstanciados.Add(ruta);
                }
                Assert.That(raiz.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"Hay un MeshCollider en Pasaje/{raiz.name}.");
            }
            foreach (ConstruirMundo3.FichaModelo3 ficha in ConstruirMundo3.CatalogoModelos3)
            {
                Assert.That(prefabsInstanciados.Contains(ficha.RutaPrefab), Is.True,
                    $"El prefab '{ficha.RutaPrefab}' no está conectado en Pasaje.unity.");
            }

            // Encuadres compuestos válidos a lo largo de la galería.
            var encuadres = new List<Encuadre>();
            Encuadre.Recoger(encuadres);
            Assert.That(encuadres.Count, Is.GreaterThanOrEqualTo(6));
            foreach (Encuadre e in encuadres)
            {
                Assert.That(e.Volumen, Is.Not.Null);
                Assert.That(e.Volumen.isTrigger, Is.True);
                Assert.That(Vector3.Distance(e.PosicionMundo, e.MiradaMundo), Is.GreaterThan(0.5f));
                Assert.That(e.CampoDeVision, Is.InRange(20f, 75f));
            }
        }

        [Test]
        public void CartelDeLlegadaDibujaCirculoCerradoDeCaraALaCamara()
        {
            AbrirBaseYPasaje();

            GameObject cartel = GameObject.Find("Cartel: Figura de círculo cerrado (postal)");
            Assert.That(cartel, Is.Not.Null, "Falta el cartel de llegada.");
            Transform placa = cartel.transform.Find("CartelImpresoPostal");
            Assert.That(placa, Is.Not.Null, "Falta CartelImpresoPostal.");

            Transform borde = placa.Find("BordePostal");
            Transform lamina = placa.Find("BordePostal/Lamina_cartel_carte");
            Assert.That(borde, Is.Not.Null);
            Assert.That(lamina, Is.Not.Null, "El cartel debe llevar la lámina con el círculo cerrado.");

            // El cartel y el dibujo de «la que posa» miran de cara a las cámaras de llegada y pórtico.
            var encuadres = new List<Encuadre>();
            Encuadre.Recoger(encuadres);
            Encuadre encLlegada = encuadres.FirstOrDefault(e => e.name.Contains("Vista de llegada"));
            Encuadre encPortico = encuadres.FirstOrDefault(e => e.name.Contains("Pórtico del cartel"));
            Assert.That(encLlegada, Is.Not.Null);
            Assert.That(encPortico, Is.Not.Null);

            foreach (Encuadre enc in new[] { encLlegada, encPortico })
            {
                Vector3 haciaCam = (enc.PosicionMundo - placa.position).normalized;
                Assert.That(Vector3.Dot(placa.forward, haciaCam), Is.GreaterThan(0.5f),
                    $"El cartel de llegada debe presentar su cara dibujada hacia '{enc.name}' (no de espaldas).");
            }

            // La lámina queda del lado de la cámara y su cara visible mira hacia fuera de la placa.
            float zBorde = Vector3.Dot(borde.position - placa.position, placa.forward);
            Assert.That(Vector3.Dot(lamina.position - placa.position, placa.forward), Is.GreaterThan(zBorde + 0.02f));
            Assert.That(Vector3.Dot(-lamina.forward, placa.forward), Is.GreaterThan(0.99f),
                "La cara impresa de la lámina debe mirar hacia las cámaras.");
            Material material = lamina.GetComponent<Renderer>().sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("PortSemblant/Impreso"));
            Assert.That(material.GetTexture("_MainTex"), Is.Not.Null);

            GameObject mirada = GameObject.Find("Mirada: La que posa");
            Assert.That(mirada, Is.Not.Null);
            Transform dibujo = mirada.transform.Find("DibujoLaQuePosa");
            Assert.That(dibujo, Is.Not.Null);
            Vector3 haciaPortico = (encPortico.PosicionMundo - dibujo.position).normalized;
            Assert.That(Vector3.Dot(dibujo.forward, haciaPortico), Is.GreaterThan(0.5f),
                "El caballete de «la que posa» debe mirar hacia la cámara de llegada.");
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void TodosLosElementosDeCadaSignoDelMundo3CabenSinObstaculos(float aspecto)
        {
            AbrirBaseYPasaje();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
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

                    foreach (Transform elem in signo.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elem);
                        foreach (Vector3 esq in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esq);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane), $"{signo.name}/{elem.name} detrás de la cámara.");
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f), $"{signo.name}/{elem.name} cortado en X ({vp.x:0.000}).");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f), $"{signo.name}/{elem.name} cortado en Y ({vp.y:0.000}).");
                        }
                    }

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);
                    PuntoDeElemento puntoSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                    Assert.That(puntoSigno, Is.Not.Null);

                    Transform objetivoLetrero = puntoSigno.transform;
                    Transform objetivoFormas = enEscena.SoporteFormas;
                    Assert.That(objetivoFormas.GetComponent<VolumenDeEncuadre>(), Is.Not.Null);
                    Assert.That(signo.Elementos.Contains(objetivoFormas), Is.True);

                    var objetivos = new (string etiqueta, Vector3 punto, Transform raizPropia)[]
                    {
                        ("letrero", SignoEncuadrable.LimitesDeElemento(objetivoLetrero).center, objetivoLetrero),
                        ("formas propuestas", SignoEncuadrable.LimitesDeElemento(objetivoFormas).center, objetivoFormas),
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
        public void LaFiguraNoTapaNingunElementoLegibleEnLosCuadrosDelMundo3(float aspecto)
        {
            AbrirBaseYPasaje();

            Camera cam = Camera.main;
            FiguraEterea figura = Object.FindAnyObjectByType<FiguraEterea>();
            Assert.That(figura, Is.Not.Null, "Falta la figura en Base.");
            Vector3 posOriginalFigura = figura.transform.position;

            var signos = new List<SignoEncuadrable>();
            SignoEncuadrable.Recoger(signos);
            Assert.That(signos.Count, Is.EqualTo(4));

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    Vector3 posFig = signo.CentroActivacionMundo;
                    posFig.y = 0.05f;
                    figura.transform.position = posFig;
                    Physics.SyncTransforms();

                    signo.CalcularCuadro(aspecto, out Vector3 camPos, out Quaternion rot, out float fov,
                        OclusionCamara.MascaraPorDefecto, figura.transform);
                    cam.transform.SetPositionAndRotation(camPos, rot);
                    cam.fieldOfView = fov;

                    // Silueta conservadora de la figura (cápsula y trazo de cabeza) proyectada a pantalla.
                    Bounds limFigura = new(posFig + new Vector3(0f, 1.0f, 0f), new Vector3(0.76f, 2.02f, 0.76f));
                    foreach (Renderer r in figura.GetComponentsInChildren<Renderer>(false))
                        // El cordón va en coordenadas de mundo: al colocar la figura de golpe queda tendido hasta su
                        // sitio anterior y no forma parte de la silueta.
                        if (r && r.enabled && r is not LineRenderer) limFigura.Encapsulate(r.bounds);

                    if (!ProyectarRectViewport(cam, limFigura, out Rect rectFig, out float zMinFig, out _))
                        continue;

                    // Expande ligeramente la silueta en pantalla como margen de seguridad legible.
                    rectFig = Rect.MinMaxRect(rectFig.xMin - 0.01f, rectFig.yMin - 0.01f, rectFig.xMax + 0.01f, rectFig.yMax + 0.01f);

                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    Assert.That(enEscena, Is.Not.Null);

                    // 1. Todos los puntos de vínculo quedan fuera de la silueta de la figura.
                    foreach (PuntoDeElemento p in enEscena.Puntos)
                    {
                        if (!p) continue;
                        Vector3 vp = cam.WorldToViewportPoint(p.PosicionAnclaMundo);
                        if (vp.z > zMinFig)
                        {
                            Assert.That(rectFig.Contains(new Vector2(vp.x, vp.y)), Is.False,
                                $"La silueta de la figura tapa el punto '{p.IdElemento}' en '{signo.name}' (aspecto {aspecto:0.00}). Punto {vp}, silueta {rectFig}, límites {limFigura}, cámara {camPos}, campo {fov:0.0}, giro {rot.eulerAngles}.");
                        }
                    }

                    // 2. El signo principal, las formas propuestas y cada habitante del cuadro quedan fuera de la silueta.
                    var comprobados = new List<(string etiqueta, Bounds limites)>();
                    PuntoDeElemento pSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                    if (pSigno) comprobados.Add(("signo", SignoEncuadrable.LimitesDeElemento(pSigno.transform)));
                    comprobados.Add(("formas propuestas", SignoEncuadrable.LimitesDeElemento(enEscena.SoporteFormas)));
                    foreach (HabitanteEnEscena hab in signo.GetComponentsInChildren<HabitanteEnEscena>(false))
                        comprobados.Add(($"habitante '{hab.name}'", SignoEncuadrable.LimitesDeElemento(hab.transform)));

                    foreach (var (etiqueta, limObj) in comprobados)
                    {
                        if (!ProyectarRectViewport(cam, limObj, out Rect rectObj, out _, out float zMaxObj))
                            continue;
                        if (zMinFig < zMaxObj)
                        {
                            Assert.That(rectFig.Overlaps(rectObj), Is.False,
                                $"La silueta de la figura solapa {etiqueta} en '{signo.name}' (aspecto {aspecto:0.00}). Figura {rectFig} {limFigura}, objeto {rectObj} {limObj}.");
                        }
                    }
                }
            }
            finally
            {
                figura.transform.position = posOriginalFigura;
                Physics.SyncTransforms();
                cam.ResetAspect();
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void PersonasDelSignoClaveQuedanLibresEnCabezaTorsoYManosEnAmbosUsos(float aspecto)
        {
            AbrirBaseYPasaje();

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "Falta Camera.main en Base.");
            FiguraEterea figura = Object.FindAnyObjectByType<FiguraEterea>();
            Vector3 posOriginalFigura = figura ? figura.transform.position : Vector3.zero;

            SignoEnEscena postal = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                .FirstOrDefault(s => s && s.Datos && s.Datos.idSigno == "postal-vendedora");
            Assert.That(postal, Is.Not.Null, "Falta el signo clave 'postal-vendedora' en Pasaje.");

            HabitanteEnEscena[] habitantes = postal.GetComponentsInChildren<HabitanteEnEscena>(true);
            string[] idsClave = { "la-vendedora", "taller-telon", "quien-fotografia" };
            var porId = new Dictionary<string, HabitanteEnEscena>(StringComparer.Ordinal);
            foreach (string id in idsClave)
            {
                HabitanteEnEscena hab = habitantes.FirstOrDefault(h => h && h.IdPersona == id);
                Assert.That(hab, Is.Not.Null, $"Falta el habitante '{id}' en el signo clave.");
                porId[id] = hab;
            }

            var cacheMallas = new Dictionary<Mesh, (Vector3[] verts, int[] tris)>();

            try
            {
                cam.aspect = aspecto;
                if (figura)
                {
                    Vector3 posFig = postal.Encuadrable.CentroActivacionMundo;
                    posFig.y = 0.05f;
                    figura.transform.position = posFig;
                }
                Physics.SyncTransforms();

                postal.Encuadrable.CalcularCuadro(
                    aspecto, out Vector3 camPos, out Quaternion camRot, out float fov,
                    OclusionCamara.MascaraPorDefecto, figura ? figura.transform : null);
                cam.transform.SetPositionAndRotation(camPos, camRot);
                cam.fieldOfView = fov;

                // Todos los puntos enlazables del signo clave siguen dentro del encuadre y alcanzables.
                foreach (PuntoDeElemento punto in postal.Puntos)
                {
                    Assert.That(punto, Is.Not.Null);
                    Vector3 vpPunto = cam.WorldToViewportPoint(punto.PosicionAnclaMundo);
                    Assert.That(vpPunto.z, Is.GreaterThan(cam.nearClipPlane),
                        $"El punto '{punto.IdElemento}' quedó detrás de la cámara (aspecto {aspecto:0.00}).");
                    Assert.That(vpPunto.x, Is.InRange(0.03f, 0.97f),
                        $"El punto '{punto.IdElemento}' quedó fuera en X ({vpPunto.x:0.000}, aspecto {aspecto:0.00}).");
                    Assert.That(vpPunto.y, Is.InRange(0.03f, 0.97f),
                        $"El punto '{punto.IdElemento}' quedó fuera en Y ({vpPunto.y:0.000}, aspecto {aspecto:0.00}).");
                }

                var escenarios = new (string etiqueta, string idUsoActivo, bool rehecho)[]
                {
                    ("antes", null, false),
                    ("uso-vendedora", "la-vendedora", true),
                    ("uso-taller", "taller-telon", true),
                };

                foreach (var (etiqueta, idUsoActivo, rehecho) in escenarios)
                {
                    postal.ActualizarPartesDesmontadas(_ => rehecho);
                    foreach (VarianteVisualDeUso v in postal.Variantes)
                    {
                        bool elegida = rehecho && v != null && v.idPersona == idUsoActivo;
                        if (v?.visualRehecho) v.visualRehecho.SetActive(elegida);
                        if (v?.zona != null && v.zona.Impresos != null)
                        {
                            for (int i = 0; i < v.zona.Impresos.Length; i++)
                                if (v.zona.Impresos[i]) v.zona.Impresos[i].enabled = !rehecho;
                        }
                    }

                    porId["la-vendedora"].AplicarEstado(rehecho && idUsoActivo == "la-vendedora", inmediato: true);
                    porId["taller-telon"].AplicarEstado(rehecho && idUsoActivo == "taller-telon", inmediato: true);
                    porId["quien-fotografia"].AplicarEstado(rehecho, inmediato: true);
                    Physics.SyncTransforms();

                    Renderer[] renderersEscena = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

                    foreach (string id in idsClave)
                    {
                        HabitanteEnEscena hab = porId[id];
                        ComportamientoMundo3 comp = hab.GetComponentInChildren<ComportamientoMundo3>(true);
                        Assert.That(comp, Is.Not.Null, $"Falta ComportamientoMundo3 en '{id}'.");
                        EsqueletoPersonaje esq = comp.Esqueleto;

                        Transform cabeza = esq.Cabeza;
                        Transform pecho = esq.Pecho;
                        Transform columna = esq.ObtenerTransform("Columna");
                        Transform manoD = esq.ManoD;
                        Transform manoI = esq.ManoI;
                        Assert.That(cabeza, Is.Not.Null, $"Falta hueso Cabeza en '{id}'.");
                        Assert.That(pecho, Is.Not.Null, $"Falta hueso Pecho en '{id}'.");
                        Assert.That(columna, Is.Not.Null, $"Falta hueso Columna en '{id}'.");
                        Assert.That(manoD, Is.Not.Null, $"Falta hueso Mano.D en '{id}'.");
                        Assert.That(manoI, Is.Not.Null, $"Falta hueso Mano.I en '{id}'.");

                        var puntosCuerpo = new (string parte, Vector3 pos)[]
                        {
                            ("cabeza", cabeza.position),
                            ("torso (pecho)", pecho.position),
                            ("torso (columna)", columna.position),
                            ("mano derecha", manoD.position),
                            ("mano izquierda", manoI.position),
                        };

                        foreach (var (parte, destino) in puntosCuerpo)
                        {
                            Vector3 vp = cam.WorldToViewportPoint(destino);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                                $"'{id}' ({parte}) quedó detrás de la cámara en {etiqueta} (aspecto {aspecto:0.00}).");
                            Assert.That(vp.x, Is.InRange(0.02f, 0.98f),
                                $"'{id}' ({parte}) quedó cortado en X ({vp.x:0.000}) en {etiqueta} (aspecto {aspecto:0.00}).");
                            Assert.That(vp.y, Is.InRange(0.02f, 0.98f),
                                $"'{id}' ({parte}) quedó cortado en Y ({vp.y:0.000}) en {etiqueta} (aspecto {aspecto:0.00}).");

                            Vector3 vec = destino - camPos;
                            float dist = vec.magnitude;
                            Assert.That(dist, Is.GreaterThan(0.5f));
                            Ray rayo = new(camPos, vec / dist);

                            foreach (Renderer r in renderersEscena)
                            {
                                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                                if (r is LineRenderer || r is ParticleSystemRenderer) continue;
                                if (r.transform == hab.transform || r.transform.IsChildOf(hab.transform)) continue;
                                if (EsParteDeFigura(r.transform)) continue;

                                if (!r.bounds.IntersectRay(rayo, out float tLimites) || tLimites >= dist - 0.06f)
                                    continue;

                                if (RayoGolpeaRendererAntesDe(rayo, dist - 0.06f, r, cacheMallas, out float tImpacto))
                                {
                                    Assert.Fail(
                                        $"'{r.name}' tapa {parte} de '{id}' en {etiqueta} (aspecto {aspecto:0.00}, t={tImpacto:F2}/{dist:F2} m).");
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                postal.ActualizarPartesDesmontadas(_ => false);
                foreach (VarianteVisualDeUso v in postal.Variantes)
                {
                    if (v?.visualRehecho) v.visualRehecho.SetActive(false);
                    if (v?.zona != null && v.zona.Impresos != null)
                    {
                        for (int i = 0; i < v.zona.Impresos.Length; i++)
                            if (v.zona.Impresos[i]) v.zona.Impresos[i].enabled = true;
                    }
                }
                foreach (string id in idsClave)
                    porId[id].AplicarEstado(false, inmediato: true);
                if (figura) figura.transform.position = posOriginalFigura;
                Physics.SyncTransforms();
                cam.ResetAspect();
            }
        }

        static bool RayoGolpeaRendererAntesDe(
            Ray rayoMundo,
            float distMaxima,
            Renderer r,
            Dictionary<Mesh, (Vector3[] verts, int[] tris)> cacheMallas,
            out float mejorT)
        {
            mejorT = float.PositiveInfinity;

            if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh && mf.sharedMesh.isReadable)
            {
                Mesh malla = mf.sharedMesh;
                if (!cacheMallas.TryGetValue(malla, out var datosMalla))
                {
                    datosMalla = (malla.vertices, malla.triangles);
                    cacheMallas[malla] = datosMalla;
                }

                Matrix4x4 inv = r.transform.worldToLocalMatrix;
                Vector3 ro = inv.MultiplyPoint3x4(rayoMundo.origin);
                Vector3 rd = inv.MultiplyVector(rayoMundo.direction);
                Vector3[] verts = datosMalla.verts;
                int[] tris = datosMalla.tris;

                bool impacto = false;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    if (InterseccionRayoTriangulo(ro, rd, verts[tris[i]], verts[tris[i + 1]], verts[tris[i + 2]], out float t)
                        && t > 0.05f && t < distMaxima && t < mejorT)
                    {
                        mejorT = t;
                        impacto = true;
                    }
                }
                return impacto;
            }

            if (r.bounds.IntersectRay(rayoMundo, out float tCaja) && tCaja > 0.05f && tCaja < distMaxima)
            {
                mejorT = tCaja;
                return true;
            }
            return false;
        }

        static bool InterseccionRayoTriangulo(Vector3 ro, Vector3 rd, Vector3 v0, Vector3 v1, Vector3 v2, out float t)
        {
            t = 0f;
            Vector3 e1 = v1 - v0;
            Vector3 e2 = v2 - v0;
            Vector3 p = Vector3.Cross(rd, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-7f) return false;
            float invDet = 1f / det;
            Vector3 s = ro - v0;
            float u = Vector3.Dot(s, p) * invDet;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(rd, q) * invDet;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * invDet;
            return t > 0f;
        }

        [Test]
        public void NingunSignoDelMundo3TineElementosDeOtroSigno()
        {
            AbrirBaseYPasaje();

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
                            if (!r || !r.sharedMaterial || r.sharedMaterial.shader.name != ConstruirModelos.ShaderGrisalla)
                                continue;
                            float distancia = Mathf.Sqrt(r.bounds.SqrDistance(origen));
                            Assert.That(distancia, Is.GreaterThan(alcance + margenDeformacion),
                                $"La zona {origenSigno.name}/{variante.zona.name} (alcance {alcance:F2} m) alcanza {otroSigno.name}/{r.name} a {distancia:F2} m.");
                        }
                    }
                }
            }
        }

        static void AbrirBaseYPasaje()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + ConstruirMundo3.NombreEscenaMundo3 + ".unity", OpenSceneMode.Additive);
        }

        static bool ProyectarRectViewport(Camera cam, Bounds b, out Rect rect, out float zMin, out float zMax)
        {
            float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity;
            float xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
            zMin = float.PositiveInfinity;
            zMax = float.NegativeInfinity;
            bool delante = false;

            foreach (Vector3 esq in Esquinas(b))
            {
                Vector3 vp = cam.WorldToViewportPoint(esq);
                if (vp.z <= cam.nearClipPlane) continue;
                delante = true;
                if (vp.x < xMin) xMin = vp.x;
                if (vp.x > xMax) xMax = vp.x;
                if (vp.y < yMin) yMin = vp.y;
                if (vp.y > yMax) yMax = vp.y;
                if (vp.z < zMin) zMin = vp.z;
                if (vp.z > zMax) zMax = vp.z;
            }

            if (!delante || xMax < 0f || xMin > 1f || yMax < 0f || yMin > 1f)
            {
                rect = default;
                return false;
            }
            rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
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
