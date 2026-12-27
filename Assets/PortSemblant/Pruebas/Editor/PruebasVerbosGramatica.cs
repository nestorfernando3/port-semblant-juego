using System;
using NUnit.Framework;
using PortSemblant.Gramatica;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasVerbosGramatica
    {
        // ---- RASTREAR ----

        [Test]
        public void RastrearResisteAlSeguirHuellasEnOrdenYUneLaCosaSinVinculoDirecto()
        {
            var g = CrearRastrear(out var signo, out var h1, out var h2, out var h3, out var cosa, out var pA, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Trazar(h2, h3), Is.True);
            Assert.That(g.RastroCompleto, Is.True);

            // Al llegar a la última huella la cosa ya queda unida; basta enlazar a quien la usa.
            Assert.That(g.Trazar(cosa, pA), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            g.EvaluarVinculosActuales(out Cosa cEval, out Persona pEval);
            Assert.That(cEval, Is.SameAs(cosa));
            Assert.That(pEval, Is.SameAs(pA));

            Assert.That(g.Proponer("saco", cEval, pEval), Is.True);
            Assert.That(g.Soltar(out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.Paleta, Is.EqualTo("cultivo"));
        }

        [Test]
        public void RastrearSoloMuestraLaPrimeraHuellaYExigeOrdenEstricto()
        {
            var g = CrearRastrear(out var signo, out var h1, out var h2, out var h3, out _, out _, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);

            Assert.That(g.EsElementoVisible(h1), Is.True);
            Assert.That(g.EsElementoVisible(h2), Is.False);
            Assert.That(g.EsElementoVisible(h3), Is.False);

            // Saltar huellas antes de desbloquearlas queda rechazado.
            Assert.That(g.Trazar(signo, h2), Is.False);
            Assert.That(g.Trazar(h1, h2), Is.False);
            Assert.That(g.Trazar(h2, h3), Is.False);

            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.HuellasAlcanzadas, Is.EqualTo(1));
            Assert.That(g.EsElementoVisible(h2), Is.True);
            Assert.That(g.EsElementoVisible(h3), Is.False);

            // Unir signo con h2 en vez de h1 con h2 no avanza el rastro ni revela h3.
            Assert.That(g.Trazar(signo, h2), Is.True);
            Assert.That(g.HuellasAlcanzadas, Is.EqualTo(1));
            Assert.That(g.EsElementoVisible(h3), Is.False);

            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.HuellasAlcanzadas, Is.EqualTo(2));
            Assert.That(g.EsElementoVisible(h3), Is.True);

            Assert.That(g.Trazar(h2, h3), Is.True);
            Assert.That(g.RastroCompleto, Is.True);

            // Borrar el primer tramo rompe el rastro completo.
            Assert.That(g.Borrar(signo, h1), Is.True);
            Assert.That(g.RastroCompleto, Is.False);
            Assert.That(g.HuellasAlcanzadas, Is.EqualTo(0));
        }

        [Test]
        public void RastrearUnirLaCosaSinHuellasDejaVinculoDebilYFallaPorCadaFalta()
        {
            var g = CrearRastrear(out var signo, out var h1, out var h2, out var h3, out var cosa, out var pA, out _);

            // 1. Unir la cosa y persona sin pasar por las huellas -> Falta.Huella.
            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.Trazar(cosa, pA), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("saco", cosa, pA), Is.True);
            Assert.That(g.Soltar(out var faltaHuella), Is.True);
            Assert.That(faltaHuella.Resiste, Is.False);
            Assert.That(faltaHuella.Faltantes, Is.EqualTo(Falta.Huella));

            // 2. Rastro completo sin persona -> Falta.QuienLaUsa.
            Assert.That(g.Abandonar(), Is.True);
            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Trazar(h2, h3), Is.True);
            Assert.That(g.Proponer("saco", cosa, null), Is.True);
            Assert.That(g.Soltar(out var faltaPersona), Is.True);
            Assert.That(faltaPersona.Resiste, Is.False);
            Assert.That(faltaPersona.Faltantes, Is.EqualTo(Falta.QuienLaUsa));

            // 3. Rastro completo y persona sin forma -> Falta.Forma.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(h3, pA), Is.True);
            Assert.That(g.Proponer(" ", cosa, pA), Is.True);
            Assert.That(g.Soltar(out var faltaForma), Is.True);
            Assert.That(faltaForma.Resiste, Is.False);
            Assert.That(faltaForma.Faltantes, Is.EqualTo(Falta.Forma));
        }

        [Test]
        public void RastrearAdmiteDosUsosYRelectura()
        {
            var g = CrearRastrear(out var signo, out var h1, out var h2, out var h3, out var cosa, out var pA, out var pB);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Trazar(h2, h3), Is.True);
            Assert.That(g.Trazar(signo, pA), Is.True);
            Assert.That(g.Proponer("saco", cosa, pA), Is.True);
            Assert.That(g.Soltar(out var resA), Is.True);
            Assert.That(resA.Paleta, Is.EqualTo("cultivo"));

            // Relectura abandonada conserva el primero; completada cambia al segundo uso.
            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Abandonar(), Is.True);
            Assert.That(g.SignosRehechos[signo].Paleta, Is.EqualTo("cultivo"));

            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Trazar(h2, h3), Is.True);
            Assert.That(g.Trazar(cosa, pB), Is.True);
            Assert.That(g.Proponer("huella", cosa, pB), Is.True);
            Assert.That(g.Soltar(out var resB), Is.True);
            Assert.That(resB.Resiste, Is.True);
            Assert.That(resB.Paleta, Is.EqualTo("puerto"));
        }

        // ---- DESMONTAR ----

        [Test]
        public void DesmontarResisteConDosOTresPartesFormaYPersona()
        {
            var g = CrearDesmontar(out var signo, out var pt1, out var pt2, out var pt3, out var pA, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, pt1), Is.True);
            Assert.That(g.Trazar(signo, pt2), Is.True);
            Assert.That(g.Trazar(signo, pA), Is.True);
            Assert.That(g.PartesUnidasActuales().Count, Is.EqualTo(2));
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            Assert.That(g.Trazar(signo, pt3), Is.True);
            Assert.That(g.PartesUnidasActuales().Count, Is.EqualTo(3));

            Assert.That(g.Proponer("marco-ampliado", null, pA), Is.True);
            Assert.That(g.Soltar(out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.PartesUnidas.Count, Is.EqualTo(3));
            Assert.That(res.Paleta, Is.EqualTo("vendedora"));
        }

        [Test]
        public void DesmontarFallaPorCadaFalta()
        {
            var g = CrearDesmontar(out var signo, out var pt1, out var pt2, out _, out var pA, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);

            // 1. Solo una parte + persona -> Falta.Parte.
            Assert.That(g.Trazar(signo, pt1), Is.True);
            Assert.That(g.Trazar(signo, pA), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("telon", null, pA), Is.True);
            Assert.That(g.Soltar(out var faltaParte), Is.True);
            Assert.That(faltaParte.Resiste, Is.False);
            Assert.That(faltaParte.Faltantes, Is.EqualTo(Falta.Parte));

            // 2. Dos partes sin persona -> Falta.QuienLaUsa.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(signo, pA), Is.True);
            Assert.That(g.Trazar(signo, pt2), Is.True);
            Assert.That(g.Proponer("telon", null, null), Is.True);
            Assert.That(g.Soltar(out var faltaPersona), Is.True);
            Assert.That(faltaPersona.Resiste, Is.False);
            Assert.That(faltaPersona.Faltantes, Is.EqualTo(Falta.QuienLaUsa));

            // 3. Dos partes + persona sin forma -> Falta.Forma.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(pt2, pA), Is.True);
            Assert.That(g.Proponer("", null, pA), Is.True);
            Assert.That(g.Soltar(out var faltaForma), Is.True);
            Assert.That(faltaForma.Resiste, Is.False);
            Assert.That(faltaForma.Faltantes, Is.EqualTo(Falta.Forma));
        }

        [Test]
        public void DesmontarAdmiteDosUsosYRelectura()
        {
            var g = CrearDesmontar(out var signo, out var pt1, out var pt2, out var pt3, out var pA, out var pB);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, pt1), Is.True);
            Assert.That(g.Trazar(signo, pt2), Is.True);
            Assert.That(g.Trazar(signo, pA), Is.True);
            Assert.That(g.Proponer("marco-ampliado", null, pA), Is.True);
            Assert.That(g.Soltar(out var resA), Is.True);
            Assert.That(resA.Paleta, Is.EqualTo("vendedora"));

            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, pt2), Is.True);
            Assert.That(g.Trazar(signo, pt3), Is.True);
            Assert.That(g.Trazar(signo, pB), Is.True);
            Assert.That(g.Proponer("telon", null, pB), Is.True);
            Assert.That(g.Soltar(out var resB), Is.True);
            Assert.That(resB.Resiste, Is.True);
            Assert.That(resB.Paleta, Is.EqualTo("taller"));
        }

        // ---- DISPUTAR ----

        [Test]
        public void DisputarResisteConDosNombresRespaldadosYAlguienQueLosUseJuntos()
        {
            var g = CrearDisputar(out var signo, out var n1, out var n2, out var r1, out var r2, out var uA, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, n1), Is.True);
            Assert.That(g.Trazar(n1, r1), Is.True);
            Assert.That(g.Trazar(signo, n2), Is.True);
            Assert.That(g.Trazar(n2, r2), Is.True);
            Assert.That(g.Trazar(signo, uA), Is.True);

            Assert.That(g.NombresRespaldadosActuales().Count, Is.EqualTo(2));
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("dos-nombres", null, uA), Is.True);
            Assert.That(g.Soltar(out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.NombresRespaldados.Count, Is.EqualTo(2));
            Assert.That(res.Paleta, Is.EqualTo("biblioteca"));
        }

        [Test]
        public void DisputarFallaPorCadaFaltaIncluyendoRespaldoEquivocado()
        {
            var g = CrearDisputar(out var signo, out var n1, out var n2, out var r1, out var r2, out var uA, out _);

            // 1. Solo un nombre respaldado + usuario -> Falta.Respaldo.
            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, n1), Is.True);
            Assert.That(g.Trazar(n1, r1), Is.True);
            Assert.That(g.Trazar(signo, n2), Is.True);
            Assert.That(g.Trazar(n2, r1), Is.True); // respaldo equivocado para n2
            Assert.That(g.Trazar(signo, uA), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("dos-nombres", null, uA), Is.True);
            Assert.That(g.Soltar(out var faltaRespaldo), Is.True);
            Assert.That(faltaRespaldo.Resiste, Is.False);
            Assert.That(faltaRespaldo.Faltantes, Is.EqualTo(Falta.Respaldo));

            // 2. Dos nombres respaldados pero nadie que los use juntos -> Falta.QuienLaUsa.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(signo, uA), Is.True);
            Assert.That(g.Trazar(n2, r2), Is.True);
            g.EvaluarVinculosActuales(out Cosa c, out Persona p);
            Assert.That(p, Is.Null, "Los respaldos no sustituyen a quien usa los dos nombres juntos.");
            Assert.That(g.Proponer("dos-nombres", c, p), Is.True);
            Assert.That(g.Soltar(out var faltaUso), Is.True);
            Assert.That(faltaUso.Resiste, Is.False);
            Assert.That(faltaUso.Faltantes, Is.EqualTo(Falta.QuienLaUsa));

            // 3. Dos respaldos + usuario pero forma vacía -> Falta.Forma.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, uA), Is.True);
            Assert.That(g.Proponer(" ", null, uA), Is.True);
            Assert.That(g.Soltar(out var faltaForma), Is.True);
            Assert.That(faltaForma.Resiste, Is.False);
            Assert.That(faltaForma.Faltantes, Is.EqualTo(Falta.Forma));
        }

        [Test]
        public void DisputarAdmiteDosUsosYRelectura()
        {
            var g = CrearDisputar(out var signo, out var n1, out var n2, out var r1, out var r2, out var uA, out var uB);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, n1), Is.True);
            Assert.That(g.Trazar(n1, r1), Is.True);
            Assert.That(g.Trazar(signo, n2), Is.True);
            Assert.That(g.Trazar(n2, r2), Is.True);
            Assert.That(g.Trazar(signo, uA), Is.True);
            Assert.That(g.Proponer("dos-nombres", null, uA), Is.True);
            Assert.That(g.Soltar(out var resA), Is.True);
            Assert.That(resA.Paleta, Is.EqualTo("biblioteca"));

            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, n1), Is.True);
            Assert.That(g.Trazar(n1, r1), Is.True);
            Assert.That(g.Trazar(signo, n2), Is.True);
            Assert.That(g.Trazar(n2, r2), Is.True);
            Assert.That(g.Trazar(signo, uB), Is.True);
            Assert.That(g.Proponer("plaza-canto", null, uB), Is.True);
            Assert.That(g.Soltar(out var resB), Is.True);
            Assert.That(resB.Resiste, Is.True);
            Assert.That(resB.Paleta, Is.EqualTo("plaza"));
        }

        // ---- DUDAR ----

        [Test]
        public void DudarResisteAlSoltarExtremoAbiertoYApartarseSegunElLadoSinCastigarSiSeQuedaEncima()
        {
            var g = CrearDudar(out var signo, out var cosa, out _, out _);

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.DejarExtremoAbierto(cosa), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            Assert.That(g.Proponer("casa-abierta", cosa, null), Is.True);
            Assert.That(g.Soltar(out var inmediato), Is.False, "Dudar no resuelve antes de apartarse 3 m.");
            Assert.That(inmediato, Is.Null);
            Assert.That(g.EstaEsperandoApartarse, Is.True);

            // Si se queda encima (< 3 m), el extremo ondea y no pasa nada, sin castigo ni absorción.
            Assert.That(g.RegistrarApartarse(0.0f, -1, out var nada0), Is.False);
            Assert.That(g.RegistrarApartarse(2.9f, -1, out var nada2), Is.False);
            Assert.That(nada0, Is.Null);
            Assert.That(nada2, Is.Null);
            Assert.That(g.EstaEsperandoApartarse, Is.True);

            // Al apartarse >= 3 m hacia el lado izquierdo, lo toma quien mira desde ese lado.
            Assert.That(g.RegistrarApartarse(3.1f, -1, out var resIzq), Is.True);
            Assert.That(resIzq.Resiste, Is.True);
            Assert.That(resIzq.ConExtremoAbierto, Is.True);
            Assert.That(resIzq.Paleta, Is.EqualTo("habitantes"));

            // Relectura abandonada conserva el anterior; al apartarse hacia el lado derecho cambia al segundo uso.
            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Abandonar(), Is.True);
            Assert.That(g.SignosRehechos[signo].Paleta, Is.EqualTo("habitantes"));

            Assert.That(g.Releer(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.DejarExtremoAbierto(cosa), Is.True);
            Assert.That(g.Proponer("hilo-abierto", cosa, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.RegistrarApartarse(3.2f, 1, out var resDer), Is.True);
            Assert.That(resDer.Resiste, Is.True);
            Assert.That(resDer.Paleta, Is.EqualTo("fiesta"));
        }

        [Test]
        public void DudarFallaPorCadaFaltaIncluyendoExtremoAtadoAPersona()
        {
            var g = CrearDudar(out var signo, out var cosa, out var pIzq, out _);

            // 1. Atar el extremo a una persona -> Falta.ExtremoAtado.
            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.Trazar(cosa, pIzq), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(g.Proponer("casa-abierta", cosa, pIzq), Is.True);
            Assert.That(g.Soltar(out var atado), Is.True);
            Assert.That(atado.Resiste, Is.False);
            Assert.That(atado.Faltantes, Is.EqualTo(Falta.ExtremoAtado));

            // 2. Sin persona y sin dejar extremo abierto -> Falta.QuienLaUsa.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(cosa, pIzq), Is.True);
            Assert.That(g.Proponer("casa-abierta", cosa, null), Is.True);
            Assert.That(g.Soltar(out var sinAbierto), Is.True);
            Assert.That(sinAbierto.Resiste, Is.False);
            Assert.That(sinAbierto.Faltantes, Is.EqualTo(Falta.QuienLaUsa));

            // 3. Extremo abierto sin unir la cosa -> Falta.Cosa.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Borrar(signo, cosa), Is.True);
            Assert.That(g.DejarExtremoAbierto(signo), Is.True);
            Assert.That(g.Proponer("casa-abierta", null, null), Is.True);
            Assert.That(g.Soltar(out var sinCosa), Is.True);
            Assert.That(sinCosa.Resiste, Is.False);
            Assert.That(sinCosa.Faltantes, Is.EqualTo(Falta.Cosa));

            // 4. Forma vacía -> Falta.Forma.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.Proponer(" ", cosa, null), Is.True);
            Assert.That(g.Soltar(out var sinForma), Is.True);
            Assert.That(sinForma.Resiste, Is.False);
            Assert.That(sinForma.Faltantes, Is.EqualTo(Falta.Forma));
        }

        // ---- ACUMULACIÓN, RELECTURA CON NUEVO VERBO Y RESTAURACIÓN ----

        [Test]
        public void AcumulacionDeVerbosExigeCumplirTodosLosVerbosPedidos()
        {
            // Signo que pide Desmontar + Rastrear (ej. taza del mundo 3 con rastro del mundo 2).
            var signo = new Signo("taza");
            var h1 = new Huella("marca-saco");
            var h2 = new Huella("etiqueta-taza");
            var cosa = new Cosa("saco-del-mundo-2");
            var pt1 = new Parte("quien-lava");
            var pt2 = new Parte("quien-nombro");
            var persona = new Persona("mesera", "taza");

            var regla = new ReglaDeSigno(
                signo,
                VerboDelSigno.Desmontar,
                verbosAdicionales: new[] { VerboDelSigno.Rastrear },
                huellas: new[] { h1, h2 },
                cosaDelRastro: cosa,
                partes: new[] { pt1, pt2 },
                minimoPartes: 2,
                requiereCosaExplicita: true);

            var g = new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, h1, h2, cosa, pt1, pt2, persona },
                new[] { (signo, cosa, persona) },
                new[] { regla });

            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            // Solo desmonta sin rastrear -> Falta.Huella.
            Assert.That(g.Trazar(signo, pt1), Is.True);
            Assert.That(g.Trazar(signo, pt2), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.Trazar(signo, persona), Is.True);
            Assert.That(g.Proponer("taza-real", cosa, persona), Is.True);
            Assert.That(g.Soltar(out var faltaRastro), Is.True);
            Assert.That(faltaRastro.Resiste, Is.False);
            Assert.That(faltaRastro.Faltantes, Is.EqualTo(Falta.Huella));

            // Completa también el rastro -> resiste.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("taza-real", cosa, persona), Is.True);
            Assert.That(g.Soltar(out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.PartesUnidas.Count, Is.EqualTo(2));
        }

        [Test]
        public void AcumulacionDudarConRastrearExigeHuellasYExtremoAbierto()
        {
            var signo = new Signo("fachada-copia");
            var h1 = new Huella("postal-1");
            var h2 = new Huella("postal-2");
            var cosa = new Cosa("casa-real");
            var pIzq = new Persona("vecinos", "vecinos");
            var pDer = new Persona("fiesta", "fiesta");

            var regla = new ReglaDeSigno(
                signo,
                VerboDelSigno.Dudar,
                verbosAdicionales: new[] { VerboDelSigno.Rastrear },
                huellas: new[] { h1, h2 },
                cosaDelRastro: cosa,
                distanciaApartarse: 3f,
                candidatosPorLado: new[] { (-1, pIzq), (1, pDer) });

            var g = new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, h1, h2, cosa, pIzq, pDer },
                new[] { (signo, cosa, pIzq), (signo, cosa, pDer) },
                new[] { regla });

            // Sin huellas pero con extremo abierto -> Falta.Huella.
            Assert.That(g.Encuadrar(signo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, cosa), Is.True);
            Assert.That(g.DejarExtremoAbierto(cosa), Is.True);
            Assert.That(g.Proponer("casa-abierta", cosa, null), Is.True);
            Assert.That(g.Soltar(out var sinHuellas), Is.True);
            Assert.That(sinHuellas.Resiste, Is.False);
            Assert.That(sinHuellas.Faltantes, Is.EqualTo(Falta.Huella));

            // Completa el rastro y mantiene el extremo abierto -> espera apartarse y resiste al apartarse 3 m.
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(signo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(g.Proponer("casa-abierta", cosa, null), Is.True);
            Assert.That(g.Soltar(out _), Is.False);
            Assert.That(g.EstaEsperandoApartarse, Is.True);
            Assert.That(g.RegistrarApartarse(3.2f, 1, out var res), Is.True);
            Assert.That(res.Resiste, Is.True);
            Assert.That(res.Paleta, Is.EqualTo("fiesta"));
        }

        [TestCase(2501)]
        [TestCase(2502)]
        [TestCase(2503)]
        public void DoscientasSecuenciasAleatoriasConLosCincoVerbosNuncaAtascanLaGramatica(int semilla)
        {
            var sDist = new Signo("s-dist", "fam", "propio");
            var sGem = new Signo("s-gem", "fam", "otro");
            var cDist = new Cosa("c-dist");
            var pDist = new Persona("p-dist", "dist");

            var sRast = new Signo("s-rast");
            var h1 = new Huella("h-1");
            var h2 = new Huella("h-2");
            var cRast = new Cosa("c-rast");
            var pRast = new Persona("p-rast", "rast");

            var sDesm = new Signo("s-desm");
            var pt1 = new Parte("pt-1");
            var pt2 = new Parte("pt-2");
            var pDesm = new Persona("p-desm", "desm");

            var sDisp = new Signo("s-disp");
            var n1 = new Nombre("n-1", "Nombre 1");
            var n2 = new Nombre("n-2", "Nombre 2");
            var r1 = new Persona("r-1", "r1");
            var r2 = new Persona("r-2", "r2");
            var pDisp = new Persona("p-disp", "disp");

            var sDud = new Signo("s-dud");
            var cDud = new Cosa("c-dud");
            var pDudA = new Persona("p-dud-a", "dud-a");
            var pDudB = new Persona("p-dud-b", "dud-b");

            ElementoDelCuadro[] todos =
            {
                sDist, sGem, cDist, pDist,
                sRast, h1, h2, cRast, pRast,
                sDesm, pt1, pt2, pDesm,
                sDisp, n1, n2, r1, r2, pDisp,
                sDud, cDud, pDudA, pDudB,
            };
            Signo[] signos = { sDist, sRast, sDesm, sDisp, sDud };

            var g = new GramaticaDelSigno(
                todos,
                new[]
                {
                    (sDist, cDist, pDist),
                    (sRast, cRast, pRast),
                    (sDesm, (Cosa)null, pDesm),
                    (sDisp, (Cosa)null, pDisp),
                    (sDud, cDud, pDudA),
                    (sDud, cDud, pDudB),
                },
                new[]
                {
                    new ReglaDeSigno(sRast, VerboDelSigno.Rastrear, huellas: new[] { h1, h2 }, cosaDelRastro: cRast),
                    new ReglaDeSigno(sDesm, VerboDelSigno.Desmontar, partes: new[] { pt1, pt2 }, minimoPartes: 2),
                    new ReglaDeSigno(sDisp, VerboDelSigno.Disputar, nombres: new[] { n1, n2 }, respaldos: new[] { (n1, r1), (n2, r2) }, minimoNombresRespaldados: 2),
                    new ReglaDeSigno(sDud, VerboDelSigno.Dudar, distanciaApartarse: 3f, candidatosPorLado: new[] { (-1, pDudA), (1, pDudB) }),
                });

            var azar = new Random(semilla);
            for (int paso = 0; paso < 200; paso++)
            {
                switch (azar.Next(11))
                {
                    case 0: g.Encuadrar(signos[azar.Next(signos.Length)]); break;
                    case 1: g.Vincular(); break;
                    case 2: g.Trazar(todos[azar.Next(todos.Length)], todos[azar.Next(todos.Length)]); break;
                    case 3: g.Borrar(todos[azar.Next(todos.Length)], todos[azar.Next(todos.Length)]); break;
                    case 4: g.Distinguir(sGem, out _); break;
                    case 5: g.DejarExtremoAbierto(todos[azar.Next(todos.Length)]); break;
                    case 6: g.RetirarExtremoAbierto(); break;
                    case 7:
                        g.EvaluarVinculosActuales(out Cosa c, out Persona p);
                        g.Proponer(azar.Next(2) == 0 ? "forma" : "", c, p);
                        break;
                    case 8: g.Soltar(out _); break;
                    case 9: g.RegistrarApartarse(azar.Next(2) == 0 ? 1.5f : 3.5f, azar.Next(2) == 0 ? -1 : 1, out _); break;
                    case 10:
                        if (azar.Next(2) == 0) g.RetirarPropuesta();
                        else g.Abandonar();
                        break;
                }
            }

            if (g.Paso != PasoDelSigno.SinEncuadre) g.Abandonar();

            // Todos los signos pendientes siguen siendo resolubles sin atasco.
            if (!g.SignosRehechos.ContainsKey(sDist))
            {
                Assert.That(g.Encuadrar(sDist), Is.True);
                Assert.That(g.Vincular(), Is.True);
                Assert.That(g.Trazar(sDist, cDist), Is.True);
                Assert.That(g.Trazar(cDist, pDist), Is.True);
                Assert.That(g.Proponer("forma", cDist, pDist), Is.True);
                Assert.That(g.Soltar(out var r), Is.True);
                Assert.That(r.Resiste, Is.True);
            }
            if (!g.SignosRehechos.ContainsKey(sRast))
            {
                Assert.That(g.Encuadrar(sRast), Is.True);
                Assert.That(g.Vincular(), Is.True);
                Assert.That(g.Trazar(sRast, h1), Is.True);
                Assert.That(g.Trazar(h1, h2), Is.True);
                Assert.That(g.Trazar(sRast, pRast), Is.True);
                Assert.That(g.Proponer("forma", cRast, pRast), Is.True);
                Assert.That(g.Soltar(out var r), Is.True);
                Assert.That(r.Resiste, Is.True);
            }
            if (!g.SignosRehechos.ContainsKey(sDesm))
            {
                Assert.That(g.Encuadrar(sDesm), Is.True);
                Assert.That(g.Vincular(), Is.True);
                Assert.That(g.Trazar(sDesm, pt1), Is.True);
                Assert.That(g.Trazar(sDesm, pt2), Is.True);
                Assert.That(g.Trazar(sDesm, pDesm), Is.True);
                Assert.That(g.Proponer("forma", null, pDesm), Is.True);
                Assert.That(g.Soltar(out var r), Is.True);
                Assert.That(r.Resiste, Is.True);
            }
            if (!g.SignosRehechos.ContainsKey(sDisp))
            {
                Assert.That(g.Encuadrar(sDisp), Is.True);
                Assert.That(g.Vincular(), Is.True);
                Assert.That(g.Trazar(sDisp, n1), Is.True);
                Assert.That(g.Trazar(n1, r1), Is.True);
                Assert.That(g.Trazar(sDisp, n2), Is.True);
                Assert.That(g.Trazar(n2, r2), Is.True);
                Assert.That(g.Trazar(sDisp, pDisp), Is.True);
                Assert.That(g.Proponer("forma", null, pDisp), Is.True);
                Assert.That(g.Soltar(out var r), Is.True);
                Assert.That(r.Resiste, Is.True);
            }
            if (!g.SignosRehechos.ContainsKey(sDud))
            {
                Assert.That(g.Encuadrar(sDud), Is.True);
                Assert.That(g.Vincular(), Is.True);
                Assert.That(g.Trazar(sDud, cDud), Is.True);
                Assert.That(g.DejarExtremoAbierto(cDud), Is.True);
                Assert.That(g.Proponer("forma", cDud, null), Is.True);
                Assert.That(g.Soltar(out _), Is.False);
                Assert.That(g.RegistrarApartarse(3.2f, -1, out var r), Is.True);
                Assert.That(r.Resiste, Is.True);
            }
            Assert.That(g.SignosRehechos.Count, Is.EqualTo(5));
        }

        [Test]
        public void RelecturaConNuevoVerboPermiteReleerSignoDeDistinguirConRastrear()
        {
            var hielo = new Signo("hielo", "pescado", "Solo vende hielo");
            var bloque = new Cosa("bloque-hielo");
            var vendedor = new Persona("vendedor-hielo", "hielo");
            var camara = new Persona("almacen-frio", "frio");
            var h1 = new Huella("charco");
            var h2 = new Huella("puerta-frio");

            var g = new GramaticaDelSigno(
                new ElementoDelCuadro[] { hielo, bloque, vendedor, camara, h1, h2 },
                new[] { (hielo, bloque, vendedor), (hielo, bloque, camara) });

            // En el mundo 1 se rehace con Distinguir.
            Assert.That(g.Encuadrar(hielo), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(hielo, bloque), Is.True);
            Assert.That(g.Trazar(bloque, vendedor), Is.True);
            Assert.That(g.Proponer("bloque", bloque, vendedor), Is.True);
            Assert.That(g.Soltar(out var primero), Is.True);
            Assert.That(primero.Paleta, Is.EqualTo("hielo"));

            // En el mundo 2 se relee con Rastrear.
            var reglaRastrear = new ReglaDeSigno(hielo, VerboDelSigno.Rastrear, huellas: new[] { h1, h2 }, cosaDelRastro: bloque);
            Assert.That(g.ReleerConRegla(hielo, reglaRastrear), Is.True);
            Assert.That(g.Vincular(), Is.True);
            Assert.That(g.Trazar(hielo, h1), Is.True);
            Assert.That(g.Trazar(h1, h2), Is.True);
            Assert.That(g.Trazar(bloque, camara), Is.True);
            Assert.That(g.Proponer("hielo-partido", bloque, camara), Is.True);
            Assert.That(g.Soltar(out var releido), Is.True);
            Assert.That(releido.Resiste, Is.True);
            Assert.That(releido.Paleta, Is.EqualTo("frio"));
        }

        [Test]
        public void RestaurarRehechoSoportaTodosLosVerbosYConservaEstado()
        {
            var gR = CrearRastrear(out var sR, out _, out _, out _, out var cR, out var pRA, out _);
            Assert.That(gR.RestaurarRehecho(sR, "saco", cR, pRA), Is.True);
            Assert.That(gR.SignosRehechos[sR].Paleta, Is.EqualTo("cultivo"));

            var gD = CrearDesmontar(out var sD, out var pt1, out var pt2, out _, out var pDA, out _);
            Assert.That(gD.RestaurarRehecho(sD, "telon", null, pDA, new (ElementoDelCuadro, ElementoDelCuadro)[] { (sD, pt1), (sD, pt2), (sD, pDA) }), Is.True);
            Assert.That(gD.SignosRehechos[sD].PartesUnidas.Count, Is.EqualTo(2));

            var gP = CrearDisputar(out var sP, out var n1, out var n2, out var r1, out var r2, out var uA, out _);
            Assert.That(gP.RestaurarRehecho(sP, "dos-nombres", null, uA, new (ElementoDelCuadro, ElementoDelCuadro)[] { (sP, n1), (n1, r1), (sP, n2), (n2, r2), (sP, uA) }), Is.True);
            Assert.That(gP.SignosRehechos[sP].NombresRespaldados.Count, Is.EqualTo(2));

            var gU = CrearDudar(out var sU, out var cU, out var pUI, out _);
            Assert.That(gU.RestaurarRehecho(sU, "casa-abierta", cU, pUI), Is.True);
            Assert.That(gU.SignosRehechos[sU].ConExtremoAbierto, Is.True);
            Assert.That(gU.SignosRehechos[sU].Paleta, Is.EqualTo("habitantes"));
        }

        // ---- Constructores auxiliares ----

        static GramaticaDelSigno CrearRastrear(
            out Signo signo, out Huella h1, out Huella h2, out Huella h3, out Cosa cosa, out Persona pA, out Persona pB)
        {
            signo = new Signo("saco-cafe");
            h1 = new Huella("mano");
            h2 = new Huella("polvo");
            h3 = new Huella("bascula");
            cosa = new Cosa("grano-origen");
            pA = new Persona("quien-cultiva", "cultivo");
            pB = new Persona("quien-carga", "puerto");

            var regla = new ReglaDeSigno(signo, VerboDelSigno.Rastrear, huellas: new[] { h1, h2, h3 }, cosaDelRastro: cosa);
            return new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, h1, h2, h3, cosa, pA, pB },
                new[] { (signo, cosa, pA), (signo, cosa, pB) },
                new[] { regla });
        }

        static GramaticaDelSigno CrearDesmontar(
            out Signo signo, out Parte pt1, out Parte pt2, out Parte pt3, out Persona pA, out Persona pB)
        {
            signo = new Signo("postal");
            pt1 = new Parte("fotografo");
            pt2 = new Parte("telon");
            pt3 = new Parte("carga");
            pA = new Persona("vendedora", "vendedora");
            pB = new Persona("taller", "taller");

            var regla = new ReglaDeSigno(signo, VerboDelSigno.Desmontar, partes: new[] { pt1, pt2, pt3 }, minimoPartes: 2);
            return new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, pt1, pt2, pt3, pA, pB },
                new[] { (signo, (Cosa)null, pA), (signo, (Cosa)null, pB) },
                new[] { regla });
        }

        static GramaticaDelSigno CrearDisputar(
            out Signo signo, out Nombre n1, out Nombre n2, out Persona r1, out Persona r2, out Persona uA, out Persona uB)
        {
            signo = new Signo("nombre-ciudad");
            n1 = new Nombre("port-semblant", "Port-Semblant");
            n2 = new Nombre("la-otra-orilla", "La Otra Orilla");
            r1 = new Persona("respaldo-puerto", "rp");
            r2 = new Persona("respaldo-orilla", "ro");
            uA = new Persona("biblioteca", "biblioteca");
            uB = new Persona("plaza", "plaza");

            var regla = new ReglaDeSigno(
                signo, VerboDelSigno.Disputar,
                nombres: new[] { n1, n2 },
                respaldos: new[] { (n1, r1), (n2, r2) },
                minimoNombresRespaldados: 2);
            return new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, n1, n2, r1, r2, uA, uB },
                new[] { (signo, (Cosa)null, uA), (signo, (Cosa)null, uB) },
                new[] { regla });
        }

        static GramaticaDelSigno CrearDudar(
            out Signo signo, out Cosa cosa, out Persona pIzq, out Persona pDer)
        {
            signo = new Signo("casa-postal");
            cosa = new Cosa("casa-habitada");
            pIzq = new Persona("quienes-habitan", "habitantes");
            pDer = new Persona("fiesta-calle", "fiesta");

            var regla = new ReglaDeSigno(
                signo, VerboDelSigno.Dudar,
                distanciaApartarse: 3f,
                candidatosPorLado: new[] { (-1, pIzq), (1, pDer) });
            return new GramaticaDelSigno(
                new ElementoDelCuadro[] { signo, cosa, pIzq, pDer },
                new[] { (signo, cosa, pIzq), (signo, cosa, pDer) },
                new[] { regla });
        }
    }
}
