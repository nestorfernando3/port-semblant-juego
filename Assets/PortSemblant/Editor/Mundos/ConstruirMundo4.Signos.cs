using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        // ---- 1. UMBRAL: la placa pequeña que nadie mira y el banco que todos llaman de otra manera ----

        static void ConstruirUmbralBanco(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // Colocado en el flanco este de la Terraza 1 (y = 1,5), mirando hacia el centro libre (-X).
            Transform st = MaterialesBase.Contenedor("Umbral: La placa y el banco", raiz);
            st.SetPositionAndRotation(new Vector3(11.5f, YTerrazaBanco, 43.5f), Quaternion.Euler(0f, -90f, 0f));

            // Muro urbano de piedra y cal detrás del banco y el poste: los nombres viven anclados en el muro y la madera, nada flota.
            Transform muro = MaterialesBase.Contenedor("MuroRespaldoUmbral", st);
            MaterialesBase.Caja("ZocaloMuroBanco", muro, 0.0f, 0.35f, -0.96f, 6.20f, 0.70f, 0.44f, piedra);
            MaterialesBase.Caja("ParamentoBanco", muro, 0.0f, 1.80f, -0.98f, 6.00f, 2.20f, 0.36f, piedraClara);
            MaterialesBase.Caja("CornisaMuroBanco", muro, 0.0f, 2.96f, -0.92f, 6.32f, 0.16f, 0.48f, piedra, false);
            MaterialesBase.Caja("PilastraIzqBanco", muro, -2.92f, 1.50f, -0.92f, 0.32f, 3.00f, 0.46f, piedra, false);
            MaterialesBase.Caja("PilastraDerBanco", muro, 2.92f, 1.50f, -0.92f, 0.32f, 3.00f, 0.46f, piedra, false);

            // Banco de terraza gastado (protagonista comunitario) y poste rígido de la placa oficial.
            Transform banco = InstanciarPrefabMundo4("Banco_Terraza", st, new Vector3(0.45f, 0f, -0.25f), 0f, "BancoTerraza");
            InstanciarPrefabMundo4("Poste_Placa", st, new Vector3(-2.10f, 0f, -0.10f), 0f, "PostePlacaOficial");
            MaterialesBase.Caja("SoportePlacaPoste", st, -2.10f, 1.66f, 0.14f, 0.22f, 0.14f, 0.16f, hierro, false);

            // Placa oficial impresa «Banc N° 12» fijada al bastidor del poste (nunca se borra al rehacer).
            Transform impresoBase = MaterialesBase.Contenedor("PlacaPequenaImpresa", st);
            impresoBase.localPosition = new Vector3(-2.10f, 1.66f, 0.26f);
            PlacaImpresaLegible(impresoBase, "M4_Imp_Banc12", 1.10f, 0.48f, hierro);

            // Dos nombres en disputa físicamente sujetos al muro: placa esmaltada con herrajes (izq) y tablero pintado sobre la pared del banco (der).
            (Transform nOficial, GameObject respOf, GameObject rehOf) = CrearNombreEnMuro(
                st, "Nombre: Banc N° 12", new Vector3(-1.45f, 2.42f, -0.74f), 1.48f, 0.56f,
                "M4_Pint_Banc12", "M4_Reh_Banc12", hierro, m);
            (Transform nVecinos, GameObject respVec, GameObject rehVec) = CrearNombreEnMuro(
                st, "Nombre: El Mirador", new Vector3(1.25f, 2.42f, -0.74f), 1.48f, 0.56f,
                "M4_Pint_ElMirador", "M4_Reh_ElMirador", maderaOsc, m);

            // Habitantes con profundidades, perfiles y estaturas diferenciadas (sin filas rígidas).
            HabitanteEnEscena respA = CrearHabitanteConEscala(
                st, "Respaldo de la placa", "respaldo-placa-banco",
                new Vector3(-3.30f, 0f, 0.35f), 56f,
                new Vector3(-3.00f, 0f, 0.58f), 74f,
                new Vector3(0.96f, 0.96f, 0.96f), m);
            HabitanteEnEscena usuario = CrearHabitanteConEscala(
                st, "Quien usa el banco", "quien-usa-banco",
                new Vector3(0.50f, 0f, 0.18f), -32f,
                new Vector3(0.80f, 0f, 0.42f), -54f,
                new Vector3(1.00f, 0.86f, 1.00f), m); // sentado/descansando junto al banco
            HabitanteEnEscena respB = CrearHabitanteConEscala(
                st, "Respaldo del banco", "respaldo-nombre-banco",
                new Vector3(2.85f, 0f, 1.15f), -72f,
                new Vector3(2.55f, 0f, 1.28f), -86f,
                new Vector3(1.04f, 1.06f, 1.04f), m);

            // Visual rehecho en acrílico denso (_SoloConColor = 1): mural pintado a pincel en el muro y trazo en las losas.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: umbral-banco", st);
            QuadroPintado(rehecho, "MuralParedBanco", new Vector3(0.40f, 1.55f, -0.78f), Quaternion.Euler(0f, 180f, 0f),
                2.80f, 1.38f, "M4_Pint_MuralBanco");
            QuadroPintado(rehecho, "TrazoLosasBanco", new Vector3(0.35f, 0.018f, 1.05f), Quaternion.Euler(90f, 180f, 0f),
                2.80f, 1.25f, "M4_Pint_MuralBanco");

            // En Disputar la placa base impresa NO va en impresos: queda intacta debajo.
            ZonaDeColor zona = MaterialesBase.Zona(
                st, "umbral-banco", new Vector3(0.0f, 1.2f, 0.2f), 4.6f,
                rehecho.gameObject, Array.Empty<Renderer>(), PaletaUmbralBanco);
            zona.Tecnica = TecnicaDeColor.AcrilicoDenso;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesSigno(st, new Vector3(0f, 3.55f, -0.15f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(impresoBase.gameObject, "umbral-banco", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.10f), 0.18f);
            PuntoDeElemento pN1 = AnadirPunto(nOficial.gameObject, "nombre-placa-oficial", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pN2 = AnadirPunto(nVecinos.gameObject, "nombre-banco-vecinos", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pR1 = AnadirPunto(respA.gameObject, "respaldo-placa-banco", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pR2 = AnadirPunto(respB.gameObject, "respaldo-nombre-banco", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pUso = AnadirPunto(usuario.gameObject, "quien-usa-banco", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            // Centro de activación en esquina libre de primer término (x = -4,8, z = 4,6): la figura nunca tapa el signo, puntos ni personas.
            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { impresoBase, banco, nOficial, nVecinos, respA.transform, respB.transform, usuario.transform, sopFormas },
                new Vector3(-4.8f, 0f, 4.6f), 7.4f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pN1, pN2, pR1, pR2, pUso },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-usa-banco",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = usuario,
                    },
                },
                sopFormas, sopAbs,
                habVecinos: new[] { respA, respB },
                letrero: impresoBase);
            enEscena.PrepararDisputar(impresoBase, new[]
            {
                new NombreEnEscena { idNombre = "nombre-placa-oficial", visualRespaldado = respOf, visualRehecho = rehOf },
                new NombreEnEscena { idNombre = "nombre-banco-vecinos", visualRespaldado = respVec, visualRehecho = rehVec },
            });
        }

        // ---- 2. DESARROLLO: la grúa con número de inventario («Grue N° 407» / «La Garúa») ----

        static void ConstruirDesarrolloGrua(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // Colocado en el cantil oeste de la Terraza 2 (y = 4,5), mirando hacia el centro libre (+X).
            Transform st = MaterialesBase.Contenedor("Desarrollo: La grúa con número", raiz);
            st.SetPositionAndRotation(new Vector3(-13.0f, YTerrazaGrua, 74.5f), Quaternion.Euler(0f, 90f, 0f));

            // Grúa portuaria de hierro roblonado con dos pescantes integrados (y=2,86..3,55, z_grua=+0,42, z_local=-1,23).
            InstanciarPrefabMundo4("Grua_Puerto", st, new Vector3(1.45f, 0f, -1.65f), 0f, "GruaPuerto");

            // Volumen de encuadre reservado sobre el gancho y cable forjado de la grúa (la Cosa vinculable).
            Transform cosaGrua = MaterialesBase.Contenedor("Brazo y gancho de la grúa", st);
            cosaGrua.localPosition = new Vector3(-4.03f, 2.55f, -1.65f);
            cosaGrua.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.20f, 1.35f, 0.90f));

            // Placa de inventario oficial «Grue N° 407 · Le Catalogue» fijada al frente del tambor de piedra (queda debajo).
            MaterialesBase.Caja("SoportePlacaTambor", st, 1.45f, 1.28f, -0.29f, 0.30f, 0.24f, 0.24f, hierro, false);
            Transform impresoBase = MaterialesBase.Contenedor("PlacaInventarioGrua", st);
            impresoBase.localPosition = new Vector3(1.45f, 1.28f, -0.14f);
            PlacaImpresaLegible(impresoBase, "M4_Imp_Grue407", 1.56f, 0.56f, hierro);

            // Placa gemela en una caja numerada al pie (permite combinar Distinguir + Disputar).
            Transform gemela = MaterialesBase.Contenedor("PlacaInventarioGemela", st);
            gemela.localPosition = new Vector3(3.75f, 1.05f, 0.25f);
            MaterialesBase.Caja("CajaNumerada", gemela, 0f, -0.52f, -0.25f, 0.95f, 1.04f, 0.85f, m.Oscuro, false);
            PlacaImpresaLegible(gemela, "M4_Imp_Grue407", 0.82f, 0.38f, hierro);

            // Dos nombres en disputa colgados físicamente de los dos pescantes de la propia grúa (nada flota):
            // chapa remachada «Grue N° 407» en el brazo izquierdo y tela cosida «La Garúa» colgando del pescante derecho.
            (Transform nNumero, GameObject respNum, GameObject rehNum) = CrearNombreColgadoEnHierro(
                st, "Nombre: Grue N° 407", new Vector3(0.05f, 3.20f, -1.20f), 1.54f, 0.58f,
                "M4_Pint_Grue407", "M4_Reh_Grue407", hierro, esTela: false, m);
            (Transform nPropio, GameObject respProp, GameObject rehProp) = CrearNombreColgadoEnHierro(
                st, "Nombre: La Garúa", new Vector3(2.82f, 3.20f, -1.20f), 1.50f, 0.58f,
                "M4_Pint_LaGarua", "M4_Reh_LaGarua", maderaOsc, esTela: true, m);

            // Habitantes con posturas, profundidades y estaturas distintas: uno mirando al gancho, otro junto al torno, otro agachado en la caja.
            HabitanteEnEscena trabA = CrearHabitanteConEscala(
                st, "Trabajador de la grúa A", "trabajador-grua-a",
                new Vector3(-3.35f, 0f, -0.25f), -64f,
                new Vector3(-3.05f, 0f, 0.05f), -42f,
                new Vector3(1.03f, 1.05f, 1.03f), m);
            HabitanteEnEscena mantiene = CrearHabitanteConEscala(
                st, "Quien mantiene la grúa", "quien-mantiene-grua",
                new Vector3(-0.75f, 0f, 0.95f), 44f,
                new Vector3(-0.55f, 0f, 0.72f), 26f,
                new Vector3(0.94f, 0.94f, 0.94f), m);
            HabitanteEnEscena trabB = CrearHabitanteConEscala(
                st, "Trabajador de la grúa B", "trabajador-grua-b",
                new Vector3(2.55f, 0f, 1.15f), -70f,
                new Vector3(2.25f, 0f, 1.25f), -52f,
                new Vector3(1.00f, 0.88f, 1.00f), m);

            // Visual rehecho en acrílico denso: emblema pintado a pincel del gancho y la piedra sobre el tambor y el suelo junto a la grúa.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: desarrollo-grua", st);
            QuadroPintado(rehecho, "EmblemaTamborGrua", new Vector3(1.45f, 2.24f, -0.45f), Quaternion.Euler(0f, 180f, 0f),
                1.55f, 0.95f, "M4_Pint_EmblemaGrua");
            QuadroPintado(rehecho, "EmblemaSueloGrua", new Vector3(-1.35f, 0.018f, -0.15f), Quaternion.Euler(90f, 180f, 0f),
                2.60f, 1.45f, "M4_Pint_EmblemaGrua");

            ZonaDeColor zona = MaterialesBase.Zona(
                st, "desarrollo-grua", new Vector3(-0.4f, 1.5f, -0.2f), 5.8f,
                rehecho.gameObject, Array.Empty<Renderer>(), PaletaDesarrolloGrua);
            zona.Tecnica = TecnicaDeColor.AcrilicoDenso;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesSigno(st, new Vector3(0.20f, 4.45f, 0.05f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(impresoBase.gameObject, "desarrollo-grua", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pGemela = AnadirPunto(gemela.gameObject, "placa-inventario-gemela", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.10f), 0.16f);
            PuntoDeElemento pCosa = AnadirPunto(cosaGrua.gameObject, "brazo-de-grua", TipoElementoSigno.Cosa, Vector3.zero, 0.18f);
            PuntoDeElemento pN1 = AnadirPunto(nNumero.gameObject, "nombre-numero-grua", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pN2 = AnadirPunto(nPropio.gameObject, "nombre-propio-grua", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pTA = AnadirPunto(trabA.gameObject, "trabajador-grua-a", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pTB = AnadirPunto(trabB.gameObject, "trabajador-grua-b", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pMant = AnadirPunto(mantiene.gameObject, "quien-mantiene-grua", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { impresoBase, gemela, cosaGrua, nNumero, nPropio, trabA.transform, trabB.transform, mantiene.transform, sopFormas },
                new Vector3(-5.0f, 0f, 5.2f), 7.8f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pGemela, pCosa, pN1, pN2, pTA, pTB, pMant },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-mantiene-grua",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = mantiene,
                    },
                },
                sopFormas, sopAbs,
                gemela: gemela,
                habVecinos: new[] { trabA, trabB },
                letrero: impresoBase);
            enEscena.PrepararDisputar(impresoBase, new[]
            {
                new NombreEnEscena { idNombre = "nombre-numero-grua", visualRespaldado = respNum, visualRehecho = rehNum },
                new NombreEnEscena { idNombre = "nombre-propio-grua", visualRespaldado = respProp, visualRehecho = rehProp },
            });
        }

        // ---- 3. CLAVE: el nombre de la ciudad («Port-Semblant» y «La Otra Orilla», dos usos y dos paletas) ----

        struct NucleoNombreCiudad
        {
            public Transform impresoBase;
            public Transform nPort;
            public GameObject respPort;
            public GameObject rehPort;
            public Transform nOrilla;
            public GameObject respOrilla;
            public GameObject rehOrilla;
            public HabitanteEnEscena bib;
            public HabitanteEnEscena plaza;
            public GameObject rehBib;
            public GameObject formaBibDos;
            public GameObject formaBibCanto;
            public GameObject rehPlaza;
        }

        static NucleoNombreCiudad ConstruirNucleoNombreCiudad(Transform st, MaterialesBase m, bool compactoRegreso)
        {
            if (prefabsMundo4.Count == 0 || !matRehechoPrincipal)
                PrepararModelosYMaterialesMundo4(m);

            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // Estela cívica esculpida en Blender (piedra tallada y doble bastidor de hierro forjado en x=+-1,78, y=2,40..3,06, z=0,08).
            InstanciarPrefabMundo4("Estela_Nombre", st, Vector3.zero, 0f, "EstelaNombre");

            // Placa oficial impresa «Port-Semblant · Le Catalogue» encastrada en el frente de piedra de la estela (NUNCA se borra).
            Transform impresoBase = MaterialesBase.Contenedor("PlacaOficialPortSemblant", st);
            impresoBase.localPosition = new Vector3(0f, 1.48f, 0.42f);
            PlacaImpresaLegible(impresoBase, "M4_Imp_PortSemblant", 1.86f, 0.62f, hierro);

            // Dos nombres en disputa alojados DENTRO de los bastidores de hierro de la estela (con herrajes y anillas reales):
            // +X local apunta al OESTE (Biblioteca: tablilla tallada «Port-Semblant») y -X local al ESTE (Plaza: tela cosida «La Otra Orilla»).
            (Transform nPort, GameObject respPort, GameObject rehPort) = CrearNombreColgadoEnHierro(
                st, "Nombre: Port-Semblant", new Vector3(1.78f, 2.73f, 0.12f), 1.38f, 0.56f,
                "M4_Pint_PortSemblant", "M4_Reh_PortSemblant", piedraClara, esTela: false, m);
            (Transform nOrilla, GameObject respOrilla, GameObject rehOrilla) = CrearNombreColgadoEnHierro(
                st, "Nombre: La Otra Orilla", new Vector3(-1.78f, 2.73f, 0.12f), 1.38f, 0.56f,
                "M4_Pint_LaOtraOrilla", "M4_Reh_LaOtraOrilla", maderaOsc, esTela: true, m);

            // Atril abierto con el nombre «Port-Semblant» escrito en el propio libro del archivo.
            Transform atril = InstanciarPrefabMundo4("Atril_Biblioteca", st,
                new Vector3(compactoRegreso ? 2.25f : 2.85f, 0f, 1.38f), -34f, "AtrilClave", conColision: false);
            QuadroPintado(atril, "TituloLomoLibro", new Vector3(0f, 1.30f, 0.04f), Quaternion.Euler(68f, 180f, 0f),
                0.62f, 0.36f, "M4_Pint_PortSemblant");

            HabitanteEnEscena bib = CrearHabitanteConEscala(
                st, "Quien cuida la biblioteca", "quien-cuida-biblioteca",
                new Vector3(2.05f, 0f, 1.65f), 46f,
                new Vector3(1.85f, 0f, 1.38f), -28f,
                new Vector3(0.94f, 0.94f, 0.94f), m);
            HabitanteEnEscena plaza = CrearHabitanteConEscala(
                st, "Quien canta en la plaza", "quien-canta-plaza",
                new Vector3(-2.05f, 0f, 1.85f), 52f,
                new Vector3(-1.80f, 0f, 1.52f), 32f,
                new Vector3(0.98f, 0.98f, 0.98f), m);

            // Visual rehecho Uso 1 (La biblioteca escribe los dos nombres: emblema de libro abierto remachado en el arco + cintas colgantes de los tirantes).
            Transform rehBib = MaterialesBase.Contenedor("Rehecho: biblioteca", st);
            Transform formaBibDos = MaterialesBase.Contenedor("Forma: biblioteca dos-nombres", rehBib);
            QuadroPintado(formaBibDos, "EmblemaLibroCorona", new Vector3(0f, 3.48f, 0.13f), Quaternion.Euler(0f, 180f, 0f),
                2.20f, 1.05f, "M4_Pint_EmblemaBib");
            MaterialesBase.Caja("GallardeteBibDer", formaBibDos, 1.38f, 1.72f, 0.12f, 0.28f, 1.32f, 0.03f, matRehechoPrincipal, false);
            MaterialesBase.Caja("RibeteBibDer", formaBibDos, 1.38f, 1.72f, 0.14f, 0.10f, 1.24f, 0.02f, matRehechoSecundario, false);
            MaterialesBase.Caja("GallardeteBibIzq", formaBibDos, -1.38f, 1.72f, 0.12f, 0.28f, 1.32f, 0.03f, matRehechoAcento, false);
            MaterialesBase.Caja("RibeteBibIzq", formaBibDos, -1.38f, 1.72f, 0.14f, 0.10f, 1.24f, 0.02f, matRehechoSecundario, false);

            Transform formaBibCanto = MaterialesBase.Contenedor("Forma: biblioteca plaza-canto", rehBib);
            QuadroPintado(formaBibCanto, "EmblemaLibroArco", new Vector3(0f, 3.48f, 0.13f), Quaternion.Euler(0f, 180f, 0f),
                2.30f, 1.08f, "M4_Pint_EmblemaBib");
            QuadroPintado(formaBibCanto, "TrazoLibroSuelo", new Vector3(0f, 0.018f, compactoRegreso ? 1.55f : 2.25f), Quaternion.Euler(90f, 180f, 0f),
                compactoRegreso ? 3.20f : 4.20f, compactoRegreso ? 1.40f : 1.85f, "M4_Pint_MuralPlaza");
            formaBibCanto.gameObject.SetActive(false);

            // Visual rehecho Uso 2 (La plaza canta los dos nombres y los pinta en el suelo con trazo de pincel + guirnalda atada a las dos columnas).
            Transform rehPlaza = MaterialesBase.Contenedor("Rehecho: plaza", st);
            QuadroPintado(rehPlaza, "MuralSueloPlaza", new Vector3(0f, 0.018f, compactoRegreso ? 1.85f : 2.95f), Quaternion.Euler(90f, 180f, 0f),
                compactoRegreso ? 3.60f : 5.80f, compactoRegreso ? 1.95f : 3.45f, "M4_Pint_MuralPlaza");
            for (int i = 0; i < 6; i++)
            {
                float t0 = i / 6f, t1 = (i + 1) / 6f;
                float x0 = Mathf.Lerp(-1.32f, 1.32f, t0), x1 = Mathf.Lerp(-1.32f, 1.32f, t1);
                float y0 = 3.26f - Mathf.Sin(t0 * Mathf.PI) * 0.24f;
                float y1 = 3.26f - Mathf.Sin(t1 * Mathf.PI) * 0.24f;
                Vector3 pa = new(x0, y0, 0.14f), pb = new(x1, y1, 0.14f);
                Transform tramo = MaterialesBase.Caja("CuerdaGuirnalda_" + i, rehPlaza,
                    (pa.x + pb.x) * 0.5f, (pa.y + pb.y) * 0.5f, 0.14f,
                    Vector3.Distance(pa, pb), 0.032f, 0.032f, matRehechoTinta, false);
                tramo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg);

                Material matBand = i % 3 == 0 ? matRehechoPrincipal : (i % 3 == 1 ? matRehechoSecundario : matRehechoAcento);
                Transform band = MaterialesBase.Caja("BanderinColgado_" + i, rehPlaza,
                    (pa.x + pb.x) * 0.5f, (pa.y + pb.y) * 0.5f - 0.18f, 0.15f,
                    0.30f, 0.32f, 0.025f, matBand, false);
                band.localRotation = Quaternion.Euler(0f, 0f, (i - 2.5f) * 4f);
            }

            return new NucleoNombreCiudad
            {
                impresoBase = impresoBase,
                nPort = nPort,
                respPort = respPort,
                rehPort = rehPort,
                nOrilla = nOrilla,
                respOrilla = respOrilla,
                rehOrilla = rehOrilla,
                bib = bib,
                plaza = plaza,
                rehBib = rehBib.gameObject,
                formaBibDos = formaBibDos.gameObject,
                formaBibCanto = formaBibCanto.gameObject,
                rehPlaza = rehPlaza.gameObject,
            };
        }

        internal static ResultadoSignoDeRegreso ConstruirSignoClaveParaRegreso(Transform padre, MaterialesBase m)
        {
            NucleoNombreCiudad n = ConstruirNucleoNombreCiudad(padre, m, compactoRegreso: true);
            return new ResultadoSignoDeRegreso
            {
                UsoA = n.rehBib,
                UsoB = n.rehPlaza,
                FormasUsoA = new[]
                {
                    new FormaVisualOpcional { idForma = "dos-nombres", visual = n.formaBibDos },
                    new FormaVisualOpcional { idForma = "plaza-canto", visual = n.formaBibCanto },
                },
                VisualesComunesAlColor = new[] { n.rehPort, n.rehOrilla },
                // Disputar nunca borra la placa oficial impresa: ambos nombres conviven pintados junto a ella.
                ImpresosBase = Array.Empty<Renderer>(),
                HabitantesUsoA = new[] { n.bib },
                HabitantesUsoB = new[] { n.plaza },
                AlcanceZona = 4.5f,
                CentroZonaLocal = new Vector3(0.0f, 1.5f, 1.0f),
            };
        }

        static void ConstruirClaveNombreCiudad(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            // Eje ceremonial de la Plaza Alta (y = 7,5), mirando hacia el sur (-Z), con la Biblioteca a su derecha (oeste).
            Transform st = MaterialesBase.Contenedor("Clave: El nombre de la ciudad", raiz);
            st.SetPositionAndRotation(new Vector3(0.0f, YPlazaAlta, 117.5f), Quaternion.Euler(0f, 180f, 0f));

            NucleoNombreCiudad n = ConstruirNucleoNombreCiudad(st, m, compactoRegreso: false);

            // Habitantes de respaldo propios de Disputar en la plaza.
            HabitanteEnEscena rPort = CrearHabitanteConEscala(
                st, "Respaldo de Port-Semblant", "respaldo-port-semblant",
                new Vector3(3.65f, 0f, 0.55f), -56f,
                new Vector3(3.35f, 0f, 0.85f), -38f,
                new Vector3(1.03f, 1.05f, 1.03f), m);
            HabitanteEnEscena rOrilla = CrearHabitanteConEscala(
                st, "Respaldo de La Otra Orilla", "respaldo-la-otra-orilla",
                new Vector3(-3.75f, 0f, 0.65f), 68f,
                new Vector3(-3.45f, 0f, 0.95f), 46f,
                new Vector3(1.04f, 1.06f, 1.04f), m);

            ZonaDeColor zonaBib = MaterialesBase.Zona(
                st, "quien cuida la biblioteca", new Vector3(1.2f, 1.4f, 1.1f), 6.6f,
                n.rehBib, Array.Empty<Renderer>(), PaletaBiblioteca);
            zonaBib.Tecnica = TecnicaDeColor.AcrilicoDenso;

            ZonaDeColor zonaPlaza = MaterialesBase.Zona(
                st, "quien canta en la plaza", new Vector3(-1.2f, 1.4f, 1.1f), 6.6f,
                n.rehPlaza, Array.Empty<Renderer>(), PaletaPlaza);
            zonaPlaza.Tecnica = TecnicaDeColor.AcrilicoDenso;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesSigno(st, new Vector3(0f, 4.48f, 0.48f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(n.impresoBase.gameObject, "nombre-ciudad", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pNPort = AnadirPunto(n.nPort.gameObject, "nombre-port-semblant", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pNOrilla = AnadirPunto(n.nOrilla.gameObject, "nombre-la-otra-orilla", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pRPort = AnadirPunto(rPort.gameObject, "respaldo-port-semblant", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pROrilla = AnadirPunto(rOrilla.gameObject, "respaldo-la-otra-orilla", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pBib = AnadirPunto(n.bib.gameObject, "quien-cuida-biblioteca", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pPlaza = AnadirPunto(n.plaza.gameObject, "quien-canta-plaza", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            // Centro de activación apartado en primer término (-5,4, 0, 5,6; en mundo (+5,4, 7,5, 111,9)):
            // holguraFigura >> 1,15 m, vista 0° estable sin saltos de cámara y figura siempre fuera de los elementos.
            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { n.impresoBase, n.nPort, n.nOrilla, rPort.transform, rOrilla.transform, n.bib.transform, n.plaza.transform, sopFormas },
                new Vector3(-5.4f, 0f, 5.6f), 8.4f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pNPort, pNOrilla, pRPort, pROrilla, pBib, pPlaza },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-cuida-biblioteca",
                        zona = zonaBib,
                        visualRehecho = n.rehBib,
                        habitante = n.bib,
                        formasOpcionales = new[]
                        {
                            new FormaVisualOpcional { idForma = "dos-nombres", visual = n.formaBibDos },
                            new FormaVisualOpcional { idForma = "plaza-canto", visual = n.formaBibCanto },
                        },
                    },
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-canta-plaza",
                        zona = zonaPlaza,
                        visualRehecho = n.rehPlaza,
                        habitante = n.plaza,
                    },
                },
                sopFormas, sopAbs,
                habVecinos: new[] { rPort, rOrilla },
                letrero: n.impresoBase);
            enEscena.PrepararDisputar(n.impresoBase, new[]
            {
                new NombreEnEscena { idNombre = "nombre-port-semblant", visualRespaldado = n.respPort, visualRehecho = n.rehPort },
                new NombreEnEscena { idNombre = "nombre-la-otra-orilla", visualRespaldado = n.respOrilla, visualRehecho = n.rehOrilla },
            });
        }

        // ---- 4. RELECTURA OPCIONAL: el sello de una caja (elemento traído del Mundo 2) ----

        static void ConstruirRelecturaCaja(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material maderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;

            // En el mirador de carga del extremo este de la Plaza Alta (y = 7,5), a 28 m del signo clave.
            Transform st = MaterialesBase.Contenedor("Relectura: El sello de la caja", raiz);
            st.SetPositionAndRotation(new Vector3(26.5f, YPlazaAlta, 108.5f), Quaternion.Euler(0f, -90f, 0f));

            // Pórtico de aduana de piedra y viga de hierro detrás de la caja: de él cuelgan físicamente los dos nombres.
            Transform portico = MaterialesBase.Contenedor("PorticoAduanaRelectura", st);
            MaterialesBase.Caja("PilarAduanaIzq", portico, -2.55f, 1.50f, -1.05f, 0.44f, 3.00f, 0.48f, piedra);
            MaterialesBase.Caja("PilarAduanaDer", portico, 2.55f, 1.50f, -1.05f, 0.44f, 3.00f, 0.48f, piedra);
            MaterialesBase.Caja("MuroBajoAduana", portico, 0.0f, 1.15f, -1.12f, 5.20f, 2.30f, 0.30f, piedraClara);
            MaterialesBase.Caja("VigaAduana", portico, 0.0f, 2.86f, -1.00f, 5.75f, 0.20f, 0.36f, hierro, false);

            // Caja de carga esculpida en Blender, con visual dual según si se rehízo en el Mundo 2.
            Transform cajaRaiz = MaterialesBase.Contenedor("Caja del puerto (Mundo 2)", st);
            cajaRaiz.localPosition = new Vector3(-0.65f, 0f, 0.0f);
            InstanciarPrefabMundo4("Caja_Relectura", cajaRaiz, Vector3.zero, 0f, "CajaRelecturaMalla");

            Transform visSiRehecho = MaterialesBase.Contenedor("ManchasOrigenRehecho", cajaRaiz);
            MaterialesBase.Caja("MarcaMelazaM2", visSiRehecho, -0.35f, 0.72f, 0.54f, 0.36f, 0.42f, 0.04f, m.Pescado, false);
            MaterialesBase.Caja("MarcaSalM2", visSiRehecho, 0.38f, 0.66f, 0.54f, 0.32f, 0.32f, 0.04f, m.Papel, false);
            visSiRehecho.gameObject.SetActive(false);

            Transform visSiGrisalla = MaterialesBase.Contenedor("ManchasOrigenGrisalla", cajaRaiz);
            MaterialesBase.Caja("SombraManchaGris", visSiGrisalla, -0.20f, 0.70f, 0.53f, 0.42f, 0.32f, 0.03f, m.Oscuro, false);

            Color[] paletaOrigenCajas =
            {
                new(0.36f, 0.62f, 0.64f), new(0.58f, 0.28f, 0.16f), new(0.78f, 0.30f, 0.18f), new(0.86f, 0.79f, 0.66f),
            };
            ZonaDeColor zonaOrigenCaja = MaterialesBase.Zona(
                cajaRaiz, "origen-caja-mundo-2", new Vector3(0f, 0.70f, 0.30f), 0.95f,
                visSiRehecho.gameObject, Array.Empty<Renderer>(), paletaOrigenCajas);
            zonaOrigenCaja.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            // Sello impreso «Produit de France» sobre las tablas frontales de la caja (queda debajo sin tachar).
            Transform impresoBase = MaterialesBase.Contenedor("SelloProduitDeFrance", st);
            impresoBase.localPosition = new Vector3(-0.65f, 1.05f, 0.61f);
            PlacaImpresaLegible(impresoBase, "M4_Imp_ProduitFrance", 1.22f, 0.46f, maderaOsc);

            // Dos nombres en disputa colgados de la viga de hierro del pórtico de aduana (nada flota):
            // chapa de aduana «Produit de France» (izq) y tela de arpillera cosida «Caña y Sal» (der).
            (Transform nFrancia, GameObject respFr, GameObject rehFr) = CrearNombreColgadoEnHierro(
                st, "Nombre: Produit de France", new Vector3(-1.45f, 2.38f, -0.88f), 1.56f, 0.56f,
                "M4_Pint_ProduitFrance", "M4_Reh_ProduitFrance", hierro, esTela: false, m);
            (Transform nIsla, GameObject respIs, GameObject rehIs) = CrearNombreColgadoEnHierro(
                st, "Nombre: Caña y Sal", new Vector3(1.45f, 2.38f, -0.88f), 1.44f, 0.56f,
                "M4_Pint_CanaYSal", "M4_Reh_CanaYSal", maderaOsc, esTela: true, m);

            HabitanteEnEscena rAduana = CrearHabitanteConEscala(
                st, "Respaldo de aduana", "respaldo-sello-aduana",
                new Vector3(-3.05f, 0f, 0.45f), 62f,
                new Vector3(-2.75f, 0f, 0.68f), 44f,
                new Vector3(1.04f, 1.05f, 1.04f), m);
            HabitanteEnEscena anota = CrearHabitanteConEscala(
                st, "Quien anota la caja", "quien-anota-caja",
                new Vector3(1.00f, 0f, 1.05f), -54f,
                new Vector3(0.75f, 0f, 0.85f), -36f,
                new Vector3(0.93f, 0.93f, 0.93f), m);
            HabitanteEnEscena rCarga = CrearHabitanteConEscala(
                st, "Respaldo de carga", "respaldo-sello-carga",
                new Vector3(2.85f, 0f, 0.55f), -76f,
                new Vector3(2.55f, 0f, 0.78f), -58f,
                new Vector3(1.02f, 0.86f, 1.02f), m); // agachado sobre la carga lateral

            // Emblema pintado a pincel de caña y sal sobre el muro de aduana y sobre la caja (sin barras flotantes).
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: sello-caja", st);
            QuadroPintado(rehecho, "MuralCanaYSalAduana", new Vector3(0.05f, 1.45f, -0.94f), Quaternion.Euler(0f, 180f, 0f),
                2.20f, 1.25f, "M4_Pint_EmblemaCaja");
            QuadroPintado(rehecho, "MarcaCanaSuelo", new Vector3(-0.35f, 0.018f, 1.25f), Quaternion.Euler(90f, 180f, 0f),
                2.40f, 1.15f, "M4_Pint_EmblemaCaja");

            ZonaDeColor zona = MaterialesBase.Zona(
                st, "relectura-sello-caja", new Vector3(0.0f, 1.2f, 0.2f), 4.8f,
                rehecho.gameObject, Array.Empty<Renderer>(), PaletaRelecturaCaja);
            zona.Tecnica = TecnicaDeColor.AcrilicoDenso;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesSigno(st, new Vector3(0f, 3.55f, -0.50f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(impresoBase.gameObject, "relectura-sello-caja", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(cajaRaiz.gameObject, "caja-sellada-puerto", TipoElementoSigno.Cosa, new Vector3(0f, 1.48f, 0.35f), 0.18f);
            pCosa.ConfigurarOrigenOtroMundo("mundo-2", "desarrollo-cajas", visSiRehecho.gameObject, visSiGrisalla.gameObject, zonaOrigenCaja);

            PuntoDeElemento pN1 = AnadirPunto(nFrancia.gameObject, "nombre-sello-francia", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pN2 = AnadirPunto(nIsla.gameObject, "nombre-origen-isla", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.12f), 0.18f);
            PuntoDeElemento pR1 = AnadirPunto(rAduana.gameObject, "respaldo-sello-aduana", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pR2 = AnadirPunto(rCarga.gameObject, "respaldo-sello-carga", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);
            PuntoDeElemento pUso = AnadirPunto(anota.gameObject, "quien-anota-caja", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { impresoBase, cajaRaiz, nFrancia, nIsla, rAduana.transform, rCarga.transform, anota.transform, sopFormas },
                new Vector3(-4.8f, 0f, 4.8f), 7.6f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pCosa, pN1, pN2, pR1, pR2, pUso },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-anota-caja",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = anota,
                    },
                },
                sopFormas, sopAbs,
                habVecinos: new[] { rAduana, rCarga },
                letrero: impresoBase);
            enEscena.PrepararDisputar(impresoBase, new[]
            {
                new NombreEnEscena { idNombre = "nombre-sello-francia", visualRespaldado = respFr, visualRehecho = rehFr },
                new NombreEnEscena { idNombre = "nombre-origen-isla", visualRespaldado = respIs, visualRehecho = rehIs },
            });
        }

        // ---- Utilidades compartidas de los signos de Disputar ----

        static HabitanteEnEscena CrearHabitanteConEscala(
            Transform padre, string nombre, string idPersona,
            Vector3 posPose, float giroPose,
            Vector3 posPropia, float giroPropio,
            Vector3 escala, MaterialesBase m)
        {
            HabitanteEnEscena hab = MontarPersonajes.CrearHabitante(padre, nombre, idPersona, posPose, giroPose, posPropia, giroPropio, m);
            hab.transform.localScale = escala;
            return hab;
        }

        static void PlacaImpresaLegible(Transform padre, string claveMatImpreso, float ancho, float alto, Material matRespaldo)
        {
            // Soporte físico fino detrás + cara frontal impresa con tipografía limpia de Le Catalogue (sin grano ni tinta).
            MaterialesBase.Caja("ChapaRespaldoImpresa", padre, 0f, 0f, -0.025f, ancho + 0.04f, alto + 0.04f, 0.04f, matRespaldo, false);
            QuadroConMaterial(padre, "CaraImpresa", new Vector3(0f, 0f, 0.005f), Quaternion.Euler(0f, 180f, 0f),
                ancho, alto, ObtenerMaterialTexturaMundo4(claveMatImpreso), proyectarSombra: false);
        }

        static (Transform raiz, GameObject visualRespaldado, GameObject visualRehecho) CrearNombreEnMuro(
            Transform padre, string nombre, Vector3 posLocal, float ancho, float alto,
            string claveMatGris, string claveMatReh, Material matHerraje, MaterialesBase m)
        {
            Transform n = MaterialesBase.Contenedor(nombre, padre);
            n.localPosition = posLocal;

            // Dos ménsulas y marco físico atornillados al muro de piedra (z = 0 hasta z = -0,22).
            MaterialesBase.Caja("AnclajeMuroIzq", n, -ancho * 0.36f, 0f, -0.10f, 0.07f, alto * 0.72f, 0.22f, matHerraje, false);
            MaterialesBase.Caja("AnclajeMuroDer", n, ancho * 0.36f, 0f, -0.10f, 0.07f, alto * 0.72f, 0.22f, matHerraje, false);
            MaterialesBase.Caja("TableroNombre", n, 0f, 0f, 0f, ancho + 0.08f, alto + 0.08f, 0.05f, matHerraje, false);
            QuadroConMaterial(n, "TextoPintadoBase", new Vector3(0f, 0f, 0.032f), Quaternion.Euler(0f, 180f, 0f),
                ancho, alto, ObtenerMaterialTexturaMundo4(claveMatGris), proyectarSombra: false);

            // Marca de respaldo (corchetes de tinta laterales cuando está respaldado en el cuadro).
            Transform resp = MaterialesBase.Contenedor("RespaldoActivo", n);
            MaterialesBase.Caja("ClavoRespaldoIzq", resp, -ancho * 0.54f, 0f, 0.04f, 0.07f, alto * 0.92f, 0.03f, m.Tinta, false);
            MaterialesBase.Caja("ClavoRespaldoDer", resp, ancho * 0.54f, 0f, 0.04f, 0.07f, alto * 0.92f, 0.03f, m.Tinta, false);
            resp.gameObject.SetActive(false);

            // Capa pintada en acrílico denso (_SoloConColor = 1) cuando el signo queda rehecho.
            Transform reh = MaterialesBase.Contenedor("NombreRehecho", n);
            QuadroConMaterial(reh, "TextoPintadoRehecho", new Vector3(0f, 0f, 0.048f), Quaternion.Euler(0f, 180f, 0f),
                ancho * 1.04f, alto * 1.06f, ObtenerMaterialTexturaMundo4(claveMatReh), proyectarSombra: false);
            reh.gameObject.SetActive(false);

            return (n, resp.gameObject, reh.gameObject);
        }

        static (Transform raiz, GameObject visualRespaldado, GameObject visualRehecho) CrearNombreColgadoEnHierro(
            Transform padre, string nombre, Vector3 posLocal, float ancho, float alto,
            string claveMatGris, string claveMatReh, Material matSoporte, bool esTela, MaterialesBase m)
        {
            Transform n = MaterialesBase.Contenedor(nombre, padre);
            n.localPosition = posLocal;

            // Anillas superiores reales que agarran el travesaño / pescante de hierro situado en +alto*0,55.
            for (int i = -1; i <= 1; i++)
                MaterialesBase.Caja("AnillaColgar_" + (i + 1), n, i * ancho * 0.34f, alto * 0.54f, -0.02f, 0.06f, 0.14f, 0.08f, m.Tinta, false);

            if (esTela)
            {
                // Tela cosida con listón superior y varilla inferior de madera para que cuelgue con peso propio.
                MaterialesBase.Caja("VarillaTelaSup", n, 0f, alto * 0.51f, 0f, ancho + 0.14f, 0.05f, 0.05f, matSoporte, false);
                MaterialesBase.Caja("VarillaTelaInf", n, 0f, -alto * 0.51f, 0f, ancho + 0.10f, 0.045f, 0.045f, matSoporte, false);
                MaterialesBase.Caja("PanoTela", n, 0f, 0f, 0f, ancho, alto, 0.028f, m.Claro, false);
            }
            else
            {
                // Tablilla/chapa rígida encajada en el bastidor metálico.
                MaterialesBase.Caja("MarcoChapa", n, 0f, 0f, -0.01f, ancho + 0.08f, alto + 0.08f, 0.045f, matSoporte, false);
            }

            QuadroConMaterial(n, "TextoPintadoBase", new Vector3(0f, 0f, 0.022f), Quaternion.Euler(0f, 180f, 0f),
                ancho, alto, ObtenerMaterialTexturaMundo4(claveMatGris), proyectarSombra: false);

            Transform resp = MaterialesBase.Contenedor("RespaldoActivo", n);
            MaterialesBase.Caja("CorcheteIzq", resp, -ancho * 0.54f, 0f, 0.035f, 0.07f, alto * 0.92f, 0.03f, m.Tinta, false);
            MaterialesBase.Caja("CorcheteDer", resp, ancho * 0.54f, 0f, 0.035f, 0.07f, alto * 0.92f, 0.03f, m.Tinta, false);
            resp.gameObject.SetActive(false);

            Transform reh = MaterialesBase.Contenedor("NombreRehecho", n);
            QuadroConMaterial(reh, "TextoPintadoRehecho", new Vector3(0f, 0f, 0.038f), Quaternion.Euler(0f, 180f, 0f),
                ancho * 1.04f, alto * 1.06f, ObtenerMaterialTexturaMundo4(claveMatReh), proyectarSombra: false);
            reh.gameObject.SetActive(false);

            return (n, resp.gameObject, reh.gameObject);
        }

        static Transform QuadroPintado(Transform padre, string nombre, Vector3 posLocal, Quaternion rotLocal, float ancho, float alto, string claveMat) =>
            QuadroConMaterial(padre, nombre, posLocal, rotLocal, ancho, alto, ObtenerMaterialTexturaMundo4(claveMat), proyectarSombra: false);

        static Transform QuadroConMaterial(
            Transform padre, string nombre, Vector3 posLocal, Quaternion rotLocal,
            float ancho, float alto, Material mat, bool proyectarSombra = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = nombre;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, rotLocal);
            go.transform.localScale = new Vector3(ancho, alto, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = proyectarSombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go.transform;
        }

        static (Transform sopFormas, Transform sopAbs) CrearSoportesSigno(Transform padre, Vector3 posFormas, Vector3 tamVolumen)
        {
            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", padre);
            sopFormas.localPosition = posFormas;
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(tamVolumen, new Vector3(0f, 0f, 0.10f));

            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", padre);
            sopAbs.localPosition = posFormas + new Vector3(0f, -0.58f, 0.16f);
            return (sopFormas, sopAbs);
        }

        static PuntoDeElemento AnadirPunto(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }
    }
}
