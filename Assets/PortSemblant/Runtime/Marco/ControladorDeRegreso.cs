using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Coordina la escena de regreso al muelle (orden 6): fija la luz previa al amanecer del prólogo,
    /// aplica los cinco signos clave según <see cref="ProgresoDePartida"/> dejando grises los ausentes,
    /// coloca la figura con <c>Definicion = 1</c> y sus manchas, y conecta el acto final con los créditos.
    /// </summary>
    public sealed class ControladorDeRegreso : MonoBehaviour
    {
        [SerializeField] TramoDeRegreso[] tramos = System.Array.Empty<TramoDeRegreso>();
        [SerializeField] ActoFinalMuelle actoFinal;

        GestorDeMundo gestor;
        HoraDelDia horaDelDia;

        public IReadOnlyList<TramoDeRegreso> Tramos => tramos;
        public ActoFinalMuelle ActoFinal => actoFinal;

        public int CantidadTramosConColor
        {
            get
            {
                int n = 0;
                for (int i = 0; i < tramos.Length; i++)
                    if (tramos[i] && tramos[i].TieneColor) n++;
                return n;
            }
        }

        public int CantidadTramosGrises => tramos.Length - CantidadTramosConColor;

        public void PrepararEstructura(TramoDeRegreso[] listaTramos, ActoFinalMuelle final)
        {
            tramos = listaTramos ?? System.Array.Empty<TramoDeRegreso>();
            actoFinal = final;
        }

        public void InicializarConGestor(GestorDeMundo g, DatosDeProgreso progresoExplicito = null)
        {
            gestor = g;
            horaDelDia = gestor ? gestor.HoraDelDia : FindAnyObjectByType<HoraDelDia>();
            if (horaDelDia) horaDelDia.FraccionFija = 0f;

            DatosDeProgreso datos = progresoExplicito ?? ResolverDatosDeProgreso();
            ReaplicarDesdeProgreso(datos);

            if (actoFinal)
            {
                actoFinal.AlCompletarFinal -= AlTerminarImagenFinal;
                actoFinal.AlCompletarFinal += AlTerminarImagenFinal;
                actoFinal.Preparar(gestor);
            }
        }

        public void ReaplicarDesdeProgreso(DatosDeProgreso datos)
        {
            datos ??= new DatosDeProgreso();
            datos.NormalizarListas();

            var manchasActivas = new List<(string idMundo, int orden, Color pigmento)>();
            for (int i = 0; i < tramos.Length; i++)
            {
                TramoDeRegreso tramo = tramos[i];
                if (!tramo) continue;
                DatosDeMundo dm = BuscarDatosDeMundo(tramo.OrdenMundo);
                if (tramo.AplicarDesdeProgreso(datos, dm))
                    manchasActivas.Add((tramo.IdMundo, tramo.OrdenMundo, tramo.PigmentoManchaAplicado));
            }

            FiguraEterea fig = gestor ? gestor.Figura : FindAnyObjectByType<FiguraEterea>();
            if (fig)
            {
                fig.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                fig.Definicion = 1f;
                fig.LimpiarMancha();
                if (manchasActivas.Count > 0)
                {
                    for (int i = 0; i < manchasActivas.Count; i++)
                        fig.FijarManchaDeMundo(manchasActivas[i].idMundo, manchasActivas[i].orden, manchasActivas[i].pigmento);
                }
                else if (datos.manchasPorMundo is { Count: > 0 })
                {
                    for (int i = 0; i < datos.manchasPorMundo.Count; i++)
                    {
                        ManchaDeMundoGuardada m = datos.manchasPorMundo[i];
                        if (m != null) fig.FijarManchaDeMundo(m.idMundo, m.ordenMundo, m.pigmento);
                    }
                }
            }
        }

        public TramoDeRegreso BuscarTramo(int ordenMundo)
        {
            for (int i = 0; i < tramos.Length; i++)
                if (tramos[i] && tramos[i].OrdenMundo == ordenMundo)
                    return tramos[i];
            return null;
        }

        void Start()
        {
            if (!gestor)
            {
                GestorDeMundo g = FindAnyObjectByType<GestorDeMundo>();
                if (g && g.Listo) InicializarConGestor(g);
            }
        }

        void OnDisable()
        {
            if (horaDelDia) horaDelDia.FraccionFija = null;
            if (actoFinal) actoFinal.AlCompletarFinal -= AlTerminarImagenFinal;
        }

        void OnDestroy()
        {
            if (horaDelDia) horaDelDia.FraccionFija = null;
            if (actoFinal) actoFinal.AlCompletarFinal -= AlTerminarImagenFinal;
        }

        void AlTerminarImagenFinal()
        {
            if (gestor) gestor.AbrirCreditosDesdeFinal();
        }

        DatosDeProgreso ResolverDatosDeProgreso()
        {
            if (!gestor) return new DatosDeProgreso();
            if (gestor.Progreso.IntentarCargar(out DatosDeProgreso enDisco) &&
                enDisco.signosRehechos.Count >= gestor.EstadoPartida.signosRehechos.Count)
            {
                return enDisco;
            }
            return gestor.EstadoPartida;
        }

        DatosDeMundo BuscarDatosDeMundo(int ordenMundo)
        {
            if (!gestor || gestor.Mundos == null) return null;
            for (int i = 0; i < gestor.Mundos.Count; i++)
                if (gestor.Mundos[i] && gestor.Mundos[i].orden == ordenMundo)
                    return gestor.Mundos[i];
            return null;
        }
    }
}
