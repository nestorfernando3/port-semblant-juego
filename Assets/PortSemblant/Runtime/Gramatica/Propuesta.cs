using System;
using System.Collections.Generic;

namespace PortSemblant.Gramatica
{
    public sealed class Propuesta
    {
        public Signo Signo { get; }
        public string Forma { get; }
        public Cosa Cosa { get; }
        public Persona QuienLaUsa { get; }

        internal Propuesta(Signo signo, string forma, Cosa cosa, Persona quienLaUsa)
        {
            Signo = signo;
            Forma = forma;
            Cosa = cosa;
            QuienLaUsa = quienLaUsa;
        }
    }

    [Flags]
    public enum Falta
    {
        Ninguna = 0,
        Forma = 1,
        Cosa = 2,
        QuienLaUsa = 4,
        Huella = 8,
        Parte = 16,
        Respaldo = 32,
        ExtremoAtado = 64,
    }

    public sealed class ResultadoDeSoltar
    {
        public Propuesta Propuesta { get; }
        public Falta Faltantes { get; }
        public bool Resiste => Faltantes == Falta.Ninguna;
        public string Paleta => Resiste ? Propuesta.QuienLaUsa?.Paleta : null;
        public IReadOnlyList<Vinculo> Vinculos { get; }
        public IReadOnlyList<Parte> PartesUnidas { get; }
        public IReadOnlyList<Nombre> NombresRespaldados { get; }
        public bool ConExtremoAbierto { get; }

        internal ResultadoDeSoltar(
            Propuesta propuesta,
            Falta faltantes,
            List<Vinculo> vinculos,
            List<Parte> partesUnidas = null,
            List<Nombre> nombresRespaldados = null,
            bool conExtremoAbierto = false)
        {
            Propuesta = propuesta;
            Faltantes = faltantes;
            Vinculos = Array.AsReadOnly(vinculos.ToArray());
            PartesUnidas = Array.AsReadOnly(partesUnidas != null ? partesUnidas.ToArray() : Array.Empty<Parte>());
            NombresRespaldados = Array.AsReadOnly(nombresRespaldados != null ? nombresRespaldados.ToArray() : Array.Empty<Nombre>());
            ConExtremoAbierto = conExtremoAbierto;
        }
    }
}
