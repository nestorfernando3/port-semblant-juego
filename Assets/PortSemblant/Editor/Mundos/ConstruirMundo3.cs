using System;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 3: El Pasaje (Desmontar · Mediodía · Acrílico).
    /// Galería larga y estrecha de vidrio y hierro con rotonda central acristalada, reflejos y luz cenital.
    /// Genera sus datos en <c>Datos/Mundo3/</c>, sus prefabs en <c>Modelos/Mundo3/</c> y la escena <c>Pasaje.unity</c>.
    /// </summary>
    public sealed partial class ConstruirMundo3 : IConstructorDeMundo
    {
        public const string IdMundo = "mundo-3";
        public const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo3/";
        public const string NombreEscenaMundo3 = "Pasaje";
        public const string NombreSiguiente = "CiudadAlta";

        // Planta de El Pasaje desde el origen (146 m de recorrido; la luz de mediodía se fija en DatosDeMundo.luz).
        public const float ZEntradaTerraza = 0f;
        public const float ZInicioGaleria = 24f;
        public const float ZInicioRotonda = 84f;
        public const float ZCentroRotonda = 95f;
        public const float ZFinRotonda = 106f;
        public const float ZSalida = 133f;
        public const float ZPasoCompletado = 135.2f;
        public const float ZFinTerraza = 146f;

        public static readonly Vector3 PosicionEntradaMundo3 = new(0f, 0.05f, 6.0f);

        public int Orden => 3;
        public string NombreEscena => NombreEscenaMundo3;

        // Paletas del Mundo 3 (técnica: Acrílico plano, opaco y saturado de mediodía).
        // Uso 1 (la vendedora): carmín vivo, verde esmeralda hondo, crema luminosa, piedra cálida.
        static readonly Color[] PaletaVendedora =
        {
            new(0.92f, 0.11f, 0.24f), new(0.06f, 0.58f, 0.38f), new(0.99f, 0.93f, 0.72f), new(0.95f, 0.78f, 0.64f),
        };
        // Uso 2 (el taller que pintó el telón): violeta saturado, amarillo cadmio, azul cerúleo, alabastro frío.
        static readonly Color[] PaletaTaller =
        {
            new(0.48f, 0.16f, 0.86f), new(0.98f, 0.82f, 0.10f), new(0.20f, 0.58f, 0.88f), new(0.86f, 0.90f, 0.97f),
        };
        // Umbral (escaparate con reflejo): azul cobalto vidrio, amarillo ocre vivo, verde turquesa, marfil.
        static readonly Color[] PaletaEscaparate =
        {
            new(0.10f, 0.56f, 0.86f), new(0.98f, 0.74f, 0.12f), new(0.08f, 0.66f, 0.50f), new(0.98f, 0.94f, 0.82f),
        };
        // Desarrollo (taza «Exotique»): bermellón tostado, turquesa loza, oro ocre, crema cálida.
        static readonly Color[] PaletaTaza =
        {
            new(0.84f, 0.24f, 0.10f), new(0.06f, 0.72f, 0.74f), new(0.98f, 0.72f, 0.14f), new(0.98f, 0.92f, 0.76f),
        };
        // Relectura (toldo del mercado visto desde el mirador): terracota coral, cobalto vivo, oro lienzo, marfil.
        static readonly Color[] PaletaRelecturaToldo =
        {
            new(0.94f, 0.24f, 0.18f), new(0.12f, 0.44f, 0.90f), new(0.98f, 0.78f, 0.16f), new(0.98f, 0.94f, 0.84f),
        };
        // Trazos tenues de origen entre mundos (Mundo 2 y Mundo 1) cuando el signo de origen ya se rehízo allí.
        static readonly Color[] PaletaOrigenSacoM2 =
        {
            new(0.76f, 0.28f, 0.16f), new(0.22f, 0.52f, 0.24f), new(0.46f, 0.68f, 0.22f), new(0.86f, 0.72f, 0.54f),
        };
        static readonly Color[] PaletaOrigenToldoM1 =
        {
            new(0.86f, 0.32f, 0.36f), new(0.96f, 0.74f, 0.22f), new(0.28f, 0.62f, 0.46f), new(0.95f, 0.88f, 0.74f),
        };

        public DatosDeMundo Construir(MaterialesBase m)
        {
            PrepararModelosMundo3();
            ConstruirPersonajesMundo3.Ejecutar();
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("El Pasaje").transform;

            // Planta, galería estrecha de vidrio y hierro, escaparates vestidos, reflejos, rotonda central y vistas.
            ConstruirArquitecturaPasaje(raiz, m);

            // Cartel de la figura de círculo cerrado (pose de postal) y habitantes que la nombran «la que posa».
            ConstruirCartelPostalYMirada(raiz, m);

            // 1. Umbral: escaparate cuyo reflejo enseña lo que el cristal no deja ver.
            ConstruirUmbralEscaparate(raiz, datos.umbral, m);

            // 2. Desarrollo: taza vendida como «Exotique» (Desmontar + Rastrear + saco del mundo 2).
            ConstruirDesarrolloTaza(raiz, datos.taza, m);

            // 3. Clave: la postal de la vendedora (dos usos y dos paletas + respuesta clara visible sin texto).
            ConstruirClavePostal(raiz, datos.postal, m);

            // 4. Relectura opcional: un toldo del mercado visible desde el mirador este.
            ConstruirRelecturaToldo(raiz, datos.relectura, m);

            // 5. Salida hacia Ciudad Alta (se abre al rehacer la postal) y vista final elevada.
            ConstruirSalidaCiudadAlta(raiz, m);

            // 6. Encuadres compuestos a lo largo de los 140 m de galería, rotonda y terrazas.
            ConstruirEncuadresPasaje(raiz);

            // 7. Sustituye los nueve habitantes provisionales por sus prefabs articulados conservando idPersona y encuadre.
            ConstruirPersonajesMundo3.MontarMundo3();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }

        static (DatosDeMundo mundo, DatosDeSigno umbral, DatosDeSigno taza, DatosDeSigno postal, DatosDeSigno relectura) ConstruirDatos()
        {
            var umbral = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_UmbralEscaparate.asset", d =>
            {
                d.idSigno = "umbral-escaparate";
                d.familia = "escaparate-pasaje";
                d.rasgo = "El reflejo enseña el bastidor oculto";
                d.verbo = VerboDelSigno.Desmontar;
                d.verbosAdicionales = Array.Empty<VerboDelSigno>();
                d.esUmbral = true;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.Acrilico;
                d.frecuenciaMelodia = 440f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "parte-reflejo-trastienda", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-reflejo-bastidor", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "quien-limpia-cristal", tipo = TipoElementoSigno.Persona, idPaleta = "escaparate" },
                };
                d.partesOmitidas = new[] { "parte-reflejo-trastienda", "parte-reflejo-bastidor" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "quien-limpia-cristal",
                        idPaleta = "escaparate",
                        idVarianteVisual = "quien-limpia-cristal",
                        alcanceZona = 4.5f,
                        paleta = PaletaEscaparate,
                        pigmentoFigura = PaletaEscaparate[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                    new FormaDato { id = "telon", icono = "telon" },
                };
                d.vecinosDistinguibles = Array.Empty<string>();
                d.ordenHuellas = Array.Empty<string>();
                d.idCosaDelRastro = null;
            });

            var taza = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_TazaExotique.asset", d =>
            {
                d.idSigno = "taza-exotique";
                d.familia = "rotulo-cafe";
                d.rasgo = "Café de saco y loza lavada, no adjetivo eterno";
                d.verbo = VerboDelSigno.Desmontar;
                d.verbosAdicionales = new[] { VerboDelSigno.Rastrear };
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.Acrilico;
                d.frecuenciaMelodia = 493.88f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "huella-grano", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-molino", tipo = TipoElementoSigno.Huella },
                    new ElementoDato
                    {
                        id = "saco-cafe-almacenes",
                        tipo = TipoElementoSigno.Cosa,
                        idMundoOrigen = "mundo-2",
                        idSignoOrigen = "clave-saco-cafe",
                    },
                    new ElementoDato { id = "parte-lavado", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-rotulista", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "quien-lava-tazas", tipo = TipoElementoSigno.Persona, idPaleta = "taza-cafe" },
                };
                d.ordenHuellas = new[] { "huella-grano", "huella-molino" };
                d.idCosaDelRastro = "saco-cafe-almacenes";
                d.partesOmitidas = new[] { "parte-lavado", "parte-rotulista" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "saco-cafe-almacenes",
                        idPersona = "quien-lava-tazas",
                        idPaleta = "taza-cafe",
                        idVarianteVisual = "quien-lava-tazas",
                        alcanceZona = 4.6f,
                        paleta = PaletaTaza,
                        pigmentoFigura = PaletaTaza[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "saco", icono = "saco" },
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                };
                d.vecinosDistinguibles = Array.Empty<string>();
            });

            var postal = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_PostalVendedora.asset", d =>
            {
                d.idSigno = "postal-vendedora";
                d.familia = "postal-pasaje";
                d.rasgo = "La postal se amplía para mostrar estudio, telón y carga";
                d.verbo = VerboDelSigno.Desmontar;
                d.verbosAdicionales = Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = true;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.Acrilico;
                d.frecuenciaMelodia = 523.25f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "parte-fotografo", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-telon", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-carga", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "la-vendedora", tipo = TipoElementoSigno.Persona, idPaleta = "vendedora" },
                    new ElementoDato { id = "taller-telon", tipo = TipoElementoSigno.Persona, idPaleta = "taller" },
                };
                d.partesOmitidas = new[] { "parte-fotografo", "parte-telon", "parte-carga" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "la-vendedora",
                        idPaleta = "vendedora",
                        idVarianteVisual = "la-vendedora",
                        alcanceZona = 6.2f,
                        paleta = PaletaVendedora,
                        pigmentoFigura = PaletaVendedora[0],
                    },
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "taller-telon",
                        idPaleta = "taller",
                        idVarianteVisual = "taller-telon",
                        alcanceZona = 6.2f,
                        paleta = PaletaTaller,
                        pigmentoFigura = PaletaTaller[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                    new FormaDato { id = "telon", icono = "telon" },
                };
                d.vecinosDistinguibles = Array.Empty<string>();
                d.ordenHuellas = Array.Empty<string>();
                d.idCosaDelRastro = null;
            });

            var relectura = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_RelecturaToldo.asset", d =>
            {
                d.idSigno = "relectura-toldo";
                d.familia = "toldo-mercado";
                d.rasgo = "Toldo cosido y articulado del mercado";
                d.verbo = VerboDelSigno.Desmontar;
                d.verbosAdicionales = Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.Acrilico;
                d.frecuenciaMelodia = 587.33f;
                d.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = "toldo-adorno-pasaje",
                        tipo = TipoElementoSigno.Signo,
                        familia = "toldo-mercado",
                        rasgo = "Cenefa fija de catálogo sin sombra real",
                    },
                    new ElementoDato { id = "parte-costura-lona", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-brazo-hierro", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "quien-cose-toldo", tipo = TipoElementoSigno.Persona, idPaleta = "relectura-toldo" },
                };
                d.partesOmitidas = new[] { "parte-costura-lona", "parte-brazo-hierro" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "quien-cose-toldo",
                        idPaleta = "relectura-toldo",
                        idVarianteVisual = "quien-cose-toldo",
                        alcanceZona = 4.5f,
                        paleta = PaletaRelecturaToldo,
                        pigmentoFigura = PaletaRelecturaToldo[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "franjas", icono = "franjas" },
                    new FormaDato { id = "vela", icono = "vela" },
                    new FormaDato { id = "telon", icono = "telon" },
                };
                d.vecinosDistinguibles = new[] { "toldo-adorno-pasaje" };
                d.ordenHuellas = Array.Empty<string>();
                d.idCosaDelRastro = null;
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo3_Pasaje.asset", dm =>
            {
                dm.idMundo = IdMundo;
                dm.nombreEscena = NombreEscenaMundo3;
                dm.orden = 3;
                dm.tecnica = TecnicaDeColor.Acrilico;
                dm.signos = new[] { umbral, taza, postal, relectura };
                dm.signosClaveRequeridos = new[] { "postal-vendedora" };
                dm.idSignoPigmento = "postal-vendedora";
                dm.nombreSiguienteMundo = NombreSiguiente;
                dm.posicionEntrada = PosicionEntradaMundo3;
                // Luz cenital de mediodía aplicada por HoraDelDia.FijarMundo: sombras nítidas de celosía
                // sobre el suelo y bandas calibradas para acrílico plano, opaco y saturado en ambos flancos.
                dm.luz = new LuzDeMundo
                {
                    activa = true,
                    variante = 0,
                    rotacion = new Vector3(64f, 0f, 0f),
                    intensidad = 1.68f,
                    bandas = new Vector4(0.03f, 0.155f, 0.030f, 0.14f),
                    tonos = new Vector4(0.46f, 0.86f, 0.14f, 0.22f),
                    niebla = 0.88f,
                };
            });

            return (mundo, umbral, taza, postal, relectura);
        }
    }
}
