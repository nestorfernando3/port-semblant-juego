using System;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Banco de piezas cortas de sonido vivo asociado en datos a un <c>UsoDato.idPersona</c>,
    /// evitando hacer crecer el enumerado <see cref="TipoPuestoVivo"/> por cada habitante.
    /// </summary>
    [CreateAssetMenu(menuName = "Port-Semblant/Sonido/Banco de sonido vivo", fileName = "Banco_")]
    public sealed class BancoSonidoVivo : ScriptableObject
    {
        public string idPersona;
        public int ordenMundo = 2;
        public AudioClip[] piezas = Array.Empty<AudioClip>();
        public int[] familias = Array.Empty<int>();
        public int semillaPorDefecto = 101;
        [Range(0f, 1f)] public float volumenBase = 0.68f;
        public float esperaMinima = 0.45f;
        public float esperaMaxima = 1.55f;
        public float alturaMinima = 0.88f;
        public float alturaMaxima = 1.14f;
        public float intensidadMinima = 0.52f;
        public float intensidadMaxima = 1.0f;
        public bool sinPulsoRegular;

        public bool EsValido => !string.IsNullOrWhiteSpace(idPersona) && piezas != null && piezas.Length > 0;
    }
}
