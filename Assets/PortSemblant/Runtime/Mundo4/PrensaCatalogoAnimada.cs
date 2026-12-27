using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Mueve de forma autónoma y mecánica la prensa de Le Catalogue en la oficina vacía:
    /// los rodillos y el volante giran solos y las placas recién impresas bajan por la rampa sin operador.
    /// </summary>
    public sealed class PrensaCatalogoAnimada : MonoBehaviour
    {
        [SerializeField] Transform rodilloSuperior;
        [SerializeField] Transform rodilloInferior;
        [SerializeField] Transform volante;
        [SerializeField] Transform[] placasEnRampa;
        [SerializeField] Vector3 inicioRampaLocal = new(0f, 1.06f, -0.34f);
        [SerializeField] Vector3 finRampaLocal = new(0f, 0.62f, -1.24f);
        [SerializeField] float gradosPorSegundo = 72f;
        [SerializeField] float ciclosPorSegundo = 0.24f;

        public bool Activa => enabled && rodilloSuperior != null;

        void Awake() => OrigenEstable.Fijar(gameObject);

        public void Preparar(
            Transform sup, Transform inf, Transform vol,
            Transform[] placas, Vector3 inicioRampa, Vector3 finRampa)
        {
            rodilloSuperior = sup;
            rodilloInferior = inf;
            volante = vol;
            placasEnRampa = placas;
            inicioRampaLocal = inicioRampa;
            finRampaLocal = finRampa;
            ActualizarPlacas(0f);
        }

        void Update()
        {
            if (OpcionesDelJuego.ReducirMovimiento) return;
            float dt = Time.deltaTime;
            float paso = gradosPorSegundo * dt;
            if (rodilloSuperior) rodilloSuperior.Rotate(paso, 0f, 0f, Space.Self);
            if (rodilloInferior) rodilloInferior.Rotate(-paso * 1.15f, 0f, 0f, Space.Self);
            if (volante) volante.Rotate(paso * 0.85f, 0f, 0f, Space.Self);

            ActualizarPlacas(Time.time * ciclosPorSegundo);
        }

        void ActualizarPlacas(float fase)
        {
            if (placasEnRampa == null || placasEnRampa.Length == 0) return;
            int n = placasEnRampa.Length;
            for (int i = 0; i < n; i++)
            {
                Transform p = placasEnRampa[i];
                if (!p) continue;
                float u = Mathf.Repeat(fase + (float)i / n, 1f);
                p.localPosition = Vector3.Lerp(inicioRampaLocal, finRampaLocal, u);
            }
        }
    }
}
