using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Regreso al muelle (orden 6): el muelle a la hora del prólogo, un día después.
    /// Ordena los cinco signos clave a lo largo del camino hacia el embarcadero, cada uno con quien lo usa
    /// en su gesto, y cierra en el extremo del muelle con el cartel en blanco iluminado, la línea larga
    /// sobre el agua y otra figura de círculo abierto acercándose desde lejos.
    /// </summary>
    public sealed class ConstruirRegreso : IConstructorDeMundo
    {
        const string CarpetaDatos = "Assets/PortSemblant/Datos/Regreso/";

        public int Orden => 6;
        public string NombreEscena => "Regreso";

        public static readonly Vector3 EntradaRegreso = new(0f, 0.05f, 22f);

        public DatosDeMundo Construir(MaterialesBase m)
        {
            DatosDeMundo datos = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo6_Regreso.asset", dm =>
            {
                dm.idMundo = "regreso";
                dm.nombreEscena = NombreEscena;
                dm.orden = Orden;
                dm.tecnica = TecnicaDeColor.Acuarela;
                dm.signos = Array.Empty<DatosDeSigno>();
                dm.signosClaveRequeridos = Array.Empty<string>();
                dm.idSignoPigmento = string.Empty;
                dm.nombreSiguienteMundo = string.Empty;
                dm.posicionEntrada = EntradaRegreso;
            });

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Regreso al muelle").transform;

            ConstruirBasePortuaria(raiz, m);

            // Cinco tramos escalonados a lo largo del camino central hacia el embarcadero con los signos clave reales.
            // Separación mínima entre centros: 15,1 m (> 4,5 + 4,5 + 1,85 = 10,85 m), cero sangrado entre zonas y paso despejado.
            var tramos = new TramoDeRegreso[5];
            tramos[0] = ConstruirTramo(raiz, 1, "mundo-1", "Tramo 1: Letreros de pescado", new Vector3(-5.2f, 0f, 14.0f), 74f, TecnicaDeColor.Acuarela, m);
            tramos[1] = ConstruirTramo(raiz, 2, "mundo-2", "Tramo 2: Saco de café", new Vector3(5.2f, 0f, 3.0f), -74f, TecnicaDeColor.AcuarelaConTintaCorrida, m);
            tramos[2] = ConstruirTramo(raiz, 3, "mundo-3", "Tramo 3: Postal de la vendedora", new Vector3(-5.2f, 0f, -8.0f), 74f, TecnicaDeColor.Acrilico, m);
            tramos[3] = ConstruirTramo(raiz, 4, "mundo-4", "Tramo 4: Nombre de la ciudad", new Vector3(5.2f, 0f, -19.0f), -74f, TecnicaDeColor.AcrilicoDenso, m);
            tramos[4] = ConstruirTramoSobrePilotes(raiz, 5, "mundo-5", "Tramo 5: Casa de la postal", new Vector3(-5.4f, 0f, -34.0f), 82f, TecnicaDeColor.Oleo, m);

            ActoFinalMuelle actoFinal = ConstruirImagenFinal(raiz, escena, m);

            ConstruirEncuadresRegreso(raiz);

            var controlador = raiz.gameObject.AddComponent<ControladorDeRegreso>();
            controlador.PrepararEstructura(tramos, actoFinal);

            // Monta y compensa escala y accesorios (como la máscara del tramo 5) en los prefabs de los mundos 2 a 5.
            ConstruirPersonajesMundo2.MontarMundo2();
            ConstruirPersonajesMundo3.MontarMundo3();
            ConstruirPersonajesMundo4.MontarMundo4();
            ConstruirPersonajesMundo5.MontarMundo5();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos;
        }

        static void ConstruirBasePortuaria(Transform raiz, MaterialesBase m)
        {
            Material madera = FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;

            // Marea alta previa al amanecer (superficie en y = -0,78, justo bajo las vigas del embarcadero en y = -0,60).
            MaterialesBase.Caja("Mar", raiz, 0f, -1.28f, -60f, 460f, 1f, 460f, m.Mar);
            MaterialesBase.Caja("Explanada", raiz, 0f, -1.5f, 0f, 64f, 3f, 52f, m.Claro);
            MaterialesBase.Caja("Terreno", raiz, 0f, -1.6f, 152f, 420f, 3f, 212f, m.Claro);

            // Paseo adoquinado y bordillos que conducen desde la ciudad hacia el embarcadero enmarcando los cinco signos.
            Transform camino = MaterialesBase.Contenedor("CaminoAlEmbarcadero", raiz);
            MaterialesBase.Caja("CalzadaCentral", camino, 0f, -0.02f, 0f, 6.2f, 0.06f, 50f, m.Papel, false);
            MaterialesBase.Caja("BordilloOeste", camino, -3.25f, 0.04f, 0f, 0.28f, 0.12f, 50f, piedra, false);
            MaterialesBase.Caja("BordilloEste", camino, 3.25f, 0.04f, 0f, 0.28f, 0.12f, 50f, piedra, false);
            for (int i = 0; i < 8; i++)
            {
                float zTab = -22f + i * 6.0f;
                MaterialesBase.Caja("Traviesa_" + i, camino, 0f, 0.012f, zTab, 5.6f, 0.015f, 0.22f, madera, false);
            }

            // Embarcadero de madera en 9 módulos (z = -61..-25), cara superior exacta en y = 0.
            Transform embarcadero = MaterialesBase.Contenedor("Embarcadero", raiz);
            for (int i = 0; i < 9; i++)
            {
                float z = -59f + i * 4f;
                FabricaDeModelos.TablonesEmbarcadero(embarcadero, new Vector3(0f, -0.6f, z), $"Embarcadero_Tablones_{i}");
                FabricaDeModelos.Pilote(embarcadero, new Vector3(-2.42f, -2.62f, z), i * 47f);
                FabricaDeModelos.Pilote(embarcadero, new Vector3(2.42f, -2.62f, z), -i * 53f + 30f);
            }

            // Límites invisibles del recorrido (en CapaIgnorarRayos para no estorbar la cámara).
            MaterialesBase.Limite("Límite izquierdo", raiz, -2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite derecho", raiz, 2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite del mar", raiz, 0f, -61f, 5.4f, 0.2f);
            MaterialesBase.Limite("Límite explanada izq.", raiz, -17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite explanada der.", raiz, 17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite oeste", raiz, -16f, 0f, 0.2f, 52f);
            MaterialesBase.Limite("Límite este", raiz, 16f, 0f, 0.2f, 52f);
            MaterialesBase.Limite("Límite norte", raiz, 0f, 25.5f, 34f, 0.2f);

            Transform bolardos = MaterialesBase.Contenedor("Bolardos", raiz);
            for (int i = 0; i < 6; i++)
                FabricaDeModelos.Bolardo(bolardos, new Vector3(-15f + i * 6f, 0f, -24.6f), i * 27f - 15f);

            // Faroles y carga portuaria flanqueando los bordes exteriores para dar ritmo al paseo sin estorbar la vista.
            Transform faroles = MaterialesBase.Contenedor("Faroles", raiz);
            FabricaDeModelos.Farol(faroles, new Vector3(-8.8f, 0f, 18.0f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(8.8f, 0f, 8.5f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-8.8f, 0f, -2.5f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(8.8f, 0f, -13.5f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-9.5f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(9.5f, 0f, -24.2f), 180f);

            Transform carga = MaterialesBase.Contenedor("CargaPortuaria", raiz);
            FabricaDeModelos.Cajas(carga, new Vector3(11.2f, 0f, 15.5f), -18f);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(9.6f, 0f, 14.5f), 20f, m);
            FabricaDeModelos.Cajas(carga, new Vector3(-11.2f, 0f, 4.5f), 16f);
            FabricaDeModelos.Red(carga, new Vector3(-9.8f, 0f, 2.2f), 12f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(10.4f, 0f, -7.5f), -22f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-10.4f, 0f, -18.5f), 32f, m);

            Transform flota = MaterialesBase.Contenedor("Barcos", raiz);
            FabricaDeModelos.Barco(flota, new Vector3(-34f, -1.6f, -54f), 14f);
            FabricaDeModelos.Barco(flota, new Vector3(36f, -1.6f, -68f), -162f);

            Transform almacenes = MaterialesBase.Contenedor("Almacenes", raiz);
            for (int i = 0; i < 4; i++)
            {
                float z = -18f + i * 11.5f;
                FabricaDeModelos.Almacen(almacenes, new Vector3(-19.5f, 0f, z), 90f);
                FabricaDeModelos.Almacen(almacenes, new Vector3(19.5f, 0f, z), -90f);
            }

            FabricaDeModelos.ColinasDeFondo(raiz, new Vector3(0f, 0f, 264f));
        }

        static TramoDeRegreso ConstruirTramo(
            Transform raiz, int orden, string idMundo, string nombre,
            Vector3 posicion, float giroY, TecnicaDeColor tecnica, MaterialesBase m)
        {
            Transform t = MaterialesBase.Contenedor(nombre, raiz);
            t.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));

            bool avisoPrevio = MontarPersonajes.AvisarSiFaltaPrefab;
            MontarPersonajes.AvisarSiFaltaPrefab = true;
            ResultadoSignoDeRegreso res;
            HabitanteEnEscena habPrincipal;
            HabitanteEnEscena[] habsA;
            HabitanteEnEscena[] habsB;
            try
            {
                res = FabricaDeSignosDeRegreso.ConstruirCompleto(orden, t, m);

                habPrincipal = res.HabitantesUsoA is { Length: > 0 } && res.HabitantesUsoA[0]
                    ? res.HabitantesUsoA[0]
                    : (res.HabitantesUsoB is { Length: > 0 } ? res.HabitantesUsoB[0] : null);

                habsA = res.HabitantesUsoA ?? Array.Empty<HabitanteEnEscena>();
                habsB = res.HabitantesUsoB ?? Array.Empty<HabitanteEnEscena>();
                if (!habPrincipal)
                {
                    habPrincipal = MontarPersonajes.CrearHabitante(
                        t, "Habitante_" + idMundo, "habitante-" + idMundo,
                        new Vector3(1.38f, 0f, 0.58f), -26f,
                        new Vector3(1.18f, 0f, 0.78f), -44f, m);
                    habsA = new[] { habPrincipal };
                    habsB = new[] { habPrincipal };
                }
            }
            finally
            {
                MontarPersonajes.AvisarSiFaltaPrefab = avisoPrevio;
            }

            Color[] paletaBase = PaletasDeRegreso.ObtenerDefinicion(orden).PaletaUsoA;
            ZonaDeColor zona = MaterialesBase.Zona(
                t, idMundo, res.CentroZonaLocal, res.AlcanceZona,
                res.UsoA, res.ImpresosBase ?? Array.Empty<Renderer>(), paletaBase);
            zona.Tecnica = tecnica;

            var tramo = t.gameObject.AddComponent<TramoDeRegreso>();
            tramo.PrepararCompleto(
                orden, idMundo, tecnica, zona,
                res.UsoA, res.UsoB,
                res.FormasUsoA, res.FormasUsoB,
                res.VisualesComunesAlColor, res.ImpresosBase,
                habPrincipal, habsA, habsB);
            return tramo;
        }

        static TramoDeRegreso ConstruirTramoSobrePilotes(
            Transform raiz, int orden, string idMundo, string nombre,
            Vector3 posicion, float giroY, TecnicaDeColor tecnica, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Transform soporte = MaterialesBase.Contenedor("Plataforma_" + idMundo, raiz);
            soporte.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));
            // Plataforma dimensionada para sostener la casa real de la postal y sus habitantes junto al embarcadero.
            MaterialesBase.Caja("BasePantalan", soporte, 0f, -0.55f, -1.8f, 9.6f, 1.1f, 8.8f, piedra, false);
            foreach (float px in new[] { -4.2f, 0f, 4.2f })
                foreach (float pz in new[] { -5.4f, -1.8f, 1.8f })
                    FabricaDeModelos.Pilote(soporte, new Vector3(px, -2.55f, pz), (px + pz) * 11f, conColision: false);

            return ConstruirTramo(raiz, orden, idMundo, nombre, posicion, giroY, tecnica, m);
        }

        static ActoFinalMuelle ConstruirImagenFinal(Transform raiz, Scene escena, MaterialesBase m)
        {
            Transform finalRaiz = MaterialesBase.Contenedor("Imagen final: Muelle y agua", raiz);
            finalRaiz.position = new Vector3(0f, 0f, -59.5f);

            // 1. La misma pared iluminada del prólogo con el cartel en blanco: orientado a 276° para recibir el sol
            // previo al amanecer de lleno (dot ≈ 0,905 > 0,74) y sin sombras proyectadas sobre la hoja blanca.
            Transform paredBlanca = ConstruirCartelEnBlanco(
                finalRaiz, new Vector3(-4.0f, 0f, -1.2f), 276f, m,
                out Transform cuadroCartelBlanco, out Renderer hojaBlanca);

            // 2. Bolardo en el borde del embarcadero: ancla del extremo de la línea del jugador.
            Transform bolardo = FabricaDeModelos.Bolardo(finalRaiz, new Vector3(0.4f, 0f, -0.9f), 12f);
            bolardo.name = "BolardoFinalMuelle";
            var pMuelle = bolardo.gameObject.AddComponent<PuntoDeElemento>();
            // La línea nace del cuello del bolardo, no del aire.
            float altoBolardo = SignoEncuadrable.LimitesDeElemento(bolardo).max.y - bolardo.position.y;
            pMuelle.Preparar(ActoFinalMuelle.IdAnclaMuelle, TipoElementoSigno.Cosa, new Vector3(0f, altoBolardo * 0.72f, 0f), 0.18f);

            // 3. Extremo abierto largo sobre el agua (6,1 m desde el bolardo hacia el mar abierto al otro lado del cuadro).
            Transform extremoAgua = MaterialesBase.Contenedor("ExtremoAbiertoSobreAgua", finalRaiz);
            extremoAgua.localPosition = new Vector3(5.4f, 0.25f, -4.4f);
            extremoAgua.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.1f, 0.9f, 0.9f));
            var pAgua = extremoAgua.gameObject.AddComponent<PuntoDeElemento>();
            pAgua.Preparar(ActoFinalMuelle.IdExtremoAgua, TipoElementoSigno.Parte, Vector3.zero, 0.18f);

            // 4. Otra figura de círculo abierto acercándose sobre el agua durante 12 s, con su cabeza sobre el horizonte contra el cielo.
            Vector3 origenOtra = new(-18.5f, -0.78f, -91.4f);
            Vector3 destinoOtra = new(-2.8f, -0.78f, -67.5f);
            Transform otraFig = ConstruirOtraFigura(finalRaiz, escena, origenOtra, out FiguraEterea otraEt);

            // Posición de la protagonista de espaldas en el borde derecho del cuadro mirando el agua y la línea.
            Vector3 posProtagonista = new(1.72f, 0.05f, -57.45f);

            var enc = finalRaiz.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { cuadroCartelBlanco, bolardo, extremoAgua },
                new Vector3(1.4f, 0f, 2.7f),
                6.2f,
                new Vector3(0.62f, -0.04f, 0.78f),
                44f,
                0.08f);

            var acto = finalRaiz.gameObject.AddComponent<ActoFinalMuelle>();
            acto.PrepararEstructura(enc, paredBlanca, hojaBlanca, pMuelle, pAgua, otraFig, otraEt, posProtagonista, origenOtra, destinoOtra);
            return acto;
        }

        static Transform ConstruirCartelEnBlanco(
            Transform padre, Vector3 posLocal, float giroY, MaterialesBase m,
            out Transform laminaEnBlanco, out Renderer hojaBlancaRenderer)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material papelCartelBlanco = MaterialCartelEnBlanco();

            Transform raiz = MaterialesBase.Contenedor("Cartel en blanco", padre);
            raiz.localPosition = posLocal;
            raiz.localRotation = Quaternion.Euler(0f, giroY, 0f);

            // Misma arquitectura de pared y marco del prólogo, sin sombras proyectadas sobre la lámina blanca.
            DesactivarSombras(MaterialesBase.Caja("BaseParedFinal", raiz, 0f, -0.55f, 0f, 3.6f, 1.1f, 1.4f, piedra, false).transform);
            FabricaDeModelos.Pilote(raiz, new Vector3(-1.55f, -2.55f, 0.25f), 14f, conColision: false);
            FabricaDeModelos.Pilote(raiz, new Vector3(1.55f, -2.55f, 0.25f), -22f, conColision: false);

            Transform pared = MaterialesBase.Caja("ParedIluminadaFinal", raiz, 0f, 2.0f, 0.25f, 3.4f, 4.0f, 0.35f, papelCartelBlanco, false);
            Transform marcoIzq = MaterialesBase.Caja("MarcoIzqFinal", raiz, -1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            Transform marcoDer = MaterialesBase.Caja("MarcoDerFinal", raiz, 1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            Transform alero = MaterialesBase.Caja("AleroFinal", raiz, 0f, 4.08f, -0.15f, 3.7f, 0.18f, 1.15f, hierro, false);
            Transform farolPie = FabricaDeModelos.Farol(raiz, new Vector3(-2.18f, 0f, -0.35f), 58f, conColision: false);

            // Cartel en blanco: papel vacío luminoso de grisalla (_Valor = 1), nunca impreso.
            Transform cartel = MaterialesBase.Contenedor("LaminaEnBlanco", raiz);
            cartel.localPosition = new Vector3(0f, 2.05f, 0.02f);
            Transform marcoPapel = MaterialesBase.Caja("MarcoPapelBlanco", cartel, 0f, 0f, 0f, 1.98f, 2.78f, 0.04f, m.Claro, false);
            Transform hoja = MaterialesBase.Caja("HojaBlanca", cartel, 0f, 0.02f, -0.025f, 1.80f, 2.56f, 0.02f, papelCartelBlanco, false);

            // Evita que el alero o los marcos proyecten sombra sobre la hoja en blanco al estar el sol bajo.
            DesactivarSombras(pared, marcoIzq, marcoDer, alero, farolPie, marcoPapel, hoja);

            laminaEnBlanco = cartel;
            hojaBlancaRenderer = hoja.GetComponent<Renderer>();
            return raiz;
        }

        static Material MaterialCartelEnBlanco()
        {
            const string ruta = "Assets/PortSemblant/Materiales/CartelEnBlanco.mat";
            Shader s = Shader.Find("PortSemblant/Grisalla");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetFloat("_Valor", 1.0f);
            mat.SetFloat("_Deriva", 0f);
            mat.SetFloat("_Pigmento", 3f);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetFloat("_SoloConColor", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void DesactivarSombras(params Transform[] piezas)
        {
            for (int i = 0; i < piezas.Length; i++)
            {
                if (!piezas[i]) continue;
                foreach (Renderer r in piezas[i].GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Transform ConstruirOtraFigura(Transform padre, Scene escena, Vector3 posicionMundo, out FiguraEterea eterea)
        {
            GameObject prefabFigura = ConstruirFigura.Ejecutar();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "OtraFiguraCirculoAbierto";
            go.transform.SetParent(padre, true);
            go.transform.position = posicionMundo;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 1.24f;

            // Retira control del jugador y el hilo de tinta (evita que HiloDeTinta se alce hacia y = 0 sobre su cabeza).
            var mov = go.GetComponent<MovimientoFigura>();
            if (mov) Object.DestroyImmediate(mov);
            var cc = go.GetComponent<CharacterController>();
            if (cc) Object.DestroyImmediate(cc);
            foreach (HiloDeTinta hilo in go.GetComponentsInChildren<HiloDeTinta>(true))
                Object.DestroyImmediate(hilo.gameObject);

            eterea = go.GetComponent<FiguraEterea>();
            if (eterea) eterea.Definicion = 0.25f;

            go.SetActive(false);
            return go.transform;
        }

        static void ConstruirEncuadresRegreso(Transform raiz)
        {
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);

            // Encuadres cercanos siguiendo el paseo hacia el embarcadero, dejando ver los signos uno a uno y las manchas de la figura.
            MaterialesBase.CrearEncuadre("Encuadre Regreso: Inicio del camino", encuadres,
                new Vector3(0f, 3f, 15.5f), new Vector3(32f, 8f, 18f),
                new Vector3(0f, 0f, 14.0f),
                new Vector3(2.8f, 2.8f, 24.5f),
                new Vector3(-1.4f, 1.6f, 4.0f),
                45f, new Vector2(16f, 9f), 10);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Paseo medio", encuadres,
                new Vector3(0f, 3f, -1.5f), new Vector3(32f, 8f, 18f),
                new Vector3(0f, 0f, -2.0f),
                new Vector3(-2.8f, 2.8f, 9.0f),
                new Vector3(1.1f, 1.6f, -12.0f),
                45f, new Vector2(16f, 9f), 11);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Llegada al muelle", encuadres,
                new Vector3(0f, 3f, -17.5f), new Vector3(32f, 8f, 16f),
                new Vector3(0f, 0f, -18.0f),
                new Vector3(2.6f, 2.9f, -6.5f),
                new Vector3(-0.6f, 1.6f, -30.0f),
                45f, new Vector2(16f, 9f), 12);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Embarcadero", encuadres,
                new Vector3(0f, 3f, -36.5f), new Vector3(14f, 8f, 22f),
                new Vector3(0f, 0f, -35.0f),
                new Vector3(2.8f, 2.8f, -25.0f),
                new Vector3(-1.0f, 1.6f, -49.0f),
                45f, new Vector2(15f, 8f), 13);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Extremo del muelle", encuadres,
                new Vector3(0f, 3f, -54.0f), new Vector3(14f, 8f, 18f),
                new Vector3(0f, 0f, -55.0f),
                new Vector3(1.6f, 2.6f, -46.0f),
                new Vector3(-0.8f, 1.6f, -64.0f),
                44f, new Vector2(14f, 8f), 14);
        }
    }
}