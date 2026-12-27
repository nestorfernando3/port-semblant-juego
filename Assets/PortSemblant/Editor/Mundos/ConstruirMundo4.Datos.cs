using PortSemblant.Datos;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        // Paletas del Mundo 4 (Acrílico denso · Atardecer) con alta saturación y cuerpo cromático
        // para compensar la mezcla opaca de segunda mano en Zonas.hlsl y evitar ocres o verdes oliva apagados.
        static readonly Color[] PaletaUmbralBanco =
        {
            new(0.96f, 0.24f, 0.12f), // bermellón terracota vivo
            new(1.00f, 0.76f, 0.08f), // amarillo cadmio dorado
            new(0.08f, 0.42f, 0.90f), // azul cobalto intenso
            new(0.97f, 0.91f, 0.78f), // crema luminoso
        };

        static readonly Color[] PaletaDesarrolloGrua =
        {
            new(0.94f, 0.18f, 0.08f), // rojo minio vivo
            new(0.06f, 0.64f, 0.80f), // azul puerto limpio
            new(1.00f, 0.78f, 0.10f), // latón luminoso
            new(0.95f, 0.89f, 0.78f), // piedra tibia clara
        };

        // Clave · Uso 1: la biblioteca, que escribe los dos nombres (granate, oro vivo, azul noche intenso).
        static readonly Color[] PaletaBiblioteca =
        {
            new(0.82f, 0.06f, 0.18f), // granate carmín saturado
            new(1.00f, 0.76f, 0.10f), // oro vivo de archivo
            new(0.10f, 0.26f, 0.86f), // azul noche ultramar
            new(0.96f, 0.90f, 0.76f), // vitela cálida
        };

        // Clave · Uso 2: la plaza, que lo canta y lo pinta en el suelo (naranja, magenta pintado, verde agua).
        static readonly Color[] PaletaPlaza =
        {
            new(1.00f, 0.34f, 0.04f), // naranja cadmio puro
            new(0.95f, 0.06f, 0.56f), // magenta pintado saturado
            new(0.04f, 0.82f, 0.70f), // verde agua vibrante
            new(0.97f, 0.88f, 0.74f), // cal soleada
        };

        static readonly Color[] PaletaRelecturaCaja =
        {
            new(0.90f, 0.18f, 0.14f), // carmín caña y melaza
            new(0.06f, 0.72f, 0.56f), // verde salino limpio
            new(1.00f, 0.76f, 0.10f), // caña dorada
            new(0.96f, 0.90f, 0.78f), // arpillera clara
        };

        static (DatosDeMundo mundo, DatosDeSigno umbral, DatosDeSigno grua, DatosDeSigno clave, DatosDeSigno relectura) ConstruirDatos()
        {
            var umbral = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_UmbralBanco.asset", d =>
            {
                d.idSigno = "umbral-banco";
                d.familia = "placa-terraza";
                d.rasgo = "Placa pequeña junto al banco que todos nombran a su modo";
                d.verbo = VerboDelSigno.Disputar;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = true;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.AcrilicoDenso;
                d.frecuenciaMelodia = 440f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "nombre-placa-oficial", tipo = TipoElementoSigno.Nombre, textoNombre = "Banc N° 12" },
                    new ElementoDato { id = "nombre-banco-vecinos", tipo = TipoElementoSigno.Nombre, textoNombre = "El Mirador" },
                    new ElementoDato { id = "respaldo-placa-banco", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-placa-banco" },
                    new ElementoDato { id = "respaldo-nombre-banco", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-nombre-banco" },
                    new ElementoDato { id = "quien-usa-banco", tipo = TipoElementoSigno.Persona, idPaleta = "banco" },
                };
                d.nombresEnDisputa = new[] { "nombre-placa-oficial", "nombre-banco-vecinos" };
                d.respaldos = new[]
                {
                    new RespaldoDato { idNombre = "nombre-placa-oficial", idPersona = "respaldo-placa-banco" },
                    new RespaldoDato { idNombre = "nombre-banco-vecinos", idPersona = "respaldo-nombre-banco" },
                };
                d.minimoNombresRespaldados = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "quien-usa-banco",
                        idPaleta = "banco",
                        idVarianteVisual = "banco",
                        alcanceZona = 4.6f,
                        paleta = PaletaUmbralBanco,
                        pigmentoFigura = PaletaUmbralBanco[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "dos-nombres", icono = "dos-nombres" },
                    new FormaDato { id = "plaza-canto", icono = "plaza-canto" },
                };
                d.vecinosDistinguibles = System.Array.Empty<string>();
            });

            var grua = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_DesarrolloGrua.asset", d =>
            {
                d.idSigno = "desarrollo-grua";
                d.familia = "inventario-puerto";
                d.rasgo = "Grúa que levantó la piedra de la biblioteca";
                d.verbo = VerboDelSigno.Disputar;
                d.verbosAdicionales = new[] { VerboDelSigno.Distinguir };
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcrilicoDenso;
                d.frecuenciaMelodia = 493.88f;
                d.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = "placa-inventario-gemela",
                        tipo = TipoElementoSigno.Signo,
                        familia = "inventario-puerto",
                        rasgo = "Caja numerada de catálogo sin obra propia",
                    },
                    new ElementoDato { id = "brazo-de-grua", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "nombre-numero-grua", tipo = TipoElementoSigno.Nombre, textoNombre = "Grue N° 407" },
                    new ElementoDato { id = "nombre-propio-grua", tipo = TipoElementoSigno.Nombre, textoNombre = "La Garúa" },
                    new ElementoDato { id = "trabajador-grua-a", tipo = TipoElementoSigno.Persona, idPaleta = "trabajador-grua-a" },
                    new ElementoDato { id = "trabajador-grua-b", tipo = TipoElementoSigno.Persona, idPaleta = "trabajador-grua-b" },
                    new ElementoDato { id = "quien-mantiene-grua", tipo = TipoElementoSigno.Persona, idPaleta = "grua" },
                };
                d.nombresEnDisputa = new[] { "nombre-numero-grua", "nombre-propio-grua" };
                d.respaldos = new[]
                {
                    new RespaldoDato { idNombre = "nombre-numero-grua", idPersona = "trabajador-grua-a" },
                    new RespaldoDato { idNombre = "nombre-propio-grua", idPersona = "trabajador-grua-b" },
                };
                d.minimoNombresRespaldados = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "brazo-de-grua",
                        idPersona = "quien-mantiene-grua",
                        idPaleta = "grua",
                        idVarianteVisual = "grua",
                        alcanceZona = 5.8f,
                        paleta = PaletaDesarrolloGrua,
                        pigmentoFigura = PaletaDesarrolloGrua[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "dos-nombres", icono = "dos-nombres" },
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                };
                d.vecinosDistinguibles = new[] { "placa-inventario-gemela" };
            });

            var clave = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_NombreCiudad.asset", d =>
            {
                d.idSigno = "nombre-ciudad";
                d.familia = "nombre-de-ciudad";
                d.rasgo = "Dos nombres que conviven sin borrarse";
                d.verbo = VerboDelSigno.Disputar;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = true;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.AcrilicoDenso;
                d.frecuenciaMelodia = 554.37f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "nombre-port-semblant", tipo = TipoElementoSigno.Nombre, textoNombre = "Port-Semblant" },
                    new ElementoDato { id = "nombre-la-otra-orilla", tipo = TipoElementoSigno.Nombre, textoNombre = "La Otra Orilla" },
                    new ElementoDato { id = "respaldo-port-semblant", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-port-semblant" },
                    new ElementoDato { id = "respaldo-la-otra-orilla", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-la-otra-orilla" },
                    new ElementoDato { id = "quien-cuida-biblioteca", tipo = TipoElementoSigno.Persona, idPaleta = "biblioteca" },
                    new ElementoDato { id = "quien-canta-plaza", tipo = TipoElementoSigno.Persona, idPaleta = "plaza" },
                };
                d.nombresEnDisputa = new[] { "nombre-port-semblant", "nombre-la-otra-orilla" };
                d.respaldos = new[]
                {
                    new RespaldoDato { idNombre = "nombre-port-semblant", idPersona = "respaldo-port-semblant" },
                    new RespaldoDato { idNombre = "nombre-la-otra-orilla", idPersona = "respaldo-la-otra-orilla" },
                };
                d.minimoNombresRespaldados = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "quien-cuida-biblioteca",
                        idPaleta = "biblioteca",
                        idVarianteVisual = "biblioteca",
                        alcanceZona = 6.6f,
                        paleta = PaletaBiblioteca,
                        pigmentoFigura = PaletaBiblioteca[0],
                    },
                    new UsoDato
                    {
                        idCosa = null,
                        idPersona = "quien-canta-plaza",
                        idPaleta = "plaza",
                        idVarianteVisual = "plaza",
                        alcanceZona = 6.6f,
                        paleta = PaletaPlaza,
                        pigmentoFigura = PaletaPlaza[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "dos-nombres", icono = "dos-nombres" },
                    new FormaDato { id = "plaza-canto", icono = "plaza-canto" },
                };
                d.vecinosDistinguibles = System.Array.Empty<string>();
            });

            var relectura = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_RelecturaCaja.asset", d =>
            {
                d.idSigno = "relectura-sello-caja";
                d.familia = "sello-mercancia";
                d.rasgo = "Sello de caja releído desde el mirador de la Ciudad Alta";
                d.verbo = VerboDelSigno.Disputar;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcrilicoDenso;
                d.frecuenciaMelodia = 587.33f;
                d.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = "caja-sellada-puerto",
                        tipo = TipoElementoSigno.Cosa,
                        idMundoOrigen = "mundo-2",
                        idSignoOrigen = "desarrollo-cajas",
                    },
                    new ElementoDato { id = "nombre-sello-francia", tipo = TipoElementoSigno.Nombre, textoNombre = "Produit de France" },
                    new ElementoDato { id = "nombre-origen-isla", tipo = TipoElementoSigno.Nombre, textoNombre = "Caña y Sal" },
                    new ElementoDato { id = "respaldo-sello-aduana", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-sello-aduana" },
                    new ElementoDato { id = "respaldo-sello-carga", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-sello-carga" },
                    new ElementoDato { id = "quien-anota-caja", tipo = TipoElementoSigno.Persona, idPaleta = "caja-releida" },
                };
                d.nombresEnDisputa = new[] { "nombre-sello-francia", "nombre-origen-isla" };
                d.respaldos = new[]
                {
                    new RespaldoDato { idNombre = "nombre-sello-francia", idPersona = "respaldo-sello-aduana" },
                    new RespaldoDato { idNombre = "nombre-origen-isla", idPersona = "respaldo-sello-carga" },
                };
                d.minimoNombresRespaldados = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "caja-sellada-puerto",
                        idPersona = "quien-anota-caja",
                        idPaleta = "caja-releida",
                        idVarianteVisual = "caja-releida",
                        alcanceZona = 4.8f,
                        paleta = PaletaRelecturaCaja,
                        pigmentoFigura = PaletaRelecturaCaja[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "saco", icono = "saco" },
                    new FormaDato { id = "dos-nombres", icono = "dos-nombres" },
                };
                d.vecinosDistinguibles = System.Array.Empty<string>();
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo4_CiudadAlta.asset", dm =>
            {
                dm.idMundo = IdMundo4;
                dm.nombreEscena = EscenaCiudadAlta;
                dm.orden = 4;
                dm.tecnica = TecnicaDeColor.AcrilicoDenso;
                dm.signos = new[] { umbral, grua, clave, relectura };
                dm.signosClaveRequeridos = new[] { "nombre-ciudad" };
                dm.idSignoPigmento = "nombre-ciudad";
                dm.nombreSiguienteMundo = "BarrioViejo";
                dm.posicionEntrada = PosicionEntradaMundo4;
                // Luz propia del Mundo 4 gestionada por HoraDelDia.FijarMundo: atardecer raso en contraluz y sombras muy largas.
                dm.luz = new LuzDeMundo
                {
                    activa = true,
                    variante = 0,
                    rotacion = new Vector3(7.5f, 148f, 0f),
                    intensidad = 1.62f,
                    bandas = new Vector4(0.10f, 0.46f, 0.05f, 0.28f),
                    tonos = new Vector4(0.30f, 0.74f, 0.24f, 0.34f),
                    niebla = 0.78f,
                };
            });

            return (mundo, umbral, grua, clave, relectura);
        }
    }
}
