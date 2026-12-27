using UnityEngine;

namespace PortSemblant
{
    /// <summary>Mantiene quieta a la figura hasta que existe suelo bajo ella.</summary>
    public sealed class EsperaDeZonas : MonoBehaviour
    {
        [SerializeField] CargadorDeZonas cargador;
        [SerializeField] MovimientoFigura figura;

        public void Preparar(CargadorDeZonas c, MovimientoFigura f) { cargador = c; figura = f; }

        void Awake() => figura.enabled = false;

        void Update()
        {
            if (!cargador.Listo) return;
            figura.enabled = true;
            enabled = false;
        }
    }
}
