using PortSemblant.Datos;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        // Paletas oficiales del Mundo 5 ajustadas para brillar en óleo contra la noche.
        // Uso 1 clave (quienes la habitan ahora): ámbar luminoso, azul petróleo vivo, rosa sucio cálido.
        static readonly Color[] PaletaHabitantes =
        {
            new(0.96f, 0.66f, 0.20f), new(0.14f, 0.46f, 0.56f), new(0.88f, 0.54f, 0.58f), new(0.80f, 0.68f, 0.52f),
        };
        // Uso 2 clave (la fiesta que la cruza): rojo fiesta luminoso, turquesa vibrante, blanco cálido.
        static readonly Color[] PaletaFiesta =
        {
            new(0.94f, 0.22f, 0.20f), new(0.14f, 0.74f, 0.76f), new(0.99f, 0.95f, 0.84f), new(0.86f, 0.56f, 0.42f),
        };
        // Umbral (el naranja y azul al óleo del primer hallazgo).
        static readonly Color[] PaletaUmbralFachada =
        {
            new(0.88f, 0.54f, 0.20f), new(0.16f, 0.42f, 0.56f), new(0.95f, 0.78f, 0.44f), new(0.70f, 0.60f, 0.50f),
        };
        // Desarrollo (carnaval libre: carmín cálido, turquesa noche y dorado farol, luminosos sobre la tarima).
        static readonly Color[] PaletaCarnaval =
        {
            new(0.92f, 0.34f, 0.24f), new(0.16f, 0.68f, 0.72f), new(0.98f, 0.82f, 0.30f), new(0.82f, 0.66f, 0.52f),
        };
        // Relectura de la postal del Pasaje (taller nocturno cálido: carmín, verde marino, marfil).
        static readonly Color[] PaletaRelecturaPostal =
        {
            new(0.86f, 0.28f, 0.34f), new(0.16f, 0.52f, 0.48f), new(0.96f, 0.88f, 0.70f), new(0.76f, 0.66f, 0.56f),
        };

        static (DatosDeMundo mundo, DatosDeSigno umbral, DatosDeSigno carnaval, DatosDeSigno relectura, DatosDeSigno clave) ConstruirDatos()
        {
            // 1. Umbral: fachada copiada de una postal que copia otra postal; seguir el rastro devuelve al principio y se suelta abierto.
            var umbral = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_UmbralFachada.asset", d =>
            {
                d.idSigno = "umbral-fachada";
                d.familia = "fachada-postal";
                d.rasgo = "Fachada copiada de una postal que copia otra postal";
                d.verbo = VerboDelSigno.Dudar;
                d.verbosAdicionales = new[] { VerboDelSigno.Rastrear };
                d.esUmbral = true;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = false;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.Oleo;
                d.frecuenciaMelodia = 440f;
                d.distanciaApartarse = 3f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "postal-copia-1", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "postal-copia-2", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "muro-de-fachada", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "vecina-fachada", tipo = TipoElementoSigno.Persona, idPaleta = "fachada-noche" },
                };
                d.ordenHuellas = new[] { "postal-copia-1", "postal-copia-2" };
                d.idCosaDelRastro = "muro-de-fachada";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "muro-de-fachada",
                        idPersona = "vecina-fachada",
                        idPaleta = "fachada-noche",
                        idVarianteVisual = "vecina-fachada",
                        ladoApartarse = -1,
                        alcanceZona = 6.2f,
                        paleta = PaletaUmbralFachada,
                        pigmentoFigura = PaletaUmbralFachada[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "hilo-abierto", icono = "hilo-abierto" },
                    new FormaDato { id = "casa-abierta", icono = "casa-abierta" },
                };
            });

            // 2. Desarrollo: folleto del carnaval; desmonta tambor y máscaras, deja la línea abierta y cada cual improvisa.
            var carnaval = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_DesarrolloCarnaval.asset", d =>
            {
                d.idSigno = "desarrollo-carnaval";
                d.familia = "folleto-carnaval";
                d.rasgo = "Pasos improvisados sin mirar el folleto";
                d.verbo = VerboDelSigno.Dudar;
                d.verbosAdicionales = new[] { VerboDelSigno.Desmontar };
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = false;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.Oleo;
                d.frecuenciaMelodia = 493.88f;
                d.distanciaApartarse = 3f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "parte-tambor", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-mascaras", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "pista-carnaval", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "comparsa-improvisa", tipo = TipoElementoSigno.Persona, idPaleta = "carnaval-libre" },
                };
                d.partesOmitidas = new[] { "parte-tambor", "parte-mascaras" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "pista-carnaval",
                        idPersona = "comparsa-improvisa",
                        idPaleta = "carnaval-libre",
                        idVarianteVisual = "comparsa-improvisa",
                        ladoApartarse = -1,
                        alcanceZona = 7.0f,
                        paleta = PaletaCarnaval,
                        pigmentoFigura = PaletaCarnaval[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "plaza-canto", icono = "plaza-canto" },
                    new FormaDato { id = "hilo-abierto", icono = "hilo-abierto" },
                };
            });

            // 3. Relectura opcional: la postal del Pasaje (conectada al signo clave del mundo 3).
            var relectura = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_RelecturaPostal.asset", d =>
            {
                d.idSigno = "relectura-postal";
                d.familia = "postal-pasaje";
                d.rasgo = "La postal del Pasaje releída en la calle nocturna";
                d.verbo = VerboDelSigno.Dudar;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.Oleo;
                d.frecuenciaMelodia = 587.33f;
                d.distanciaApartarse = 3f;
                d.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = "postal-del-pasaje",
                        tipo = TipoElementoSigno.Cosa,
                        idMundoOrigen = "mundo-3",
                        idSignoOrigen = "postal-vendedora",
                    },
                    new ElementoDato { id = "vendedora-barrio", tipo = TipoElementoSigno.Persona, idPaleta = "postal-noche" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "postal-del-pasaje",
                        idPersona = "vendedora-barrio",
                        idPaleta = "postal-noche",
                        idVarianteVisual = "vendedora-barrio",
                        ladoApartarse = -1,
                        alcanceZona = 6.2f,
                        paleta = PaletaRelecturaPostal,
                        pigmentoFigura = PaletaRelecturaPostal[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                    new FormaDato { id = "telon", icono = "telon" },
                };
            });

            // 4. Signo clave: la casa de la postal (dos usos y dos paletas luminosas, relectura permitida).
            var clave = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_CasaPostal.asset", d =>
            {
                d.idSigno = "casa-postal";
                d.familia = "casa-de-la-postal";
                d.rasgo = "Construida hace poco a partir de la imagen, habitada de verdad";
                d.verbo = VerboDelSigno.Dudar;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = true;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.Oleo;
                d.frecuenciaMelodia = 523.25f;
                d.distanciaApartarse = 3f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "casa-habitada", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quienes-habitan", tipo = TipoElementoSigno.Persona, idPaleta = "habitantes" },
                    new ElementoDato { id = "fiesta-calle", tipo = TipoElementoSigno.Persona, idPaleta = "fiesta" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "casa-habitada",
                        idPersona = "quienes-habitan",
                        idPaleta = "habitantes",
                        idVarianteVisual = "quienes-habitan",
                        ladoApartarse = -1,
                        alcanceZona = 8.4f,
                        paleta = PaletaHabitantes,
                        pigmentoFigura = PaletaHabitantes[0],
                    },
                    new UsoDato
                    {
                        idCosa = "casa-habitada",
                        idPersona = "fiesta-calle",
                        idPaleta = "fiesta",
                        idVarianteVisual = "fiesta-calle",
                        ladoApartarse = 1,
                        alcanceZona = 8.6f,
                        paleta = PaletaFiesta,
                        pigmentoFigura = PaletaFiesta[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "casa-abierta", icono = "casa-abierta" },
                    new FormaDato { id = "hilo-abierto", icono = "hilo-abierto" },
                    new FormaDato { id = "plaza-canto", icono = "plaza-canto" },
                };
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo5_BarrioViejo.asset", dm =>
            {
                dm.idMundo = IdMundo5;
                dm.nombreEscena = EscenaMundo5;
                dm.orden = 5;
                dm.tecnica = TecnicaDeColor.Oleo;
                dm.signos = new[] { umbral, carnaval, relectura, clave };
                dm.signosClaveRequeridos = new[] { "casa-postal" };
                dm.idSignoPigmento = "casa-postal";
                dm.nombreSiguienteMundo = "Regreso";
                dm.posicionEntrada = PosicionEntradaBarrio;

                // Luz nocturna propia del Barrio Viejo con Grisalla_Empaste (variante 1).
                // Dirección desde sur-suroeste a 30°: esculpe con relieve de óleo las cuatro fachadas y deja las traseras en noche profunda.
                dm.luz = new LuzDeMundo
                {
                    activa = true,
                    variante = 1,
                    rotacion = new Vector3(30f, 18f, 0f),
                    intensidad = 1.28f,
                    bandas = new Vector4(0.11f, 0.44f, 0.03f, 0.44f),
                    tonos = new Vector4(0.24f, 0.68f, 0.0f, 0.38f),
                    niebla = 0.40f,
                    nocheCielo = 0.88f,
                };
            });

            return (mundo, umbral, carnaval, relectura, clave);
        }
    }
}
