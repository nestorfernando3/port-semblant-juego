using System;
using System.Collections.Generic;

namespace PortSemblant.Gramatica
{
    public sealed class PuestoDelMercado
    {
        public Signo Letrero { get; }
        public Cosa Cosa { get; }
        public Persona QuienLoUsa { get; }
        public IReadOnlyList<string> Formas { get; }

        internal PuestoDelMercado(string id, string rasgo, string cosa, string persona, string primeraForma, string segundaForma)
        {
            Letrero = new Signo(id, "letrero-impreso-de-pescado", rasgo);
            Cosa = new Cosa(cosa);
            QuienLoUsa = new Persona(persona, id);
            Formas = Array.AsReadOnly(new[] { primeraForma, segundaForma });
        }
    }

    public sealed class PuestosDelMercado
    {
        public IReadOnlyList<PuestoDelMercado> Puestos { get; } = Array.AsReadOnly(new PuestoDelMercado[]
        {
            new("seco", "Seca el pescado", "pescado-seco", "quien-seca", "espina", "pescado-tendido"),
            new("vivo", "Trae el pescado vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola", "pescado-en-agua"),
            new("frito", "Fríe el pescado", "pescado-frito", "quien-frie", "sarten", "pescado-en-aceite"),
            new("hielo", "Solo vende hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque", "hielo-partido"),
        });

        public GramaticaDelSigno CrearGramatica()
        {
            var elementos = new List<ElementoDelCuadro>();
            var usos = new List<(Signo, Cosa, Persona)>();
            foreach (var puesto in Puestos)
            {
                elementos.Add(puesto.Letrero);
                elementos.Add(puesto.Cosa);
                elementos.Add(puesto.QuienLoUsa);
                usos.Add((puesto.Letrero, puesto.Cosa, puesto.QuienLoUsa));
            }
            return new GramaticaDelSigno(elementos, usos);
        }
    }
}
