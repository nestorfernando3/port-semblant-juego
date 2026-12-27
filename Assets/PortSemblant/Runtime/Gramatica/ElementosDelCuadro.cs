using System;

namespace PortSemblant.Gramatica
{
    public abstract class ElementoDelCuadro
    {
        public string Id { get; }

        private protected ElementoDelCuadro(string id)
        {
            Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Falta el identificador del elemento.", nameof(id)) : id;
        }
    }

    public sealed class Signo : ElementoDelCuadro
    {
        public string Familia { get; }
        public string Rasgo { get; }

        public Signo(string id, string familia = null, string rasgo = null) : base(id)
        {
            Familia = familia;
            Rasgo = rasgo;
        }
    }

    public sealed class Cosa : ElementoDelCuadro
    {
        public Cosa(string id) : base(id) { }
    }

    public sealed class Persona : ElementoDelCuadro
    {
        public string Paleta { get; }

        public Persona(string id, string paleta) : base(id)
        {
            Paleta = paleta;
        }
    }

    public sealed class Huella : ElementoDelCuadro
    {
        public Huella(string id) : base(id) { }
    }

    public sealed class Parte : ElementoDelCuadro
    {
        public Parte(string id) : base(id) { }
    }

    public sealed class Nombre : ElementoDelCuadro
    {
        public string Texto { get; }

        public Nombre(string id, string texto = null) : base(id)
        {
            Texto = string.IsNullOrWhiteSpace(texto) ? id : texto;
        }
    }

    public readonly struct Vinculo
    {
        public ElementoDelCuadro Primero { get; }
        public ElementoDelCuadro Segundo { get; }

        internal Vinculo(ElementoDelCuadro primero, ElementoDelCuadro segundo)
        {
            Primero = primero;
            Segundo = segundo;
        }

        internal bool Une(ElementoDelCuadro uno, ElementoDelCuadro otro) =>
            (Primero == uno && Segundo == otro) || (Primero == otro && Segundo == uno);
    }
}
