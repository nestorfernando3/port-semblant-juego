using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 2: Almacenes del muelle (Rastrear · Media mañana · Acuarela con tinta corrida).
    /// La luz de media mañana vive en <see cref="DatosDeMundo.luz"/>; la escena no añade luz direccional
    /// ni componente <see cref="Grisalla"/> propios.
    /// </summary>
    public sealed partial class ConstruirMundo2 : IConstructorDeMundo
    {
        public const string IdMundo = "mundo-2";
        public const string NombreEscenaMundo2 = "Almacenes";
        public const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo2/";
        public const string CarpetaModelosM2 = "Assets/PortSemblant/Modelos/Mundo2/";
        public const string CarpetaMaterialesM2 = CarpetaModelosM2 + "Materiales/";
        public const string CarpetaPrefabsM2 = CarpetaModelosM2 + "Prefabs/";

        public static readonly Vector3 EntradaAlmacenes = new(0f, 0.05f, 18f);
        public static readonly Vector3 PosicionSalidaPasaje = new(72f, 0f, 68.5f);

        public int Orden => 2;
        public string NombreEscena => NombreEscenaMundo2;

        public DatosDeMundo Construir(MaterialesBase m)
        {
            PrepararModelosMundo2();
            ConstruirPersonajesMundo2.Ejecutar();
            DatosMundo2 datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Almacenes del muelle").transform;

            // Planta en L con naves vestidas (portones, carriles, poleas, ventanas altas y estibas),
            // canal de sal, muelle de carga, callejón frigorífico, nave alta del café con lucernario y terraza.
            ConstruirArquitecturaYAmbiente(raiz, m);

            // Cartel de la figura de círculo cerrado (pose mercancía) y dibujo de habitantes («la que inspecciona»).
            ConstruirCartelMercanciaYPizarraInspeccion(raiz, m);

            // Los cuatro signos del mundo: umbral, desarrollo, clave monumental en centro de nave y relectura del hielo.
            ConstruirUmbralHuellas(raiz, datos.umbral, m);
            ConstruirDesarrolloCajas(raiz, datos.cajas, m);
            ConstruirClaveSacoCafe(raiz, datos.cafe, m);
            ConstruirRelecturaHielo(raiz, datos.relecturaHielo, m);

            // Regreso abierto al Mercado de Hierro y salida hacia El Pasaje con silueta de vidrio y hierro al fondo.
            ConstruirRegresoMercado(raiz, m);
            ConstruirSalidaPasaje(raiz, m);

            // Siete encuadres compuestos con primer término, término medio y fondo en llegada y salida.
            ConstruirEncuadres(raiz);

            // Sustituye los nueve habitantes provisionales por sus prefabs articulados conservando idPersona y encuadre.
            ConstruirPersonajesMundo2.MontarMundo2();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }

        static void ConstruirEncuadres(Transform raiz)
        {
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);

            // 0. Vista amplia al llegar: primer término con bolardos/estiba/cartel/pizarra, medio con portones y poleas, fondo con grúa y naves altas.
            MaterialesBase.CrearEncuadre("Encuadre: Llegada a los Almacenes", encuadres,
                new Vector3(0f, 3f, 18.5f), new Vector3(22f, 8f, 16f),
                new Vector3(0f, 0f, 18f),
                new Vector3(-0.3f, 3.8f, 11.4f), new Vector3(1.2f, 2.7f, 35.5f),
                50f, new Vector2(18f, 10f), 0);

            // 1. Muelle de carga oeste (Umbral: pisadas de pintura fresca).
            MaterialesBase.CrearEncuadre("Encuadre: Muelle de carga oeste", encuadres,
                new Vector3(6f, 3f, 29f), new Vector3(34f, 8f, 16f),
                new Vector3(6f, 0f, 28f),
                new Vector3(-4.5f, 3.6f, 23.6f), new Vector3(11.0f, 2.2f, 31.5f),
                46f, new Vector2(16f, 9f), 1);

            // 2. Patio de estiba este (Desarrollo: tres cajas «Produit de France»).
            MaterialesBase.CrearEncuadre("Encuadre: Patio de estiba este", encuadres,
                new Vector3(35f, 3f, 29f), new Vector3(34f, 8f, 16f),
                new Vector3(32f, 0f, 28f),
                new Vector3(22.5f, 3.8f, 24.5f), new Vector3(35.0f, 2.2f, 31.5f),
                46f, new Vector2(16f, 9f), 2);

            // 3. Paso norte entre naves de piedra, portones corredizos y montones de sal.
            MaterialesBase.CrearEncuadre("Encuadre: Paso entre naves", encuadres,
                new Vector3(45f, 3f, 47.5f), new Vector3(18f, 8f, 25f),
                new Vector3(45f, 0f, 46f),
                new Vector3(42.5f, 3.6f, 35.8f), new Vector3(45.5f, 2.6f, 58.0f),
                46f, new Vector2(16f, 9f), 3);

            // 4. Callejón frigorífico sombreado (Relectura opcional del letrero del hielo).
            MaterialesBase.CrearEncuadre("Encuadre: Callejón frigorífico", encuadres,
                new Vector3(18f, 3f, 58f), new Vector3(42f, 8f, 18f),
                new Vector3(16f, 0f, 58f),
                new Vector3(30.5f, 3.6f, 54.0f), new Vector3(12.0f, 2.2f, 62.5f),
                46f, new Vector2(16f, 9f), 4);

            // 5. Nave alta del café (Signo clave monumental en el centro de su nave bajo luz de media mañana).
            MaterialesBase.CrearEncuadre("Encuadre: Nave alta del café", encuadres,
                new Vector3(47f, 3f, 67.5f), new Vector3(28f, 8f, 20f),
                new Vector3(45f, 0f, 67.5f),
                new Vector3(36.8f, 3.8f, 61.5f), new Vector3(46.0f, 2.6f, 70.0f),
                48f, new Vector2(16f, 9f), 5);

            // 6. Vista amplia final: primer término con estiba/bolardo, medio con puerta abierta y fondo con la galería de vidrio y hierro de El Pasaje.
            MaterialesBase.CrearEncuadre("Encuadre: Salida hacia El Pasaje", encuadres,
                new Vector3(72f, 3f, 68.5f), new Vector3(28f, 8f, 18f),
                new Vector3(68f, 0f, 68.5f),
                new Vector3(62.2f, 3.1f, 64.6f), new Vector3(79.5f, 4.6f, 69.2f),
                52f, new Vector2(18f, 10f), 6);
        }

        static PuntoDeElemento AnadirPunto(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala = 0.18f)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }
    }
}
