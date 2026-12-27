using System;
using System.Collections.Generic;

namespace PortSemblant.Gramatica
{
    /// <summary>
    /// Reglas específicas de los verbos que exige un signo (huellas ordenadas, partes omitidas,
    /// nombres respaldados o extremo abierto). Toda comprobación vive en <see cref="GramaticaDelSigno"/>.
    /// </summary>
    public sealed class ReglaDeSigno
    {
        readonly HashSet<VerboDelSigno> verbos = new();

        public Signo Signo { get; }
        public VerboDelSigno VerboPrincipal { get; }
        public IReadOnlyList<VerboDelSigno> VerbosAdicionales { get; }
        public IReadOnlyList<Huella> Huellas { get; }
        public Cosa CosaDelRastro { get; }
        public IReadOnlyList<Parte> Partes { get; }
        public int MinimoPartes { get; }
        public IReadOnlyList<Nombre> Nombres { get; }
        public IReadOnlyList<(Nombre Nombre, Persona Respaldo)> Respaldos { get; }
        public int MinimoNombresRespaldados { get; }
        public float DistanciaApartarse { get; }
        public IReadOnlyList<(int Lado, Persona Persona)> CandidatosPorLado { get; }
        public bool RequiereCosaExplicita { get; }

        public ReglaDeSigno(
            Signo signo,
            VerboDelSigno verboPrincipal,
            IEnumerable<VerboDelSigno> verbosAdicionales = null,
            IEnumerable<Huella> huellas = null,
            Cosa cosaDelRastro = null,
            IEnumerable<Parte> partes = null,
            int minimoPartes = 2,
            IEnumerable<Nombre> nombres = null,
            IEnumerable<(Nombre Nombre, Persona Respaldo)> respaldos = null,
            int minimoNombresRespaldados = 2,
            float distanciaApartarse = 3f,
            IEnumerable<(int Lado, Persona Persona)> candidatosPorLado = null,
            bool requiereCosaExplicita = false)
        {
            Signo = signo ?? throw new ArgumentNullException(nameof(signo));
            VerboPrincipal = verboPrincipal;
            verbos.Add(verboPrincipal);

            var listaAdic = new List<VerboDelSigno>();
            if (verbosAdicionales != null)
            {
                foreach (VerboDelSigno v in verbosAdicionales)
                {
                    if (verbos.Add(v)) listaAdic.Add(v);
                }
            }
            VerbosAdicionales = listaAdic.AsReadOnly();

            var listaHuellas = new List<Huella>();
            if (huellas != null)
            {
                foreach (Huella h in huellas)
                    if (h != null && !listaHuellas.Contains(h))
                        listaHuellas.Add(h);
            }
            Huellas = listaHuellas.AsReadOnly();
            CosaDelRastro = cosaDelRastro;

            var listaPartes = new List<Parte>();
            if (partes != null)
            {
                foreach (Parte p in partes)
                    if (p != null && !listaPartes.Contains(p))
                        listaPartes.Add(p);
            }
            Partes = listaPartes.AsReadOnly();
            MinimoPartes = Math.Max(1, minimoPartes);

            var listaNombres = new List<Nombre>();
            if (nombres != null)
            {
                foreach (Nombre n in nombres)
                    if (n != null && !listaNombres.Contains(n))
                        listaNombres.Add(n);
            }
            Nombres = listaNombres.AsReadOnly();

            var listaRespaldos = new List<(Nombre, Persona)>();
            if (respaldos != null)
            {
                foreach (var par in respaldos)
                    if (par.Nombre != null && par.Respaldo != null)
                        listaRespaldos.Add(par);
            }
            Respaldos = listaRespaldos.AsReadOnly();
            MinimoNombresRespaldados = Math.Max(1, minimoNombresRespaldados);

            DistanciaApartarse = distanciaApartarse > 0.1f ? distanciaApartarse : 3f;

            var listaCandidatos = new List<(int, Persona)>();
            if (candidatosPorLado != null)
            {
                foreach (var c in candidatosPorLado)
                    if (c.Persona != null)
                        listaCandidatos.Add(c);
            }
            CandidatosPorLado = listaCandidatos.AsReadOnly();
            RequiereCosaExplicita = requiereCosaExplicita;
        }

        public bool PideVerbo(VerboDelSigno verbo) => verbos.Contains(verbo);

        public bool RequiereCosa
        {
            get
            {
                if (RequiereCosaExplicita) return true;
                if (PideVerbo(VerboDelSigno.Rastrear) || PideVerbo(VerboDelSigno.Dudar)) return true;
                return !PideVerbo(VerboDelSigno.Desmontar) && !PideVerbo(VerboDelSigno.Disputar);
            }
        }

        public bool EsRespaldoValido(Nombre nombre, Persona persona)
        {
            if (nombre == null || persona == null) return false;
            bool tieneRestriccionParaNombre = false;
            for (int i = 0; i < Respaldos.Count; i++)
            {
                if (Respaldos[i].Nombre == nombre)
                {
                    tieneRestriccionParaNombre = true;
                    if (Respaldos[i].Respaldo == persona) return true;
                }
            }
            // Si el signo no restringió qué persona respalda a ese nombre, cualquier persona distinta sirve.
            return !tieneRestriccionParaNombre;
        }

        public bool EsRespaldoDeAlgunNombre(Persona persona)
        {
            if (persona == null) return false;
            for (int i = 0; i < Respaldos.Count; i++)
                if (Respaldos[i].Respaldo == persona)
                    return true;
            return false;
        }

        public Persona BuscarCandidatoPorLado(int lado)
        {
            if (CandidatosPorLado.Count == 0) return null;
            int signoLado = lado < 0 ? -1 : lado > 0 ? 1 : 0;
            if (signoLado != 0)
            {
                for (int i = 0; i < CandidatosPorLado.Count; i++)
                {
                    int cl = CandidatosPorLado[i].Lado < 0 ? -1 : CandidatosPorLado[i].Lado > 0 ? 1 : 0;
                    if (cl == signoLado) return CandidatosPorLado[i].Persona;
                }
            }
            return CandidatosPorLado[0].Persona;
        }
    }
}
