using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasSonidoMundosJuego
    {
        string rutaGuardado;
        SeleccionSimulacro seleccionTocada;
        CandidataSimulacro candidataOriginal = CandidataSimulacro.Altavoz;

        [SetUp]
        public void Preparar()
        {
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-sonido-mundos-" + Guid.NewGuid().ToString("N") + ".json");
            seleccionTocada = null;
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            if (seleccionTocada) seleccionTocada.Candidata = candidataOriginal;
            foreach (ZonaDeColor z in Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None))
                if (z) z.Retirar();
            if (!string.IsNullOrEmpty(rutaGuardado) && File.Exists(rutaGuardado))
                File.Delete(rutaGuardado);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator AvisoAmbientePasosMemoriaYSimulacrosFuncionanAlViajarEntreMundos()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            var aviso = Object.FindAnyObjectByType<AvisoSimulacro>();
            var ambiente = Object.FindAnyObjectByType<AmbienteCiudad>();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var pasos = figura.GetComponent<PasosFigura>();

            Assert.That(aviso, Is.Not.Null);
            Assert.That(ambiente, Is.Not.Null);
            Assert.That(pasos, Is.Not.Null);
            Assert.That(aviso.Seleccion, Is.Not.Null);

            seleccionTocada = aviso.Seleccion;
            candidataOriginal = seleccionTocada.Candidata;

            // Mundo 1 activo: aviso usa melodía del mundo 1 y los pasos de tierra del mundo 5 están descargados.
            yield return null;
            Assert.That(aviso.MundoActual, Is.EqualTo(1));
            Assert.That(aviso.ClipActual.name, Is.EqualTo("simulacro_b_altavoz"));
            AudioClip[] pasosTierra = pasos.BancoPara(SuperficiePaso.Tierra);
            Assert.That(pasosTierra.Length, Is.EqualTo(4));
            Assert.That(pasosTierra[0].loadState, Is.EqualTo(AudioDataLoadState.Unloaded),
                "Los pasos de un mundo no cargado deben descargarse de memoria.");

            // Viaje real a Mundo 2 (Almacenes).
            yield return gestor.IrAMundo("Almacenes");
            yield return null;

            Assert.That(aviso.MundoActual, Is.EqualTo(2));
            Assert.That(aviso.ClipActual.name, Is.EqualTo("simulacro_m2_b_altavoz"));
            Assert.That(ambiente.MundoObjetivo, Is.EqualTo(2));
            ambiente.AvanzarCruce(3.0f);
            Assert.That(ambiente.PesoMundo(2), Is.EqualTo(1f).Within(0.001f));
            Assert.That(ambiente.PesoMundo(1), Is.EqualTo(0f).Within(0.001f));
            Assert.That(pasos.DetectarSuperficie(new Vector3(0f, 0.05f, 18.5f)), Is.EqualTo(SuperficiePaso.Sal));

            // Completar el signo clave del mundo 2 calla solo su simulacro y enciende el banco de quien-cultiva.
            SonidoPuesto[] puestosM2 = Object.FindObjectsByType<SonidoPuesto>(FindObjectsSortMode.None);
            Assert.That(puestosM2.Length, Is.EqualTo(4));
            SignoEnEscena claveM2 = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            Assert.That(claveM2, Is.Not.Null);
            SonidoPuesto puestoClaveM2 = claveM2.GetComponentInChildren<SonidoPuesto>(true);
            Assert.That(puestoClaveM2.Simulacro.EstaSonando, Is.True);

            AudioClip clipSimulacroM2 = puestoClaveM2.Simulacro.ClipActual;
            SonidoVivoPuesto vivoCultiva = puestoClaveM2.Enlaces.First(e => e.Vivo.IdPersona == "quien-cultiva").Vivo;
            AudioClip clipVivoCultiva = vivoCultiva.Piezas[0];
            AudioClip clipPasoSal = pasos.BancoPara(SuperficiePaso.Sal)[0];

            claveM2.AplicarRehecho(claveM2.Datos.formas[0].id, "quien-cultiva", "cultiva", null, inmediato: true);
            yield return null;
            puestoClaveM2.Sincronizar();

            Assert.That(puestoClaveM2.Simulacro.EstaSonando, Is.False,
                "Al completar el signo clave del mundo 2 debe callar su simulacro.");
            Assert.That(vivoCultiva.Presencia, Is.EqualTo(1f).Within(0.001f));
            foreach (SonidoPuesto otro in puestosM2.Where(p => p != puestoClaveM2))
                Assert.That(otro.Simulacro.EstaSonando, Is.True,
                    "Los demás signos sin completar en Almacenes deben seguir sonando.");

            // Cambiar el único valor en SeleccionSimulacro cambia el aviso y los simulacros activos en juego.
            seleccionTocada.Candidata = CandidataSimulacro.Vitrina;
            yield return null;
            Assert.That(aviso.ClipActual.name, Is.EqualTo("simulacro_m2_a_vitrina"));
            foreach (SonidoPuesto otro in puestosM2.Where(p => p != puestoClaveM2))
                Assert.That(otro.Simulacro.ClipActual.name, Is.EqualTo("simulacro_m2_a_vitrina"));
            seleccionTocada.Candidata = CandidataSimulacro.Altavoz;
            yield return null;

            // Viaje a Mundo 5 (Barrio Viejo): se descargan de memoria los clips de Mundo 2 y los pasos no son regulares.
            yield return gestor.IrAMundo("BarrioViejo");
            yield return null;
            ambiente.AvanzarCruce(3.0f);
            yield return null;

            Assert.That(aviso.MundoActual, Is.EqualTo(5));
            Assert.That(aviso.ClipActual.name, Is.EqualTo("simulacro_m5_b_altavoz"));
            Assert.That(ambiente.PesoMundo(5), Is.EqualTo(1f).Within(0.001f));
            Assert.That(ambiente.PesoMundo(2), Is.EqualTo(0f).Within(0.001f));

            Assert.That(clipSimulacroM2.loadState, Is.EqualTo(AudioDataLoadState.Unloaded),
                "El simulacro del mundo 2 debe descargarse de memoria al salir de Almacenes.");
            Assert.That(clipVivoCultiva.loadState, Is.EqualTo(AudioDataLoadState.Unloaded),
                "El banco vivo del mundo 2 debe descargarse de memoria al salir de Almacenes.");
            Assert.That(clipPasoSal.loadState, Is.EqualTo(AudioDataLoadState.Unloaded),
                "Los pasos de sal deben descargarse de memoria al salir de Almacenes.");

            // Recorrido en tierra del Mundo 5: verifica superficie Tierra e intervalos irregulares entre pasos.
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            figura.transform.position = new Vector3(0f, 0.05f, 34f);
            cc.enabled = true;
            Physics.SyncTransforms();

            pasos.Reiniciar(555);
            Vector3 pos = figura.transform.position;
            for (int i = 0; i < 160; i++)
            {
                pos.z += 0.25f;
                pasos.RegistrarPosicion(pos);
            }

            Assert.That(pasos.UltimaSuperficie, Is.EqualTo(SuperficiePaso.Tierra));
            Assert.That(pasos.IntervalosRegistrados.Count, Is.GreaterThanOrEqualTo(20));
            double media = pasos.IntervalosRegistrados.Average();
            double varianza = pasos.IntervalosRegistrados.Average(v => (v - media) * (v - media));
            double cv = Math.Sqrt(varianza) / Math.Max(media, 1e-6);
            Assert.That(cv, Is.GreaterThan(0.22),
                $"Los intervalos entre pasos en Barrio Viejo resultaron demasiado regulares (CV={cv:F3}).");

            // Signo clave del mundo 5: completar con fiesta-calle dispara eventos sin repetir trigramas y calla solo su simulacro.
            SignoEnEscena claveM5 = gestor.BuscarSignoEnEscena("casa-postal");
            Assert.That(claveM5, Is.Not.Null);
            SonidoPuesto puestoClaveM5 = claveM5.GetComponentInChildren<SonidoPuesto>(true);
            SonidoVivoPuesto vivoFiesta = puestoClaveM5.Enlaces.First(e => e.Vivo.IdPersona == "fiesta-calle").Vivo;
            claveM5.AplicarRehecho(claveM5.Datos.formas[0].id, "fiesta-calle", "fiesta", null, inmediato: true);
            yield return null;
            puestoClaveM5.Sincronizar();

            Assert.That(puestoClaveM5.Simulacro.EstaSonando, Is.False);
            Assert.That(vivoFiesta.Presencia, Is.EqualTo(1f).Within(0.001f));
            for (int i = 0; i < 400; i++) vivoFiesta.Avanzar(0.1f);
            Assert.That(vivoFiesta.Historial.Count, Is.GreaterThan(25));

            var trigramas = new HashSet<(int, int, int)>();
            for (int i = 1; i < vivoFiesta.Historial.Count; i++)
                Assert.That(vivoFiesta.Historial[i].Indice, Is.Not.EqualTo(vivoFiesta.Historial[i - 1].Indice));
            for (int i = 2; i < vivoFiesta.Historial.Count; i++)
                Assert.That(trigramas.Add((
                    vivoFiesta.Historial[i - 2].Indice,
                    vivoFiesta.Historial[i - 1].Indice,
                    vivoFiesta.Historial[i].Indice)), Is.True);

            claveM5.RetirarRehecho();
            yield return null;
            Assert.That(puestoClaveM5.Simulacro.EstaSonando, Is.True);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator RegresoSuenaConElUsoElegidoAlAcercarseYSilenciaTramosSinRehacer()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1", idSigno = "seco", idPersona = "quien-pesca", paleta = "pesca", esSignoClave = true,
            });
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-3", idSigno = "postal-vendedora", idPersona = "taller-telon", paleta = "taller", esSignoClave = true,
            });
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-5", idSigno = "casa-postal", idPersona = "quienes-habitan", paleta = "habitan", esSignoClave = true,
            });
            gestor.Progreso.Guardar(gestor.EstadoPartida);

            yield return gestor.IrAMundo("Regreso");
            yield return null;

            Assert.That(Object.FindObjectsByType<SonidoSimulacro>(FindObjectsSortMode.None), Is.Empty,
                "En el Regreso no debe haber ningún SonidoSimulacro.");

            var ambiente = Object.FindAnyObjectByType<AmbienteCiudad>();
            Assert.That(ambiente, Is.Not.Null);
            Assert.That(ambiente.isActiveAndEnabled, Is.True);

            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso, Is.Not.Null);

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var cc = figura.GetComponent<CharacterController>();

            // Acercamiento al tramo 1 (uso B: quien-pesca).
            TramoDeRegreso t1 = regreso.BuscarTramo(1);
            cc.enabled = false;
            figura.transform.position = t1.Zona.transform.position + new Vector3(1.5f, 0.05f, 0f);
            cc.enabled = true;
            yield return null;

            Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(1f).Within(0.001f));
            Assert.That(t1.SonidoUsoA.Presencia, Is.EqualTo(0f));
            for (int i = 0; i < 60; i++) t1.SonidoUsoB.Avanzar(0.1f);
            Assert.That(t1.SonidoUsoB.Historial.Count, Is.GreaterThan(2),
                "El banco elegido del tramo 1 debe disparar piezas vivas al acercarse.");

            // Tramo 2 sin rehacer: queda en silencio incluso junto al puesto.
            TramoDeRegreso t2 = regreso.BuscarTramo(2);
            cc.enabled = false;
            figura.transform.position = t2.Zona.transform.position + new Vector3(-1.5f, 0.05f, 0f);
            cc.enabled = true;
            yield return null;

            Assert.That(t2.TieneColor, Is.False);
            Assert.That(t2.SonidoUsoA.Presencia, Is.EqualTo(0f));
            Assert.That(t2.SonidoUsoB.Presencia, Is.EqualTo(0f));

            // Tramo 5 rehecho (uso A: quienes-habitan): suena uso A y el tramo 1, lejos, queda en silencio.
            TramoDeRegreso t5 = regreso.BuscarTramo(5);
            cc.enabled = false;
            figura.transform.position = t5.Zona.transform.position + new Vector3(1.5f, 0.05f, 0f);
            cc.enabled = true;
            yield return null;

            Assert.That(t5.SonidoUsoA.Presencia, Is.EqualTo(1f).Within(0.001f));
            Assert.That(t5.SonidoUsoB.Presencia, Is.EqualTo(0f));
            Assert.That(t1.SonidoUsoB.Presencia, Is.EqualTo(0f),
                "Al alejarse del tramo 1 su sonido vivo debe callar.");
        }
    }
}
