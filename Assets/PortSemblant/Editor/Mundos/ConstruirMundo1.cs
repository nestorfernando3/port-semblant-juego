using System;
using System.Collections.Generic;
using System.Linq;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 1: Mercado de Hierro (Distinguir · Amanecer · Acuarela).
    /// Genera sus activos <see cref="DatosDeSigno"/> y <see cref="DatosDeMundo"/> en <c>Datos/Mundo1/</c>
    /// y la escena aditiva <c>Mercado.unity</c>.
    /// </summary>
    public sealed class ConstruirMundo1 : IConstructorDeMundo
    {
        public const float InicioMercado = 10f;
        public const float FinMercado = 46f;
        const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo1/";

        public int Orden => 1;
        public string NombreEscena => "Mercado";

        static readonly Color[] PaletaCestas =
        {
            new(0.22f, 0.44f, 0.66f), new(0.90f, 0.72f, 0.28f), new(0.24f, 0.64f, 0.56f), new(0.88f, 0.84f, 0.74f),
        };
        static readonly Color[] PaletaSeca =
        {
            new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f),
        };
        static readonly Color[] PaletaPesca =
        {
            new(0.12f, 0.31f, 0.70f), new(0.20f, 0.62f, 0.52f), new(0.94f, 0.50f, 0.14f), new(0.50f, 0.68f, 0.80f),
        };
        static readonly Color[] PaletaVivo =
        {
            new(0.10f, 0.48f, 0.52f), new(0.22f, 0.68f, 0.46f), new(0.88f, 0.62f, 0.18f), new(0.62f, 0.80f, 0.78f),
        };
        static readonly Color[] PaletaFrito =
        {
            new(0.86f, 0.32f, 0.14f), new(0.94f, 0.58f, 0.16f), new(0.48f, 0.24f, 0.42f), new(0.92f, 0.78f, 0.52f),
        };
        static readonly Color[] PaletaHielo =
        {
            new(0.26f, 0.52f, 0.78f), new(0.54f, 0.78f, 0.86f), new(0.20f, 0.34f, 0.58f), new(0.82f, 0.90f, 0.94f),
        };
        static readonly Color[] PaletaToldos =
        {
            new(0.80f, 0.34f, 0.38f), new(0.92f, 0.70f, 0.26f), new(0.34f, 0.58f, 0.44f), new(0.92f, 0.85f, 0.72f),
        };

        public DatosDeMundo Construir(MaterialesBase m)
        {
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Mercado de Hierro").transform;
            float largo = FinMercado - InicioMercado;
            float centro = (InicioMercado + FinMercado) / 2f;

            MaterialesBase.Caja("Suelo", raiz, 0f, -1.5f, centro, 64f, 3f, largo, m.Papel);
            // Suelo continuo tras el arco hacia los almacenes.
            MaterialesBase.Caja("Suelo salida almacenes", raiz, 0f, -1.5f, FinMercado + 6f, 28f, 3f, 12f, m.Claro);

            MaterialesBase.Limite("Límite oeste", raiz, -13f, centro, 0.2f, largo);
            MaterialesBase.Limite("Límite este", raiz, 13f, centro, 0.2f, largo);
            // Cierra los flancos de la entrada sur (z = InicioMercado) para que nadie rodee el mercado hacia el vacío.
            MaterialesBase.Limite("Límite entrada sur oeste", raiz, -22.6f, InicioMercado, 19.4f, 0.4f);
            MaterialesBase.Limite("Límite entrada sur este", raiz, 22.6f, InicioMercado, 19.4f, 0.4f);
            // Límite norte partido por el vano de la salida hacia los almacenes (x en [-3.5, 3.5]).
            MaterialesBase.Limite("Límite norte izq.", raiz, -8.25f, FinMercado - 0.5f, 9.5f, 0.2f);
            MaterialesBase.Limite("Límite norte der.", raiz, 8.25f, FinMercado - 0.5f, 9.5f, 0.2f);
            MaterialesBase.Limite("Límite almacenes oeste", raiz, -5.5f, FinMercado + 5f, 0.2f, 11f);
            MaterialesBase.Limite("Límite almacenes este", raiz, 5.5f, FinMercado + 5f, 0.2f, 11f);
            MaterialesBase.Limite("Límite almacenes fondo", raiz, 0f, FinMercado + 10.5f, 11.4f, 0.2f);

            ConstruirNaveDeHierro(raiz, m);

            // 1. Umbral: dos cestas con la misma etiqueta (una con gaviotas y olor a mar, otra vacía).
            ConstruirUmbralCestas(raiz, datos.umbral, m);

            // 2. Clave: los cuatro letreros de pescado (el de quien seca tiene dos usos y sustituye a PruebaDeColor).
            ConstruirPuestoSeca(raiz, datos.seco, m);
            ConstruirPuestoSimple(raiz, 8.4f, 19f, -90f, "Lo trae vivo", datos.vivo, "vivo", "seco",
                Estanque, new Vector3(0f, -0.02f, 1f), 38f, 0.08f, PaletaVivo, LetreroRehechoVivo, m);
            ConstruirPuestoSimple(raiz, -8.4f, 29f, 90f, "Lo fríe", datos.frito, "frito", "hielo",
                Fogon, new Vector3(-0.34f, -0.02f, 0.94f), 38f, 0.08f, PaletaFrito, LetreroRehechoFrito, m);
            ConstruirPuestoSimple(raiz, 8.4f, 29f, -90f, "Solo vende hielo", datos.hielo, "hielo", "frito",
                Hielo, new Vector3(0.34f, -0.02f, 0.94f), 38f, 0.08f, PaletaHielo, LetreroRehechoHielo, m);

            // 3. Desarrollo: los toldos (cambiar uno altera lo que dicen los vecinos).
            ConstruirDesarrolloToldos(raiz, datos.toldos, m);

            // 3b. Cartel de la figura en pose de vendedora (círculo cerrado) y gesto/dibujo «la que vende».
            ConstruirCartelVendedoraYLaQueVende(raiz, m);

            // 4. Ambientación agrupada por oficio y cierre del paso lateral del fondo izquierdo.
            VestirMercado(raiz, m);

            // 4b. Dos personas de paso que recorren la nave del mercado.
            ConstruirTranseuntes(raiz);

            // 5. Salida hacia los almacenes (se abre al rehacer los signos clave).
            ConstruirSalidaAlmacenes(raiz, m);

            // Encuadres compuestos de la nave y la salida hacia los almacenes.
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);
            MaterialesBase.CrearEncuadre("Encuadre: Entrada del mercado", encuadres,
                new Vector3(0f, 3f, 10.25f), new Vector3(30f, 8f, 12.5f),
                new Vector3(0f, 0f, 10f), new Vector3(3.2f, 2.8f, -1.5f), new Vector3(-0.8f, 2.4f, 21.0f),
                45f, new Vector2(16f, 9f), 3);
            MaterialesBase.CrearEncuadre("Encuadre: Nave de los puestos", encuadres,
                new Vector3(0f, 3f, 21.0f), new Vector3(30f, 8f, 11.0f),
                new Vector3(0f, 0f, 21f), new Vector3(-1.3f, 2.7f, 8.6f), new Vector3(0.2f, 1.9f, 24.5f),
                48f, new Vector2(16f, 9f), 4);
            MaterialesBase.CrearEncuadre("Encuadre: Fondo del mercado", encuadres,
                new Vector3(0f, 3f, 35.5f), new Vector3(30f, 8f, 19.0f),
                new Vector3(0f, 0f, 34f), new Vector3(2.0f, 2.8f, 20.5f), new Vector3(-0.4f, 2.0f, 37.0f),
                46f, new Vector2(16f, 9f), 5);
            MaterialesBase.CrearEncuadre("Encuadre: Paso a los almacenes", encuadres,
                new Vector3(0f, 3f, 49.0f), new Vector3(24f, 8f, 10.0f),
                new Vector3(0f, 0f, 47f), new Vector3(2.6f, 2.8f, 37.2f), new Vector3(0f, 2.0f, 51.0f),
                46f, new Vector2(16f, 9f), 6);

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }

        static (DatosDeMundo mundo, DatosDeSigno umbral, DatosDeSigno seco, DatosDeSigno vivo, DatosDeSigno frito, DatosDeSigno hielo, DatosDeSigno toldos) ConstruirDatos()
        {
            var umbral = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_UmbralCestas.asset", d =>
            {
                d.idSigno = "umbral-cestas";
                d.familia = "etiqueta-cesta";
                d.rasgo = "Huele a mar y reúne gaviotas";
                d.esUmbral = true;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 440f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "umbral-cesta-vacia", tipo = TipoElementoSigno.Signo, familia = "etiqueta-cesta", rasgo = "Cesta sin mar ni gaviotas" },
                    new ElementoDato { id = "gaviotas-del-mar", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-recoge-cestas", tipo = TipoElementoSigno.Persona, idPaleta = "cestas" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "gaviotas-del-mar", idPersona = "quien-recoge-cestas", idPaleta = "cestas",
                        idVarianteVisual = "cestas", alcanceZona = 3.4f, paleta = PaletaCestas,
                        pigmentoFigura = PaletaCestas[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "gaviota", icono = "gaviota" },
                    new FormaDato { id = "ola-cesta", icono = "ola-cesta" },
                };
                d.vecinosDistinguibles = new[] { "umbral-cesta-vacia" };
            });

            var seco = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Seco.asset", d =>
            {
                d.idSigno = "seco";
                d.familia = "letrero-impreso-de-pescado";
                d.rasgo = "Seca el pescado";
                d.esUmbral = false;
                d.esSignoClave = true;
                d.esDesarrollo = false;
                d.permiteRelectura = true;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 523.25f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "pescado-seco", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-seca", tipo = TipoElementoSigno.Persona, idPaleta = "seco" },
                    new ElementoDato { id = "quien-pesca", tipo = TipoElementoSigno.Persona, idPaleta = "pesca" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "pescado-seco", idPersona = "quien-seca", idPaleta = "seco",
                        idVarianteVisual = "quien-seca", alcanceZona = 4.5f, paleta = PaletaSeca,
                        pigmentoFigura = PaletaSeca[0],
                    },
                    new UsoDato
                    {
                        idCosa = "pescado-seco", idPersona = "quien-pesca", idPaleta = "pesca",
                        idVarianteVisual = "quien-pesca", alcanceZona = 5.0f, paleta = PaletaPesca,
                        pigmentoFigura = PaletaPesca[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "pescado-tendido", icono = "pescado-tendido" },
                    new FormaDato { id = "espina", icono = "espina" },
                    new FormaDato { id = "pez-salto", icono = "pez-salto" },
                };
                d.vecinosDistinguibles = new[] { "vivo", "frito", "hielo" };
            });

            var vivo = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Vivo.asset", d =>
            {
                d.idSigno = "vivo";
                d.familia = "letrero-impreso-de-pescado";
                d.rasgo = "Trae el pescado vivo";
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 587.33f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "pescado-vivo", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-lo-trae-vivo", tipo = TipoElementoSigno.Persona, idPaleta = "vivo" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "pescado-vivo", idPersona = "quien-lo-trae-vivo", idPaleta = "vivo",
                        idVarianteVisual = "vivo", alcanceZona = 4.4f, paleta = PaletaVivo,
                        pigmentoFigura = PaletaVivo[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "cola", icono = "cola" },
                    new FormaDato { id = "pescado-en-agua", icono = "pescado-en-agua" },
                };
                d.vecinosDistinguibles = new[] { "seco", "frito", "hielo" };
            });

            var frito = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Frito.asset", d =>
            {
                d.idSigno = "frito";
                d.familia = "letrero-impreso-de-pescado";
                d.rasgo = "Fríe el pescado";
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 493.88f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "pescado-frito", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-frie", tipo = TipoElementoSigno.Persona, idPaleta = "frito" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "pescado-frito", idPersona = "quien-frie", idPaleta = "frito",
                        idVarianteVisual = "frito", alcanceZona = 4.4f, paleta = PaletaFrito,
                        pigmentoFigura = PaletaFrito[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "sarten", icono = "sarten" },
                    new FormaDato { id = "pescado-en-aceite", icono = "pescado-en-aceite" },
                };
                d.vecinosDistinguibles = new[] { "seco", "vivo", "hielo" };
            });

            var hielo = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Hielo.asset", d =>
            {
                d.idSigno = "hielo";
                d.familia = "letrero-impreso-de-pescado";
                d.rasgo = "Solo vende hielo";
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = false;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 659.25f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "hielo-en-bloque", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-vende-hielo", tipo = TipoElementoSigno.Persona, idPaleta = "hielo" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "hielo-en-bloque", idPersona = "quien-vende-hielo", idPaleta = "hielo",
                        idVarianteVisual = "hielo", alcanceZona = 4.4f, paleta = PaletaHielo,
                        pigmentoFigura = PaletaHielo[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "bloque", icono = "bloque" },
                    new FormaDato { id = "hielo-partido", icono = "hielo-partido" },
                };
                d.vecinosDistinguibles = new[] { "seco", "vivo", "frito" };
            });

            var toldos = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Toldos.asset", d =>
            {
                d.idSigno = "toldos";
                d.familia = "toldo-mercado";
                d.rasgo = "Da sombra propia al corredor";
                d.esUmbral = false;
                d.esSignoClave = false;
                d.esDesarrollo = true;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.frecuenciaMelodia = 466.16f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "toldo-vecino", tipo = TipoElementoSigno.Signo, familia = "toldo-mercado", rasgo = "Repite el reclamo de los vecinos" },
                    new ElementoDato { id = "lona-de-sombra", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "quien-tiende-toldo", tipo = TipoElementoSigno.Persona, idPaleta = "toldos" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "lona-de-sombra", idPersona = "quien-tiende-toldo", idPaleta = "toldos",
                        idVarianteVisual = "toldos", alcanceZona = 4.2f, paleta = PaletaToldos,
                        pigmentoFigura = PaletaToldos[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "franjas", icono = "franjas" },
                    new FormaDato { id = "vela", icono = "vela" },
                };
                d.vecinosDistinguibles = new[] { "toldo-vecino" };
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo1_Mercado.asset", dm =>
            {
                dm.idMundo = "mundo-1";
                dm.nombreEscena = "Mercado";
                dm.orden = 1;
                dm.tecnica = TecnicaDeColor.Acuarela;
                dm.signos = new[] { umbral, seco, vivo, frito, hielo, toldos };
                dm.signosClaveRequeridos = new[] { "seco", "vivo", "frito", "hielo" };
                dm.idSignoPigmento = "seco";
                dm.nombreSiguienteMundo = "Almacenes";
                dm.posicionEntrada = new Vector3(0f, 0.05f, 10f);
            });

            return (mundo, umbral, seco, vivo, frito, hielo, toldos);
        }

        static void ConstruirNaveDeHierro(Transform raiz, MaterialesBase m)
        {
            Transform nave = MaterialesBase.Contenedor("Nave de hierro", raiz);

            for (int i = 0; i <= 6; i++)
            {
                float z = InicioMercado + i * 6f;
                FabricaDeModelos.ColumnaBaja(nave, new Vector3(-12f, 0f, z));
                FabricaDeModelos.ColumnaAlta(nave, new Vector3(-5f, 0f, z));
                FabricaDeModelos.ColumnaAlta(nave, new Vector3(5f, 0f, z));
                FabricaDeModelos.ColumnaBaja(nave, new Vector3(12f, 0f, z));
                FabricaDeModelos.ArcoMercado(nave, new Vector3(0f, 8.4f, z));
            }

            for (int i = 0; i < 6; i++)
            {
                float cz = InicioMercado + 3f + i * 6f;
                FabricaDeModelos.VigaMercado(nave, new Vector3(-12f, 4.92f, cz));
                FabricaDeModelos.VigaMercado(nave, new Vector3(-5f, 7.92f, cz));
                FabricaDeModelos.VigaMercado(nave, new Vector3(5f, 7.92f, cz));
                FabricaDeModelos.VigaMercado(nave, new Vector3(12f, 4.92f, cz));
                FabricaDeModelos.VigaMercado(nave, new Vector3(0f, 10.55f, cz));
                FabricaDeModelos.CubiertaMercado(nave, new Vector3(-8.8f, 5.12f, cz), 0f);
                FabricaDeModelos.CubiertaMercado(nave, new Vector3(8.8f, 5.12f, cz), 180f);
            }
        }

        static void ConstruirUmbralCestas(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            // Colocado en la explanada ante el arco del mercado, lejos de los cuatro puestos para no teñir ninguno.
            Transform u = MaterialesBase.Contenedor("Umbral: Dos cestas", raiz);
            u.SetPositionAndRotation(new Vector3(-6.2f, 0f, 5.2f), Quaternion.Euler(0f, 122f, 0f));

            // Dos cestas con la misma etiqueta impresa: izquierda huele a mar con gaviotas; derecha vacía.
            Transform cestaMar = FabricaDeModelos.Cesta(u, "Cesta del mar", new Vector3(-1.05f, 0f, 0.65f), true, m);
            Transform cestaVacia = FabricaDeModelos.Cesta(u, "Cesta vacía", new Vector3(1.15f, 0f, 0.65f), false, m);

            Transform etiquetaMar = MaterialesBase.Contenedor("Etiqueta mar", u);
            etiquetaMar.localPosition = new Vector3(-1.05f, 1.12f, 1.32f);
            MaterialesBase.Lamina(MaterialesBase.Caja("Etiqueta impresa", etiquetaMar, 0f, 0f, 0f, 1.15f, 0.42f, 0.05f, m.Impreso, false), "panier");

            Transform etiquetaVacia = MaterialesBase.Contenedor("Etiqueta vacía", u);
            etiquetaVacia.localPosition = new Vector3(1.15f, 1.12f, 1.32f);
            MaterialesBase.Lamina(MaterialesBase.Caja("Etiqueta gemela", etiquetaVacia, 0f, 0f, 0f, 1.15f, 0.42f, 0.05f, m.Impreso, false), "panier");

            HabitanteEnEscena persona = MontarPersonajes.CrearHabitante(
                u, "Quien recoge cestas", "quien-recoge-cestas",
                new Vector3(0.05f, 0f, -0.55f), 0f,
                new Vector3(-0.35f, 0f, -0.35f), -26f, m);

            // Visual rehecho de la etiqueta del umbral (solo aparece donde llegó la acuarela).
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: cestas", u);
            MaterialesBase.Caja("TablaCesta", rehecho, -1.05f, 1.12f, 1.34f, 1.35f, 0.56f, 0.04f, m.TablaS, false)
                .localRotation = Quaternion.Euler(0f, 0f, -2f);
            MaterialesBase.Malla("OlaEtiqueta", rehecho, m.MallaOla, new Vector3(-1.05f, 1.02f, 1.38f), 0f, new Vector3(0.55f, 0.16f, 1f), m.OlaS);
            MaterialesBase.Caja("AlaGaviotaI", rehecho, -1.16f, 1.24f, 1.39f, 0.24f, 0.045f, 0.02f, m.CuerdaS, false)
                .localRotation = Quaternion.Euler(0f, 0f, 22f);
            MaterialesBase.Caja("AlaGaviotaD", rehecho, -0.94f, 1.24f, 1.39f, 0.24f, 0.045f, 0.02f, m.CuerdaS, false)
                .localRotation = Quaternion.Euler(0f, 0f, -22f);

            ZonaDeColor zona = MaterialesBase.Zona(
                u, "umbral-cestas", new Vector3(-0.2f, 1.2f, 0.2f), 3.4f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(etiquetaMar), PaletaCestas);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", u);
            sopFormas.localPosition = new Vector3(0.05f, 2.18f, 1.28f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.40f, 0.90f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", u);
            sopAbs.localPosition = new Vector3(0.05f, 1.72f, 1.35f);

            PuntoDeElemento pSigno = AnadirPunto(etiquetaMar.gameObject, "umbral-cestas", TipoElementoSigno.Signo, Vector3.zero, 0.18f);
            PuntoDeElemento pGemela = AnadirPunto(etiquetaVacia.gameObject, "umbral-cesta-vacia", TipoElementoSigno.Signo, Vector3.zero, 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(cestaMar.gameObject, "gaviotas-del-mar", TipoElementoSigno.Cosa, new Vector3(0f, 1.62f, 0f), 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(persona.gameObject, "quien-recoge-cestas", TipoElementoSigno.Persona, new Vector3(0f, 1.35f, 0f), 0.18f);

            var enc = u.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { etiquetaMar, etiquetaVacia, cestaMar, cestaVacia, persona.transform, sopFormas },
                new Vector3(0f, 0f, 4.2f), 4.8f, new Vector3(0f, -0.02f, 1f), 40f, 0.08f);

            var enEscena = u.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pGemela, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-recoge-cestas",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = persona,
                    },
                },
                sopFormas, sopAbs, etiquetaVacia, letrero: etiquetaMar);
        }

        struct NucleoPuestoSeca
        {
            public Transform puesto;
            public Transform letrero;
            public Transform secadero;
            public Transform red;
            public HabitanteEnEscena quienSeca;
            public HabitanteEnEscena quienPesca;
            public GameObject raizSeca;
            public GameObject formaTendido;
            public GameObject formaEspina;
            public GameObject raizPesca;
        }

        static NucleoPuestoSeca ConstruirNucleoPuestoSeca(Transform raiz, MaterialesBase m)
        {
            Transform p = FabricaDeModelos.PuestoBase(raiz, "Seca el pescado", m);
            Transform letrero = LetreroImpresoPescado(p, m);
            Transform secadero = Secadero(p, m);

            HabitanteEnEscena quienSeca = MontarPersonajes.CrearHabitante(
                p, "Vendedor", "quien-seca",
                new Vector3(0.9f, 0f, -0.5f), 0f,
                new Vector3(0.65f, 0f, -0.25f), -24f, m);

            // Quien pesca está en el lado sur del puesto (+X local) para mantener distancia libre del puesto siguiente.
            HabitanteEnEscena quienPesca = MontarPersonajes.CrearHabitante(
                p, "Quien pesca", "quien-pesca",
                new Vector3(2.5f, 0f, 1.9f), 0f,
                new Vector3(2.15f, 0f, 1.75f), -32f, m);
            Transform red = FabricaDeModelos.Red(p, new Vector3(3.15f, 0f, 2.05f), -28f, "Red");

            // Uso 1: quien seca (cuatro pescados colgados; segunda forma: espina pintada, ambos bajo el mismo contenedor de ZonaDeColor).
            Transform raizSeca = MaterialesBase.Contenedor("Rehecho: quien lo seca", p);
            Transform aTendido = MaterialesBase.Contenedor("Forma: pescado tendido", raizSeca);
            MaterialesBase.Caja("Tabla", aTendido, 0f, 2.42f, 1.72f, 3.5f, 1.15f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            MaterialesBase.Caja("Cuerda", aTendido, 0f, 2.86f, 1.78f, 3.3f, 0.035f, 0.03f, m.CuerdaS, false).localRotation = Quaternion.Euler(0f, 0f, 1.1f);
            float[] largos = { 0.40f, 0.33f, 0.44f, 0.36f }, giros = { 84f, 95f, 88f, 99f };
            for (int i = 0; i < 4; i++)
                m.Pez(aTendido, new Vector3(-1.2f + i * 0.8f, 2.86f - largos[i], 1.79f), giros[i], largos[i]);

            Transform aEspina = MaterialesBase.Contenedor("Forma: espina", raizSeca);
            MaterialesBase.Caja("TablaEspina", aEspina, 0f, 2.42f, 1.72f, 3.5f, 1.15f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, 1.2f);
            MaterialesBase.Caja("ColumnaEspina", aEspina, -0.1f, 2.44f, 1.79f, 2.3f, 0.07f, 0.03f, m.CuerdaS, false);
            for (int i = 0; i < 6; i++)
                MaterialesBase.Caja("Costilla_" + i, aEspina, -0.95f + i * 0.34f, 2.44f, 1.79f, 0.06f, 0.65f - Mathf.Abs(i - 2.5f) * 0.12f, 0.03f, m.PezS, false);
            MaterialesBase.Caja("ColaEspina", aEspina, 1.15f, 2.44f, 1.79f, 0.38f, 0.48f, 0.03f, m.PezS, false).localRotation = Quaternion.Euler(0f, 0f, 45f);
            aEspina.gameObject.SetActive(false);

            // Uso 2: quien pesca (pez que salta sobre el agua).
            Transform bPesca = MaterialesBase.Contenedor("Rehecho: quien lo pesca", p);
            MaterialesBase.Caja("Tabla", bPesca, 0f, 2.52f, 1.72f, 3.5f, 1.05f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, 1.8f);
            m.Pez(bPesca, new Vector3(-0.1f, 2.70f, 1.79f), -17f, 0.80f);
            for (int i = 0; i < 2; i++)
                MaterialesBase.Malla("Ola", bPesca, m.MallaOla, new Vector3(-0.25f + i * 0.5f, 2.26f - i * 0.12f, 1.79f + i * 0.02f),
                    1.5f - i * 3f, new Vector3(1.4f, 0.30f, 1f), m.OlaS);

            return new NucleoPuestoSeca
            {
                puesto = p,
                letrero = letrero,
                secadero = secadero,
                red = red,
                quienSeca = quienSeca,
                quienPesca = quienPesca,
                raizSeca = raizSeca.gameObject,
                formaTendido = aTendido.gameObject,
                formaEspina = aEspina.gameObject,
                raizPesca = bPesca.gameObject,
            };
        }

        internal static ResultadoSignoDeRegreso ConstruirSignoClaveParaRegreso(Transform padre, MaterialesBase m)
        {
            NucleoPuestoSeca n = ConstruirNucleoPuestoSeca(padre, m);
            n.puesto.localPosition = Vector3.zero;
            n.puesto.localRotation = Quaternion.identity;

            return new ResultadoSignoDeRegreso
            {
                UsoA = n.raizSeca,
                UsoB = n.raizPesca,
                FormasUsoA = new[]
                {
                    new FormaVisualOpcional { idForma = "pescado-tendido", visual = n.formaTendido },
                    new FormaVisualOpcional { idForma = "espina", visual = n.formaEspina },
                },
                ImpresosBase = MaterialesBase.ImpresosDe(n.letrero),
                HabitantesUsoA = new[] { n.quienSeca },
                HabitantesUsoB = new[] { n.quienPesca },
                AlcanceZona = 4.4f,
                CentroZonaLocal = new Vector3(0.6f, 1.4f, 0.6f),
            };
        }

        static void ConstruirPuestoSeca(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            NucleoPuestoSeca n = ConstruirNucleoPuestoSeca(raiz, m);
            Transform p = n.puesto;
            p.SetPositionAndRotation(new Vector3(-8.4f, 0f, 19f), Quaternion.Euler(0f, 90f, 0f));

            Transform vecino = LetreroVecino(p, new Vector3(-2.22f, 2.25f, 1.36f), m);

            Renderer[] impresosLetrero = MaterialesBase.ImpresosDe(n.letrero);
            ZonaDeColor za = MaterialesBase.Zona(p, "quien lo seca", new Vector3(0.3f, 1.4f, 0.2f), 4.5f, n.raizSeca, impresosLetrero, PaletaSeca);
            ZonaDeColor zb = MaterialesBase.Zona(p, "quien lo pesca", new Vector3(1.8f, 1.3f, 1.4f), 5.0f, n.raizPesca, impresosLetrero, PaletaPesca);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", p);
            sopFormas.localPosition = new Vector3(0f, 2.82f, 1.86f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(3.20f, 0.90f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", p);
            sopAbs.localPosition = new Vector3(0f, 2.28f, 1.92f);

            PuntoDeElemento pSigno = AnadirPunto(n.letrero.gameObject, "seco", TipoElementoSigno.Signo, new Vector3(0f, 2.24f, 1.86f), 0.18f);
            PuntoDeElemento pVecino = AnadirPunto(vecino.gameObject, "vivo", TipoElementoSigno.Signo, Vector3.zero, 0.16f);
            PuntoDeElemento pCosa = AnadirPunto(n.secadero.gameObject, "pescado-seco", TipoElementoSigno.Cosa, new Vector3(-0.6f, 1.75f, 0.95f), 0.18f);
            PuntoDeElemento pSeca = AnadirPunto(n.quienSeca.gameObject, "quien-seca", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pPesca = AnadirPunto(n.quienPesca.gameObject, "quien-pesca", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = p.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { n.letrero, n.secadero, n.quienSeca.transform, n.quienPesca.transform, n.red, vecino, sopFormas },
                new Vector3(0f, 0f, 3.8f), 5.0f, new Vector3(-0.34f, -0.02f, 0.94f), 40f, 0.08f);

            var enEscena = p.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pVecino, pCosa, pSeca, pPesca },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-seca",
                        zona = za,
                        visualRehecho = n.raizSeca,
                        habitante = n.quienSeca,
                        formasOpcionales = new[]
                        {
                            new FormaVisualOpcional { idForma = "pescado-tendido", visual = n.formaTendido },
                            new FormaVisualOpcional { idForma = "espina", visual = n.formaEspina },
                        },
                    },
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-pesca",
                        zona = zb,
                        visualRehecho = n.raizPesca,
                        habitante = n.quienPesca,
                    },
                },
                sopFormas, sopAbs, vecino, letrero: n.letrero);
        }

        static void ConstruirPuestoSimple(
            Transform raiz, float x, float z, float giro, string nombre,
            DatosDeSigno datos, string idSigno, string idVecino,
            Func<Transform, MaterialesBase, Transform> construirCosa,
            Vector3 vistaLocal, float fov, float margen,
            Color[] paleta, Func<Transform, MaterialesBase, GameObject> construirRehecho, MaterialesBase m)
        {
            Transform p = FabricaDeModelos.PuestoBase(raiz, nombre, m);
            p.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, giro, 0f));

            Transform letrero = LetreroImpresoPescado(p, m);
            float ladoVecino = giro > 0f ? 2.22f : -2.22f;
            Transform vecino = LetreroVecino(p, new Vector3(ladoVecino, 2.25f, 1.36f), m);
            Transform cosa = construirCosa(p, m);

            string idPersona = datos.usos[0].idPersona;
            string idCosa = datos.usos[0].idCosa;

            HabitanteEnEscena vendedor = MontarPersonajes.CrearHabitante(
                p, "Vendedor", idPersona,
                new Vector3(0.9f, 0f, -0.5f), 0f,
                new Vector3(0.65f, 0f, -0.25f), -22f, m);

            GameObject visualRehecho = construirRehecho(p, m);
            ZonaDeColor zona = MaterialesBase.Zona(
                p, nombre, new Vector3(0.2f, 1.4f, 0.3f), 4.4f,
                visualRehecho, MaterialesBase.ImpresosDe(letrero), paleta);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", p);
            sopFormas.localPosition = new Vector3(0f, 2.82f, 1.86f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.40f, 0.90f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", p);
            sopAbs.localPosition = new Vector3(0f, 2.28f, 1.92f);

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, idSigno, TipoElementoSigno.Signo, new Vector3(0f, 2.24f, 1.86f), 0.18f);
            PuntoDeElemento pVecino = AnadirPunto(vecino.gameObject, idVecino, TipoElementoSigno.Signo, Vector3.zero, 0.16f);
            PuntoDeElemento pCosa = AnadirPunto(cosa.gameObject, idCosa, TipoElementoSigno.Cosa, Vector3.zero, 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(vendedor.gameObject, idPersona, TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = p.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, cosa, vendedor.transform, vecino, sopFormas },
                new Vector3(0f, 0f, 3.8f), 5.0f, vistaLocal, fov, margen);

            var enEscena = p.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pVecino, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = idPersona,
                        zona = zona,
                        visualRehecho = visualRehecho,
                        habitante = vendedor,
                    },
                },
                sopFormas, sopAbs, vecino, letrero: letrero);
        }

        static void ConstruirDesarrolloToldos(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            // Dos puestos vecinos enfrente (lado este, z=40.5 y z=43.8) que responden al cambiar este toldo.
            var toldosVecinos = new List<Transform>();
            var impresosVecinos = new List<Renderer>();
            var habVecinos = new List<HabitanteEnEscena>();

            foreach (float zVec in new[] { 40.5f, 43.8f })
            {
                Transform pv = MaterialesBase.Contenedor("Toldo vecino", raiz);
                pv.SetPositionAndRotation(new Vector3(8.4f, 0f, zVec), Quaternion.Euler(0f, -90f, 0f));
                MaterialesBase.Caja("MostradorVecino", pv, 0f, 0.5f, 0.7f, 2.8f, 1f, 1.3f, m.Mostrador);
                Transform t = MaterialesBase.Caja("ToldoInclinado", pv, 0f, 2.85f, 0.55f, 3.2f, 0.08f, 2.1f, m.Toldo);
                t.localRotation = Quaternion.Euler(14f, 0f, 0f);
                Transform cenefa = MaterialesBase.Lamina(MaterialesBase.Caja("CenefaImpresaVecino", pv, 0f, 2.55f, 1.55f, 2.9f, 0.34f, 0.05f, m.Impreso, false), "friso");
                impresosVecinos.AddRange(cenefa.GetComponentsInChildren<Renderer>());
                toldosVecinos.Add(t);

                HabitanteEnEscena hv = MontarPersonajes.CrearHabitante(
                    pv, "Vecino del toldo", "vecino-toldo-" + zVec,
                    new Vector3(0.4f, 0f, -0.4f), 0f,
                    new Vector3(0.2f, 0f, -0.1f), 28f, m);
                habVecinos.Add(hv);
            }

            // Desarrollo de los toldos (lado oeste, z=42.5, centrado entre columnas z=40 y z=46).
            // Se nombra «Desarrollo: Los toldos» para conservar exactos los cuatro «Puesto: » del sonido.
            Transform p = FabricaDeModelos.PuestoBase(raiz, "Los toldos", m);
            p.name = "Desarrollo: Los toldos";
            p.SetPositionAndRotation(new Vector3(-8.4f, 0f, 42.5f), Quaternion.Euler(0f, 90f, 0f));

            Transform letrero = MaterialesBase.Contenedor("Cenefa del toldo", p);
            MaterialesBase.Lamina(MaterialesBase.Caja("Banda impresa", letrero, 0f, 2.55f, 1.75f, 3.4f, 0.65f, 0.06f, m.Impreso, false), "toile");

            Transform gemela = MaterialesBase.Contenedor("Cenefa vecina", p);
            gemela.localPosition = new Vector3(2.22f, 2.25f, 1.36f);
            MaterialesBase.Lamina(MaterialesBase.Caja("Banda gemela", gemela, 0f, 0f, 0f, 0.72f, 0.42f, 0.05f, m.Impreso, false), "toile_gemela");

            Transform lona = MaterialesBase.Contenedor("Lona y tensores", p);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "RolloLona", lona, new Vector3(-0.9f, 1.24f, 0.7f), new Vector3(0.45f, 1.15f, 0.45f), m.Toldo, false)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            MaterialesBase.Caja("Tensor", lona, -0.9f, 1.95f, 0.9f, 0.05f, 1.5f, 0.05f, m.Tinta, false);

            HabitanteEnEscena tiende = MontarPersonajes.CrearHabitante(
                p, "Quien tiende el toldo", "quien-tiende-toldo",
                new Vector3(0.9f, 0f, -0.5f), 0f,
                new Vector3(0.6f, 0f, -0.2f), -26f, m);

            // Visual rehecho del toldo (franjas pintadas).
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: toldos", p);
            MaterialesBase.Caja("CenefaPintada", rehecho, 0f, 2.52f, 1.74f, 3.6f, 0.72f, 0.05f, m.TablaS, false);
            for (int i = 0; i < 6; i++)
                MaterialesBase.Caja("BandaColor_" + i, rehecho, -1.45f + i * 0.58f, 2.52f, 1.79f, 0.24f, 0.64f, 0.03f, i % 2 == 0 ? m.OlaS : m.AcentoS, false);

            ZonaDeColor zona = MaterialesBase.Zona(
                p, "toldos", new Vector3(0.2f, 1.4f, 0.3f), 4.2f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaToldos);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", p);
            sopFormas.localPosition = new Vector3(0f, 2.82f, 1.86f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.40f, 0.90f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", p);
            sopAbs.localPosition = new Vector3(0f, 2.28f, 1.92f);

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "toldos", TipoElementoSigno.Signo, new Vector3(0f, 2.24f, 1.86f), 0.18f);
            PuntoDeElemento pVecino = AnadirPunto(gemela.gameObject, "toldo-vecino", TipoElementoSigno.Signo, Vector3.zero, 0.16f);
            PuntoDeElemento pCosa = AnadirPunto(lona.gameObject, "lona-de-sombra", TipoElementoSigno.Cosa, new Vector3(-0.9f, 1.35f, 0.7f), 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(tiende.gameObject, "quien-tiende-toldo", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = p.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, lona, tiende.transform, gemela, sopFormas },
                new Vector3(0f, 0f, 3.8f), 5.0f, new Vector3(0f, -0.02f, 1f), 40f, 0.08f);

            var enEscena = p.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pVecino, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-tiende-toldo",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = tiende,
                    },
                },
                sopFormas, sopAbs, gemela,
                toldosVecinos.ToArray(), impresosVecinos.ToArray(), habVecinos.ToArray(), letrero: letrero);
        }

        static void ConstruirCartelVendedoraYLaQueVende(Transform raiz, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material madera = FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // 1. Cartel impreso de Le Catalogue: silueta de la figura con CÍRCULO CERRADO en pose de VENDEDORA,
            //    en el flanco este de la entrada del mercado (equilibrando el umbral de las cestas al oeste).
            Transform cartelRaiz = MaterialesBase.Contenedor("Cartel: Figura de círculo cerrado (vendedora)", raiz);
            cartelRaiz.SetPositionAndRotation(new Vector3(6.2f, 0f, 7.6f), Quaternion.Euler(0f, 28f, 0f));

            MaterialesBase.Caja("MuroCartelVendedora", cartelRaiz, 0f, 1.85f, 0.24f, 2.75f, 3.70f, 0.32f, piedra);
            MaterialesBase.Caja("MarcoCartelIzq", cartelRaiz, -1.42f, 1.85f, 0.20f, 0.14f, 3.82f, 0.40f, hierro, false);
            MaterialesBase.Caja("MarcoCartelDer", cartelRaiz, 1.42f, 1.85f, 0.20f, 0.14f, 3.82f, 0.40f, hierro, false);
            MaterialesBase.Caja("TejadilloCartel", cartelRaiz, 0f, 3.76f, -0.04f, 3.10f, 0.16f, 0.86f, hierro, false);

            Transform cartel = MaterialesBase.Contenedor("CartelImpresoVendedora", cartelRaiz);
            cartel.localPosition = new Vector3(0f, 1.92f, 0.03f);
            MaterialesBase.Lamina(MaterialesBase.Caja("BordeCartel", cartel, 0f, 0f, 0f, 1.96f, 2.70f, 0.04f, m.Impreso, false), "cartel_marchande", haciaAtras: true);

            // 2. Cómo la nombran los habitantes («la que vende»): pizarra pintada en grisalla con círculo abierto
            //    y una habitante de perfil señalando el trazo junto a una cesta del mercado.
            Transform nombrarRaiz = MaterialesBase.Contenedor("Nombrar: La que vende", raiz);
            nombrarRaiz.SetPositionAndRotation(new Vector3(-7.2f, 0f, 12.2f), Quaternion.Euler(0f, -28f, 0f));

            MaterialesBase.Caja("PostePizarraIzq", nombrarRaiz, -0.96f, 1.32f, 0.10f, 0.12f, 2.64f, 0.12f, maderaOsc);
            MaterialesBase.Caja("PostePizarraDer", nombrarRaiz, 0.96f, 1.32f, 0.10f, 0.12f, 2.64f, 0.12f, maderaOsc);
            MaterialesBase.Caja("TableroPizarra", nombrarRaiz, 0f, 1.72f, 0.06f, 2.10f, 1.66f, 0.08f, madera);
            MaterialesBase.Caja("PapelDibujoVende", nombrarRaiz, 0f, 1.72f, -0.005f, 1.80f, 1.36f, 0.03f, m.Papel, false);

            Transform dibujo = MaterialesBase.Contenedor("TintaLaQueVende", nombrarRaiz);
            dibujo.localPosition = new Vector3(0f, 1.72f, -0.035f);
            MaterialesBase.Caja("TrazoCuerpoVende", dibujo, -0.34f, -0.14f, 0f, 0.24f, 0.58f, 0.02f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, -8f);
            for (int i = 0; i < 11; i++)
            {
                float ang = (i * 22f + 55f) * Mathf.Deg2Rad;
                float cx = -0.28f + Mathf.Cos(ang) * 0.16f;
                float cy = 0.32f + Mathf.Sin(ang) * 0.16f;
                MaterialesBase.Caja("AroAbiertoDibujo_" + i, dibujo, cx, cy, 0f, 0.08f, 0.042f, 0.018f, m.Tinta, false)
                    .localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }
            MaterialesBase.Caja("TrazoBrazoVende", dibujo, 0.02f, 0.04f, 0f, 0.44f, 0.055f, 0.018f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, 8f);
            MaterialesBase.Caja("CestaDibujoBase", dibujo, 0.44f, -0.30f, 0f, 0.50f, 0.05f, 0.018f, m.Oscuro, false);
            MaterialesBase.Caja("CestaDibujoIzq", dibujo, 0.22f, -0.16f, 0f, 0.045f, 0.30f, 0.018f, m.Oscuro, false)
                .localRotation = Quaternion.Euler(0f, 0f, 12f);
            MaterialesBase.Caja("CestaDibujoDer", dibujo, 0.66f, -0.16f, 0f, 0.045f, 0.30f, 0.018f, m.Oscuro, false)
                .localRotation = Quaternion.Euler(0f, 0f, -12f);
            MaterialesBase.Caja("PezDibujoCuerpo", dibujo, 0.44f, -0.02f, 0f, 0.34f, 0.11f, 0.018f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, 14f);
            MaterialesBase.Caja("PezDibujoCola", dibujo, 0.64f, 0.04f, 0f, 0.12f, 0.12f, 0.018f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, 45f);

            HabitanteEnEscena vecina = MontarPersonajes.CrearHabitante(
                nombrarRaiz, "Habitante que la nombra", "vecina-la-que-vende",
                new Vector3(1.42f, 0f, -0.44f), -104f,
                new Vector3(1.28f, 0f, -0.38f), -120f, m);
            vecina.transform.localScale = new Vector3(0.96f, 0.95f, 0.96f);
            vecina.AplicarEstado(true, inmediato: true);
        }

        static void ConstruirSalidaAlmacenes(Transform raiz, MaterialesBase m)
        {
            Transform salida = MaterialesBase.Contenedor("Salida: Hacia los almacenes", raiz);
            salida.localPosition = new Vector3(0f, 0f, FinMercado - 0.6f);

            // Pilares y dintel de hierro del paso hacia los almacenes.
            MaterialesBase.Caja("PilarSalidaIzq", salida, -3.5f, 2.8f, 0f, 0.42f, 5.6f, 0.42f, m.Tinta);
            MaterialesBase.Caja("PilarSalidaDer", salida, 3.5f, 2.8f, 0f, 0.42f, 5.6f, 0.42f, m.Tinta);
            MaterialesBase.Caja("DintelSalida", salida, 0f, 5.5f, 0f, 7.6f, 0.75f, 0.46f, m.Oscuro);

            // Hojas de reja de hierro (pivote en cada pilar).
            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.3f, 0f, 0f);
            ConstruirHojaReja(hojaIzq, 1f, m);

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.3f, 0f, 0f);
            ConstruirHojaReja(hojaDer, -1f, m);

            // Colisionador de cierre mientras no se hayan rehecho los signos clave.
            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.8f, 4.4f, 0.4f);

            // Cinta impresa de Le Catalogue cruzando la reja cerrada.
            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.85f, -0.18f, 6.4f, 0.46f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            // Cinco medallones en el dintel: el umbral de las cestas a la izquierda y los cuatro letreros de pescado a la derecha.
            string[] idsSalida = { "umbral-cestas", "seco", "vivo", "frito", "hielo" };
            float[] xsMedallones = { -2.62f, -1.16f, 0.08f, 1.32f, 2.56f };
            MaterialesBase.Caja("SeparadorUmbralSalida", salida, -1.89f, 5.5f, -0.25f, 0.08f, 0.56f, 0.07f, m.Tinta, false);

            var medallones = new MedallonDeSalida[idsSalida.Length];
            for (int i = 0; i < idsSalida.Length; i++)
            {
                float mx = xsMedallones[i];
                bool esUmbral = i == 0;
                GameObject imp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_" + idsSalida[i], salida, mx, 5.5f, -0.26f,
                    esUmbral ? 0.78f : 0.64f, esUmbral ? 0.52f : 0.46f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
                GameObject pint;
                if (esUmbral)
                {
                    Transform pUmbral = MaterialesBase.Contenedor("MedallonPintado_" + idsSalida[i], salida);
                    pUmbral.localPosition = new Vector3(mx, 5.5f, -0.26f);
                    MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonCestaBase", pUmbral,
                        Vector3.zero, new Vector3(0.76f, 0.52f, 0.14f), m.Papel, false);
                    MaterialesBase.Caja("MedallonAlaI", pUmbral, -0.14f, 0.08f, -0.08f, 0.24f, 0.05f, 0.03f, m.Tinta, false)
                        .localRotation = Quaternion.Euler(0f, 0f, 20f);
                    MaterialesBase.Caja("MedallonAlaD", pUmbral, 0.14f, 0.08f, -0.08f, 0.24f, 0.05f, 0.03f, m.Tinta, false)
                        .localRotation = Quaternion.Euler(0f, 0f, -20f);
                    pint = pUmbral.gameObject;
                }
                else
                {
                    Transform pSigno = MaterialesBase.Contenedor("MedallonPintado_" + idsSalida[i], salida);
                    pSigno.localPosition = new Vector3(mx, 5.5f, -0.26f);
                    MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondo_" + idsSalida[i], pSigno,
                        Vector3.zero, new Vector3(0.64f, 0.48f, 0.14f), m.Papel, false);
                    DibujarMedallonDePescado(pSigno, idsSalida[i], m.Tinta);
                    pint = pSigno.gameObject;
                }
                pint.SetActive(false);
                medallones[i] = new MedallonDeSalida { idSigno = idsSalida[i], impreso = imp, pintado = pint };
            }

            // Silueta de los almacenes al otro lado del arco para leer el destino sin texto.
            FabricaDeModelos.Almacen(salida, new Vector3(-11.2f, 0f, 11.1f), 90f);
            FabricaDeModelos.Almacen(salida, new Vector3(11.2f, 0f, 11.1f), -90f);
            FabricaDeModelos.Cajas(salida, new Vector3(-3.8f, 0f, 5.4f), 18f);
            FabricaDeModelos.Cajas(salida, new Vector3(3.9f, 0f, 5.8f), -24f);
            FabricaDeModelos.Farol(salida, new Vector3(4.6f, 0f, 2.8f), -120f);

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar("mundo-1", hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones, FinMercado + 1.4f);
        }

        /// <summary>Un dibujo distinto por puesto: colgado, nadando, en la sartén y sobre hielo.</summary>
        static void DibujarMedallonDePescado(Transform padre, string id, Material tinta)
        {
            void Trazo(string nombre, float x, float y, float ancho, float alto, float giro) =>
                MaterialesBase.Caja(nombre, padre, x, y, -0.08f, ancho, alto, 0.03f, tinta, false)
                    .localRotation = Quaternion.Euler(0f, 0f, giro);
            void Mancha(string nombre, float x, float y, float ancho, float alto) =>
                MaterialesBase.Pieza(PrimitiveType.Sphere, nombre, padre, new Vector3(x, y, -0.08f), new Vector3(ancho, alto, 0.04f), tinta, false);

            switch (id)
            {
                case "seco":
                    Trazo("MedallonCuerda", 0f, 0.13f, 0.36f, 0.03f, 0f);
                    for (int i = -1; i <= 1; i++) Mancha("MedallonColgado_" + (i + 1), i * 0.12f, 0f, 0.07f, 0.22f);
                    break;
                case "vivo":
                    Mancha("MedallonPezVivo", -0.03f, 0.05f, 0.26f, 0.12f);
                    Trazo("MedallonColaVivo", 0.13f, 0.05f, 0.09f, 0.09f, 45f);
                    Trazo("MedallonOlaI", -0.09f, -0.11f, 0.19f, 0.035f, 14f);
                    Trazo("MedallonOlaD", 0.09f, -0.11f, 0.19f, 0.035f, -14f);
                    break;
                case "frito":
                    Mancha("MedallonSarten", -0.06f, 0f, 0.26f, 0.24f);
                    Trazo("MedallonMango", 0.15f, 0.04f, 0.20f, 0.05f, 12f);
                    break;
                case "hielo":
                    Trazo("MedallonHieloI", -0.11f, -0.05f, 0.14f, 0.14f, 8f);
                    Trazo("MedallonHieloD", 0.09f, -0.06f, 0.14f, 0.14f, -10f);
                    Trazo("MedallonHieloAlto", -0.01f, 0.11f, 0.13f, 0.13f, 45f);
                    break;
            }
        }

        static void ConstruirHojaReja(Transform pivote, float direccion, MaterialesBase m)
        {
            float ancho = 3.2f;
            MaterialesBase.Caja("BarraSuperior", pivote, direccion * ancho * 0.5f, 3.6f, 0f, ancho, 0.12f, 0.10f, m.Tinta, false);
            MaterialesBase.Caja("BarraMedia", pivote, direccion * ancho * 0.5f, 1.9f, 0f, ancho, 0.10f, 0.10f, m.Tinta, false);
            MaterialesBase.Caja("BarraInferior", pivote, direccion * ancho * 0.5f, 0.25f, 0f, ancho, 0.12f, 0.10f, m.Tinta, false);
            for (int i = 0; i <= 5; i++)
                MaterialesBase.Caja("Barrote_" + i, pivote, direccion * (0.2f + i * 0.56f), 1.95f, 0f, 0.08f, 3.6f, 0.08f, m.Tinta, false);
        }

        static Transform LetreroImpresoPescado(Transform p, MaterialesBase m)
        {
            Transform letrero = MaterialesBase.Contenedor("Letrero", p);
            MaterialesBase.Lamina(MaterialesBase.Caja("Letrero impreso", letrero, 0f, 2.55f, 1.75f, 3.2f, 0.8f, 0.06f, m.Impreso), "poisson");
            return letrero;
        }

        static Transform LetreroVecino(Transform p, Vector3 localPos, MaterialesBase m)
        {
            // Réplica colgada en el poste exterior que permite distinguir este letrero de su vecino dentro del mismo cuadro.
            Transform v = MaterialesBase.Contenedor("Letrero vecino", p);
            v.localPosition = localPos;
            MaterialesBase.Lamina(MaterialesBase.Caja("Placa vecina", v, 0f, 0f, 0f, 0.72f, 0.42f, 0.04f, m.Impreso, false), "poisson_gemelo");
            return v;
        }

        static GameObject LetreroRehechoVivo(Transform p, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Rehecho: lo trae vivo", p);
            MaterialesBase.Caja("Tabla", r, 0f, 2.48f, 1.72f, 3.5f, 1.1f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, 1.4f);
            MaterialesBase.Malla("OlaA", r, m.MallaOla, new Vector3(0f, 2.22f, 1.79f), 0f, new Vector3(1.5f, 0.28f, 1f), m.OlaS);
            m.Pez(r, new Vector3(-0.55f, 2.66f, 1.79f), 12f, 0.52f);
            m.Pez(r, new Vector3(0.65f, 2.58f, 1.79f), -16f, 0.46f);
            return r.gameObject;
        }

        static GameObject LetreroRehechoFrito(Transform p, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Rehecho: lo fríe", p);
            MaterialesBase.Caja("Tabla", r, 0f, 2.48f, 1.72f, 3.5f, 1.1f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "CalderoPintado", r, new Vector3(-0.25f, 2.28f, 1.79f), new Vector3(1.35f, 0.52f, 0.08f), m.CuerdaS, false);
            MaterialesBase.Caja("MangoPintado", r, 0.72f, 2.38f, 1.79f, 0.9f, 0.12f, 0.04f, m.CuerdaS, false).localRotation = Quaternion.Euler(0f, 0f, 14f);
            for (int i = 0; i < 3; i++)
                MaterialesBase.Pieza(PrimitiveType.Sphere, "HumoPintado_" + i, r, new Vector3(-0.55f + i * 0.38f, 2.74f + (i % 2) * 0.12f, 1.79f),
                    new Vector3(0.32f, 0.28f, 0.06f), m.AcentoS, false);
            return r.gameObject;
        }

        static GameObject LetreroRehechoHielo(Transform p, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Rehecho: solo vende hielo", p);
            MaterialesBase.Caja("Tabla", r, 0f, 2.48f, 1.72f, 3.5f, 1.1f, 0.05f, m.TablaS, false).localRotation = Quaternion.Euler(0f, 0f, 1.2f);
            for (int i = 0; i < 3; i++)
                MaterialesBase.Caja("CuboHielo_" + i, r, -0.88f + i * 0.88f, 2.48f + (i == 1 ? 0.08f : -0.04f), 1.79f,
                    0.56f, 0.56f, 0.07f, m.OlaS, false).localRotation = Quaternion.Euler(0f, 0f, -8f + i * 9f);
            return r.gameObject;
        }

        static Transform Secadero(Transform p, MaterialesBase m)
        {
            Transform c = MaterialesBase.Contenedor("Secadero", p);
            c.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.70f, 1.25f, 0.45f), new Vector3(-0.65f, 1.65f, 0.72f));
            FabricaDeModelos.Pescado(c, "Pez_Colgado", new Vector3(0.60f, 1.50f, 0.86f), 16f);
            return c;
        }

        static Transform Estanque(Transform p, MaterialesBase m)
        {
            Transform c = MaterialesBase.Contenedor("Estanque", p);
            c.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.10f, 1.15f, 0.95f), new Vector3(-0.80f, 1.55f, 0.72f));
            FabricaDeModelos.Pescado(c, "Pez_Vivo", new Vector3(0.62f, 1.00f, 0.72f), -24f);
            return c;
        }

        static Transform Fogon(Transform p, MaterialesBase m)
        {
            Transform c = MaterialesBase.Contenedor("Fogón", p);
            c.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.50f, 1.35f, 0.95f), new Vector3(-0.90f, 1.65f, 0.70f));
            FabricaDeModelos.Pescado(c, "Pez_Frito", new Vector3(1.66f, 1.00f, 0.96f), 14f);
            return c;
        }

        static Transform Hielo(Transform p, MaterialesBase m)
        {
            Transform c = MaterialesBase.Contenedor("Hielo", p);
            c.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.25f, 1.10f, 0.85f), new Vector3(-0.85f, 1.52f, 0.70f));
            FabricaDeModelos.Pescado(c, "Pez_Sobre_Hielo", new Vector3(0.76f, 1.00f, 0.76f), -12f);
            return c;
        }

        static void VestirMercado(Transform raiz, MaterialesBase m)
        {
            Transform ambiente = MaterialesBase.Contenedor("Ambiente del mercado", raiz);
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // Muro norte del mercado a ambos lados de la salida hacia los almacenes (estructura en tono de fondo).
            foreach (float signo in new[] { -1f, 1f })
            {
                string lado = signo < 0f ? "Oeste" : "Este";
                MaterialesBase.Caja("MuroFondo_" + lado, ambiente, signo * 8.15f, 1.35f, FinMercado - 0.65f, 8.9f, 2.7f, 0.32f, piedraClara);
                MaterialesBase.Caja("ZocaloFondo_" + lado, ambiente, signo * 8.15f, 0.38f, FinMercado - 0.65f, 8.96f, 0.76f, 0.38f, piedra, false);
                MaterialesBase.Caja("CornisaFondo_" + lado, ambiente, signo * 8.15f, 2.76f, FinMercado - 0.65f, 9.04f, 0.14f, 0.42f, hierro, false);
            }

            // Cierre físico y visible del rincón izquierdo del fondo (x cerca de -7, z cerca de 43,6) para impedir salir del paso.
            FabricaDeModelos.Cajas(ambiente, new Vector3(-5.45f, 0f, 44.45f), 0f, conColision: true);
            FabricaDeModelos.Cajas(ambiente, new Vector3(-10.45f, 0f, 44.45f), 0f, conColision: true);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(-6.75f, 0f, 44.48f), 18f, m, conColision: true);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-6.70f, 0f, 43.65f), -12f, m);
            MaterialesBase.Limite("Cierre paso fondo izq.", ambiente, -6.85f, 44.25f, 2.9f, 2.5f);
            MaterialesBase.Limite("Cierre trasero toldos", ambiente, -10.5f, 42.2f, 4.6f, 6.6f);

            // Equilibrio en el rincón derecho del fondo (despejado de los toldos vecinos en x >= 7,05 y del muro en z = 45,19).
            FabricaDeModelos.Cajas(ambiente, new Vector3(5.10f, 0f, 44.45f), 0f, conColision: true);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(6.60f, 0f, 44.50f), -22f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(5.85f, 0f, 43.45f), 28f, m);

            // 1. Entrada oeste (sur de «Seca el pescado»): cajas de salazón, cesta, soga y pescados colgados.
            FabricaDeModelos.Cajas(ambiente, new Vector3(-10.3f, 0f, 13.8f), 14f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(-9.5f, 0f, 12.5f), 15f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-8.8f, 0f, 14.3f), -18f, m);
            Transform caballeteSeco = MaterialesBase.Contenedor("Tendedero auxiliar", ambiente);
            caballeteSeco.localPosition = new Vector3(-10.8f, 0f, 11.7f);
            caballeteSeco.localRotation = Quaternion.Euler(0f, 28f, 0f);
            MaterialesBase.Caja("PosteSecoA", caballeteSeco, -0.55f, 0.85f, 0f, 0.08f, 1.7f, 0.08f, maderaOsc, false);
            MaterialesBase.Caja("PosteSecoB", caballeteSeco, 0.55f, 0.85f, 0f, 0.08f, 1.7f, 0.08f, maderaOsc, false);
            MaterialesBase.Caja("BarraSeco", caballeteSeco, 0f, 1.64f, 0f, 1.32f, 0.06f, 0.06f, maderaOsc, false);
            FabricaDeModelos.Pescado(caballeteSeco, "Pez_Colgado", new Vector3(-0.26f, 1.02f, 0f), 12f);
            FabricaDeModelos.Pescado(caballeteSeco, "Pez_Colgado", new Vector3(0.24f, 1.00f, 0f), -16f);

            // 2. Entrada este (sur de «Lo trae vivo»): cajas, red tendida, cesta con pescado vivo y soga.
            FabricaDeModelos.Cajas(ambiente, new Vector3(10.3f, 0f, 13.7f), -14f);
            FabricaDeModelos.Red(ambiente, new Vector3(9.3f, 0f, 12.1f), 155f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(9.5f, 0f, 15.0f), -24f, m, "Pez_Vivo");
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(10.5f, 0f, 15.1f), 20f, m);

            // 3. Entrepuesto oeste (entre «Seca» y «Lo fríe»): redes, cajas, cestas y soga.
            FabricaDeModelos.Cajas(ambiente, new Vector3(-10.4f, 0f, 24.0f), -12f);
            FabricaDeModelos.Red(ambiente, new Vector3(-9.1f, 0f, 22.3f), 62f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(-9.4f, 0f, 25.4f), 32f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-10.5f, 0f, 25.3f), -10f, m);

            // 4. Entrepuesto este (entre «Lo trae vivo» y «Solo vende hielo»): hielo, pescado fresco, cajas y soga.
            FabricaDeModelos.Cajas(ambiente, new Vector3(10.3f, 0f, 24.0f), 14f);
            FabricaDeModelos.PilaDeHielo(ambiente, new Vector3(9.5f, 0f, 25.5f), -12f, m);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(9.3f, 0f, 22.7f), -18f, m, "Pez_Sobre_Hielo");
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(10.5f, 0f, 22.7f), 14f, m);

            // 5. Corredor fondo-oeste (entre «Lo fríe» y «Los toldos»): cocina, bandejas, cestas y cajas de lonas.
            FabricaDeModelos.Cajas(ambiente, new Vector3(-10.5f, 0f, 33.4f), 10f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(-8.7f, 0f, 33.2f), 20f, m);
            MaterialesBase.Caja("MesaAuxFrito", ambiente, -9.4f, 0.37f, 34.7f, 0.88f, 0.74f, 0.68f, maderaOsc, false);
            FabricaDeModelos.Pescado(ambiente, "Pez_Frito", new Vector3(-9.4f, 0.74f, 34.7f), 26f);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-10.4f, 0f, 34.8f), -22f, m);

            FabricaDeModelos.Cajas(ambiente, new Vector3(-10.5f, 0f, 37.6f), -16f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(-8.8f, 0f, 38.8f), -14f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-9.0f, 0f, 36.7f), 34f, m);

            // 6. Corredor fondo-este (entre «Solo vende hielo» y los toldos vecinos): depósito de hielo, cajas y red.
            FabricaDeModelos.Cajas(ambiente, new Vector3(10.4f, 0f, 33.6f), -12f);
            FabricaDeModelos.PilaDeHielo(ambiente, new Vector3(9.5f, 0f, 32.2f), 18f, m);
            MaterialesBase.Caja("CajaHieloFresco", ambiente, 9.4f, 0.37f, 34.9f, 0.82f, 0.74f, 0.66f, maderaOsc, false);
            FabricaDeModelos.Pescado(ambiente, "Pez_Sobre_Hielo", new Vector3(9.4f, 0.74f, 34.9f), -20f);
            FabricaDeModelos.CestaDeOficio(ambiente, new Vector3(10.5f, 0f, 35.1f), 16f, m);

            FabricaDeModelos.Cajas(ambiente, new Vector3(10.4f, 0f, 37.6f), 16f);
            FabricaDeModelos.Red(ambiente, new Vector3(9.0f, 0f, 36.2f), -115f);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(9.2f, 0f, 38.5f), -24f, m);

            // Dos faroles en los extremos exteriores del pórtico de entrada del mercado.
            FabricaDeModelos.Farol(ambiente, new Vector3(-11.0f, 0f, 9.6f), 20f);
            FabricaDeModelos.Farol(ambiente, new Vector3(11.0f, 0f, 9.6f), -20f);
        }

        static void ConstruirTranseuntes(Transform raiz)
        {
            Transform grupo = MaterialesBase.Contenedor("Personas de paso", raiz);

            // Posiciones iniciales despejadas de las visuales de los seis signos (entre z = 14 y z = 24).
            InstanciarTranseunte(
                grupo, RolPersonaje.TranseunteParaguas, "Personaje · TranseunteParaguas",
                new Vector3(-1.4f, 0f, 24.0f), 165f, 14.2f, 0.95f, 3.2f,
                new[]
                {
                    new Vector3(-1.4f, 0f, 24.0f),
                    new Vector3(-1.8f, 0f, 34.5f),
                    new Vector3(2.2f, 0f, 35.0f),
                    new Vector3(2.0f, 0f, 24.0f),
                });

            InstanciarTranseunte(
                grupo, RolPersonaje.TranseunteMochila, "Personaje · TranseunteMochila",
                new Vector3(2.4f, 0f, 14.2f), -20f, 21.8f, 1.38f, 1.9f,
                new[]
                {
                    new Vector3(2.4f, 0f, 14.2f),
                    new Vector3(2.2f, 0f, 24.5f),
                    new Vector3(-0.8f, 0f, 33.5f),
                    new Vector3(1.6f, 0f, 14.2f),
                });
        }

        static void InstanciarTranseunte(
            Transform padre, RolPersonaje rol, string nombre,
            Vector3 posicion, float giroY, float semilla, float velocidad, float pausa, Vector3[] ruta)
        {
            string rutaPrefab = ConstruirPersonajes.RutaPrefab(rol);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[Port-Semblant] Falta el prefab de transeúnte '{rutaPrefab}'.");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));

            var comp = go.GetComponent<ComportamientoPersonaje>() ?? go.AddComponent<ComportamientoPersonaje>();
            comp.Configurar(rol, semilla);

            var rec = go.GetComponent<RecorridoTranseunte>() ?? go.AddComponent<RecorridoTranseunte>();
            rec.Configurar(ruta, velocidad, pausa);
        }

        static PuntoDeElemento AnadirPunto(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }
    }
}
