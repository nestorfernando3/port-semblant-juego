using PortSemblant.Datos;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 5: Barrio Viejo (Dudar · Noche · Óleo con Grisalla_Empaste).
    /// La luz y la variante de grisalla se configuran declarativamente en <see cref="DatosDeMundo.luz"/>,
    /// sin luz direccional ni componente Grisalla propios en la escena.
    /// </summary>
    public sealed partial class ConstruirMundo5 : IConstructorDeMundo
    {
        public const string IdMundo5 = "mundo-5";
        public const string EscenaMundo5 = "BarrioViejo";
        public const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo5/";
        public const string CarpetaModelosM5 = "Assets/PortSemblant/Modelos/Mundo5/";
        public const string CarpetaPrefabsM5 = CarpetaModelosM5 + "Prefabs/";
        public const string CarpetaMaterialesM5 = CarpetaModelosM5 + "Materiales/";
        public const string CarpetaMallasM5 = CarpetaModelosM5 + "Mallas/";

        // Llegada en el mirador alto al inicio de la calle nocturna que desciende hacia el barrio y el mar.
        public static readonly Vector3 PosicionEntradaBarrio = new(0f, 2.05f, 6.0f);

        public int Orden => 5;
        public string NombreEscena => EscenaMundo5;

        public DatosDeMundo Construir(MaterialesBase m)
        {
            PrepararPrefabsMundo5();
            ConstruirPersonajesMundo5.Ejecutar();
            PrepararMallasDibujosM5();
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Barrio Viejo").transform;

            ConstruirTerrenoYCallesCurvas(raiz, m);
            ConstruirCartelFachadaYNombrar(raiz, m);

            // 1. Umbral: fachada copiada de una postal que copia otra postal (Dudar + Rastrear).
            ConstruirUmbralFachada(raiz, datos.umbral, m);

            // 2. Desarrollo: folleto del carnaval; música parada en la tarima y cada cual improvisa (Dudar + Desmontar).
            ConstruirDesarrolloCarnaval(raiz, datos.carnaval, m);

            // 3. Relectura opcional: la postal del Pasaje en el taller nocturno de la vendedora (Dudar + origen mundo-3).
            ConstruirRelecturaPostal(raiz, datos.relectura, m);

            // 4. Clave: la casa de la postal por fuera y por dentro, dos usos y dos paletas luminosas al óleo (Dudar).
            ConstruirCasaPostalClave(raiz, datos.clave, m);

            // 5. Salida hacia el regreso al muelle y mirador final sobre el mar nocturno.
            ConstruirSalidaRegreso(raiz, m);

            // 6. Encuadres compuestos: llegada, bajada, curva, umbral y su costado de tramoya, carnaval, relectura, casa y salida.
            ConstruirEncuadresBarrio(raiz);

            // 7. Sustituye los volúmenes provisionales de los diez habitantes por sus figuras articuladas.
            ConstruirPersonajesMundo5.MontarMundo5();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }
    }
}
