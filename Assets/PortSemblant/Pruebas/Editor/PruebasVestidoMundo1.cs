using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Comprueba la conexión de prefabs en Muelle y Mercado, la visibilidad limpia de los signos,
    /// los materiales compartidos con instanciado e intención de _Pigmento, el cierre del rincón
    /// izquierdo del fondo y la distancia mínima de 2 m de CamaraCompuesta.
    /// </summary>
    public sealed class PruebasVestidoMundo1
    {
        static readonly (string nombrePuesto, string prefabEsperado)[] PuestosEsperados =
        {
            ("Puesto: Seca el pescado", "Puesto_Secadero"),
            ("Puesto: Lo trae vivo", "Puesto_Estanque"),
            ("Puesto: Lo fríe", "Puesto_Fogon"),
            ("Puesto: Solo vende hielo", "Puesto_Hielo"),
        };

        [Test]
        public void CadaPuestoUsaSuPrefabYConservaColisionesSimples()
        {
            AbrirEscenasCompletas();

            Scene mercado = SceneManager.GetSceneByName("Mercado");
            Assert.That(mercado.isLoaded, Is.True);

            var puestos = new List<Transform>();
            foreach (GameObject raiz in mercado.GetRootGameObjects())
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Puesto: ", StringComparison.Ordinal))
                        puestos.Add(t);

            Assert.That(puestos.Count, Is.EqualTo(4), "Deben existir exactamente cuatro puestos con el prefijo 'Puesto: '.");

            foreach (var (nombrePuesto, prefabEsperado) in PuestosEsperados)
            {
                Transform puesto = puestos.FirstOrDefault(p => p.name == nombrePuesto);
                Assert.That(puesto, Is.Not.Null, $"Falta el puesto '{nombrePuesto}' en Mercado.");

                string rutaEsperada = FabricaDeModelos.CarpetaPrefabs + prefabEsperado + ".prefab";
                bool usaPrefab = puesto.GetComponentsInChildren<Transform>(true)
                    .Any(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) == rutaEsperada);

                Assert.That(usaPrefab, Is.True, $"'{nombrePuesto}' debe instanciar el prefab '{rutaEsperada}'.");
                Assert.That(puesto.GetComponentsInChildren<BoxCollider>(true).Length, Is.GreaterThanOrEqualTo(3),
                    $"'{nombrePuesto}' debe conservar sus cajas simples de colisión.");
                Assert.That(puesto.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                    $"'{nombrePuesto}' no debe usar MeshCollider.");
            }
        }

        [Test]
        public void MuelleYMercadoConectanTodosLosPrefabsSinCasasDeCajaNiMeshColliders()
        {
            AbrirEscenasCompletas();

            var rutasInstanciadas = new HashSet<string>(StringComparer.Ordinal);
            var casasDeCaja = new List<string>();

            foreach (string nombreEscena in new[] { "Muelle", "Mercado" })
            {
                Scene escena = SceneManager.GetSceneByName(nombreEscena);
                Assert.That(escena.isLoaded, Is.True);
                foreach (GameObject raiz in escena.GetRootGameObjects())
                {
                    foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                    {
                        string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                        if (!string.IsNullOrEmpty(ruta))
                            rutasInstanciadas.Add(ruta);

                        if (nombreEscena == "Muelle" && t.name == "Casa")
                            casasDeCaja.Add(t.name);
                    }

                    Assert.That(raiz.GetComponentsInChildren<MeshCollider>(true), Is.Empty,
                        $"Hay un MeshCollider en {nombreEscena}/{raiz.name}.");
                }
            }

            Assert.That(casasDeCaja, Is.Empty, "Las colinas deben reemplazar por completo los edificios de caja ('Casa') en Muelle.");

            foreach (ConstruirModelos.Ficha ficha in ConstruirModelos.Catalogo)
            {
                Assert.That(rutasInstanciadas.Contains(ficha.RutaPrefab), Is.True,
                    $"El prefab '{ficha.RutaPrefab}' no está conectado en Muelle ni en Mercado.");
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void NingunModeloTapaUnSignoNiSusFormasPropuestas(float aspecto)
        {
            AbrirEscenasCompletas();
            Physics.SyncTransforms();

            var signos = new List<SignoEncuadrable>();
            SignoEncuadrable.Recoger(signos);
            Assert.That(signos.Count, Is.EqualTo(6));

            Renderer[] todosRenderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            foreach (SignoEncuadrable signo in signos)
            {
                signo.CalcularCuadro(aspecto, out Vector3 camPos, out _, out _, OclusionCamara.MascaraPorDefecto);
                Assert.That(signo.ElementosSinObstaculoExterno(camPos, OclusionCamara.MascaraPorDefecto), Is.True,
                    $"Un colisionador externo tapa los elementos de {signo.name} (aspecto {aspecto:0.00}).");

                SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                Assert.That(enEscena, Is.Not.Null);

                // Comprueba el punto del letrero del signo y el volumen reservado para las formas propuestas.
                PuntoDeElemento puntoSigno = enEscena.Puntos.FirstOrDefault(p => p && p.Tipo == TipoElementoSigno.Signo);
                Assert.That(puntoSigno, Is.Not.Null, $"{signo.name} no tiene PuntoDeElemento de tipo Signo.");

                Transform objetivoLetrero = puntoSigno.transform;
                Transform objetivoFormas = enEscena.SoporteFormas;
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

                    // 1. Ningún colisionador del mundo (ni siquiera de otro modelo) cruza la visual al letrero o formas.
                    RaycastHit[] impactos = Physics.RaycastAll(rayo, dist - 0.08f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
                    foreach (RaycastHit hit in impactos)
                    {
                        if (!hit.collider) continue;
                        if (hit.collider.transform == raizPropia || hit.collider.transform.IsChildOf(raizPropia)) continue;
                        Assert.Fail($"El colisionador '{hit.collider.name}' tapa {etiqueta} de '{signo.name}' (aspecto {aspecto:0.00}, d={hit.distance:F2} m).");
                    }

                    // 2. Tampoco ningún volumen renderizado visible en grisalla (aunque no lleve collider, como redes o cubiertas).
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

        [Test]
        public void MaterialesCompartidosUsanInstanciadoYPigmentoIntencional()
        {
            AbrirEscenasCompletas();

            string[] estructura = { "Modelo_Hierro", "Modelo_Piedra", "Modelo_Piedra_Clara", "Modelo_Madera_Estructura" };
            foreach (string nombre in estructura)
            {
                Material m = FabricaDeModelos.MaterialModelo(nombre);
                Assert.That(m, Is.Not.Null, $"Falta el material compartido {nombre}.");
                Assert.That(m.enableInstancing, Is.True, $"{nombre} debe tener instanciado GPU activo.");
                Assert.That(Mathf.RoundToInt(m.GetFloat("_Pigmento")), Is.EqualTo(3),
                    $"La estructura ({nombre}) debe llevar el tono de fondo (_Pigmento = 3).");
            }

            Material pescado = FabricaDeModelos.MaterialModelo("Modelo_Pescado");
            Assert.That(pescado, Is.Not.Null);
            Assert.That(pescado.enableInstancing, Is.True);
            Assert.That(Mathf.RoundToInt(pescado.GetFloat("_Pigmento")), Is.EqualTo(2),
                "La mercancía (Modelo_Pescado) debe llevar el acento puro (_Pigmento = 2).");

            Material rehechoPez = AssetDatabase.LoadAssetAtPath<Material>(MaterialesBase.CarpetaMateriales + "Rehecho_Pez.mat");
            Material rehechoAcento = AssetDatabase.LoadAssetAtPath<Material>(MaterialesBase.CarpetaMateriales + "Rehecho_Acento.mat");
            Assert.That(rehechoPez, Is.Not.Null);
            Assert.That(rehechoAcento, Is.Not.Null);
            Assert.That(Mathf.RoundToInt(rehechoPez.GetFloat("_Pigmento")), Is.EqualTo(2));
            Assert.That(Mathf.RoundToInt(rehechoAcento.GetFloat("_Pigmento")), Is.EqualTo(2));

            // Las cubiertas del mercado deben usar Modelo_Madera_Estructura (tono de fondo) para sus lamas.
            Material maderaEst = FabricaDeModelos.MaterialModelo("Modelo_Madera_Estructura");
            Scene mercado = SceneManager.GetSceneByName("Mercado");
            int cubiertas = 0;
            foreach (GameObject raiz in mercado.GetRootGameObjects())
            {
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) != FabricaDeModelos.CarpetaPrefabs + "Mercado_Cubierta.prefab")
                        continue;
                    cubiertas++;
                    Renderer r = t.GetComponent<Renderer>();
                    Assert.That(r, Is.Not.Null);
                    Assert.That(r.sharedMaterials.Contains(maderaEst), Is.True,
                        "Mercado_Cubierta debe usar Modelo_Madera_Estructura (_Pigmento = 3) como estructura.");
                }
            }
            Assert.That(cubiertas, Is.GreaterThanOrEqualTo(12));
        }

        [Test]
        public void PasoIzquierdoDelFondoEstaCerradoYCamaraNuncaBajaDeDosMetros()
        {
            AbrirEscenasCompletas();
            Physics.SyncTransforms();

            // 1. El punto problemático (x ≈ -7, z ≈ 43,6) queda cerrado por colisión (cajas o límite).
            Vector3 puntoCerrado = new(-7.0f, 0.9f, 43.6f);
            bool bloqueado = Physics.CheckSphere(puntoCerrado, 0.35f, ~0, QueryTriggerInteraction.Ignore);
            Assert.That(bloqueado, Is.True, "El paso izquierdo del fondo (-7, 43,6) debe estar cerrado.");

            // 2. Comprueba en escena aislada que CamaraCompuesta jamás se acerca a menos de 2 m aunque haya un muro a 0,55 m.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var goEncA = new GameObject("EncuadreBloqueado");
            var goEncB = new GameObject("EncuadreVecino");
            var goObj = new GameObject("FiguraPrueba");
            var goCam = new GameObject("CamaraPrueba");
            var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                goObj.transform.position = Vector3.zero;
                Vector3 foco = Vector3.up * 1.15f;

                var encA = goEncA.AddComponent<Encuadre>();
                encA.Preparar(Vector3.zero, new Vector3(12f, 8f, 12f), Vector3.zero,
                    new Vector3(0f, 2.6f, -8f), new Vector3(0f, 1.5f, 4f), 45f, new Vector2(12f, 6f), 0);

                // Muro pegado a 0,55 m detrás de la figura, bloqueando el eje de encA.
                muro.transform.position = new Vector3(0f, 2.0f, -0.75f);
                muro.transform.localScale = new Vector3(6f, 4f, 0.4f);

                goCam.AddComponent<Camera>();
                var camComp = goCam.AddComponent<CamaraCompuesta>();
                camComp.Preparar(goObj.transform, null, ModoCamara.ConMargen);

                // Caso A: sin encuadre vecino, busca posición lateral despejada a >= 2 m.
                goEncB.SetActive(false);
                Physics.SyncTransforms();
                camComp.Actualizar(0f, inmediato: true);

                float distLateral = Vector3.Distance(goCam.transform.position, foco);
                Assert.That(distLateral, Is.GreaterThanOrEqualTo(CamaraCompuesta.DistanciaMinimaSegura - 0.01f),
                    $"La cámara se acercó demasiado ({distLateral:F2} m < 2 m) sin encuadre vecino.");
                Assert.That(OclusionCamara.TieneLineaLibre(goCam.transform.position, foco, goObj.transform, OclusionCamara.MascaraPorDefecto),
                    Is.True, "La posición lateral de respaldo debe conservar visión directa hacia la figura.");

                // Caso B: con encuadre vecino despejado, adopta el encuadre vecino sin bajar de 2 m.
                goEncB.SetActive(true);
                var encB = goEncB.AddComponent<Encuadre>();
                encB.Preparar(new Vector3(0f, 0f, 12f), new Vector3(12f, 8f, 12f), new Vector3(0f, 0f, 12f),
                    new Vector3(4.5f, 2.8f, 6.0f), new Vector3(0f, 1.5f, 0f), 45f, new Vector2(12f, 6f), 1);
                Physics.SyncTransforms();
                camComp.Actualizar(0f, inmediato: true);

                float distVecino = Vector3.Distance(goCam.transform.position, foco);
                Assert.That(distVecino, Is.GreaterThanOrEqualTo(CamaraCompuesta.DistanciaMinimaSegura - 0.01f),
                    $"La cámara bajó de 2 m con encuadre vecino ({distVecino:F2} m).");
                Assert.That(Vector3.Distance(goCam.transform.position, encB.PosicionMundo), Is.LessThan(0.5f),
                    "Debe adoptar la vista despejada del encuadre vecino cuando el actual no cabe.");
                Assert.That(OclusionCamara.TieneLineaLibre(goCam.transform.position, foco, goObj.transform, OclusionCamara.MascaraPorDefecto),
                    Is.True);
            }
            finally
            {
                Object.DestroyImmediate(muro);
                Object.DestroyImmediate(goCam);
                Object.DestroyImmediate(goObj);
                Object.DestroyImmediate(goEncA);
                Object.DestroyImmediate(goEncB);
            }
        }

        static void AbrirEscenasCompletas()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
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
