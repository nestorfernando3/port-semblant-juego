using NUnit.Framework;
using PortSemblant.Gramatica;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasGramatica
    {
        PuestosDelMercado mercado;
        GramaticaDelSigno gramatica;
        PuestoDelMercado seco;
        PuestoDelMercado vivo;

        [SetUp]
        public void Preparar()
        {
            mercado = new PuestosDelMercado();
            gramatica = mercado.CrearGramatica();
            seco = mercado.Puestos[0];
            vivo = mercado.Puestos[1];
        }

        [Test]
        public void LasTransicionesFueraDeOrdenDejanElIntentoIntacto()
        {
            Assert.That(gramatica.Vincular(), Is.False);
            Assert.That(gramatica.Proponer("forma"), Is.False);
            Assert.That(gramatica.Soltar(out var antes), Is.False);
            Assert.That(antes, Is.Null);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.SinEncuadre));
            Assert.That(gramatica.SignoEncuadrado, Is.Null);

            Assert.That(gramatica.Encuadrar(seco.Letrero), Is.True);
            Assert.That(gramatica.Encuadrar(vivo.Letrero), Is.False);
            Assert.That(gramatica.Proponer("forma"), Is.False);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.False);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.Encuadrar));
            Assert.That(gramatica.SignoEncuadrado, Is.SameAs(seco.Letrero));

            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Vincular(), Is.False);
            Assert.That(gramatica.Soltar(out _), Is.False);
            Assert.That(gramatica.Proponer("forma", new Cosa(seco.Cosa.Id)), Is.False);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.Vincular));

            TrazarEnCadena(seco);
            Assert.That(gramatica.Proponer("espina", seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Vincular(), Is.False);
            Assert.That(gramatica.Borrar(seco.Letrero, seco.Cosa), Is.False);
            Assert.That(gramatica.Proponer("otra forma"), Is.False);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.Proponer));
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Propuesta.Forma, Is.EqualTo("espina"));
            Assert.That(resultado.Resiste, Is.True);
            Assert.That(gramatica.Soltar(out _), Is.False);
        }

        [Test]
        public void TrazarElMismoVinculoEnCualquierSentidoNoLoDuplica()
        {
            AbrirVinculos(seco);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.False);
            Assert.That(gramatica.Trazar(seco.Cosa, seco.Letrero), Is.False);
            Assert.That(gramatica.Vinculos.Count, Is.EqualTo(1));
        }

        [Test]
        public void BorrarRetiraSoloElVinculoElegido()
        {
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Borrar(seco.Cosa, seco.Letrero), Is.True);
            Assert.That(gramatica.Borrar(seco.Letrero, seco.Cosa), Is.False);
            Assert.That(gramatica.Vinculos.Count, Is.EqualTo(1));
            Assert.That(gramatica.Vinculos[0].Primero, Is.SameAs(seco.Cosa));
            Assert.That(gramatica.Vinculos[0].Segundo, Is.SameAs(seco.QuienLoUsa));
        }

        [Test]
        public void SoloSeTrazanVinculosEntreElementosDistintosDelCuadro()
        {
            AbrirVinculos(seco);
            Assert.That(gramatica.Trazar(seco.Letrero, new Cosa(seco.Cosa.Id)), Is.False);
            Assert.That(gramatica.Trazar(seco.Cosa, seco.Cosa), Is.False);
            Assert.That(gramatica.Trazar(seco.Letrero, null), Is.False);
            Assert.That(gramatica.Vinculos, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UnaPropuestaResisteSiSusTresElementosQuedanUnidos(int disposicion)
        {
            AbrirVinculos(seco);
            if (disposicion != 0) Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            if (disposicion != 1) Assert.That(gramatica.Trazar(seco.Letrero, seco.QuienLoUsa), Is.True);
            if (disposicion != 2) Assert.That(gramatica.Trazar(seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Resiste, Is.True);
            Assert.That(resultado.Faltantes, Is.EqualTo(Falta.Ninguna));
            Assert.That(gramatica.SignosRehechos[seco.Letrero], Is.SameAs(resultado));
        }

        [TestCase(Falta.Forma)]
        [TestCase(Falta.Cosa)]
        [TestCase(Falta.QuienLaUsa)]
        [TestCase(Falta.Forma | Falta.Cosa | Falta.QuienLaUsa)]
        public void LaAbsorcionIndicaCadaElementoQueFalta(Falta faltantes)
        {
            AbrirVinculos(seco);
            if (!faltantes.HasFlag(Falta.Cosa))
                Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            if (!faltantes.HasFlag(Falta.QuienLaUsa))
                Assert.That(gramatica.Trazar(seco.Letrero, seco.QuienLoUsa), Is.True);
            string forma = faltantes.HasFlag(Falta.Forma) ? " " : seco.Formas[0];

            Assert.That(gramatica.Proponer(forma, seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Resiste, Is.False);
            Assert.That(resultado.Faltantes, Is.EqualTo(faltantes));
            Assert.That(resultado.Paleta, Is.Null);
            Assert.That(resultado.Propuesta.Forma, Is.EqualTo(forma));
        }

        [Test]
        public void TrazarHastaUnaPersonaNoBastaSiEsaPersonaNoUsaLaPropuesta()
        {
            AbrirVinculos(seco);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            Assert.That(gramatica.Trazar(seco.Cosa, vivo.QuienLoUsa), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, vivo.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Faltantes, Is.EqualTo(Falta.QuienLaUsa));
        }

        [Test]
        public void LaFirmezaAcompanaElTrazoYLaPropuestaAntesDeSoltar()
        {
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(gramatica.Borrar(seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(gramatica.Trazar(seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Proponer(null, seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
        }

        [Test]
        public void TrasLaAbsorcionSeReintentaConElMismoEncuadreYLosMismosVinculos()
        {
            AbrirVinculos(seco);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa), Is.True);
            Assert.That(gramatica.Soltar(out var absorcion), Is.True);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.Encuadrar));
            Assert.That(gramatica.SignoEncuadrado, Is.SameAs(seco.Letrero));
            Assert.That(gramatica.Vinculos.Count, Is.EqualTo(1));
            Assert.That(gramatica.Proponer(seco.Formas[1]), Is.False);

            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Proponer(seco.Formas[1], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Resiste, Is.True);
            Assert.That(absorcion.Vinculos.Count, Is.EqualTo(1));
        }

        [Test]
        public void LaAbsorcionNoBorraSignosRehechosNiSusVinculos()
        {
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var rehecho), Is.True);

            AbrirVinculos(vivo);
            Assert.That(gramatica.Proponer(vivo.Formas[0]), Is.True);
            Assert.That(gramatica.Soltar(out var absorcion), Is.True);
            Assert.That(absorcion.Resiste, Is.False);
            Assert.That(gramatica.SignosRehechos.Count, Is.EqualTo(1));
            Assert.That(gramatica.SignosRehechos[seco.Letrero], Is.SameAs(rehecho));
            Assert.That(rehecho.Vinculos.Count, Is.EqualTo(2));
        }

        [Test]
        public void DistinguirRevelaElRasgoDeCadaLetreroParecidoConUnSoloVinculo()
        {
            AbrirVinculos(seco);
            Assert.That(gramatica.Distinguir(vivo.Letrero, out var diferencia), Is.True);
            Assert.That(diferencia.Encuadrado, Is.EqualTo("Seca el pescado"));
            Assert.That(diferencia.Otro, Is.EqualTo("Trae el pescado vivo"));
            Assert.That(gramatica.Distinguir(vivo.Letrero, out _), Is.True);
            Assert.That(gramatica.Vinculos.Count, Is.EqualTo(1));
            Assert.That(gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
        }

        [Test]
        public void DistinguirRechazaSignosQueNoSonParecidos()
        {
            var sal = new Signo("sal", "sal", "Vende sal");
            var hielo = new Signo("hielo", "pescado", "Solo vende hielo");
            gramatica = new GramaticaDelSigno(new[] { sal, hielo }, new (Signo, Cosa, Persona)[0]);
            Assert.That(gramatica.Encuadrar(sal), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Distinguir(hielo, out var diferencia), Is.False);
            Assert.That(diferencia.Encuadrado, Is.Null);
            Assert.That(gramatica.Vinculos, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void CadaPuestoAdmiteDosFormasSinCambiarLaPaletaDeQuienLoUsa(int forma)
        {
            foreach (var puesto in mercado.Puestos)
            {
                AbrirVinculos(puesto);
                TrazarEnCadena(puesto);
                Assert.That(puesto.Formas[0], Is.Not.EqualTo(puesto.Formas[1]));
                Assert.That(gramatica.Proponer(puesto.Formas[forma], puesto.Cosa, puesto.QuienLoUsa), Is.True);
                Assert.That(gramatica.Soltar(out var resultado), Is.True);
                Assert.That(resultado.Resiste, Is.True);
                Assert.That(resultado.Paleta, Is.EqualTo(puesto.QuienLoUsa.Paleta));
            }
            Assert.That(gramatica.SignosRehechos.Count, Is.EqualTo(4));
        }

        [TestCase(false, "seco")]
        [TestCase(true, "vivo")]
        public void ParaUnaMismaFormaLaPaletaDependeDeLaPersonaVinculada(bool usaElSegundo, string paleta)
        {
            var elementos = new ElementoDelCuadro[] { seco.Letrero, seco.Cosa, seco.QuienLoUsa, vivo.QuienLoUsa };
            var usos = new[] { (seco.Letrero, seco.Cosa, seco.QuienLoUsa), (seco.Letrero, seco.Cosa, vivo.QuienLoUsa) };
            gramatica = new GramaticaDelSigno(elementos, usos);
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Trazar(seco.Cosa, vivo.QuienLoUsa), Is.True);

            Persona persona = usaElSegundo ? vivo.QuienLoUsa : seco.QuienLoUsa;
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, persona), Is.True);
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Resiste, Is.True);
            Assert.That(resultado.Paleta, Is.EqualTo(paleta));
        }

        [Test]
        public void ElCuartoLetreroDistingueUnPuestoQueSoloVendeHielo()
        {
            var hielo = mercado.Puestos[3];
            AbrirVinculos(hielo);
            Assert.That(gramatica.Distinguir(seco.Letrero, out var diferencia), Is.True);
            Assert.That(diferencia.Encuadrado, Is.EqualTo("Solo vende hielo"));
            Assert.That(hielo.Cosa.Id, Is.EqualTo("hielo-en-bloque"));
        }

        [Test]
        public void RetirarPropuestaPermiteCambiarVinculosYFormaSinPerderElEncuadre()
        {
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.PropuestaActual.Forma, Is.EqualTo(seco.Formas[0]));
            Assert.That(gramatica.RetirarPropuesta(), Is.True);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.Vincular));
            Assert.That(gramatica.PropuestaActual, Is.Null);
            Assert.That(gramatica.Proponer(seco.Formas[1], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var resultado), Is.True);
            Assert.That(resultado.Resiste, Is.True);
            Assert.That(resultado.Propuesta.Forma, Is.EqualTo(seco.Formas[1]));
        }

        [Test]
        public void AbandonarLimpiaElIntentoSinAlterarSignosRehechos()
        {
            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out _), Is.True);

            AbrirVinculos(vivo);
            Assert.That(gramatica.Trazar(vivo.Letrero, vivo.Cosa), Is.True);
            Assert.That(gramatica.Abandonar(), Is.True);
            Assert.That(gramatica.Paso, Is.EqualTo(PasoDelSigno.SinEncuadre));
            Assert.That(gramatica.SignoEncuadrado, Is.Null);
            Assert.That(gramatica.Vinculos, Is.Empty);
            Assert.That(gramatica.SignosRehechos.Count, Is.EqualTo(1));
        }

        [Test]
        public void ReleerConservaElSignoPrevioSiSeAbandonaOLoActualizaSiResiste()
        {
            var elementos = new ElementoDelCuadro[] { seco.Letrero, seco.Cosa, seco.QuienLoUsa, vivo.QuienLoUsa };
            var usos = new[] { (seco.Letrero, seco.Cosa, seco.QuienLoUsa), (seco.Letrero, seco.Cosa, vivo.QuienLoUsa) };
            gramatica = new GramaticaDelSigno(elementos, usos);

            AbrirVinculos(seco);
            TrazarEnCadena(seco);
            Assert.That(gramatica.Proponer(seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var primero), Is.True);
            Assert.That(primero.Paleta, Is.EqualTo("seco"));

            Assert.That(gramatica.Releer(seco.Letrero), Is.True);
            Assert.That(gramatica.EstaEnRelectura, Is.True);
            Assert.That(gramatica.Abandonar(), Is.True);
            Assert.That(gramatica.SignosRehechos[seco.Letrero].Paleta, Is.EqualTo("seco"));

            Assert.That(gramatica.Releer(seco.Letrero), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            Assert.That(gramatica.Trazar(seco.Cosa, vivo.QuienLoUsa), Is.True);
            Assert.That(gramatica.Proponer(seco.Formas[1], seco.Cosa, vivo.QuienLoUsa), Is.True);
            Assert.That(gramatica.Soltar(out var segundo), Is.True);
            Assert.That(segundo.Resiste, Is.True);
            Assert.That(segundo.Paleta, Is.EqualTo("vivo"));
            Assert.That(gramatica.SignosRehechos[seco.Letrero].Paleta, Is.EqualTo("vivo"));
        }

        [Test]
        public void EvaluarVinculosActualesPrefiereLaUltimaPersonaValidaVinculada()
        {
            var elementos = new ElementoDelCuadro[] { seco.Letrero, seco.Cosa, seco.QuienLoUsa, vivo.QuienLoUsa };
            var usos = new[] { (seco.Letrero, seco.Cosa, seco.QuienLoUsa), (seco.Letrero, seco.Cosa, vivo.QuienLoUsa) };
            gramatica = new GramaticaDelSigno(elementos, usos);

            AbrirVinculos(seco);
            Assert.That(gramatica.Trazar(seco.Letrero, seco.Cosa), Is.True);
            Assert.That(gramatica.Trazar(seco.Cosa, seco.QuienLoUsa), Is.True);
            gramatica.EvaluarVinculosActuales(out Cosa c1, out Persona p1);
            Assert.That(c1, Is.SameAs(seco.Cosa));
            Assert.That(p1, Is.SameAs(seco.QuienLoUsa));

            Assert.That(gramatica.Trazar(seco.Cosa, vivo.QuienLoUsa), Is.True);
            gramatica.EvaluarVinculosActuales(out Cosa c2, out Persona p2);
            Assert.That(c2, Is.SameAs(seco.Cosa));
            Assert.That(p2, Is.SameAs(vivo.QuienLoUsa));
        }

        [Test]
        public void RestaurarRehechoRecuperaElSignoYRechazaUsosInvalidos()
        {
            Assert.That(gramatica.RestaurarRehecho(seco.Letrero, seco.Formas[0], seco.Cosa, vivo.QuienLoUsa), Is.False);
            Assert.That(gramatica.RestaurarRehecho(seco.Letrero, seco.Formas[0], seco.Cosa, seco.QuienLoUsa), Is.True);
            Assert.That(gramatica.SignosRehechos.ContainsKey(seco.Letrero), Is.True);
            Assert.That(gramatica.SignosRehechos[seco.Letrero].Paleta, Is.EqualTo("seco"));
        }

        [TestCase(17)]
        [TestCase(42)]
        [TestCase(99)]
        [TestCase(2026)]
        public void SecuenciasAleatoriasConSemillaFijaNuncaBloqueanLaGramatica(int semilla)
        {
            var azar = new System.Random(semilla);
            var todos = new ElementoDelCuadro[mercado.Puestos.Count * 3];
            for (int i = 0; i < mercado.Puestos.Count; i++)
            {
                todos[i * 3] = mercado.Puestos[i].Letrero;
                todos[i * 3 + 1] = mercado.Puestos[i].Cosa;
                todos[i * 3 + 2] = mercado.Puestos[i].QuienLoUsa;
            }

            for (int paso = 0; paso < 150; paso++)
            {
                int accion = azar.Next(8);
                PuestoDelMercado p = mercado.Puestos[azar.Next(mercado.Puestos.Count)];
                switch (accion)
                {
                    case 0: gramatica.Encuadrar(p.Letrero); break;
                    case 1: gramatica.Vincular(); break;
                    case 2: gramatica.Trazar(todos[azar.Next(todos.Length)], todos[azar.Next(todos.Length)]); break;
                    case 3: gramatica.Borrar(todos[azar.Next(todos.Length)], todos[azar.Next(todos.Length)]); break;
                    case 4: gramatica.Distinguir(p.Letrero, out _); break;
                    case 5:
                        gramatica.EvaluarVinculosActuales(out Cosa c, out Persona per);
                        gramatica.Proponer(azar.Next(2) == 0 ? p.Formas[0] : "", c, per);
                        break;
                    case 6: gramatica.Soltar(out _); break;
                    case 7:
                        if (azar.Next(2) == 0) gramatica.RetirarPropuesta();
                        else gramatica.Abandonar();
                        break;
                }
            }

            // Tras cualquier ráfaga caótica, siempre se puede abandonar y terminar todos los signos pendientes.
            if (gramatica.Paso != PasoDelSigno.SinEncuadre) gramatica.Abandonar();

            foreach (PuestoDelMercado p in mercado.Puestos)
            {
                if (gramatica.SignosRehechos.ContainsKey(p.Letrero)) continue;
                Assert.That(gramatica.Encuadrar(p.Letrero), Is.True);
                Assert.That(gramatica.Vincular(), Is.True);
                Assert.That(gramatica.Trazar(p.Letrero, p.Cosa), Is.True);
                Assert.That(gramatica.Trazar(p.Cosa, p.QuienLoUsa), Is.True);
                Assert.That(gramatica.Proponer(p.Formas[0], p.Cosa, p.QuienLoUsa), Is.True);
                Assert.That(gramatica.Soltar(out var res), Is.True);
                Assert.That(res.Resiste, Is.True);
            }
            Assert.That(gramatica.SignosRehechos.Count, Is.EqualTo(4));
        }

        void AbrirVinculos(PuestoDelMercado puesto)
        {
            Assert.That(gramatica.Encuadrar(puesto.Letrero), Is.True);
            Assert.That(gramatica.Vincular(), Is.True);
        }

        void TrazarEnCadena(PuestoDelMercado puesto)
        {
            Assert.That(gramatica.Trazar(puesto.Letrero, puesto.Cosa), Is.True);
            Assert.That(gramatica.Trazar(puesto.Cosa, puesto.QuienLoUsa), Is.True);
        }
    }
}
