using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>Aplica el estilo de la grisalla. La aguada es la base; el empaste queda reservado para una zona posterior.</summary>
    [ExecuteAlways]
    public sealed class Grisalla : MonoBehaviour
    {
        [SerializeField] EstiloGrisalla[] variantes;
        [SerializeField] int actual;

        public EstiloGrisalla[] Variantes { get => variantes; set => variantes = value; }

        public int Actual
        {
            get => actual;
            set
            {
                actual = Mathf.Clamp(value, 0, variantes.Length - 1);
                variantes[actual].Aplicar();
                if (Application.isPlaying)
                    OpcionesDelJuego.AplicarAjustesVisualesDeShader();
            }
        }

        void OnEnable() { if (variantes is { Length: > 0 }) Actual = actual; }
    }
}
