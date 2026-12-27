using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PortSemblant.Gramatica
{
    public enum PasoDelSigno { SinEncuadre, Encuadrar, Vincular, Proponer, EsperandoApartarse }
    public enum FirmezaDelVinculo { Debil, Firme }

    public sealed class GramaticaDelSigno
    {
        readonly HashSet<ElementoDelCuadro> elementos = new();
        readonly List<(Signo Signo, Cosa Cosa, Persona Persona)> usos = new();
        readonly Dictionary<Signo, ReglaDeSigno> reglas = new();
        readonly List<Vinculo> vinculos = new();
        readonly Dictionary<Signo, ResultadoDeSoltar> signosRehechos = new();

        Propuesta propuesta;
        ResultadoDeSoltar relecturaPrevia;
        ReglaDeSigno reglaRelectura;
        ElementoDelCuadro origenExtremoAbierto;

        public PasoDelSigno Paso { get; private set; }
        public Signo SignoEncuadrado { get; private set; }
        public Propuesta PropuestaActual => propuesta;
        public bool EstaEnRelectura => relecturaPrevia != null;
        public bool EstaEsperandoApartarse => Paso == PasoDelSigno.EsperandoApartarse;
        public bool TieneExtremoAbierto => origenExtremoAbierto != null;
        public ElementoDelCuadro OrigenExtremoAbierto => origenExtremoAbierto;
        public IReadOnlyList<Vinculo> Vinculos { get; }
        public IReadOnlyDictionary<Signo, ResultadoDeSoltar> SignosRehechos { get; }

        public ReglaDeSigno ReglaActual
        {
            get
            {
                if (SignoEncuadrado == null) return null;
                if (reglaRelectura != null && reglaRelectura.Signo == SignoEncuadrado) return reglaRelectura;
                return reglas.TryGetValue(SignoEncuadrado, out var r) ? r : null;
            }
        }

        public int HuellasAlcanzadas => HuellasAlcanzadasEnOrden(ReglaActual);
        public bool RastroCompleto => EsRastroCompleto(ReglaActual);

        public GramaticaDelSigno(
            IEnumerable<ElementoDelCuadro> elementosDelCuadro,
            IEnumerable<(Signo Signo, Cosa Cosa, Persona Persona)> usosDelSigno)
            : this(elementosDelCuadro, usosDelSigno, null)
        {
        }

        public GramaticaDelSigno(
            IEnumerable<ElementoDelCuadro> elementosDelCuadro,
            IEnumerable<(Signo Signo, Cosa Cosa, Persona Persona)> usosDelSigno,
            IEnumerable<ReglaDeSigno> reglasDeSignos)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var elemento in elementosDelCuadro)
            {
                if (elemento == null || !ids.Add(elemento.Id))
                    throw new ArgumentException("Cada elemento del cuadro necesita un identificador distinto.", nameof(elementosDelCuadro));
                elementos.Add(elemento);
            }

            if (reglasDeSignos != null)
            {
                foreach (var regla in reglasDeSignos)
                {
                    if (regla == null) continue;
                    ValidarRegla(regla);
                    reglas[regla.Signo] = regla;
                }
            }

            foreach (var uso in usosDelSigno)
            {
                bool permiteSinCosa = uso.Signo != null && reglas.TryGetValue(uso.Signo, out var r) && !r.RequiereCosa;
                if (!elementos.Contains(uso.Signo) ||
                    (uso.Cosa == null ? !permiteSinCosa : !elementos.Contains(uso.Cosa)) ||
                    !elementos.Contains(uso.Persona))
                {
                    throw new ArgumentException("El uso debe reunir elementos del mismo cuadro.", nameof(usosDelSigno));
                }
                usos.Add(uso);
            }

            Vinculos = vinculos.AsReadOnly();
            SignosRehechos = new ReadOnlyDictionary<Signo, ResultadoDeSoltar>(signosRehechos);
        }

        public bool Encuadrar(Signo signo)
        {
            if (Paso != PasoDelSigno.SinEncuadre || !elementos.Contains(signo) || signosRehechos.ContainsKey(signo))
                return false;

            SignoEncuadrado = signo;
            Paso = PasoDelSigno.Encuadrar;
            return true;
        }

        public bool Vincular()
        {
            if (Paso != PasoDelSigno.Encuadrar) return false;
            Paso = PasoDelSigno.Vincular;
            return true;
        }

        public bool Trazar(ElementoDelCuadro uno, ElementoDelCuadro otro)
        {
            if (Paso != PasoDelSigno.Vincular || !elementos.Contains(uno) || !elementos.Contains(otro) ||
                uno == otro || (uno is Signo && uno != SignoEncuadrado) || (otro is Signo && otro != SignoEncuadrado))
                return false;

            if ((uno is Huella && !EsElementoVisible(uno)) || (otro is Huella && !EsElementoVisible(otro)))
                return false;

            return AgregarVinculo(uno, otro);
        }

        public bool Borrar(ElementoDelCuadro uno, ElementoDelCuadro otro)
        {
            if (Paso != PasoDelSigno.Vincular) return false;
            int indice = IndiceDelVinculo(uno, otro);
            if (indice < 0) return false;
            vinculos.RemoveAt(indice);
            return true;
        }

        public bool DejarExtremoAbierto(ElementoDelCuadro origen)
        {
            ReglaDeSigno regla = ReglaActual;
            if (Paso != PasoDelSigno.Vincular || regla == null || !regla.PideVerbo(VerboDelSigno.Dudar))
                return false;
            if (origen == null || !elementos.Contains(origen) || origen is Persona)
                return false;
            if (origen is Signo && origen != SignoEncuadrado)
                return false;
            if (origen is Huella && !EsElementoVisible(origen))
                return false;

            origenExtremoAbierto = origen;
            return true;
        }

        public bool RetirarExtremoAbierto()
        {
            if (Paso != PasoDelSigno.Vincular || origenExtremoAbierto == null)
                return false;
            origenExtremoAbierto = null;
            return true;
        }

        public bool Distinguir(Signo otro, out (string Encuadrado, string Otro) diferencia)
        {
            diferencia = default;
            if (Paso != PasoDelSigno.Vincular || !elementos.Contains(otro) || otro == SignoEncuadrado ||
                string.IsNullOrWhiteSpace(SignoEncuadrado.Familia) || SignoEncuadrado.Familia != otro.Familia ||
                string.IsNullOrWhiteSpace(SignoEncuadrado.Rasgo) || string.IsNullOrWhiteSpace(otro.Rasgo) ||
                SignoEncuadrado.Rasgo == otro.Rasgo)
                return false;

            AgregarVinculo(SignoEncuadrado, otro);
            diferencia = (SignoEncuadrado.Rasgo, otro.Rasgo);
            return true;
        }

        public bool Proponer(string forma, Cosa cosa = null, Persona quienLaUsa = null)
        {
            if (Paso != PasoDelSigno.Vincular || (cosa != null && !elementos.Contains(cosa)) ||
                (quienLaUsa != null && !elementos.Contains(quienLaUsa)))
                return false;

            propuesta = new Propuesta(SignoEncuadrado, forma, cosa, quienLaUsa);
            Paso = PasoDelSigno.Proponer;
            return true;
        }

        public FirmezaDelVinculo Firmeza
        {
            get
            {
                if (SignoEncuadrado == null) return FirmezaDelVinculo.Debil;

                ReglaDeSigno regla = ReglaActual;
                if (!UsaReglaExtendida(regla))
                {
                    if (propuesta != null)
                        return Faltantes(propuesta) == Falta.Ninguna ? FirmezaDelVinculo.Firme : FirmezaDelVinculo.Debil;

                    foreach (var uso in usos)
                        if (uso.Signo == SignoEncuadrado && FaltantesEntreLosTres(uso.Cosa, uso.Persona) == Falta.Ninguna)
                            return FirmezaDelVinculo.Firme;

                    return FirmezaDelVinculo.Debil;
                }

                if (propuesta != null)
                    return FaltantesConRegla(propuesta, regla) == Falta.Ninguna
                        ? FirmezaDelVinculo.Firme
                        : FirmezaDelVinculo.Debil;

                if (regla.PideVerbo(VerboDelSigno.Dudar))
                {
                    foreach (var uso in usos)
                    {
                        if (uso.Signo != SignoEncuadrado) continue;
                        var prueba = new Propuesta(SignoEncuadrado, "forma", uso.Cosa, null);
                        if (FaltantesConRegla(prueba, regla) == Falta.Ninguna)
                            return FirmezaDelVinculo.Firme;
                    }
                    return FirmezaDelVinculo.Debil;
                }

                foreach (var uso in usos)
                {
                    if (uso.Signo != SignoEncuadrado) continue;
                    var prueba = new Propuesta(SignoEncuadrado, "forma", uso.Cosa, uso.Persona);
                    if (FaltantesConRegla(prueba, regla) == Falta.Ninguna)
                        return FirmezaDelVinculo.Firme;
                }
                return FirmezaDelVinculo.Debil;
            }
        }

        public bool Releer(Signo signo)
        {
            if (Paso != PasoDelSigno.SinEncuadre || !elementos.Contains(signo) || !signosRehechos.TryGetValue(signo, out var previa))
                return false;

            relecturaPrevia = previa;
            reglaRelectura = null;
            SignoEncuadrado = signo;
            Paso = PasoDelSigno.Encuadrar;
            return true;
        }

        public bool ReleerConRegla(Signo signo, ReglaDeSigno nuevaRegla)
        {
            if (nuevaRegla == null || nuevaRegla.Signo != signo) return false;
            if (Paso != PasoDelSigno.SinEncuadre || !elementos.Contains(signo) || !signosRehechos.TryGetValue(signo, out var previa))
                return false;

            ValidarRegla(nuevaRegla);
            relecturaPrevia = previa;
            reglaRelectura = nuevaRegla;
            SignoEncuadrado = signo;
            Paso = PasoDelSigno.Encuadrar;
            return true;
        }

        public bool RetirarPropuesta()
        {
            if (Paso != PasoDelSigno.Proponer && Paso != PasoDelSigno.EsperandoApartarse) return false;
            propuesta = null;
            Paso = PasoDelSigno.Vincular;
            return true;
        }

        public bool Abandonar()
        {
            if (Paso == PasoDelSigno.SinEncuadre) return false;
            if (relecturaPrevia != null && SignoEncuadrado != null)
                signosRehechos[SignoEncuadrado] = relecturaPrevia;

            relecturaPrevia = null;
            reglaRelectura = null;
            propuesta = null;
            origenExtremoAbierto = null;
            vinculos.Clear();
            SignoEncuadrado = null;
            Paso = PasoDelSigno.SinEncuadre;
            return true;
        }

        public bool RestaurarRehecho(
            Signo signo, string forma, Cosa cosa, Persona persona,
            IEnumerable<(ElementoDelCuadro Primero, ElementoDelCuadro Segundo)> vinculosGuardados = null)
        {
            if (signo == null || !elementos.Contains(signo) || string.IsNullOrWhiteSpace(forma)) return false;
            if (persona == null || !elementos.Contains(persona)) return false;
            if (cosa != null && !elementos.Contains(cosa)) return false;

            ReglaDeSigno regla = reglas.TryGetValue(signo, out var r) ? r : null;
            bool usoValido = false;
            foreach (var uso in usos)
            {
                if (uso.Signo != signo || uso.Persona != persona) continue;
                bool coincideCosa = cosa == null
                    ? (uso.Cosa == null || (regla != null && !regla.RequiereCosa))
                    : (uso.Cosa == null || uso.Cosa == cosa);
                if (coincideCosa)
                {
                    if (cosa == null && uso.Cosa != null) cosa = uso.Cosa;
                    usoValido = true;
                    break;
                }
            }
            if (!usoValido) return false;

            var lista = new List<Vinculo>();
            var partes = new List<Parte>();
            var nombres = new List<Nombre>();
            if (vinculosGuardados != null)
            {
                foreach (var (uno, otro) in vinculosGuardados)
                {
                    if (uno == null || otro == null || uno == otro || !elementos.Contains(uno) || !elementos.Contains(otro)) continue;
                    lista.Add(new Vinculo(uno, otro));
                    if (uno is Parte p1 && !partes.Contains(p1)) partes.Add(p1);
                    if (otro is Parte p2 && !partes.Contains(p2)) partes.Add(p2);
                    if (uno is Nombre n1 && !nombres.Contains(n1)) nombres.Add(n1);
                    if (otro is Nombre n2 && !nombres.Contains(n2)) nombres.Add(n2);
                }
            }
            if (lista.Count == 0)
            {
                if (cosa != null)
                {
                    lista.Add(new Vinculo(signo, cosa));
                    if (regla == null || !regla.PideVerbo(VerboDelSigno.Dudar))
                        lista.Add(new Vinculo(cosa, persona));
                }
                else
                {
                    lista.Add(new Vinculo(signo, persona));
                }
            }

            if (regla != null)
            {
                if (regla.PideVerbo(VerboDelSigno.Desmontar) && partes.Count == 0)
                    for (int i = 0; i < Math.Min(regla.MinimoPartes, regla.Partes.Count); i++)
                        partes.Add(regla.Partes[i]);

                if (regla.PideVerbo(VerboDelSigno.Disputar) && nombres.Count == 0)
                    for (int i = 0; i < Math.Min(regla.MinimoNombresRespaldados, regla.Nombres.Count); i++)
                        nombres.Add(regla.Nombres[i]);
            }

            bool abierto = regla != null && regla.PideVerbo(VerboDelSigno.Dudar);
            var intento = new Propuesta(signo, forma, cosa, persona);
            signosRehechos[signo] = new ResultadoDeSoltar(intento, Falta.Ninguna, lista, partes, nombres, abierto);
            return true;
        }

        public void Reiniciar()
        {
            signosRehechos.Clear();
            vinculos.Clear();
            propuesta = null;
            relecturaPrevia = null;
            reglaRelectura = null;
            origenExtremoAbierto = null;
            SignoEncuadrado = null;
            Paso = PasoDelSigno.SinEncuadre;
        }

        public bool TieneVinculo(ElementoDelCuadro uno, ElementoDelCuadro otro) => HayVinculo(uno, otro);

        public bool EsElementoVisible(ElementoDelCuadro elemento)
        {
            if (SignoEncuadrado == null || elemento == null || !elementos.Contains(elemento)) return false;
            if (elemento is not Huella huella) return true;

            ReglaDeSigno regla = ReglaActual;
            if (regla == null || !regla.PideVerbo(VerboDelSigno.Rastrear) || regla.Huellas.Count == 0)
                return true;

            for (int i = 0; i < regla.Huellas.Count; i++)
                if (regla.Huellas[i] == huella)
                    return i <= HuellasAlcanzadasEnOrden(regla);

            return false;
        }

        public bool EstaParteUnida(Parte parte)
        {
            ReglaDeSigno regla = ReglaActual;
            if (parte == null || regla == null || !regla.PideVerbo(VerboDelSigno.Desmontar)) return false;
            return ObtenerPartesUnidas(regla).Contains(parte);
        }

        public IReadOnlyList<Parte> PartesUnidasActuales()
        {
            ReglaDeSigno regla = ReglaActual;
            if (regla == null || !regla.PideVerbo(VerboDelSigno.Desmontar))
                return Array.Empty<Parte>();
            return ObtenerPartesUnidas(regla).AsReadOnly();
        }

        public bool EstaNombreRespaldado(Nombre nombre)
        {
            ReglaDeSigno regla = ReglaActual;
            if (nombre == null || regla == null || !regla.PideVerbo(VerboDelSigno.Disputar)) return false;
            return ObtenerNombresRespaldados(regla).Contains(nombre);
        }

        public IReadOnlyList<Nombre> NombresRespaldadosActuales()
        {
            ReglaDeSigno regla = ReglaActual;
            if (regla == null || !regla.PideVerbo(VerboDelSigno.Disputar))
                return Array.Empty<Nombre>();
            return ObtenerNombresRespaldados(regla).AsReadOnly();
        }

        public bool TienePersonaAtadaEnDudarActual()
        {
            ReglaDeSigno regla = ReglaActual;
            return regla != null && regla.PideVerbo(VerboDelSigno.Dudar) && TienePersonaAtadaEnDudar(regla);
        }

        public bool PuedeDistinguir(Signo otro)
        {
            if (SignoEncuadrado == null || otro == null || !elementos.Contains(otro) || otro == SignoEncuadrado) return false;
            return !string.IsNullOrWhiteSpace(SignoEncuadrado.Familia) && SignoEncuadrado.Familia == otro.Familia &&
                   !string.IsNullOrWhiteSpace(SignoEncuadrado.Rasgo) && !string.IsNullOrWhiteSpace(otro.Rasgo) &&
                   SignoEncuadrado.Rasgo != otro.Rasgo;
        }

        /// <summary>
        /// Deduce la cosa y la persona vinculadas actualmente al signo encuadrado.
        /// Cuando hay dos personas válidas vinculadas, prevalece la que recibió el vínculo más reciente.
        /// </summary>
        public void EvaluarVinculosActuales(out Cosa cosaVinculada, out Persona personaVinculada)
        {
            cosaVinculada = null;
            personaVinculada = null;
            if (SignoEncuadrado == null) return;

            ReglaDeSigno regla = ReglaActual;
            if (UsaReglaExtendida(regla))
            {
                EvaluarVinculosConRegla(regla, out cosaVinculada, out personaVinculada);
                return;
            }

            // Primero busca un uso completo válido, prefiriendo la persona vinculada más tarde.
            int mejorOrden = -1;
            foreach (var uso in usos)
            {
                if (uso.Signo != SignoEncuadrado) continue;
                if (FaltantesEntreLosTres(uso.Cosa, uso.Persona) != Falta.Ninguna) continue;
                int orden = UltimoIndiceCon(uso.Persona);
                if (orden >= mejorOrden)
                {
                    mejorOrden = orden;
                    cosaVinculada = uso.Cosa;
                    personaVinculada = uso.Persona;
                }
            }
            if (mejorOrden >= 0) return;

            // Si aún es débil, extrae la cosa y persona conectadas para que Soltar señale exactamente qué faltó.
            int ordenCosa = -1;
            int ordenPersona = -1;
            for (int i = 0; i < vinculos.Count; i++)
            {
                Vinculo v = vinculos[i];
                ExtraerConectado(v.Primero, i, ref cosaVinculada, ref ordenCosa, ref personaVinculada, ref ordenPersona);
                ExtraerConectado(v.Segundo, i, ref cosaVinculada, ref ordenCosa, ref personaVinculada, ref ordenPersona);
            }
        }

        public bool Soltar(out ResultadoDeSoltar resultado)
        {
            resultado = null;
            if (Paso != PasoDelSigno.Proponer) return false;

            ReglaDeSigno regla = ReglaActual;
            Falta faltantes = UsaReglaExtendida(regla)
                ? FaltantesConRegla(propuesta, regla)
                : Faltantes(propuesta);

            // En Dudar, si el extremo queda abierto y firme, el jugador se aparta unos 3 m antes de que alguien lo tome.
            if (regla != null && regla.PideVerbo(VerboDelSigno.Dudar) && faltantes == Falta.Ninguna)
            {
                Paso = PasoDelSigno.EsperandoApartarse;
                return false;
            }

            List<Parte> partes = regla != null && regla.PideVerbo(VerboDelSigno.Desmontar) ? ObtenerPartesUnidas(regla) : null;
            List<Nombre> nombres = regla != null && regla.PideVerbo(VerboDelSigno.Disputar) ? ObtenerNombresRespaldados(regla) : null;
            resultado = new ResultadoDeSoltar(propuesta, faltantes, vinculos, partes, nombres, TieneExtremoAbierto);
            propuesta = null;

            if (resultado.Resiste)
            {
                if (reglaRelectura != null && SignoEncuadrado != null)
                    reglas[SignoEncuadrado] = reglaRelectura;
                signosRehechos[SignoEncuadrado] = resultado;
                relecturaPrevia = null;
                reglaRelectura = null;
                origenExtremoAbierto = null;
                vinculos.Clear();
                SignoEncuadrado = null;
                Paso = PasoDelSigno.SinEncuadre;
            }
            else
            {
                Paso = PasoDelSigno.Encuadrar;
            }

            return true;
        }

        /// <summary>
        /// Completa el paso de Dudar cuando la figura se aparta al menos <see cref="ReglaDeSigno.DistanciaApartarse"/>
        /// hacia un lado. Si permanece cerca, no ocurre nada ni hay castigo.
        /// </summary>
        public bool RegistrarApartarse(float distanciaMetros, int lado, out ResultadoDeSoltar resultado)
        {
            resultado = null;
            ReglaDeSigno regla = ReglaActual;
            if (Paso != PasoDelSigno.EsperandoApartarse || regla == null || !regla.PideVerbo(VerboDelSigno.Dudar) || propuesta == null)
                return false;
            if (distanciaMetros < regla.DistanciaApartarse)
                return false;

            Persona elegida = ResolverPersonaParaLado(regla, propuesta.Cosa, lado);
            if (elegida == null) return false;
            return CompletarDudarConPersona(regla, elegida, out resultado);
        }

        /// <summary>
        /// Completa el paso de Dudar cuando la figura se aparta y una persona concreta del uso toma el extremo abierto.
        /// </summary>
        public bool RegistrarApartarse(float distanciaMetros, Persona quienLoToma, out ResultadoDeSoltar resultado)
        {
            resultado = null;
            ReglaDeSigno regla = ReglaActual;
            if (Paso != PasoDelSigno.EsperandoApartarse || regla == null || !regla.PideVerbo(VerboDelSigno.Dudar) || propuesta == null)
                return false;
            if (distanciaMetros < regla.DistanciaApartarse || quienLoToma == null || !elementos.Contains(quienLoToma))
                return false;
            if (!TieneUsoParaRegla(propuesta.Cosa, quienLoToma, regla))
                return false;

            return CompletarDudarConPersona(regla, quienLoToma, out resultado);
        }

        bool CompletarDudarConPersona(ReglaDeSigno regla, Persona elegida, out ResultadoDeSoltar resultado)
        {
            List<Parte> partes = regla.PideVerbo(VerboDelSigno.Desmontar) ? ObtenerPartesUnidas(regla) : null;
            List<Nombre> nombres = regla.PideVerbo(VerboDelSigno.Disputar) ? ObtenerNombresRespaldados(regla) : null;

            var propuestaFinal = new Propuesta(SignoEncuadrado, propuesta.Forma, propuesta.Cosa, elegida);
            resultado = new ResultadoDeSoltar(propuestaFinal, Falta.Ninguna, vinculos, partes, nombres, conExtremoAbierto: true);

            if (reglaRelectura != null && SignoEncuadrado != null)
                reglas[SignoEncuadrado] = reglaRelectura;
            signosRehechos[SignoEncuadrado] = resultado;
            relecturaPrevia = null;
            reglaRelectura = null;
            propuesta = null;
            origenExtremoAbierto = null;
            vinculos.Clear();
            SignoEncuadrado = null;
            Paso = PasoDelSigno.SinEncuadre;
            return true;
        }

        Persona ResolverPersonaParaLado(ReglaDeSigno regla, Cosa cosa, int lado)
        {
            Persona porLado = regla.BuscarCandidatoPorLado(lado);
            if (porLado != null && TieneUsoParaRegla(cosa, porLado, regla))
                return porLado;

            var candidatas = new List<Persona>();
            foreach (var uso in usos)
            {
                if (uso.Signo != SignoEncuadrado) continue;
                if (cosa != null && uso.Cosa != null && uso.Cosa != cosa) continue;
                if (!candidatas.Contains(uso.Persona)) candidatas.Add(uso.Persona);
            }
            if (candidatas.Count == 0) return null;
            if (lado > 0 && candidatas.Count > 1) return candidatas[1];
            return candidatas[0];
        }

        static bool UsaReglaExtendida(ReglaDeSigno regla)
        {
            if (regla == null) return false;
            return regla.VerboPrincipal != VerboDelSigno.Distinguir || regla.VerbosAdicionales.Count > 0;
        }

        void ValidarRegla(ReglaDeSigno regla)
        {
            if (!elementos.Contains(regla.Signo))
                throw new ArgumentException("La regla debe pertenecer a un signo del cuadro.", nameof(regla));
            foreach (Huella h in regla.Huellas)
                if (!elementos.Contains(h))
                    throw new ArgumentException("Cada huella de la regla debe existir en el cuadro.", nameof(regla));
            if (regla.CosaDelRastro != null && !elementos.Contains(regla.CosaDelRastro))
                throw new ArgumentException("La cosa del rastro debe existir en el cuadro.", nameof(regla));
            foreach (Parte p in regla.Partes)
                if (!elementos.Contains(p))
                    throw new ArgumentException("Cada parte de la regla debe existir en el cuadro.", nameof(regla));
            foreach (Nombre n in regla.Nombres)
                if (!elementos.Contains(n))
                    throw new ArgumentException("Cada nombre de la regla debe existir en el cuadro.", nameof(regla));
            foreach (var par in regla.Respaldos)
                if (!elementos.Contains(par.Nombre) || !elementos.Contains(par.Respaldo))
                    throw new ArgumentException("Cada respaldo debe unir elementos del cuadro.", nameof(regla));
            foreach (var c in regla.CandidatosPorLado)
                if (!elementos.Contains(c.Persona))
                    throw new ArgumentException("Cada persona candidata de dudar debe existir en el cuadro.", nameof(regla));
        }

        int HuellasAlcanzadasEnOrden(ReglaDeSigno regla)
        {
            if (regla == null || regla.Huellas.Count == 0 || SignoEncuadrado == null) return 0;
            ElementoDelCuadro previo = regla.Signo;
            int alcanzadas = 0;
            for (int i = 0; i < regla.Huellas.Count; i++)
            {
                if (HayVinculo(previo, regla.Huellas[i]))
                {
                    alcanzadas++;
                    previo = regla.Huellas[i];
                }
                else
                {
                    break;
                }
            }
            return alcanzadas;
        }

        bool EsRastroCompleto(ReglaDeSigno regla) =>
            regla != null && regla.PideVerbo(VerboDelSigno.Rastrear) &&
            regla.Huellas.Count > 0 && HuellasAlcanzadasEnOrden(regla) == regla.Huellas.Count;

        bool EsCosaValidaParaRastro(ReglaDeSigno regla, Cosa cosa)
        {
            if (cosa == null) return false;
            if (regla.CosaDelRastro != null) return cosa == regla.CosaDelRastro;
            foreach (var uso in usos)
                if (uso.Signo == SignoEncuadrado && uso.Cosa == cosa)
                    return true;
            return false;
        }

        HashSet<ElementoDelCuadro> AlcanzablesDesdeSigno(ReglaDeSigno regla, bool excluirPersonas)
        {
            var visitados = new HashSet<ElementoDelCuadro>();
            if (SignoEncuadrado == null) return visitados;

            var cola = new Queue<ElementoDelCuadro>();
            visitados.Add(SignoEncuadrado);
            cola.Enqueue(SignoEncuadrado);

            bool rastroCompleto = EsRastroCompleto(regla);
            Huella ultimaHuella = rastroCompleto ? regla.Huellas[regla.Huellas.Count - 1] : null;

            while (cola.Count > 0)
            {
                ElementoDelCuadro actual = cola.Dequeue();

                // Al llegar a la última huella, la cosa del rastro queda unida automáticamente.
                if (ultimaHuella != null && actual == ultimaHuella)
                {
                    if (regla.CosaDelRastro != null)
                    {
                        if (visitados.Add(regla.CosaDelRastro)) cola.Enqueue(regla.CosaDelRastro);
                    }
                    else
                    {
                        foreach (var uso in usos)
                            if (uso.Signo == SignoEncuadrado && uso.Cosa != null && visitados.Add(uso.Cosa))
                                cola.Enqueue(uso.Cosa);
                    }
                }

                for (int i = 0; i < vinculos.Count; i++)
                {
                    ElementoDelCuadro vecino = null;
                    if (vinculos[i].Primero == actual) vecino = vinculos[i].Segundo;
                    else if (vinculos[i].Segundo == actual) vecino = vinculos[i].Primero;
                    if (vecino == null) continue;
                    if (vecino is Signo && vecino != SignoEncuadrado) continue;
                    if (excluirPersonas && vecino is Persona) continue;
                    if (visitados.Add(vecino)) cola.Enqueue(vecino);
                }
            }

            return visitados;
        }

        List<Parte> ObtenerPartesUnidas(ReglaDeSigno regla)
        {
            var resultado = new List<Parte>();
            if (regla == null || regla.Partes.Count == 0 || SignoEncuadrado == null) return resultado;

            bool excluirPersonas = regla.PideVerbo(VerboDelSigno.Dudar);
            HashSet<ElementoDelCuadro> alcanzables = AlcanzablesDesdeSigno(regla, excluirPersonas);
            for (int i = 0; i < regla.Partes.Count; i++)
                if (alcanzables.Contains(regla.Partes[i]))
                    resultado.Add(regla.Partes[i]);

            return resultado;
        }

        List<Nombre> ObtenerNombresRespaldados(ReglaDeSigno regla)
        {
            var resultado = new List<Nombre>();
            if (regla == null || regla.Nombres.Count == 0 || SignoEncuadrado == null) return resultado;

            HashSet<ElementoDelCuadro> alcanzables = AlcanzablesDesdeSigno(regla, excluirPersonas: false);
            for (int i = 0; i < regla.Nombres.Count; i++)
            {
                Nombre nombre = regla.Nombres[i];
                if (!alcanzables.Contains(nombre)) continue;

                bool respaldado = false;
                for (int v = 0; v < vinculos.Count; v++)
                {
                    Persona p = null;
                    if (vinculos[v].Primero == nombre && vinculos[v].Segundo is Persona p2) p = p2;
                    else if (vinculos[v].Segundo == nombre && vinculos[v].Primero is Persona p1) p = p1;
                    if (p != null && regla.EsRespaldoValido(nombre, p))
                    {
                        respaldado = true;
                        break;
                    }
                }
                if (respaldado) resultado.Add(nombre);
            }

            return resultado;
        }

        bool TienePersonaAtadaEnDudar(ReglaDeSigno regla)
        {
            bool combinaDisputar = regla.PideVerbo(VerboDelSigno.Disputar);
            for (int i = 0; i < vinculos.Count; i++)
            {
                ElementoDelCuadro a = vinculos[i].Primero;
                ElementoDelCuadro b = vinculos[i].Segundo;
                if (EsAtaduraProhibidaEnDudar(a, b, regla, combinaDisputar) ||
                    EsAtaduraProhibidaEnDudar(b, a, regla, combinaDisputar))
                    return true;
            }
            return false;
        }

        bool EsAtaduraProhibidaEnDudar(ElementoDelCuadro posiblePersona, ElementoDelCuadro otro, ReglaDeSigno regla, bool combinaDisputar)
        {
            if (posiblePersona is not Persona persona) return false;
            if (!combinaDisputar) return true;
            // Si combina Dudar con Disputar, se permite respaldar un nombre, pero nunca atar el uso o el resto del signo.
            if (otro is Nombre nombre && regla.EsRespaldoValido(nombre, persona) && !EsPersonaDeUso(persona))
                return false;
            return true;
        }

        bool EsPersonaDeUso(Persona persona)
        {
            foreach (var uso in usos)
                if (uso.Signo == SignoEncuadrado && uso.Persona == persona)
                    return true;
            return false;
        }

        Falta FaltantesConRegla(Propuesta intento, ReglaDeSigno regla)
        {
            Falta faltantes = Falta.Ninguna;

            if (string.IsNullOrWhiteSpace(intento.Forma))
                faltantes |= Falta.Forma;

            bool pideRastrear = regla.PideVerbo(VerboDelSigno.Rastrear) && regla.Huellas.Count > 0;
            bool rastroCompleto = pideRastrear && EsRastroCompleto(regla);
            if (pideRastrear && !rastroCompleto)
                faltantes |= Falta.Huella;

            if (regla.PideVerbo(VerboDelSigno.Desmontar) && ObtenerPartesUnidas(regla).Count < regla.MinimoPartes)
                faltantes |= Falta.Parte;

            if (regla.PideVerbo(VerboDelSigno.Disputar) && ObtenerNombresRespaldados(regla).Count < regla.MinimoNombresRespaldados)
                faltantes |= Falta.Respaldo;

            bool pideDudar = regla.PideVerbo(VerboDelSigno.Dudar);
            HashSet<ElementoDelCuadro> alcanzables = AlcanzablesDesdeSigno(regla, excluirPersonas: pideDudar);

            if (regla.RequiereCosa)
            {
                if (pideRastrear)
                {
                    if (rastroCompleto && (intento.Cosa == null || !EsCosaValidaParaRastro(regla, intento.Cosa)))
                        faltantes |= Falta.Cosa;
                }
                else
                {
                    if (intento.Cosa == null || !alcanzables.Contains(intento.Cosa))
                        faltantes |= Falta.Cosa;
                }
            }

            if (pideDudar)
            {
                if (TienePersonaAtadaEnDudar(regla) || intento.QuienLaUsa != null)
                {
                    faltantes |= Falta.ExtremoAtado;
                }
                else if (!TieneExtremoAbierto || !alcanzables.Contains(origenExtremoAbierto))
                {
                    faltantes |= Falta.QuienLaUsa;
                }

                if (intento.Cosa != null && !ExisteUsoConCosa(intento.Cosa))
                    faltantes |= Falta.Cosa;
            }
            else
            {
                bool personaConectada = intento.QuienLaUsa != null && alcanzables.Contains(intento.QuienLaUsa);
                if (!personaConectada || !TieneUsoParaRegla(intento.Cosa, intento.QuienLaUsa, regla))
                    faltantes |= Falta.QuienLaUsa;
            }

            return faltantes;
        }

        bool ExisteUsoConCosa(Cosa cosa)
        {
            foreach (var uso in usos)
                if (uso.Signo == SignoEncuadrado && (uso.Cosa == null || uso.Cosa == cosa))
                    return true;
            return false;
        }

        bool TieneUsoParaRegla(Cosa cosa, Persona persona, ReglaDeSigno regla)
        {
            if (persona == null) return false;
            foreach (var uso in usos)
            {
                if (uso.Signo != SignoEncuadrado || uso.Persona != persona) continue;
                if (uso.Cosa == null) return true;
                if (cosa == null && !regla.RequiereCosa) return true;
                if (cosa == null || uso.Cosa == cosa) return true;
            }
            return false;
        }

        void EvaluarVinculosConRegla(ReglaDeSigno regla, out Cosa cosaVinculada, out Persona personaVinculada)
        {
            cosaVinculada = null;
            personaVinculada = null;

            bool pideDudar = regla.PideVerbo(VerboDelSigno.Dudar);
            bool rastroCompleto = EsRastroCompleto(regla);
            HashSet<ElementoDelCuadro> alcanzables = AlcanzablesDesdeSigno(regla, excluirPersonas: pideDudar);

            if (pideDudar)
            {
                if (rastroCompleto)
                {
                    cosaVinculada = regla.CosaDelRastro ?? PrimeraCosaDeUso();
                }
                else
                {
                    foreach (var uso in usos)
                    {
                        if (uso.Signo == SignoEncuadrado && uso.Cosa != null && alcanzables.Contains(uso.Cosa))
                        {
                            cosaVinculada = uso.Cosa;
                            break;
                        }
                    }
                }

                if (TienePersonaAtadaEnDudar(regla))
                {
                    bool combinaDisputar = regla.PideVerbo(VerboDelSigno.Disputar);
                    for (int i = vinculos.Count - 1; i >= 0; i--)
                    {
                        if (EsAtaduraProhibidaEnDudar(vinculos[i].Primero, vinculos[i].Segundo, regla, combinaDisputar) &&
                            vinculos[i].Primero is Persona p1)
                        {
                            personaVinculada = p1;
                            break;
                        }
                        if (EsAtaduraProhibidaEnDudar(vinculos[i].Segundo, vinculos[i].Primero, regla, combinaDisputar) &&
                            vinculos[i].Segundo is Persona p2)
                        {
                            personaVinculada = p2;
                            break;
                        }
                    }
                }
                return;
            }

            // Busca primero un uso cuyo vínculo con la persona sea válido y conectado (prefiriendo la más reciente).
            int mejorOrden = -1;
            foreach (var uso in usos)
            {
                if (uso.Signo != SignoEncuadrado) continue;
                if (!alcanzables.Contains(uso.Persona)) continue;

                bool cosaOk = !regla.RequiereCosa || uso.Cosa == null ||
                              (rastroCompleto && EsCosaValidaParaRastro(regla, uso.Cosa)) ||
                              alcanzables.Contains(uso.Cosa);
                if (!cosaOk) continue;

                int orden = UltimoIndiceCon(uso.Persona);
                if (orden >= mejorOrden)
                {
                    mejorOrden = orden;
                    cosaVinculada = uso.Cosa;
                    personaVinculada = uso.Persona;
                }
            }
            if (mejorOrden >= 0) return;

            // Si aún es débil, extrae la mejor cosa y persona conectadas para informar el hueco exacto al soltar.
            if (rastroCompleto)
                cosaVinculada = regla.CosaDelRastro ?? PrimeraCosaDeUso();

            int ordenCosa = -1;
            int ordenPersona = -1;
            for (int i = 0; i < vinculos.Count; i++)
            {
                ElementoDelCuadro[] extremos = { vinculos[i].Primero, vinculos[i].Segundo };
                for (int e = 0; e < 2; e++)
                {
                    if (extremos[e] is Cosa c && cosaVinculada == null)
                    {
                        int puntaje = (alcanzables.Contains(c) ? 1000 : 0) + (ExisteUsoConCosa(c) ? 500 : 0) + i;
                        if (puntaje > ordenCosa) { ordenCosa = puntaje; cosaVinculada = c; }
                    }
                    else if (extremos[e] is Persona p)
                    {
                        bool esUso = EsPersonaDeUso(p);
                        if (regla.PideVerbo(VerboDelSigno.Disputar) && !esUso && regla.EsRespaldoDeAlgunNombre(p))
                            continue;
                        int puntaje = (alcanzables.Contains(p) ? 1000 : 0) + (esUso ? 500 : 0) + i;
                        if (puntaje > ordenPersona) { ordenPersona = puntaje; personaVinculada = p; }
                    }
                }
            }
        }

        Cosa PrimeraCosaDeUso()
        {
            foreach (var uso in usos)
                if (uso.Signo == SignoEncuadrado && uso.Cosa != null)
                    return uso.Cosa;
            return null;
        }

        int UltimoIndiceCon(ElementoDelCuadro objetivo)
        {
            for (int i = vinculos.Count - 1; i >= 0; i--)
                if (vinculos[i].Primero == objetivo || vinculos[i].Segundo == objetivo)
                    return i;
            return -1;
        }

        void ExtraerConectado(
            ElementoDelCuadro candidato, int indice,
            ref Cosa mejorCosa, ref int ordenCosa,
            ref Persona mejorPersona, ref int ordenPersona)
        {
            if (candidato is Cosa cosa)
            {
                bool perteneceUso = false;
                foreach (var u in usos)
                    if (u.Signo == SignoEncuadrado && u.Cosa == cosa) { perteneceUso = true; break; }
                bool conectado = HayVinculo(SignoEncuadrado, cosa);
                if (!conectado)
                {
                    for (int i = 0; i < vinculos.Count; i++)
                    {
                        if (vinculos[i].Primero == cosa && vinculos[i].Segundo is Persona p && HayVinculo(SignoEncuadrado, p)) { conectado = true; break; }
                        if (vinculos[i].Segundo == cosa && vinculos[i].Primero is Persona p2 && HayVinculo(SignoEncuadrado, p2)) { conectado = true; break; }
                    }
                }
                int puntaje = (conectado ? 1000 : 0) + (perteneceUso ? 500 : 0) + indice;
                if (puntaje > ordenCosa)
                {
                    ordenCosa = puntaje;
                    mejorCosa = cosa;
                }
            }
            else if (candidato is Persona persona)
            {
                bool perteneceUso = false;
                foreach (var u in usos)
                    if (u.Signo == SignoEncuadrado && u.Persona == persona) { perteneceUso = true; break; }
                bool conectado = HayVinculo(SignoEncuadrado, persona);
                if (!conectado)
                {
                    for (int i = 0; i < vinculos.Count; i++)
                    {
                        if (vinculos[i].Primero == persona && vinculos[i].Segundo is Cosa c && HayVinculo(SignoEncuadrado, c)) { conectado = true; break; }
                        if (vinculos[i].Segundo == persona && vinculos[i].Primero is Cosa c2 && HayVinculo(SignoEncuadrado, c2)) { conectado = true; break; }
                    }
                }
                int puntaje = (conectado ? 1000 : 0) + (perteneceUso ? 500 : 0) + indice;
                if (puntaje > ordenPersona)
                {
                    ordenPersona = puntaje;
                    mejorPersona = persona;
                }
            }
        }

        bool AgregarVinculo(ElementoDelCuadro uno, ElementoDelCuadro otro)
        {
            if (HayVinculo(uno, otro)) return false;
            vinculos.Add(new Vinculo(uno, otro));
            return true;
        }

        int IndiceDelVinculo(ElementoDelCuadro uno, ElementoDelCuadro otro)
        {
            for (int i = 0; i < vinculos.Count; i++)
                if (vinculos[i].Une(uno, otro)) return i;
            return -1;
        }

        bool HayVinculo(ElementoDelCuadro uno, ElementoDelCuadro otro) => IndiceDelVinculo(uno, otro) >= 0;

        Falta Faltantes(Propuesta intento)
        {
            Falta faltantes = FaltantesEntreLosTres(intento.Cosa, intento.QuienLaUsa);
            if (string.IsNullOrWhiteSpace(intento.Forma)) faltantes |= Falta.Forma;
            if (!TieneUso(intento.Cosa, intento.QuienLaUsa)) faltantes |= Falta.QuienLaUsa;
            return faltantes;
        }

        bool TieneUso(Cosa cosa, Persona persona)
        {
            foreach (var uso in usos)
                if (uso.Signo == SignoEncuadrado && uso.Persona == persona && (cosa == null || uso.Cosa == cosa))
                    return true;
            return false;
        }

        Falta FaltantesEntreLosTres(Cosa cosa, Persona persona)
        {
            // La propuesta debe sostenerse en sus tres elementos. Un signo vecino solo aporta su diferencia.
            bool signoConCosa = HayVinculo(SignoEncuadrado, cosa);
            bool signoConPersona = HayVinculo(SignoEncuadrado, persona);
            bool cosaConPersona = HayVinculo(cosa, persona);

            Falta faltantes = Falta.Ninguna;
            if (!signoConCosa && !(signoConPersona && cosaConPersona)) faltantes |= Falta.Cosa;
            if (!signoConPersona && !(signoConCosa && cosaConPersona)) faltantes |= Falta.QuienLaUsa;

            return faltantes;
        }
    }
}
