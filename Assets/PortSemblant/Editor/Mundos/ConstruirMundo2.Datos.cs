using PortSemblant.Datos;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Activos <see cref="DatosDeSigno"/> y <see cref="DatosDeMundo"/> del Mundo 2 (Almacenes del muelle).
    /// Todos los signos emplean <see cref="TecnicaDeColor.AcuarelaConTintaCorrida"/> y el verbo dominante <see cref="VerboDelSigno.Rastrear"/>.
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        struct DatosMundo2
        {
            public DatosDeMundo mundo;
            public DatosDeSigno umbral;
            public DatosDeSigno cajas;
            public DatosDeSigno cafe;
            public DatosDeSigno relecturaHielo;
        }

        // Umbral: pintura fresca y salitre sobre madera.
        static readonly Color[] PaletaUmbralPintura =
        {
            new(0.20f, 0.44f, 0.50f), // pizarra húmeda de muelle
            new(0.76f, 0.56f, 0.28f), // ocre de tablón
            new(0.74f, 0.30f, 0.20f), // pintura de tierra corrida
            new(0.86f, 0.82f, 0.72f), // papel salino
        };

        // Desarrollo: melaza, sal marina y tierra roja sobre madera de estiba.
        static readonly Color[] PaletaCajasEstiba =
        {
            new(0.36f, 0.62f, 0.64f), // sal marina
            new(0.58f, 0.28f, 0.16f), // melaza tibia
            new(0.78f, 0.30f, 0.18f), // tierra roja
            new(0.86f, 0.79f, 0.66f), // madera y pergamino
        };

        // Clave · Uso 1 (quien lo cultivó): verdes y tierra roja.
        static readonly Color[] PaletaCafeCultiva =
        {
            new(0.18f, 0.46f, 0.24f), // verde cafetal hondo
            new(0.72f, 0.27f, 0.17f), // tierra roja de ladera
            new(0.38f, 0.62f, 0.22f), // verde brote vivo (acento puro)
            new(0.84f, 0.72f, 0.56f), // barro seco y pergamino
        };

        // Clave · Uso 2 (quien lo carga en el puerto): añil, óxido, hueso.
        static readonly Color[] PaletaCafeCarga =
        {
            new(0.14f, 0.24f, 0.56f), // añil portuario
            new(0.86f, 0.81f, 0.70f), // hueso y cáñamo
            new(0.72f, 0.30f, 0.15f), // óxido de hierro (acento puro)
            new(0.48f, 0.54f, 0.66f), // pizarra de muelle
        };

        // Relectura: letrero del hielo rastreado hasta la cámara frigorífica.
        static readonly Color[] PaletaFrigorifico =
        {
            new(0.42f, 0.72f, 0.82f), // escarcha y salmuera
            new(0.24f, 0.42f, 0.64f), // acero frío
            new(0.16f, 0.34f, 0.62f), // azul hondo de cámara
            new(0.84f, 0.90f, 0.94f), // hielo y cal
        };

        static DatosMundo2 ConstruirDatos()
        {
            AsegurarCarpetaAsset(CarpetaDatos);

            var umbral = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_UmbralHuellas.asset", d =>
            {
                d.idSigno = "umbral-huellas";
                d.familia = "letrero-repintado";
                d.rasgo = "Gotea pintura fresca hasta unos zapatos";
                d.verbo = VerboDelSigno.Rastrear;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = true;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.permiteRelectura = false;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                d.frecuenciaMelodia = 440f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "huella-pintura-1", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-pintura-2", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "zapatos-con-pintura", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-repinta", tipo = TipoElementoSigno.Persona, idPaleta = "pintura" },
                };
                d.ordenHuellas = new[] { "huella-pintura-1", "huella-pintura-2" };
                d.idCosaDelRastro = "zapatos-con-pintura";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "zapatos-con-pintura",
                        idPersona = "quien-repinta",
                        idPaleta = "pintura",
                        idVarianteVisual = "quien-repinta",
                        alcanceZona = 4.6f,
                        paleta = PaletaUmbralPintura,
                        pigmentoFigura = PaletaUmbralPintura[2],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "rastro-pintura", icono = "huella" },
                    new FormaDato { id = "trazo-fresco", icono = "hilo-abierto" },
                };
                d.vecinosDistinguibles = System.Array.Empty<string>();
            });

            var cajas = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_DesarrolloCajas.asset", d =>
            {
                d.idSigno = "desarrollo-cajas";
                d.familia = "sello-produit-de-france";
                d.rasgo = "Manchadas de melaza, sal y tierra roja";
                d.verbo = VerboDelSigno.Rastrear;
                d.verbosAdicionales = new[] { VerboDelSigno.Distinguir };
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = false;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                d.frecuenciaMelodia = 493.88f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "caja-sello-gemelo", tipo = TipoElementoSigno.Signo, familia = "sello-produit-de-france", rasgo = "Sello idéntico sin mancha de carga" },
                    new ElementoDato { id = "huella-melaza", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-sal", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-tierra", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "carga-local-cajas", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-estiba-cajas", tipo = TipoElementoSigno.Persona, idPaleta = "estiba" },
                };
                d.ordenHuellas = new[] { "huella-melaza", "huella-sal", "huella-tierra" };
                d.idCosaDelRastro = "carga-local-cajas";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "carga-local-cajas",
                        idPersona = "quien-estiba-cajas",
                        idPaleta = "estiba",
                        idVarianteVisual = "quien-estiba-cajas",
                        alcanceZona = 4.8f,
                        paleta = PaletaCajasEstiba,
                        pigmentoFigura = PaletaCajasEstiba[2],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "carga-mar-sal", icono = "bloque" },
                    new FormaDato { id = "rastro-estiba", icono = "huella" },
                    new FormaDato { id = "lona-carga", icono = "vela" },
                };
                d.vecinosDistinguibles = new[] { "caja-sello-gemelo" };
            });

            var cafe = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_ClaveSacoCafe.asset", d =>
            {
                d.idSigno = "clave-saco-cafe";
                d.familia = "origen-saco-cafe";
                d.rasgo = "Marca de mano, polvo del suelo y báscula";
                d.verbo = VerboDelSigno.Rastrear;
                d.verbosAdicionales = System.Array.Empty<VerboDelSigno>();
                d.esUmbral = false;
                d.esSignoClave = true;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                d.frecuenciaMelodia = 523.25f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "huella-mano", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-polvo-1", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-polvo-2", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "bascula-cafe", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-cultiva", tipo = TipoElementoSigno.Persona, idPaleta = "cultiva" },
                    new ElementoDato { id = "quien-carga", tipo = TipoElementoSigno.Persona, idPaleta = "carga" },
                };
                d.ordenHuellas = new[] { "huella-mano", "huella-polvo-1", "huella-polvo-2" };
                d.idCosaDelRastro = "bascula-cafe";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "bascula-cafe",
                        idPersona = "quien-cultiva",
                        idPaleta = "cultiva",
                        idVarianteVisual = "quien-cultiva",
                        alcanceZona = 5.4f,
                        paleta = PaletaCafeCultiva,
                        pigmentoFigura = PaletaCafeCultiva[0],
                    },
                    new UsoDato
                    {
                        idCosa = "bascula-cafe",
                        idPersona = "quien-carga",
                        idPaleta = "carga",
                        idVarianteVisual = "quien-carga",
                        alcanceZona = 5.6f,
                        paleta = PaletaCafeCarga,
                        pigmentoFigura = PaletaCafeCarga[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "saco-mano", icono = "saco" },
                    new FormaDato { id = "rastro-cafe", icono = "huella" },
                    new FormaDato { id = "lona-muelle", icono = "vela" },
                };
                d.vecinosDistinguibles = System.Array.Empty<string>();
            });

            var relecturaHielo = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_RelecturaHielo.asset", d =>
            {
                d.idSigno = "relectura-hielo";
                d.familia = "letrero-de-hielo";
                d.rasgo = "Rastro de salmuera hasta el almacén frigorífico";
                d.verbo = VerboDelSigno.Rastrear;
                d.verbosAdicionales = new[] { VerboDelSigno.Distinguir };
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.permiteRelectura = true;
                d.requiereCosa = true;
                d.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                d.frecuenciaMelodia = 659.25f;
                d.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = "hielo-del-mercado",
                        tipo = TipoElementoSigno.Signo,
                        familia = "letrero-de-hielo",
                        rasgo = "Letrero del hielo en el Mercado de Hierro",
                        idMundoOrigen = "mundo-1",
                        idSignoOrigen = "hielo",
                    },
                    new ElementoDato { id = "huella-frio-1", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-frio-2", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-frio-3", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "camara-frigorifica", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-cuida-frigorifico", tipo = TipoElementoSigno.Persona, idPaleta = "frigorifico" },
                };
                d.ordenHuellas = new[] { "huella-frio-1", "huella-frio-2", "huella-frio-3" };
                d.idCosaDelRastro = "camara-frigorifica";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "camara-frigorifica",
                        idPersona = "quien-cuida-frigorifico",
                        idPaleta = "frigorifico",
                        idVarianteVisual = "quien-cuida-frigorifico",
                        alcanceZona = 4.6f,
                        paleta = PaletaFrigorifico,
                        pigmentoFigura = PaletaFrigorifico[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "hielo-frigorifico", icono = "bloque" },
                    new FormaDato { id = "hielo-rastro", icono = "hielo-partido" },
                };
                d.vecinosDistinguibles = new[] { "hielo-del-mercado" };
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo2_Almacenes.asset", dm =>
            {
                dm.idMundo = IdMundo;
                dm.nombreEscena = NombreEscenaMundo2;
                dm.orden = 2;
                dm.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                dm.signos = new[] { umbral, cajas, cafe, relecturaHielo };
                dm.signosClaveRequeridos = new[] { "clave-saco-cafe" };
                dm.idSignoPigmento = "clave-saco-cafe";
                dm.nombreSiguienteMundo = "Pasaje";
                dm.posicionEntrada = EntradaAlmacenes;
                // Luz propia de media mañana gestionada por HoraDelDia (sin luz direccional duplicada en la escena).
                dm.luz = new LuzDeMundo
                {
                    activa = true,
                    variante = 0,
                    rotacion = new Vector3(36f, -38f, 0f),
                    intensidad = 1.68f,
                    bandas = new Vector4(0.11f, 0.52f, 0.04f, 0.22f),
                    tonos = new Vector4(0.46f, 0.84f, 0.18f, 0.25f),
                    niebla = 0.88f,
                };
            });

            return new DatosMundo2
            {
                mundo = mundo,
                umbral = umbral,
                cajas = cajas,
                cafe = cafe,
                relecturaHielo = relecturaHielo,
            };
        }
    }
}
