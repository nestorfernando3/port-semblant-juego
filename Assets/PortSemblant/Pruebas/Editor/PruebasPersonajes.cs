using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de editor de personajes: presupuesto, materiales, poses, figura, escena Elenco,
    /// sustitución completa en Mercado, puntos de vínculo alcanzables y respaldo con aviso en Regreso.
    /// </summary>
    public sealed class PruebasPersonajes
    {
        static readonly RolPersonaje[] Vendedores =
        {
            RolPersonaje.SecaPescado,
            RolPersonaje.TraeVivo,
            RolPersonaje.FriePescado,
            RolPersonaje.VendeHielo,
        };

        static readonly RolPersonaje[] Todos =
        {
            RolPersonaje.SecaPescado,
            RolPersonaje.TraeVivo,
            RolPersonaje.FriePescado,
            RolPersonaje.VendeHielo,
            RolPersonaje.TranseunteParaguas,
            RolPersonaje.TranseunteMochila,
        };

        static readonly string[] IdsPersonasSignosMundo1 =
        {
            "quien-recoge-cestas",
            "quien-seca",
            "quien-pesca",
            "quien-lo-trae-vivo",
            "quien-frie",
            "quien-vende-hielo",
            "quien-tiende-toldo",
        };

        sealed class ComportamientoFicticio : MonoBehaviour, IComportamientoHabitante
        {
            public bool EsqueletoActivo = true;
            public bool TieneEsqueleto => EsqueletoActivo;
            public float Libertad { get; private set; }
            public bool UltimoPropio { get; private set; }
            public bool UltimoInmediato { get; private set; }
            public int Llamadas { get; private set; }

            public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false)
            {
                Llamadas++;
                UltimoPropio = propio;
                UltimoInmediato = inmediato;
                if (inmediato) Libertad = propio ? 1f : 0f;
            }
        }

        [TestCaseSource(nameof(Todos))]
        public void CadaPersonajeCumplePresupuestoYGrisalla(RolPersonaje rol)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirPersonajes.RutaPrefab(rol));
            Assert.That(prefab, Is.Not.Null, $"Falta el prefab de {rol}");

            int triangulos = 0;
            foreach (SkinnedMeshRenderer smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Assert.That(smr.sharedMesh, Is.Not.Null);
                triangulos += smr.sharedMesh.triangles.Length / 3;
                foreach (Material m in smr.sharedMaterials)
                {
                    Assert.That(m, Is.Not.Null);
                    Assert.That(m.shader.name, Is.EqualTo("PortSemblant/Grisalla"));
                    // Sin color de piel fijo: el cuerpo se tiñe con la paleta de la zona.
                    Assert.That(m.GetColor("_ColorPropio").a, Is.LessThan(0.01f), $"El material {m.name} ignora la paleta.");
                }
            }

            Assert.That(triangulos, Is.GreaterThan(200), $"{rol} tiene muy pocos triángulos.");
            Assert.That(triangulos, Is.LessThanOrEqualTo(ConstruirPersonajes.LimiteTriangulos), $"{rol} supera 5000 triángulos.");
        }

        [Test]
        public void LosCuatroCompartenPoseCooptadaYDifierenEnLaPropia()
        {
            PoseArticulada[] cooptadas = new PoseArticulada[Vendedores.Length];
            PoseArticulada[] propias = new PoseArticulada[Vendedores.Length];

            for (int i = 0; i < Vendedores.Length; i++)
            {
                cooptadas[i] = PoseCooptada.Evaluar(2.5f);
                propias[i] = GestosPropios.Evaluar(Vendedores[i], 2.5f, 1f + i * 3.1f);
            }

            // Los cuatro copian la misma pose cooptada.
            for (int i = 1; i < Vendedores.Length; i++)
                Assert.That(PoseArticulada.Diferencia(cooptadas[0], cooptadas[i]), Is.LessThan(0.001f));

            // Cada pareja difiere con claridad en su gesto propio.
            for (int i = 0; i < Vendedores.Length; i++)
            {
                for (int j = i + 1; j < Vendedores.Length; j++)
                {
                    float diff = PoseArticulada.Diferencia(propias[i], propias[j]);
                    Assert.That(diff, Is.GreaterThan(40f), $"{Vendedores[i]} y {Vendedores[j]} se parecen demasiado en pose propia.");
                }
            }
        }

        [TestCaseSource(nameof(Todos))]
        public void ElGestoPropioNoSeRepiteExacto(RolPersonaje rol)
        {
            PoseArticulada referencia = GestosPropios.Evaluar(rol, 1.5f, 3.7f, 0.5f);
            float minimaDiferencia = float.MaxValue;
            for (float dt = 1.0f; dt <= 30.0f; dt += 0.5f)
            {
                PoseArticulada otra = GestosPropios.Evaluar(rol, 1.5f + dt, 3.7f, 0.5f);
                float d = PoseArticulada.Diferencia(referencia, otra);
                if (d < minimaDiferencia) minimaDiferencia = d;
            }
            Assert.That(minimaDiferencia, Is.GreaterThan(2.5f), $"{rol} repite casi exactamente su gesto.");
        }

        [Test]
        public void LaFiguraConservaUnBrazoCirculoAbiertoYManchasConCualquierDefinicion()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirFigura.RutaPrefab);
            Assert.That(prefab, Is.Not.Null);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var figura = inst.GetComponent<FiguraEterea>();
                Assert.That(figura, Is.Not.Null);
                Assert.That(figura.CantidadBrazos, Is.EqualTo(1));
                Assert.That(figura.Hombro, Is.Not.Null);
                Assert.That(figura.Codo, Is.Not.Null);
                Assert.That(figura.Muneca, Is.Not.Null);

                // Solo existe un brazo en toda la jerarquía.
                int hombros = inst.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Hombro"));
                Assert.That(hombros, Is.EqualTo(1));

                // Presupuesto total de la figura también bajo 5000 triángulos (incluye el brazo continuo con piel).
                int tris = inst.GetComponentsInChildren<MeshFilter>(true)
                    .Where(mf => mf.sharedMesh)
                    .Sum(mf => mf.sharedMesh.triangles.Length / 3)
                    + inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(smr => smr.sharedMesh)
                    .Sum(smr => smr.sharedMesh.triangles.Length / 3);
                Assert.That(tris, Is.LessThanOrEqualTo(ConstruirPersonajes.LimiteTriangulos));

                var bloque = new MaterialPropertyBlock();
                foreach (float d in new[] { 0f, 0.25f, 0.5f, 0.85f, 1f })
                {
                    figura.Definicion = d;
                    Assert.That(figura.AperturaActual, Is.GreaterThan(0.05f), $"El círculo se cerró con Definicion={d}");
                    Assert.That(figura.CirculoCabezaAbierto, Is.True);
                    figura.TrazoCabeza.GetPropertyBlock(bloque);
                    Assert.That(bloque.GetFloat("_Apertura"), Is.GreaterThan(0.05f));
                }

                // Acumulación de manchas de color por mundo (conservada de HEAD).
                figura.LimpiarMancha();
                Assert.That(figura.TieneMancha, Is.False);
                figura.FijarManchaDeMundo("mundo-1", 1, new Color(0.87f, 0.25f, 0.17f));
                figura.FijarManchaDeMundo("mundo-2", 2, new Color(0.12f, 0.31f, 0.70f));
                Assert.That(figura.TieneMancha, Is.True);
                Assert.That(figura.CantidadManchas, Is.EqualTo(2));
                Assert.That(figura.TryObtenerManchaDeMundo("mundo-1", out Color c1), Is.True);
                Assert.That(c1.r, Is.EqualTo(0.87f).Within(0.01f));
                Assert.That(figura.ObtenerManchasOrdenadas().Length, Is.EqualTo(2));
                figura.LimpiarMancha();
                Assert.That(figura.TieneMancha, Is.False);

                // Las cuatro posturas producen ángulos distintos en el único brazo.
                figura.FijarPostura(PosturaFigura.Quieta, true);
                Quaternion qQuieta = figura.Hombro.localRotation;
                figura.FijarPostura(PosturaFigura.Caminar, true);
                Quaternion qCaminar = figura.Hombro.localRotation;
                figura.FijarPostura(PosturaFigura.Senalar, true);
                Quaternion qSenalar = figura.Hombro.localRotation;
                figura.FijarPostura(PosturaFigura.Soltar, true);
                Quaternion qSoltar = figura.Hombro.localRotation;

                Assert.That(Quaternion.Angle(qQuieta, qSenalar), Is.GreaterThan(15f));
                Assert.That(Quaternion.Angle(qSenalar, qSoltar), Is.GreaterThan(15f));
                Assert.That(Quaternion.Angle(qQuieta, qCaminar), Is.GreaterThan(10f));
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void LaEscenaElencoExisteYQuedaFueraDeLaCompilacion()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ConstruirPersonajes.RutaElenco), Is.Not.Null);
            bool enCompilacion = EditorBuildSettings.scenes.Any(e => e.path == ConstruirPersonajes.RutaElenco);
            Assert.That(enCompilacion, Is.False, "Elenco.unity no debe entrar en EditorBuildSettings.");
        }

        [Test]
        public void CadaIdPersonaDelMundo1TienePersonajeYSinCapsulasProvisionales()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            try
            {
                HabitanteEnEscena[] habitantes = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
                Assert.That(habitantes.Length, Is.GreaterThanOrEqualTo(IdsPersonasSignosMundo1.Length));

                foreach (string id in IdsPersonasSignosMundo1)
                {
                    HabitanteEnEscena hab = habitantes.FirstOrDefault(h => h.IdPersona == id);
                    Assert.That(hab, Is.Not.Null, $"Falta HabitanteEnEscena para '{id}' en Mercado.");
                }

                foreach (HabitanteEnEscena hab in habitantes)
                {
                    Assert.That(hab.TieneEsqueleto, Is.True, $"'{hab.IdPersona}' sigue sin personaje articulado.");
                    SkinnedMeshRenderer smr = hab.GetComponentInChildren<SkinnedMeshRenderer>(false);
                    Assert.That(smr, Is.Not.Null, $"'{hab.IdPersona}' no tiene SkinnedMeshRenderer visible.");
                    Assert.That(smr.bones.Length, Is.GreaterThanOrEqualTo(19), $"'{hab.IdPersona}' tiene pocos huesos.");

                    // No queda ninguna cápsula ni esfera provisional visible bajo el habitante.
                    foreach (MeshFilter mf in hab.GetComponentsInChildren<MeshFilter>(false))
                    {
                        if (!mf || !mf.sharedMesh) continue;
                        string malla = mf.sharedMesh.name;
                        Assert.That(malla, Is.Not.EqualTo("Capsule").And.Not.EqualTo("Sphere"),
                            $"Queda un volumen provisional '{mf.name}' ({malla}) visible en '{hab.IdPersona}'.");
                    }
                }

                // Existen las dos personas de paso en el mercado.
                RecorridoTranseunte[] transeuntes = Object.FindObjectsByType<RecorridoTranseunte>(FindObjectsSortMode.None);
                Assert.That(transeuntes.Length, Is.GreaterThanOrEqualTo(2), "Faltan las dos personas de paso en Mercado.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void TodosLosPrefabsTienenApoyoMascaraEnCabeza()
        {
            foreach (RolPersonaje rol in Todos)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirPersonajes.RutaPrefab(rol));
                Assert.That(prefab, Is.Not.Null, $"Falta el prefab de {rol}");

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                try
                {
                    Transform cabeza = inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cabeza");
                    Assert.That(cabeza, Is.Not.Null, $"{rol} no tiene hueso Cabeza.");

                    Transform apoyo = cabeza.Find("ApoyoMascara");
                    Assert.That(apoyo, Is.Not.Null, $"{rol} no tiene ApoyoMascara como hijo directo de Cabeza.");
                    Assert.That(apoyo.GetComponents<Component>().Length, Is.EqualTo(1), $"{rol}: ApoyoMascara debe ser un Transform vacío.");

                    // En la frente, un poco por delante del rostro y mirando hacia +Z del personaje.
                    Assert.That(apoyo.position.z, Is.GreaterThan(cabeza.position.z + 0.08f), $"{rol}: ApoyoMascara no queda delante del rostro.");
                    Assert.That(apoyo.position.y, Is.GreaterThan(cabeza.position.y), $"{rol}: ApoyoMascara no queda a la altura de la frente.");
                    Assert.That(Mathf.Abs(apoyo.position.x), Is.LessThan(0.06f), $"{rol}: ApoyoMascara está descentrado.");
                    Assert.That(Vector3.Dot(apoyo.forward, inst.transform.forward), Is.GreaterThan(0.99f), $"{rol}: el eje +Z de ApoyoMascara no mira al frente.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void PuntosDeVinculoDePersonasEnMundo1SiguenAlcanzablesYEncuadrados()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            try
            {
                cam.aspect = 16f / 9f;
                SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
                Assert.That(signos.Length, Is.EqualTo(6));

                int personasComprobadas = 0;
                foreach (SignoEnEscena signo in signos)
                {
                    signo.Encuadrable.CalcularCuadro(16f / 9f, out Vector3 camPos, out Quaternion camRot, out float fov, OclusionCamara.MascaraPorDefecto);
                    cam.transform.SetPositionAndRotation(camPos, camRot);
                    cam.fieldOfView = fov;

                    foreach (PuntoDeElemento p in signo.Puntos)
                    {
                        if (!p || p.Tipo != TipoElementoSigno.Persona) continue;
                        personasComprobadas++;
                        Vector3 ancla = p.PosicionAnclaMundo;
                        Assert.That(ancla.y, Is.InRange(0.8f, 2.3f), $"Altura de ancla inesperada en {p.IdElemento}.");
                        Vector3 vp = cam.WorldToViewportPoint(ancla);
                        Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane), $"{p.IdElemento} quedó detrás de la cámara.");
                        Assert.That(vp.x, Is.InRange(0.02f, 0.98f), $"{p.IdElemento} quedó fuera horizontalmente del cuadro.");
                        Assert.That(vp.y, Is.InRange(0.02f, 0.98f), $"{p.IdElemento} quedó fuera verticalmente del cuadro.");
                    }
                }
                Assert.That(personasComprobadas, Is.EqualTo(IdsPersonasSignosMundo1.Length));
            }
            finally
            {
                cam.ResetAspect();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        // Claridad perceptual CIELAB (D65) del color resultante de *_Cuerpo en luz plena:
        // - L* <= 84 separa cara y manos del blanco papel (L* = 94,6) y de los tonos casi blancos de cualquier paleta
        //   (por ejemplo PaletaFiesta[2] = 96,4 en HabitanteVecino, PaletaVendedora[2] = 94,4 en TallerTelon o
        //   PaletaCafeCarga[1] = 85,1 en QuienCultiva), sin penalizar los amarillos cadmio saturados ni el mercado.
        // - L* >= 28 evita pieles casi negras con alto contraste frente a los trazos claros.
        const float ClaridadMinimaCuerpoLab = 28f;
        const float ClaridadMaximaCuerpoLab = 84f;
        const float MargenDeformacionZona = 1.85f;

        [Test]
        public void CadaCuerpoTieneClaridadPerceptualLegibleEnTodasSusPaletasAlcanzables()
        {
            // Variedad de valores y pigmentos en los seis habitantes del mercado.
            var valoresMercado = new float[Todos.Length];
            var pigmentosMercado = new int[Todos.Length];
            for (int i = 0; i < Todos.Length; i++)
            {
                RolPersonaje rol = Todos[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirPersonajes.RutaPrefab(rol));
                Assert.That(prefab, Is.Not.Null, $"Falta el prefab de {rol}");

                ObtenerMaterialesCuerpoYPrenda(prefab, out Material cuerpo, out Material prenda);
                Assert.That(cuerpo, Is.Not.Null, $"{rol} no tiene material *_Cuerpo.");
                Assert.That(prenda, Is.Not.Null, $"{rol} no tiene material *_Prenda.");

                int pigCuerpo = Mathf.RoundToInt(cuerpo.GetFloat("_Pigmento"));
                int pigPrenda = Mathf.RoundToInt(prenda.GetFloat("_Pigmento"));
                float valCuerpo = cuerpo.GetFloat("_Valor");

                Assert.That(pigCuerpo, Is.InRange(0, 3), $"{cuerpo.name} tiene pigmento fuera de rango.");
                Assert.That(pigCuerpo, Is.Not.EqualTo(pigPrenda), $"{cuerpo.name} repite el mismo pigmento que su prenda.");
                Assert.That(valCuerpo, Is.InRange(0.28f, 0.68f), $"{cuerpo.name} debe usar un valor medio legible en grisalla.");
                Assert.That(cuerpo.GetColor("_ColorPropio").a, Is.LessThan(0.01f));

                valoresMercado[i] = valCuerpo;
                pigmentosMercado[i] = pigCuerpo;
            }

            Assert.That(valoresMercado.Max() - valoresMercado.Min(), Is.GreaterThanOrEqualTo(0.18f),
                "Los valores de *_Cuerpo apenas varían entre personajes del mercado.");
            Assert.That(valoresMercado.Distinct().Count(), Is.GreaterThanOrEqualTo(4),
                "Falta variedad de valores entre los seis *_Cuerpo del mercado.");
            Assert.That(pigmentosMercado.Distinct().Count(), Is.GreaterThanOrEqualTo(3),
                "Deben usarse al menos tres pigmentos distintos en el elenco del mercado.");

            // Comprobación perceptual L* (CIELAB) de cada habitante en los cinco mundos y el regreso
            // para toda paleta que pueda alcanzarlo según alcance y solape de zonas.
            string[] escenas = { "Mercado", "Almacenes", "Pasaje", "CiudadAlta", "BarrioViejo", "Regreso" };
            int paresAlcanzables = 0;

            try
            {
                foreach (string nombreEscena in escenas)
                {
                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
                    var zonas = RecogerZonasConPaletas(escena, nombreEscena == "Regreso");

                    var sujetos = new List<(string etiqueta, GameObject raiz, List<Vector3> puntos)>();
                    foreach (HabitanteEnEscena hab in BuscarEnEscena<HabitanteEnEscena>(escena))
                    {
                        var pts = new List<Vector3>(4);
                        var so = new SerializedObject(hab);
                        Vector3 pPose = so.FindProperty("posicionPose").vector3Value;
                        Vector3 pPropia = so.FindProperty("posicionPropia").vector3Value;
                        Vector3 wPose = hab.transform.parent ? hab.transform.parent.TransformPoint(pPose) : pPose;
                        Vector3 wPropia = hab.transform.parent ? hab.transform.parent.TransformPoint(pPropia) : pPropia;
                        pts.Add(wPose + Vector3.up * 0.90f);
                        pts.Add(wPose + Vector3.up * 1.55f);
                        pts.Add(wPropia + Vector3.up * 0.90f);
                        pts.Add(wPropia + Vector3.up * 1.55f);
                        sujetos.Add((hab.IdPersona, hab.gameObject, pts));
                    }

                    foreach (RecorridoTranseunte tr in BuscarEnEscena<RecorridoTranseunte>(escena))
                    {
                        var pts = new List<Vector3>();
                        var so = new SerializedObject(tr);
                        SerializedProperty propPuntos = so.FindProperty("puntos");
                        int n = propPuntos != null ? propPuntos.arraySize : 0;
                        var ruta = new Vector3[n];
                        for (int i = 0; i < n; i++)
                            ruta[i] = propPuntos.GetArrayElementAtIndex(i).vector3Value;
                        for (int i = 0; i < n; i++)
                        {
                            Vector3 a = ruta[i];
                            Vector3 b = ruta[(i + 1) % n];
                            for (int k = 0; k <= 10; k++)
                                pts.Add(Vector3.Lerp(a, b, k / 10f) + Vector3.up * 1.20f);
                        }
                        if (pts.Count == 0) pts.Add(tr.transform.position + Vector3.up * 1.20f);
                        sujetos.Add((tr.name, tr.gameObject, pts));
                    }

                    foreach (var (etiqueta, raiz, puntos) in sujetos)
                    {
                        ObtenerMaterialesCuerpoYPrenda(raiz, out Material cuerpo, out Material prenda);
                        Assert.That(cuerpo, Is.Not.Null, $"{nombreEscena}/{etiqueta} no tiene material *_Cuerpo.");
                        Assert.That(prenda, Is.Not.Null, $"{nombreEscena}/{etiqueta} no tiene material *_Prenda.");
                        Assert.That(cuerpo.shader.name, Is.EqualTo("PortSemblant/Grisalla"));
                        Assert.That(cuerpo.GetColor("_ColorPropio").a, Is.LessThan(0.01f),
                            $"{nombreEscena}/{etiqueta}: {cuerpo.name} ignora la paleta.");

                        int pigCuerpo = Mathf.RoundToInt(cuerpo.GetFloat("_Pigmento"));
                        int pigPrenda = Mathf.RoundToInt(prenda.GetFloat("_Pigmento"));
                        float valCuerpo = cuerpo.GetFloat("_Valor");

                        Assert.That(pigCuerpo, Is.InRange(0, 3), $"{nombreEscena}/{etiqueta}: pigmento fuera de rango.");
                        Assert.That(pigCuerpo, Is.Not.EqualTo(pigPrenda),
                            $"{nombreEscena}/{etiqueta}: {cuerpo.name} repite el pigmento de {prenda.name}.");
                        Assert.That(valCuerpo, Is.InRange(0.28f, 0.68f),
                            $"{nombreEscena}/{etiqueta}: valor {valCuerpo:0.00} fuera de rango medio en grisalla.");

                        int zonasAlcanzadas = 0;
                        foreach (var zona in zonas)
                        {
                            float dMin = float.PositiveInfinity;
                            for (int p = 0; p < puntos.Count; p++)
                            {
                                float d = Vector3.Distance(puntos[p], zona.posicion);
                                if (d < dMin) dMin = d;
                            }
                            if (dMin > zona.alcance + MargenDeformacionZona) continue;

                            zonasAlcanzadas++;
                            paresAlcanzables++;
                            EvaluarClaridadCuerpoLab(zona.paleta, pigCuerpo, valCuerpo, zona.tecnica, out float lMin, out float lMax);

                            Assert.That(lMax, Is.LessThanOrEqualTo(ClaridadMaximaCuerpoLab),
                                $"{nombreEscena}/{etiqueta} ({cuerpo.name}, pig {pigCuerpo}, val {valCuerpo:0.00}) en '{zona.nombre}' " +
                                $"queda casi blanco: L*={lMax:0.1} > {ClaridadMaximaCuerpoLab:0.0}.");
                            Assert.That(lMin, Is.GreaterThanOrEqualTo(ClaridadMinimaCuerpoLab),
                                $"{nombreEscena}/{etiqueta} ({cuerpo.name}, pig {pigCuerpo}, val {valCuerpo:0.00}) en '{zona.nombre}' " +
                                $"queda demasiado oscuro: L*={lMin:0.1} < {ClaridadMinimaCuerpoLab:0.0}.");
                        }

                        if (zonasAlcanzadas == 0)
                        {
                            float lGris = EvaluarClaridadGrisallaLab(valCuerpo);
                            Assert.That(lGris, Is.InRange(ClaridadMinimaCuerpoLab, ClaridadMaximaCuerpoLab),
                                $"{nombreEscena}/{etiqueta} en grisalla queda fuera de rango perceptual: L*={lGris:0.1}.");
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Assert.That(paresAlcanzables, Is.GreaterThanOrEqualTo(75),
                "La prueba perceptual debe cubrir los pares habitante-paleta de los cinco mundos y el regreso.");
        }

        [Test]
        public void LaReglaDeClaridadRechazaElCasoAnteriorDeHabitanteVecino()
        {
            Color[] paletaFiesta = PaletasDeRegreso.ObtenerDefinicion(5).PaletaUsoB;
            EvaluarClaridadCuerpoLab(paletaFiesta, idxPig: 2, valor: 0.62f, TecnicaDeColor.Oleo, out _, out float lAntesVecino);
            Assert.That(lAntesVecino, Is.GreaterThan(ClaridadMaximaCuerpoLab),
                $"El caso anterior de HabitanteVecino (pig 2 en PaletaFiesta) debe fallar el umbral (L*={lAntesVecino:0.1}).");

            EvaluarClaridadCuerpoLab(paletaFiesta, idxPig: 0, valor: 0.62f, TecnicaDeColor.Oleo, out float lDespuesMin, out float lDespuesMax);
            Assert.That(lDespuesMin, Is.GreaterThanOrEqualTo(ClaridadMinimaCuerpoLab));
            Assert.That(lDespuesMax, Is.LessThanOrEqualTo(ClaridadMaximaCuerpoLab));

            // Comprueba también los otros casos detectados por datos antes de su corrección.
            Color[] paletaVendedora = PaletasDeRegreso.ObtenerDefinicion(3).PaletaUsoA;
            EvaluarClaridadCuerpoLab(paletaVendedora, idxPig: 2, valor: 0.54f, TecnicaDeColor.Acrilico, out _, out float lAntesTaller);
            Assert.That(lAntesTaller, Is.GreaterThan(ClaridadMaximaCuerpoLab));

            Color[] paletaCafeCarga = PaletasDeRegreso.ObtenerDefinicion(2).PaletaUsoB;
            EvaluarClaridadCuerpoLab(paletaCafeCarga, idxPig: 1, valor: 0.46f, TecnicaDeColor.AcuarelaConTintaCorrida, out _, out float lAntesCultiva);
            Assert.That(lAntesCultiva, Is.GreaterThan(ClaridadMaximaCuerpoLab));
        }

        static void ObtenerMaterialesCuerpoYPrenda(GameObject raiz, out Material cuerpo, out Material prenda)
        {
            cuerpo = null;
            prenda = null;
            foreach (SkinnedMeshRenderer smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr || smr.sharedMaterials == null) continue;
                foreach (Material m in smr.sharedMaterials)
                {
                    if (!m) continue;
                    if (!cuerpo && m.name.EndsWith("_Cuerpo", StringComparison.Ordinal)) cuerpo = m;
                    if (!prenda && m.name.EndsWith("_Prenda", StringComparison.Ordinal)) prenda = m;
                }
            }
        }

        static List<(string nombre, Vector3 posicion, float alcance, TecnicaDeColor tecnica, Color[] paleta)>
            RecogerZonasConPaletas(Scene escena, bool esRegreso)
        {
            var resultado = new List<(string, Vector3, float, TecnicaDeColor, Color[])>();
            if (esRegreso)
            {
                foreach (TramoDeRegreso tramo in BuscarEnEscena<TramoDeRegreso>(escena))
                {
                    if (!tramo || !tramo.Zona) continue;
                    PaletasDeRegreso.DefinicionMundoClave def = PaletasDeRegreso.ObtenerDefinicion(tramo.OrdenMundo);
                    Vector3 pos = tramo.Zona.transform.position;
                    float alc = tramo.Zona.Alcance;
                    resultado.Add(($"Tramo {tramo.OrdenMundo} Uso A", pos, alc, tramo.Tecnica, def.PaletaUsoA));
                    resultado.Add(($"Tramo {tramo.OrdenMundo} Uso B", pos, alc, tramo.Tecnica, def.PaletaUsoB));
                }
                return resultado;
            }

            foreach (ZonaDeColor z in BuscarEnEscena<ZonaDeColor>(escena))
            {
                if (!z || z.Paleta == null || z.Paleta.Length < 4 || z.Alcance <= 0f) continue;
                resultado.Add((z.name, z.transform.position, z.Alcance, z.Tecnica, z.Paleta));
            }
            return resultado;
        }

        static void EvaluarClaridadCuerpoLab(
            Color[] paleta, int idxPig, float valor, TecnicaDeColor tecnica,
            out float lMin, out float lMax)
        {
            Vector3 c0 = EvaluarColorPintadoLineal(paleta, idxPig, valor, tecnica, 0f);
            Vector3 c1 = EvaluarColorPintadoLineal(paleta, idxPig, valor, tecnica, 1f);
            float l0 = LinealAClaridadLab(c0);
            float l1 = LinealAClaridadLab(c1);
            lMin = Mathf.Min(l0, l1);
            lMax = Mathf.Max(l0, l1);
        }

        static float EvaluarClaridadGrisallaLab(float valor)
        {
            Vector3 papelSrgb = new(0.95f, 0.94f, 0.915f);
            Vector3 tintaSrgb = new(0.05f, 0.05f, 0.065f);
            Vector3 grisLineal = VectorSrgbALineal(Vector3.Lerp(tintaSrgb, papelSrgb, Mathf.Clamp01(valor)));
            return LinealAClaridadLab(grisLineal);
        }

        static Vector3 EvaluarColorPintadoLineal(Color[] paleta, int idxPig, float valor, TecnicaDeColor tecnica, float capaOMano2)
        {
            Vector3 papelSrgb = new(0.95f, 0.94f, 0.915f);
            Vector3 tintaSrgb = new(0.05f, 0.05f, 0.065f);
            Vector3 papelLin = VectorSrgbALineal(papelSrgb);
            Vector3 baseGris = VectorSrgbALineal(Vector3.Lerp(tintaSrgb, papelSrgb, Mathf.Clamp01(valor)));
            Vector3 pigLin = ColorSrgbALineal(paleta[idxPig]);
            Vector3 vecLin = ColorSrgbALineal(paleta[(idxPig + 1) % 4]);

            if (tecnica == TecnicaDeColor.Acuarela || tecnica == TecnicaDeColor.AcuarelaConTintaCorrida)
            {
                float pesoCapa = tecnica == TecnicaDeColor.Acuarela ? 0.45f : 0.46f;
                float densidad = Mathf.Max(0.05f, (0.16f + 1.25f * Mathf.Clamp01(1f - valor)) * (0.70f + pesoCapa * capaOMano2));
                float negro = Mathf.Lerp(0.14f, 1f, SuaveHlsl(0.04f, 0.40f, valor));
                return new Vector3(
                    papelLin.x * Mathf.Pow(Mathf.Max(pigLin.x, 0.012f), densidad) * negro,
                    papelLin.y * Mathf.Pow(Mathf.Max(pigLin.y, 0.012f), densidad) * negro,
                    papelLin.z * Mathf.Pow(Mathf.Max(pigLin.z, 0.012f), densidad) * negro);
            }

            if (tecnica == TecnicaDeColor.Acrilico || tecnica == TecnicaDeColor.AcrilicoDenso)
            {
                bool denso = tecnica == TecnicaDeColor.AcrilicoDenso;
                bool esAcento = idxPig == 2;
                Vector3 pigBrillo = new(
                    Mathf.Min(pigLin.x * 1.06f + 0.024f, 1f),
                    Mathf.Min(pigLin.y * 1.06f + 0.024f, 1f),
                    Mathf.Min(pigLin.z * 1.06f + 0.024f, 1f));
                Vector3 pigMate = Vector3.Lerp(pigLin, pigBrillo, denso ? 0.10f : 0.26f);
                float negro = Mathf.Lerp(denso ? 0.22f : 0.18f, 1f, SuaveHlsl(0.04f, 0.36f, valor));
                Vector3 capa1 = Vector3.Lerp(baseGris, pigMate * (negro * 0.94f), denso ? 0.88f : 0.65f);

                Vector3 pigMano2 = esAcento ? pigLin : Vector3.Lerp(pigLin, vecLin, denso ? 0.18f : 0.11f);
                Vector3 pig2Curva = new(
                    pigMano2.x * pigMano2.x * 0.34f + pigMano2.x * 0.84f,
                    pigMano2.y * pigMano2.y * 0.34f + pigMano2.y * 0.84f,
                    pigMano2.z * pigMano2.z * 0.34f + pigMano2.z * 0.84f);
                Vector3 pig2Mate = Vector3.Lerp(pigMano2, pig2Curva, denso ? 0.42f : 0.34f);
                Vector3 colorMano2 = pig2Mate * negro;
                return Vector3.Lerp(capa1, colorMano2, capaOMano2 * (denso ? 0.99f : 0.91f));
            }

            // Óleo (Mundo 5 y Tramo 5 del Regreso).
            float negroOleo = Mathf.Lerp(0.20f, 1f, SuaveHlsl(0.04f, 0.36f, valor));
            Vector3 colorOleo = pigLin * (1.04f * negroOleo);
            return Vector3.Lerp(baseGris, colorOleo, 0.97f);
        }

        static float SuaveHlsl(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float SrgbALineal(float c)
        {
            c = Mathf.Clamp01(c);
            return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        static Vector3 VectorSrgbALineal(Vector3 srgb) =>
            new(SrgbALineal(srgb.x), SrgbALineal(srgb.y), SrgbALineal(srgb.z));

        static Vector3 ColorSrgbALineal(Color srgb) =>
            new(SrgbALineal(srgb.r), SrgbALineal(srgb.g), SrgbALineal(srgb.b));

        static float LinealAClaridadLab(Vector3 rgb)
        {
            float y = 0.2126729f * Mathf.Max(0f, rgb.x)
                    + 0.7151522f * Mathf.Max(0f, rgb.y)
                    + 0.0721750f * Mathf.Max(0f, rgb.z);
            const float eps = 216f / 24389f;
            const float kappa = 24389f / 27f;
            float fy = y > eps ? Mathf.Pow(y, 1f / 3f) : (kappa * y + 16f) / 116f;
            return 116f * fy - 16f;
        }

        [Test]
        public void MontarPersonajesConservaHabitantesYSinCapsulasProvisionales()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Single);
            try
            {
                var montados = ConstruirPersonajes.MontarPersonajes();
                Assert.That(montados.Count, Is.GreaterThanOrEqualTo(7));

                foreach (HabitanteEnEscena hab in Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None))
                {
                    Assert.That(hab.gameObject.activeInHierarchy, Is.True);
                    Assert.That(hab.TieneEsqueleto, Is.True, $"'{hab.IdPersona}' quedó sin esqueleto tras MontarPersonajes.");
                    foreach (MeshFilter mf in hab.GetComponentsInChildren<MeshFilter>(false))
                    {
                        if (!mf || !mf.sharedMesh) continue;
                        Assert.That(mf.sharedMesh.name, Is.Not.EqualTo("Capsule").And.Not.EqualTo("Sphere"));
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void RegresoUsaPrefabsCuandoExistenYAvisaSiFaltaAlguno()
        {
            var m = new MaterialesBase();
            var raizTemp = new GameObject("TempRegresoPersonajes");
            bool avisoPrevio = MontarPersonajes.AvisarSiFaltaPrefab;
            try
            {
                MontarPersonajes.AvisarSiFaltaPrefab = true;

                HabitanteEnEscena seca = MontarPersonajes.CrearHabitante(
                    raizTemp.transform, "Seca", "quien-seca", Vector3.zero, 0f, Vector3.zero, 0f, m);
                Assert.That(seca.TieneEsqueleto, Is.True, "quien-seca debe usar su prefab.");

                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("sin-prefab-inexistente"));
                HabitanteEnEscena faltante = MontarPersonajes.CrearHabitante(
                    raizTemp.transform, "Faltante", "sin-prefab-inexistente", Vector3.right * 2f, 0f, Vector3.right * 2f, 0f, m);
                Assert.That(faltante.TieneEsqueleto, Is.False, "Si el prefab falta debe seguir el provisional.");
                Assert.That(faltante.transform.Find("Cuerpo"), Is.Not.Null);
            }
            finally
            {
                MontarPersonajes.AvisarSiFaltaPrefab = avisoPrevio;
                Object.DestroyImmediate(raizTemp);
            }

            // Comprueba en Regreso.unity que los cinco tramos usan los prefabs de su mundo y la otra figura el prefab nuevo.
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Regreso.unity", OpenSceneMode.Additive);
            try
            {
                ControladorDeRegreso ctrl = Object.FindAnyObjectByType<ControladorDeRegreso>();
                Assert.That(ctrl, Is.Not.Null);
                for (int orden = 1; orden <= 5; orden++)
                {
                    TramoDeRegreso tramo = ctrl.BuscarTramo(orden);
                    Assert.That(tramo, Is.Not.Null, $"Falta el tramo {orden} en Regreso.");
                    HabitanteEnEscena[] habsTramo = tramo.HabitantesUsoA.Concat(tramo.HabitantesUsoB).Distinct().ToArray();
                    Assert.That(habsTramo.Length, Is.GreaterThanOrEqualTo(2), $"Tramo {orden} sin habitantes de ambos usos.");
                    foreach (HabitanteEnEscena h in habsTramo)
                    {
                        Assert.That(h, Is.Not.Null);
                        AsegurarHabitanteConPrefabUnicoSinProvisionales(h, $"Regreso tramo {orden}");
                    }
                }
                Assert.That(ctrl.ActoFinal.OtraFiguraEterea, Is.Not.Null);
                Assert.That(ctrl.ActoFinal.OtraFiguraEterea.CantidadBrazos, Is.EqualTo(1));
                Assert.That(ctrl.ActoFinal.OtraFiguraEterea.CirculoCabezaAbierto, Is.True);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void NingunaCapsulaProvisionalVisibleEnLosCincoMundosYRegreso()
        {
            string[] escenas = { "Mercado", "Almacenes", "Pasaje", "CiudadAlta", "BarrioViejo", "Regreso" };
            try
            {
                foreach (string nombreEscena in escenas)
                {
                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
                    HabitanteEnEscena[] habitantes = BuscarEnEscena<HabitanteEnEscena>(escena);
                    Assert.That(habitantes.Length, Is.GreaterThan(0), $"No hay habitantes en {nombreEscena}.");

                    foreach (HabitanteEnEscena hab in habitantes)
                        AsegurarHabitanteConPrefabUnicoSinProvisionales(hab, nombreEscena);
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        /// <summary>Unity no enlaza un componente cuya clase no se llama como su archivo: queda vacío y la aplicación se cierra.</summary>
        [Test]
        public void NingunPrefabNiEscenaGuardaComponentesVacios()
        {
            string[] rutas = System.IO.Directory.GetFiles("Assets/PortSemblant", "*.*", System.IO.SearchOption.AllDirectories)
                .Where(r => r.EndsWith(".prefab") || r.EndsWith(".unity")).ToArray();
            Assert.That(rutas.Length, Is.GreaterThan(50));
            string[] vacios = rutas.Where(r => System.IO.File.ReadAllText(r).Contains("m_Script: {fileID: 0}")).ToArray();
            Assert.That(vacios, Is.Empty, "Con componentes vacíos: " + string.Join(", ", vacios));
        }

        [Test]
        public void CadaIdPersonaDeLosDatosTienePersonajeYBancoDeSonido()
        {
            string[] guids = AssetDatabase.FindAssets("t:DatosDeMundo", new[] { "Assets/PortSemblant/Datos" });
            List<string> rutasMundos = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(ruta => (ruta, mundo: AssetDatabase.LoadAssetAtPath<DatosDeMundo>(ruta)))
                .Where(par => par.mundo && par.mundo.orden >= 1 && par.mundo.orden <= 5
                    && par.mundo.idMundo == "mundo-" + par.mundo.orden) // El banco de verbos también declara orden 1.
                .OrderBy(par => par.mundo.orden)
                .Select(par => par.ruta)
                .ToList();

            Assert.That(rutasMundos.Count, Is.EqualTo(5), "Deben existir los cinco DatosDeMundo (mundos 1 a 5).");

            int personasVerificadas = 0;
            int bancosVerificados = 0;

            try
            {
                foreach (string rutaMundo in rutasMundos)
                {
                    DatosDeMundo mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);
                    Assert.That((bool)mundo, Is.True, $"No se pudo cargar {rutaMundo}.");
                    string nombreEscena = mundo.nombreEscena;
                    int orden = mundo.orden;

                    Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + nombreEscena + ".unity", OpenSceneMode.Single);
                    mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(rutaMundo);

                    HabitanteEnEscena[] habitantes = BuscarEnEscena<HabitanteEnEscena>(escena);
                    var porId = habitantes
                        .Where(h => h && !string.IsNullOrWhiteSpace(h.IdPersona))
                        .GroupBy(h => h.IdPersona, StringComparer.Ordinal)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
                    SignoEnEscena[] signosEscena = BuscarEnEscena<SignoEnEscena>(escena);

                    foreach (DatosDeSigno signo in mundo.signos)
                    {
                        Assert.That((bool)signo, Is.True, $"Signo nulo en {rutaMundo}.");

                        var idsSigno = new HashSet<string>(StringComparer.Ordinal);
                        if (signo.elementos != null)
                        {
                            foreach (ElementoDato el in signo.elementos)
                                if (el != null && el.tipo == TipoElementoSigno.Persona && !string.IsNullOrWhiteSpace(el.id))
                                    idsSigno.Add(el.id);
                        }
                        if (signo.usos != null)
                        {
                            foreach (UsoDato uso in signo.usos)
                                if (uso != null && !string.IsNullOrWhiteSpace(uso.idPersona))
                                    idsSigno.Add(uso.idPersona);
                        }

                        foreach (string idPersona in idsSigno)
                        {
                            string rutaPrefab = MontarPersonajes.ResolverRutaPrefab(idPersona, out _, out _, out _);
                            Assert.That(string.IsNullOrEmpty(rutaPrefab), Is.False,
                                $"idPersona '{idPersona}' ({nombreEscena}) no resuelve ninguna ruta de prefab.");
                            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
                            Assert.That(prefab, Is.Not.Null,
                                $"Falta el prefab '{rutaPrefab}' para idPersona '{idPersona}' ({nombreEscena}).");
                            Assert.That(prefab.GetComponentInChildren<IComportamientoHabitante>(true), Is.Not.Null,
                                $"El prefab '{rutaPrefab}' para '{idPersona}' no implementa IComportamientoHabitante.");

                            Assert.That(porId.TryGetValue(idPersona, out HabitanteEnEscena hab), Is.True,
                                $"Falta HabitanteEnEscena para '{idPersona}' en {nombreEscena}.");
                            AsegurarHabitanteConPrefabUnicoSinProvisionales(hab, nombreEscena);
                            personasVerificadas++;
                        }

                        SignoEnEscena enEscena = signosEscena.FirstOrDefault(s => s.Datos && s.Datos.idSigno == signo.idSigno);
                        Assert.That(enEscena, Is.Not.Null, $"Falta SignoEnEscena '{signo.idSigno}' en {nombreEscena}.");

                        if (signo.usos == null) continue;
                        foreach (UsoDato uso in signo.usos)
                        {
                            Assert.That(uso, Is.Not.Null);
                            Assert.That(string.IsNullOrWhiteSpace(uso.idPersona), Is.False);

                            if (orden >= 2 || signo.esSignoClave)
                            {
                                BancoSonidoVivo banco = ConstruirSonidoMundos.CargarBancoDeMundo(orden, uso.idPersona);
                                Assert.That(banco, Is.Not.Null,
                                    $"Falta BancoSonidoVivo para '{uso.idPersona}' en mundo {orden}.");
                                Assert.That(banco.EsValido, Is.True,
                                    $"BancoSonidoVivo inválido para '{uso.idPersona}' en mundo {orden}.");
                                Assert.That(banco.idPersona, Is.EqualTo(uso.idPersona));
                                bancosVerificados++;
                            }
                            else
                            {
                                SonidoPuesto puesto = enEscena.GetComponentInChildren<SonidoPuesto>(true);
                                if (puesto)
                                {
                                    Assert.That(puesto.Enlaces.Any(e => e.Vivo && e.Vivo.Piezas.Count > 0), Is.True,
                                        $"Falta banco de sonido vivo montado en '{signo.idSigno}' ({nombreEscena}).");
                                    bancosVerificados++;
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Assert.That(personasVerificadas, Is.GreaterThanOrEqualTo(33));
            Assert.That(bancosVerificados, Is.GreaterThanOrEqualTo(22));
        }

        [Test]
        public void CrearHabitanteYMontarMundoNoMontanDosCuerpos()
        {
            var m = new MaterialesBase();
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var raiz = new GameObject("PruebaSinDobleCuerpo");
            try
            {
                HabitanteEnEscena h2 = MontarPersonajes.CrearHabitante(raiz.transform, "H2", "quien-cultiva", Vector3.zero, 0f, Vector3.zero, 0f, m);
                h2.transform.localScale = new Vector3(1.05f, 0.96f, 1.05f);
                ConstruirPersonajesMundo2.MontarEnHabitante(h2, ConstruirPersonajesMundo2.CargarCatalogo(), escena);
                AsegurarHabitanteConPrefabUnicoSinProvisionales(h2, "MontarMundo2");

                HabitanteEnEscena h3 = MontarPersonajes.CrearHabitante(raiz.transform, "H3", "la-vendedora", Vector3.right * 2f, 0f, Vector3.right * 2f, 0f, m);
                h3.transform.localScale = new Vector3(1f, 0.98f, 1f);
                ConstruirPersonajesMundo3.MontarEnHabitante(h3, ConstruirPersonajesMundo3.CargarCatalogo(), escena);
                AsegurarHabitanteConPrefabUnicoSinProvisionales(h3, "MontarMundo3");

                HabitanteEnEscena h4 = MontarPersonajes.CrearHabitante(raiz.transform, "H4", "quien-cuida-biblioteca", Vector3.right * 4f, 0f, Vector3.right * 4f, 0f, m);
                h4.transform.localScale = new Vector3(0.94f, 0.94f, 0.94f);
                GameObject p4 = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.QuienCuidaBiblioteca));
                ConstruirPersonajesMundo4.MontarEnHabitante(h4, RolMundo4.QuienCuidaBiblioteca, p4, escena);
                AsegurarHabitanteConPrefabUnicoSinProvisionales(h4, "MontarMundo4");

                HabitanteEnEscena h5 = MontarPersonajes.CrearHabitante(raiz.transform, "H5", "fiesta-calle", Vector3.right * 6f, 0f, Vector3.right * 6f, 0f, m);
                h5.transform.localScale = new Vector3(1.05f, 1.07f, 1.05f);
                GameObject p5 = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirPersonajesMundo5.RutaPrefab(RolMundo5.FiestaCalle));
                ConstruirPersonajesMundo5.MontarEnHabitante(h5, RolMundo5.FiestaCalle, p5, escena);
                AsegurarHabitanteConPrefabUnicoSinProvisionales(h5, "MontarMundo5");
            }
            finally
            {
                Object.DestroyImmediate(raiz);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ComportamientosDeLosCincoMundosAdoptanInterfazComun()
        {
            string[] ids =
            {
                "quien-seca",
                "quien-cultiva",
                "la-vendedora",
                "quien-cuida-biblioteca",
                "quienes-habitan",
            };
            var m = new MaterialesBase();
            var raiz = new GameObject("PruebaInterfazCincoMundos");
            try
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    HabitanteEnEscena hab = MontarPersonajes.CrearHabitante(
                        raiz.transform, "Hab_" + ids[i], ids[i], Vector3.right * (i * 2f), 0f, Vector3.right * (i * 2f), 0f, m);
                    Assert.That(hab.TieneEsqueleto, Is.True, $"'{ids[i]}' sin esqueleto.");
                    Assert.That(hab.Comportamiento, Is.Not.Null, $"'{ids[i]}' no expone IComportamientoHabitante.");

                    hab.AplicarEstado(true, inmediato: true);
                    Assert.That(hab.Comportamiento.Libertad, Is.EqualTo(1f).Within(0.01f),
                        $"'{ids[i]}' no pasó a gesto propio por interfaz común.");

                    hab.AplicarEstado(false, inmediato: true);
                    Assert.That(hab.Comportamiento.Libertad, Is.EqualTo(0f).Within(0.01f),
                        $"'{ids[i]}' no volvió a pose de cartel por interfaz común.");
                }
            }
            finally
            {
                Object.DestroyImmediate(raiz);
            }
        }

        static void AsegurarHabitanteConPrefabUnicoSinProvisionales(HabitanteEnEscena hab, string contexto)
        {
            Assert.That(hab.TieneEsqueleto, Is.True, $"'{hab.IdPersona}' en {contexto} sigue sin personaje articulado.");

            IComportamientoHabitante[] cuerpos = hab.GetComponentsInChildren<IComportamientoHabitante>(true);
            Assert.That(cuerpos.Length, Is.EqualTo(1),
                $"'{hab.IdPersona}' en {contexto} tiene {cuerpos.Length} cuerpos articulados (se esperaba 1).");

            SkinnedMeshRenderer smr = hab.GetComponentInChildren<SkinnedMeshRenderer>(false);
            Assert.That(smr, Is.Not.Null, $"'{hab.IdPersona}' en {contexto} no tiene SkinnedMeshRenderer visible.");
            Assert.That(smr.bones.Length, Is.GreaterThanOrEqualTo(19), $"'{hab.IdPersona}' en {contexto} tiene pocos huesos.");

            foreach (MeshFilter mf in hab.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf || !mf.sharedMesh) continue;
                string malla = mf.sharedMesh.name;
                Assert.That(malla, Is.Not.EqualTo("Capsule").And.Not.EqualTo("Sphere"),
                    $"Queda un volumen provisional '{mf.name}' ({malla}) visible en '{hab.IdPersona}' ({contexto}).");
            }

            string[] nombresProvisionales = { "Cuerpo", "Cabeza", "BandaMedioVestir", "CaboSuelto", "GestoVisorEncuadre" };
            for (int i = 0; i < hab.transform.childCount; i++)
            {
                Transform hijo = hab.transform.GetChild(i);
                if (!hijo.gameObject.activeSelf) continue;
                Assert.That(nombresProvisionales.Contains(hijo.name), Is.False,
                    $"Queda un hijo provisional activo '{hijo.name}' en '{hab.IdPersona}' ({contexto}).");
            }
        }

        static T[] BuscarEnEscena<T>(Scene escena) where T : Component
        {
            var lista = new List<T>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
                lista.AddRange(raiz.GetComponentsInChildren<T>(true));
            return lista.ToArray();
        }

        [Test]
        public void HabitanteEnEscenaDirigeEstadoPorInterfazComun()
        {
            var raiz = new GameObject("HabitanteInterfaz");
            var hijo = new GameObject("CuerpoArticulado");
            hijo.transform.SetParent(raiz.transform, false);
            try
            {
                var comp = hijo.AddComponent<ComportamientoFicticio>();
                var hab = raiz.AddComponent<HabitanteEnEscena>();
                hab.Preparar("prueba-interfaz", Vector3.zero, 0f, Vector3.forward, 20f);

                Assert.That(hab.TieneEsqueleto, Is.True);
                Assert.That(comp.UltimoPropio, Is.False);

                hab.AplicarEstado(true, inmediato: false);
                Assert.That(hab.EnGestoPropio, Is.True);
                Assert.That(comp.UltimoPropio, Is.True);
                Assert.That(comp.UltimoInmediato, Is.False);

                hab.AplicarEstado(false, inmediato: true);
                Assert.That(hab.EnGestoPropio, Is.False);
                Assert.That(comp.UltimoPropio, Is.False);
                Assert.That(comp.UltimoInmediato, Is.True);
                Assert.That(comp.Libertad, Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(raiz);
            }
        }
    }
}
