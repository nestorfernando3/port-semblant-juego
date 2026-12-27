using System.Collections;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de juego de personajes en Mercado: cambio de estado dirigido por HabitanteEnEscena
    /// (arrancando desde las manos y revertido al retirar), mirada a la figura, origen estable y un solo balanceo.
    /// </summary>
    public sealed class PruebasPersonajesJuego
    {
        [TearDown]
        public void RestaurarTiempo()
        {
            Time.captureFramerate = 0;
            foreach (Grisalla g in Object.FindObjectsByType<Grisalla>(FindObjectsSortMode.None))
            {
                if (g && g.gameObject.scene.name == "Base" && g.Variantes is { Length: > 0 })
                    g.Actual = 0;
            }
        }

        static IEnumerator CargarJuegoListo()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ElPasoOcurreAlRehacerElSignoArrancaEnLasManosYSeDeshaceAlRetirarlo()
        {
            yield return CargarJuegoListo();

            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            Assert.That(seco, Is.Not.Null);
            seco.RetirarRehecho();

            VarianteVisualDeUso varianteSeca = seco.BuscarVariante("quien-seca");
            Assert.That(varianteSeca?.habitante, Is.Not.Null);
            HabitanteEnEscena hab = varianteSeca.habitante;
            ComportamientoPersonaje comp = hab.GetComponentInChildren<ComportamientoPersonaje>(true);
            Assert.That(comp, Is.Not.Null, "quien-seca debe tener ComportamientoPersonaje en Mercado.");
            Assert.That(hab.TieneEsqueleto, Is.True);

            yield return null;

            // En grisalla empieza cooptada.
            Assert.That(hab.EnGestoPropio, Is.False);
            Assert.That(comp.Libertad, Is.LessThan(0.05f));

            // Al rehacer el signo, HabitanteEnEscena dirige la transición desde las manos.
            Time.captureFramerate = 20;
            ZonaDeColor zona = seco.AplicarRehecho("pescado-tendido", "quien-seca", "seco", null, inmediato: false);
            Assert.That(hab.EnGestoPropio, Is.True);

            for (int f = 0; f < 12; f++) yield return null;
            Assert.That(comp.LibertadManos, Is.GreaterThan(comp.LibertadBrazos), "El gesto debe arrancar desde las manos.");
            Assert.That(comp.LibertadBrazos, Is.GreaterThan(comp.LibertadCuerpo), "Los brazos deben preceder al cuerpo.");

            // Tras completar el despertar, alcanza el estado propio pleno.
            for (int f = 0; f < 55; f++) yield return null;
            Assert.That(comp.Libertad, Is.GreaterThan(0.95f));

            // Incluso cuando la zona seca y se funde al banco seco, el habitante conserva su gesto propio.
            if (zona) zona.Fijar(zona.Total);
            for (int f = 0; f < 10; f++) yield return null;
            Assert.That(hab.EnGestoPropio, Is.True);
            Assert.That(comp.Libertad, Is.GreaterThan(0.95f));

            // Al retirar el signo rehecho, vuelve a la pose cooptada.
            seco.RetirarRehecho();
            yield return null;
            Assert.That(hab.EnGestoPropio, Is.False);
            Assert.That(comp.Libertad, Is.LessThan(0.05f), "No volvió a la pose cooptada al retirar el color.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MiranALaFiguraAlAcercarseYVuelvenALoSuyo()
        {
            yield return CargarJuegoListo();

            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            HabitanteEnEscena hab = seco.BuscarVariante("quien-seca").habitante;
            ComportamientoPersonaje comp = hab.GetComponentInChildren<ComportamientoPersonaje>(true);
            Assert.That(comp, Is.Not.Null);

            FiguraEterea figura = gestor.Figura;
            MovimientoFigura mov = gestor.Movimiento;
            CharacterController cc = figura.GetComponent<CharacterController>();
            yield return null;
            mov.enabled = false;
            cc.enabled = false;

            // Pone al personaje en gesto propio para observar el giro completo de cabeza y torso.
            hab.AplicarEstado(true, inmediato: true);
            comp.FijarObjetivoMirada(figura.transform);

            // Figura lejos: no mira.
            figura.transform.position = comp.transform.position + comp.transform.forward * 14f;
            Time.captureFramerate = 20;
            for (int f = 0; f < 15; f++) yield return null;
            Assert.That(comp.PesoMirada, Is.LessThan(0.05f));

            // Figura se acerca a 2,4 metros en diagonal frontal: gira cabeza y torso hacia ella.
            figura.transform.position = comp.transform.position + comp.transform.forward * 2.2f + comp.transform.right * 1.1f;
            for (int f = 0; f < 20; f++) yield return null;
            Assert.That(comp.PesoMirada, Is.GreaterThan(0.65f), "No miró a la figura al acercarse.");

            // Figura se aleja de nuevo: vuelve a lo suyo.
            figura.transform.position = comp.transform.position + comp.transform.forward * 14f;
            for (int f = 0; f < 35; f++) yield return null;
            Assert.That(comp.PesoMirada, Is.LessThan(0.08f), "No volvió a lo suyo al alejarse la figura.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator HabitantesYTranseuntesFijanOrigenEstableYUnSoloBalanceo()
        {
            yield return CargarJuegoListo();

            HabitanteEnEscena[] habitantes = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            RecorridoTranseunte[] transeuntes = Object.FindObjectsByType<RecorridoTranseunte>(FindObjectsSortMode.None);
            Assert.That(habitantes.Length, Is.GreaterThanOrEqualTo(7));
            Assert.That(transeuntes.Length, Is.GreaterThanOrEqualTo(2));

            // Todos los habitantes y transeúntes fijan _OrigenFijo en Awake.
            foreach (HabitanteEnEscena h in habitantes)
            {
                Renderer r = h.GetComponentsInChildren<Renderer>(false)
                    .FirstOrDefault(x => x.sharedMaterial && x.sharedMaterial.HasProperty("_OrigenFijo"));
                Assert.That(r, Is.Not.Null, $"'{h.IdPersona}' sin renderer Grisalla.");
                Assert.That(OrigenEstable.EstaFijado(r), Is.True, $"'{h.IdPersona}' no fijó OrigenEstable en Awake.");
            }

            var bloques = new MaterialPropertyBlock();
            Renderer rendererTranseunte = transeuntes[0].GetComponentsInChildren<Renderer>(false)
                .FirstOrDefault(x => x.sharedMaterial && x.sharedMaterial.HasProperty("_OrigenFijo"));
            Assert.That(rendererTranseunte, Is.Not.Null);
            Assert.That(OrigenEstable.EstaFijado(rendererTranseunte), Is.True, "Transeúnte no fijó OrigenEstable en Awake.");
            rendererTranseunte.GetPropertyBlock(bloques);
            Vector4 origenInicialTranseunte = bloques.GetVector("_OrigenFijo");

            // Un solo balanceo: la raíz de un habitante con esqueleto no oscila en altura ni cabeceo.
            HabitanteEnEscena conEsqueleto = habitantes.First(h => h.IdPersona == "quien-seca");
            Assert.That(conEsqueleto.TieneEsqueleto, Is.True);
            Time.captureFramerate = 20;

            foreach (bool propio in new[] { false, true })
            {
                conEsqueleto.AplicarEstado(propio, inmediato: true);
                float yBase = conEsqueleto.transform.localPosition.y;
                for (int f = 0; f < 20; f++)
                {
                    yield return null;
                    Assert.That(Mathf.Abs(conEsqueleto.transform.localPosition.y - yBase), Is.LessThan(0.002f),
                        $"La raíz de '{conEsqueleto.IdPersona}' se balanceó en Y teniendo esqueleto (propio={propio}).");
                    Vector3 e = conEsqueleto.transform.localEulerAngles;
                    float cabeceo = Mathf.Abs(Mathf.DeltaAngle(0f, e.x));
                    float alabeo = Mathf.Abs(Mathf.DeltaAngle(0f, e.z));
                    Assert.That(cabeceo, Is.LessThan(0.1f), $"La raíz cabeceó teniendo esqueleto (propio={propio}).");
                    Assert.That(alabeo, Is.LessThan(0.1f), $"La raíz alabeó teniendo esqueleto (propio={propio}).");
                }
            }

            // Tras avanzar varios fotogramas, el transeúnte conserva su _OrigenFijo de partida.
            rendererTranseunte.GetPropertyBlock(bloques);
            Assert.That(Vector4.Distance(bloques.GetVector("_OrigenFijo"), origenInicialTranseunte), Is.LessThan(0.001f),
                "El transeúnte cambió su _OrigenFijo al caminar.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CincoMundosYRegresoSinCapsulasProvisionalesYConOrigenEstable()
        {
            yield return CargarJuegoListo();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();

            VerificarHabitantesCargados("Mercado");

            string[] destinos = { "Almacenes", "Pasaje", "mundo-4", "mundo-5", "regreso" };
            foreach (string destino in destinos)
            {
                yield return gestor.IrAMundo(destino);
                yield return null;
                VerificarHabitantesCargados(destino);
            }

            // Verifica que FiguraEterea mantiene Definicion intacta al activar la postura de caminar.
            FiguraEterea figura = gestor.Figura;
            float defAntes = figura.Definicion;
            figura.FijarPostura(PosturaFigura.Caminar, true);
            Assert.That(figura.Definicion, Is.EqualTo(defAntes));
            var bloque = new MaterialPropertyBlock();
            figura.TrazoCabeza.GetPropertyBlock(bloque);
            Assert.That(bloque.GetFloat("_Movimiento"), Is.GreaterThan(0.5f));
            figura.LiberarPostura();
        }

        static void VerificarHabitantesCargados(string destino)
        {
            HabitanteEnEscena[] habitantes = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            Assert.That(habitantes.Length, Is.GreaterThan(0), $"Sin habitantes en {destino}.");

            foreach (HabitanteEnEscena h in habitantes)
            {
                Assert.That(h.TieneEsqueleto, Is.True, $"'{h.IdPersona}' en {destino} sin esqueleto.");
                Assert.That(h.GetComponentsInChildren<IComportamientoHabitante>(true).Length, Is.EqualTo(1),
                    $"'{h.IdPersona}' en {destino} debe tener exactamente un cuerpo articulado.");

                Renderer r = h.GetComponentsInChildren<Renderer>(false)
                    .FirstOrDefault(x => x.sharedMaterial && x.sharedMaterial.HasProperty("_OrigenFijo"));
                Assert.That(r, Is.Not.Null, $"'{h.IdPersona}' en {destino} sin renderer Grisalla.");
                Assert.That(OrigenEstable.EstaFijado(r), Is.True,
                    $"'{h.IdPersona}' en {destino} no fijó OrigenEstable en Awake.");

                foreach (MeshFilter mf in h.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (!mf || !mf.sharedMesh) continue;
                    string malla = mf.sharedMesh.name;
                    Assert.That(malla, Is.Not.EqualTo("Capsule").And.Not.EqualTo("Sphere"),
                        $"Cápsula provisional visible '{mf.name}' en '{h.IdPersona}' ({destino}).");
                }
            }
        }
    }
}
