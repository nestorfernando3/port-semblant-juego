using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Marco
{
    public enum AccionControl
    {
        MoverArriba = 0,
        MoverAbajo = 1,
        MoverIzquierda = 2,
        MoverDerecha = 3,
        Encuadrar = 4,
        Trazar = 5,
        CancelarTrazo = 6,
        SalirCuadro = 7,
        Pausa = 8,
    }

    public enum DispositivoControl
    {
        Teclado = 0,
        Mando = 1,
    }

    [Serializable]
    public sealed class AsignacionControl
    {
        public string accion;
        public string teclado;
        public string mando;
    }

    public readonly struct ResultadoReasignacion
    {
        public readonly AccionControl Accion;
        public readonly DispositivoControl Dispositivo;
        public readonly string RutaAnterior;
        public readonly string RutaNueva;
        public readonly bool TieneConflicto;
        public readonly AccionControl AccionEnConflicto;

        public ResultadoReasignacion(
            AccionControl accion,
            DispositivoControl dispositivo,
            string rutaAnterior,
            string rutaNueva,
            bool tieneConflicto,
            AccionControl accionEnConflicto)
        {
            Accion = accion;
            Dispositivo = dispositivo;
            RutaAnterior = rutaAnterior;
            RutaNueva = rutaNueva;
            TieneConflicto = tieneConflicto;
            AccionEnConflicto = accionEnConflicto;
        }
    }

    /// <summary>
    /// Mapa de controles reasignables de teclado y mando, con detección de conflictos dentro del mismo contexto
    /// y restablecimiento completo a los valores iniciales.
    /// </summary>
    public sealed class MapaDeControles
    {
        [Flags]
        enum Contexto
        {
            Recorrido = 1,
            Cuadro = 2,
        }

        static readonly AccionControl[] TodasLasAcciones = (AccionControl[])Enum.GetValues(typeof(AccionControl));

        readonly Dictionary<AccionControl, string> teclado = new();
        readonly Dictionary<AccionControl, string> mando = new();

        public static IReadOnlyList<AccionControl> Acciones => TodasLasAcciones;

        public MapaDeControles() => RestablecerPorDefecto();

        public void RestablecerPorDefecto()
        {
            teclado.Clear();
            mando.Clear();

            teclado[AccionControl.MoverArriba] = "<Keyboard>/w";
            teclado[AccionControl.MoverAbajo] = "<Keyboard>/s";
            teclado[AccionControl.MoverIzquierda] = "<Keyboard>/a";
            teclado[AccionControl.MoverDerecha] = "<Keyboard>/d";
            teclado[AccionControl.Encuadrar] = "<Keyboard>/e";
            teclado[AccionControl.Trazar] = "<Keyboard>/space";
            teclado[AccionControl.CancelarTrazo] = "<Keyboard>/backspace";
            teclado[AccionControl.SalirCuadro] = "<Keyboard>/escape";
            teclado[AccionControl.Pausa] = "<Keyboard>/escape";

            // El movimiento en mando vive en la palanca izquierda; las acciones de botones son reasignables.
            mando[AccionControl.MoverArriba] = "<Gamepad>/leftStick/up";
            mando[AccionControl.MoverAbajo] = "<Gamepad>/leftStick/down";
            mando[AccionControl.MoverIzquierda] = "<Gamepad>/leftStick/left";
            mando[AccionControl.MoverDerecha] = "<Gamepad>/leftStick/right";
            mando[AccionControl.Encuadrar] = "<Gamepad>/buttonSouth";
            mando[AccionControl.Trazar] = "<Gamepad>/buttonSouth";
            mando[AccionControl.CancelarTrazo] = "<Gamepad>/buttonWest";
            mando[AccionControl.SalirCuadro] = "<Gamepad>/buttonEast";
            mando[AccionControl.Pausa] = "<Gamepad>/start";
        }

        public static bool EsReasignableEn(AccionControl accion, DispositivoControl dispositivo)
        {
            if (dispositivo == DispositivoControl.Mando &&
                accion is AccionControl.MoverArriba or AccionControl.MoverAbajo or AccionControl.MoverIzquierda or AccionControl.MoverDerecha)
            {
                return false;
            }
            return true;
        }

        public string ObtenerRuta(AccionControl accion, DispositivoControl dispositivo)
        {
            Dictionary<AccionControl, string> mapa = dispositivo == DispositivoControl.Teclado ? teclado : mando;
            return mapa.TryGetValue(accion, out string ruta) ? ruta : string.Empty;
        }

        public ResultadoReasignacion Asignar(AccionControl accion, DispositivoControl dispositivo, string nuevaRuta)
        {
            string normalizada = NormalizarRuta(nuevaRuta);
            Dictionary<AccionControl, string> mapa = dispositivo == DispositivoControl.Teclado ? teclado : mando;
            string anterior = mapa.TryGetValue(accion, out string prev) ? prev : string.Empty;

            if (string.IsNullOrWhiteSpace(normalizada))
                return new ResultadoReasignacion(accion, dispositivo, anterior, anterior, false, default);

            bool conflicto = BuscarConflicto(accion, dispositivo, normalizada, out AccionControl otra);
            mapa[accion] = normalizada;
            return new ResultadoReasignacion(accion, dispositivo, anterior, normalizada, conflicto, otra);
        }

        public bool BuscarConflicto(AccionControl accion, DispositivoControl dispositivo, string ruta, out AccionControl conflicto)
        {
            conflicto = default;
            string normalizada = NormalizarRuta(ruta);
            if (string.IsNullOrWhiteSpace(normalizada)) return false;

            Contexto ctx = ContextoDe(accion);
            Dictionary<AccionControl, string> mapa = dispositivo == DispositivoControl.Teclado ? teclado : mando;
            for (int i = 0; i < TodasLasAcciones.Length; i++)
            {
                AccionControl otra = TodasLasAcciones[i];
                if (otra == accion) continue;
                if ((ContextoDe(otra) & ctx) == 0) continue;
                if (mapa.TryGetValue(otra, out string rutaOtra) &&
                    string.Equals(NormalizarRuta(rutaOtra), normalizada, StringComparison.OrdinalIgnoreCase))
                {
                    conflicto = otra;
                    return true;
                }
            }
            return false;
        }

        public bool TieneAlgunConflicto(out AccionControl primera, out AccionControl segunda, out DispositivoControl dispositivo)
        {
            for (int d = 0; d < 2; d++)
            {
                var disp = (DispositivoControl)d;
                for (int i = 0; i < TodasLasAcciones.Length; i++)
                {
                    AccionControl a = TodasLasAcciones[i];
                    string ruta = ObtenerRuta(a, disp);
                    if (BuscarConflicto(a, disp, ruta, out AccionControl b))
                    {
                        primera = a;
                        segunda = b;
                        dispositivo = disp;
                        return true;
                    }
                }
            }
            primera = default;
            segunda = default;
            dispositivo = DispositivoControl.Teclado;
            return false;
        }

        public List<AsignacionControl> Exportar()
        {
            var lista = new List<AsignacionControl>(TodasLasAcciones.Length);
            for (int i = 0; i < TodasLasAcciones.Length; i++)
            {
                AccionControl a = TodasLasAcciones[i];
                lista.Add(new AsignacionControl
                {
                    accion = a.ToString(),
                    teclado = ObtenerRuta(a, DispositivoControl.Teclado),
                    mando = ObtenerRuta(a, DispositivoControl.Mando),
                });
            }
            return lista;
        }

        public void Importar(IReadOnlyList<AsignacionControl> guardadas)
        {
            RestablecerPorDefecto();
            if (guardadas == null) return;
            for (int i = 0; i < guardadas.Count; i++)
            {
                AsignacionControl item = guardadas[i];
                if (item == null || !Enum.TryParse(item.accion, true, out AccionControl acc)) continue;
                if (!string.IsNullOrWhiteSpace(item.teclado))
                    teclado[acc] = NormalizarRuta(item.teclado);
                if (!string.IsNullOrWhiteSpace(item.mando) && EsReasignableEn(acc, DispositivoControl.Mando))
                    mando[acc] = NormalizarRuta(item.mando);
            }
        }

        public static string ClaveTextoDeAccion(AccionControl accion) => accion switch
        {
            AccionControl.MoverArriba => "controles.mover_arriba",
            AccionControl.MoverAbajo => "controles.mover_abajo",
            AccionControl.MoverIzquierda => "controles.mover_izquierda",
            AccionControl.MoverDerecha => "controles.mover_derecha",
            AccionControl.Encuadrar => "controles.encuadrar",
            AccionControl.Trazar => "controles.trazar",
            AccionControl.CancelarTrazo => "controles.cancelar_trazo",
            AccionControl.SalirCuadro => "controles.salir_cuadro",
            _ => "controles.pausa",
        };

        public static string EtiquetaControl(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return TextosDelJuego.Obtener("controles.sin_asignar");
            string r = NormalizarRuta(ruta);
            int barra = r.IndexOf('/');
            string cola = barra >= 0 && barra + 1 < r.Length ? r.Substring(barra + 1) : r;

            string claveTecla = cola switch
            {
                "space" => "controles.tecla.space",
                "escape" => "controles.tecla.escape",
                "enter" => "controles.tecla.enter",
                "backspace" => "controles.tecla.backspace",
                "tab" => "controles.tecla.tab",
                "leftShift" => "controles.tecla.leftShift",
                "rightShift" => "controles.tecla.rightShift",
                "leftCtrl" => "controles.tecla.leftCtrl",
                "rightCtrl" => "controles.tecla.rightCtrl",
                "upArrow" => "controles.tecla.upArrow",
                "downArrow" => "controles.tecla.downArrow",
                "leftArrow" => "controles.tecla.leftArrow",
                "rightArrow" => "controles.tecla.rightArrow",
                "buttonSouth" => "controles.tecla.buttonSouth",
                "buttonEast" => "controles.tecla.buttonEast",
                "buttonWest" => "controles.tecla.buttonWest",
                "buttonNorth" => "controles.tecla.buttonNorth",
                "leftShoulder" => "controles.tecla.leftShoulder",
                "rightShoulder" => "controles.tecla.rightShoulder",
                "leftTrigger" => "controles.tecla.leftTrigger",
                "rightTrigger" => "controles.tecla.rightTrigger",
                "start" => "controles.tecla.start",
                "select" => "controles.tecla.select",
                "leftStick/up" or "leftStick/down" or "leftStick/left" or "leftStick/right" => "controles.tecla.leftStick",
                _ => null,
            };

            if (!string.IsNullOrEmpty(claveTecla))
                return TextosDelJuego.Obtener(claveTecla);

            return cola.Length <= 2 ? cola.ToUpperInvariant() : char.ToUpperInvariant(cola[0]) + cola.Substring(1);
        }

        public static string NormalizarRuta(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return string.Empty;
            string limpia = ruta.Trim();
            if (limpia.StartsWith("/Keyboard/", StringComparison.OrdinalIgnoreCase))
                return "<Keyboard>/" + limpia.Substring("/Keyboard/".Length);
            if (limpia.StartsWith("/Gamepad/", StringComparison.OrdinalIgnoreCase))
                return "<Gamepad>/" + limpia.Substring("/Gamepad/".Length);
            return limpia;
        }

        static Contexto ContextoDe(AccionControl accion) => accion switch
        {
            AccionControl.Trazar => Contexto.Cuadro,
            AccionControl.CancelarTrazo => Contexto.Cuadro,
            AccionControl.SalirCuadro => Contexto.Cuadro,
            _ => Contexto.Recorrido,
        };
    }
}
