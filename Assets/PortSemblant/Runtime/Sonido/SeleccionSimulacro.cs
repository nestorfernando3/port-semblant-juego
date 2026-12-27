using System;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Único punto de elección de la candidata de melodía del simulacro para los cinco mundos.
    /// Cambiar este valor conmuta a la vez todos los signos y el aviso de vínculo débil.
    /// </summary>
    [CreateAssetMenu(menuName = "Port-Semblant/Sonido/Selección de simulacro", fileName = "SeleccionSimulacro")]
    public sealed class SeleccionSimulacro : ScriptableObject
    {
        [SerializeField] CandidataSimulacro candidata = CandidataSimulacro.Altavoz;

        public event Action<CandidataSimulacro> AlCambiar;

        public CandidataSimulacro Candidata
        {
            get => candidata;
            set
            {
                if (candidata == value) return;
                candidata = value;
                AlCambiar?.Invoke(candidata);
            }
        }

        void OnValidate() => AlCambiar?.Invoke(candidata);
    }
}
