using System;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Arquitectura de El Pasaje (galería de vidrio y hierro, escaparates vestidos con reflejos de transeúntes,
    /// rotonda acristalada con ventanales altos, cartel de círculo cerrado mirando a la llegada,
    /// gesto «la que posa», salida hacia Ciudad Alta con Biblioteca de Hierro y encuadres compuestos).
    /// La luz cenital de mediodía se configura en <c>DatosDeMundo.luz</c> (sin luz direccional propia en escena).
    /// </summary>
    public sealed partial class ConstruirMundo3
    {
        static void ConstruirArquitecturaPasaje(Transform raiz, MaterialesBase m)
        {
            Transform arq = MaterialesBase.Contenedor("Arquitectura de El Pasaje", raiz);
            Material hierro = materialesM3["hierro"];
            Material piedra = materialesM3["piedra"];
            Material piedraClara = materialesM3["piedra_clara"];
            Material vidrio = materialesM3["vidrio"];
            Material madera = materialesM3["madera"];
            Material maderaOsc = materialesM3["madera_oscura"];
            Material laton = materialesM3["laton"];

            // ---- 1. Suelos continuos: terraza de llegada (z = 0..24), galería, rotonda (z = 84..106) y terraza final ----
            MaterialesBase.Caja("Suelo terraza llegada", arq, 0f, -1.5f, 12f, 22f, 3f, 24f, piedraClara);
            MaterialesBase.Caja("Suelo galería sur", arq, 0f, -1.5f, 54f, 13.5f, 3f, 60f, matPisoPiedra);
            MaterialesBase.Caja("Suelo rotonda", arq, 0f, -1.5f, ZCentroRotonda, 22f, 3f, 24f, matPisoPiedra);
            MaterialesBase.Caja("Suelo galería norte", arq, 0f, -1.5f, 119.5f, 13.5f, 3f, 27f, matPisoPiedra);
            MaterialesBase.Caja("Suelo mirador este", arq, 7.6f, -1.5f, 121f, 6.2f, 3f, 10f, piedraClara);
            MaterialesBase.Caja("Suelo terraza salida", arq, 0f, -1.5f, 141f, 24f, 3f, 16f, piedraClara);

            // ---- 2. Reflejos pintados en el suelo pulido de la galería y enlosado de terrazas ----
            Transform reflejos = MaterialesBase.Contenedor("Reflejos del suelo", arq);
            // Franja central luminosa que refleja el lucernario cenital a lo largo de toda la galería.
            SinSombra(MaterialesBase.Caja("ReflejoLucernarioSur", reflejos, 0f, 0.006f, 54f, 3.2f, 0.012f, 58f, matReflejoClaro, false));
            SinSombra(MaterialesBase.Caja("ReflejoLucernarioNorte", reflejos, 0f, 0.006f, 119.5f, 3.2f, 0.012f, 25f, matReflejoClaro, false));

            // Reflejo oscuro de cada costilla de hierro del lucernario invertida sobre la losa pulida.
            for (int z = 24; z <= 84; z += 6)
                SinSombra(MaterialesBase.Caja("ReflejoCostillaS_" + z, reflejos, 0f, 0.010f, z, 8.6f, 0.010f, 0.24f, matReflejoOscuro, false));
            for (int z = 106; z <= 130; z += 6)
                SinSombra(MaterialesBase.Caja("ReflejoCostillaN_" + z, reflejos, 0f, 0.010f, z, 8.6f, 0.010f, 0.24f, matReflejoOscuro, false));

            // Enlosado geométrico de la terraza de llegada y salida (evita planicies lisas en primer y medio término).
            SinSombra(MaterialesBase.Caja("SenderoLlegadaCentro", reflejos, 0f, 0.007f, 12f, 3.8f, 0.012f, 21f, matReflejoClaro, false));
            for (int z = 4; z <= 22; z += 3)
                SinSombra(MaterialesBase.Caja("FajaLlegada_" + z, reflejos, 0f, 0.010f, z, 11.4f, 0.010f, 0.22f, matReflejoOscuro, false));
            SinSombra(MaterialesBase.Caja("SenderoSalidaCentro", reflejos, 0f, 0.007f, 138.5f, 4.4f, 0.012f, 11f, matReflejoClaro, false));
            for (int z = 135; z <= 143; z += 2)
                SinSombra(MaterialesBase.Caja("FajaSalida_" + z, reflejos, 0f, 0.010f, z, 9.6f, 0.010f, 0.18f, matReflejoOscuro, false));

            // Medallón octogonal reflejante en el centro de la rotonda, devolviendo el óculo cenital.
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "ReflejoOculoExt", reflejos,
                new Vector3(0f, 0.006f, ZCentroRotonda), new Vector3(10.8f, 0.008f, 10.8f), matReflejoClaro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "ReflejoOculoAnillo", reflejos,
                new Vector3(0f, 0.009f, ZCentroRotonda), new Vector3(6.6f, 0.008f, 6.6f), matReflejoOscuro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "ReflejoOculoCentro", reflejos,
                new Vector3(0f, 0.011f, ZCentroRotonda), new Vector3(5.8f, 0.008f, 5.8f), matReflejoClaro, false));

            // ---- 3. Límites de paso invisibles (Layer IgnorarRayos: nunca tapan cámaras) ----
            Transform limites = MaterialesBase.Contenedor("Límites", arq);
            // Terraza de llegada (x en [-7.2, +7.2], z en [0.5, 22.8])
            MaterialesBase.Limite("Límite sur llegada", limites, 0f, 0.5f, 15.2f, 0.3f);
            MaterialesBase.Limite("Límite oeste llegada", limites, -7.3f, 11.6f, 0.3f, 22.5f);
            MaterialesBase.Limite("Límite este llegada", limites, 7.3f, 11.6f, 0.3f, 22.5f);
            MaterialesBase.Limite("Embudo portico oeste", limites, -5.9f, 22.8f, 3.0f, 0.3f);
            MaterialesBase.Limite("Embudo portico este", limites, 5.9f, 22.8f, 3.0f, 0.3f);

            // Galería sur estrecha (paso libre x en [-4.55, +4.55], z en [22.8, 84.5])
            MaterialesBase.Limite("Límite galería sur oeste", limites, -4.65f, 53.6f, 0.3f, 61.8f);
            MaterialesBase.Limite("Límite galería sur este", limites, 4.65f, 53.6f, 0.3f, 61.8f);

            // Rotonda central amplia (x en [-8.2, +8.2], z en [84.5, 105.5])
            MaterialesBase.Limite("Límite rotonda sur oeste", limites, -6.6f, 84.6f, 4.2f, 0.3f);
            MaterialesBase.Limite("Límite rotonda sur este", limites, 6.6f, 84.6f, 4.2f, 0.3f);
            MaterialesBase.Limite("Límite rotonda oeste", limites, -8.3f, ZCentroRotonda, 0.3f, 21.4f);
            MaterialesBase.Limite("Límite rotonda este", limites, 8.3f, ZCentroRotonda, 0.3f, 21.4f);
            MaterialesBase.Limite("Límite rotonda norte oeste", limites, -6.6f, 105.4f, 4.2f, 0.3f);
            MaterialesBase.Limite("Límite rotonda norte este", limites, 6.6f, 105.4f, 4.2f, 0.3f);

            // Galería norte estrecha (z en [105.5, 132.8])
            MaterialesBase.Limite("Límite galería norte oeste", limites, -4.65f, 119.2f, 0.3f, 27.6f);
            MaterialesBase.Limite("Límite galería norte este", limites, 4.65f, 119.2f, 0.3f, 27.6f);

            // Salida hacia Ciudad Alta (vano central x en [-3.3, +3.3] en z = 133) y terraza final (z en [133, 144])
            MaterialesBase.Limite("Límite salida izq", limites, -4.4f, ZSalida, 2.2f, 0.3f);
            MaterialesBase.Limite("Límite salida der", limites, 4.4f, ZSalida, 2.2f, 0.3f);
            MaterialesBase.Limite("Límite terraza salida oeste", limites, -5.4f, 138.8f, 0.3f, 11.6f);
            MaterialesBase.Limite("Límite terraza salida este", limites, 5.4f, 138.8f, 0.3f, 11.6f);
            MaterialesBase.Limite("Límite terraza salida norte", limites, 0f, 144.4f, 11.4f, 0.3f);

            // ---- 4. Tramos modulares de galería de vidrio y hierro (sur y norte) ----
            Transform galeria = MaterialesBase.Contenedor("Bóveda de vidrio y hierro", arq);
            for (int z = 24; z <= 84; z += 6)
            {
                InstanciarModelo3("Pasaje_Arco_Galeria", galeria, new Vector3(0f, 0f, z), 0f, $"ArcoSur_{z}");
                if (z < 84)
                    InstanciarModelo3("Pasaje_Lucernario_Vidrio", galeria, new Vector3(0f, 0f, z + 3f), 0f, $"LucernarioSur_{z}", conColision: false, proyectarSombra: false);
                // Faroles colgantes en arcos alternos, siempre por encima de y = 5.1 m para no cruzar ningún encuadre.
                if (z is 30 or 48 or 72)
                    InstanciarModelo3("Pasaje_Farol_Colgante", galeria, new Vector3(0f, 5.18f, z), 0f, $"FarolSur_{z}", conColision: false, proyectarSombra: false);
            }

            for (int z = 106; z <= 130; z += 6)
            {
                InstanciarModelo3("Pasaje_Arco_Galeria", galeria, new Vector3(0f, 0f, z), 0f, $"ArcoNorte_{z}");
                if (z < 130)
                    InstanciarModelo3("Pasaje_Lucernario_Vidrio", galeria, new Vector3(0f, 0f, z + 3f), 0f, $"LucernarioNorte_{z}", conColision: false, proyectarSombra: false);
                if (z is 112 or 124)
                    InstanciarModelo3("Pasaje_Farol_Colgante", galeria, new Vector3(0f, 5.18f, z), 0f, $"FarolNorte_{z}", conColision: false, proyectarSombra: false);
            }

            // ---- 5. Fachadas laterales con escaparates vestidos (maniquíes, sombreros, relojes, postales) y reflejos ----
            Transform fachadas = MaterialesBase.Contenedor("Fachadas laterales", arq);
            int[] tramosSur = { 27, 33, 39, 45, 51, 57, 63, 69, 75, 81 };
            foreach (int cz in tramosSur)
            {
                MaterialesBase.Caja("MuroOeste_" + cz, fachadas, -5.85f, 3.6f, cz, 0.36f, 7.2f, 5.95f, piedraClara);
                MaterialesBase.Caja("MuroEste_" + cz, fachadas, 5.85f, 3.6f, cz, 0.36f, 7.2f, 5.95f, piedraClara);
                ConstruirVentanalAlto(fachadas, -5.62f, cz, 1f, hierro, vidrio);
                ConstruirVentanalAlto(fachadas, 5.62f, cz, -1f, hierro, vidrio);

                if (cz != 39)
                    ConstruirEscaparateAmbiente(fachadas, -5.45f, cz, 90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, cz);
                if (cz != 63)
                    ConstruirEscaparateAmbiente(fachadas, 5.45f, cz, -90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, cz + 100);
            }

            int[] tramosNorte = { 109, 115, 121, 127 };
            foreach (int cz in tramosNorte)
            {
                MaterialesBase.Caja("MuroNorteOeste_" + cz, fachadas, -5.85f, 3.6f, cz, 0.36f, 7.2f, 5.95f, piedraClara);
                ConstruirVentanalAlto(fachadas, -5.62f, cz, 1f, hierro, vidrio);
                ConstruirEscaparateAmbiente(fachadas, -5.45f, cz, 90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, cz + 200);

                if (cz != 121)
                {
                    MaterialesBase.Caja("MuroNorteEste_" + cz, fachadas, 5.85f, 3.6f, cz, 0.36f, 7.2f, 5.95f, piedraClara);
                    ConstruirVentanalAlto(fachadas, 5.62f, cz, -1f, hierro, vidrio);
                    ConstruirEscaparateAmbiente(fachadas, 5.45f, cz, -90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, cz + 300);
                }
                else
                {
                    MaterialesBase.Caja("DintelMiradorEste", fachadas, 5.65f, 6.2f, cz, 0.45f, 2.0f, 5.95f, piedraClara, false);
                    ConstruirVistaMercadoDesdeMirador(fachadas, m);
                }
            }

            // ---- 6. Rotonda central acristalada (z = 84..106, centro z = 95) con muros articulados y ventanales ----
            Transform rotonda = MaterialesBase.Contenedor("Rotonda del estudio", arq);
            InstanciarModelo3("Pasaje_Rotonda_Cupula", rotonda, new Vector3(0f, 0f, ZCentroRotonda), 0f, "CupulaOctogonal", conColision: false);

            MaterialesBase.Caja("MuroRotondaOeste", rotonda, -9.2f, 3.7f, ZCentroRotonda, 0.45f, 7.4f, 16.4f, piedraClara);
            MaterialesBase.Caja("MuroRotondaEste", rotonda, 9.2f, 3.7f, ZCentroRotonda, 0.45f, 7.4f, 16.4f, piedraClara);
            foreach (float sz in new[] { ZInicioRotonda + 1.4f, ZFinRotonda - 1.4f })
            {
                MaterialesBase.Caja("EnlaceRotOeste_" + sz, rotonda, -7.3f, 3.7f, sz, 4.0f, 7.4f, 0.45f, piedraClara);
                MaterialesBase.Caja("EnlaceRotEste_" + sz, rotonda, 7.3f, 3.7f, sz, 4.0f, 7.4f, 0.45f, piedraClara);
                // Ventanales altos y moldura en los muros de enlace para evitar paños lisos en los planos de la rotonda.
                float dirZ = sz < ZCentroRotonda ? 1f : -1f;
                ConstruirVentanalRotondaZ(rotonda, -7.3f, sz + dirZ * 0.25f, dirZ, hierro, vidrio, piedra);
                ConstruirVentanalRotondaZ(rotonda, 7.3f, sz + dirZ * 0.25f, dirZ, hierro, vidrio, piedra);
            }

            // Articulación arquitectónica de las paredes este y oeste de la rotonda: zócalo, imposta, pilastras y 3 ventanales altos.
            foreach (float sx in new[] { -8.9f, 8.9f })
            {
                float dirIn = sx < 0f ? 1f : -1f;
                MaterialesBase.Caja("ZocaloRot_" + sx, rotonda, sx + dirIn * 0.08f, 0.52f, ZCentroRotonda, 0.36f, 1.04f, 16.6f, piedra, false);
                MaterialesBase.Caja("ImpostaRot_" + sx, rotonda, sx + dirIn * 0.12f, 4.08f, ZCentroRotonda, 0.42f, 0.24f, 17.2f, piedra, false);
                MaterialesBase.Caja("CornisaRot_" + sx, rotonda, sx, 7.35f, ZCentroRotonda, 0.65f, 0.34f, 17.6f, hierro, false);
                foreach (float dz in new[] { -7.6f, -2.7f, 2.7f, 7.6f })
                    MaterialesBase.Caja("PilarRot_" + sx + "_" + dz, rotonda, sx, 3.65f, ZCentroRotonda + dz, 0.42f, 7.3f, 0.42f, hierro);
                foreach (float dz in new[] { -5.15f, 0f, 5.15f })
                    ConstruirVentanalAlto(rotonda, sx + dirIn * 0.02f, ZCentroRotonda + dz, dirIn, hierro, vidrio);
                // Escaparates laterales en los flancos norte y sur de la pared oeste (encuadran el estudio sin tapar nada).
                if (sx < 0f)
                {
                    ConstruirEscaparateAmbiente(rotonda, -8.55f, ZCentroRotonda - 5.15f, 90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, 401);
                    ConstruirEscaparateAmbiente(rotonda, -8.55f, ZCentroRotonda + 5.15f, 90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, 402);
                }
                else
                {
                    ConstruirEscaparateAmbiente(rotonda, 8.55f, ZCentroRotonda - 5.15f, -90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, 403);
                    ConstruirEscaparateAmbiente(rotonda, 8.55f, ZCentroRotonda + 5.15f, -90f, piedra, piedraClara, hierro, vidrio, maderaOsc, laton, 404);
                }
            }

            // Mobiliario secundario en el borde este de la rotonda (equilibra visualmente el estudio sin invadir el centro).
            InstanciarModelo3("Pasaje_Expositor_Postales", rotonda, new Vector3(6.8f, 0f, ZCentroRotonda + 2.8f), -108f, "ExpositorAmbienteRotonda");
            InstanciarModelo3("Pasaje_Banco_Maceta", rotonda, new Vector3(6.9f, 0f, ZCentroRotonda - 2.6f), -82f, "BancoAmbienteRotonda");
            InstanciarModelo3("Pasaje_Farol_Colgante", rotonda, new Vector3(0f, 10.6f, ZCentroRotonda), 0f, "FarolCentralRotonda", conColision: false, proyectarSombra: false);

            // ---- 7. Pórtico monumental de llegada (z = 23.4) y terraza con primer término, medio y fondo ----
            Transform portada = MaterialesBase.Contenedor("Portada de llegada", arq);
            // Muretes bajos con balaustrada calada de hierro y pilastras rítmicas en los flancos de la terraza.
            MaterialesBase.Caja("MureteLlegadaOeste", portada, -7.8f, 0.72f, 11.5f, 0.55f, 1.44f, 22f, piedra);
            MaterialesBase.Caja("MureteLlegadaEste", portada, 7.8f, 0.72f, 11.5f, 0.55f, 1.44f, 22f, piedra);
            MaterialesBase.Caja("AlbardillaOeste", portada, -7.8f, 1.50f, 11.5f, 0.72f, 0.14f, 22.2f, piedraClara, false);
            MaterialesBase.Caja("AlbardillaEste", portada, 7.8f, 1.50f, 11.5f, 0.72f, 0.14f, 22.2f, piedraClara, false);
            MaterialesBase.Caja("PasamanoLlegOeste", portada, -7.8f, 2.24f, 11.5f, 0.12f, 0.08f, 21.8f, hierro, false);
            MaterialesBase.Caja("PasamanoLlegEste", portada, 7.8f, 2.24f, 11.5f, 0.12f, 0.08f, 21.8f, hierro, false);
            for (int z = 2; z <= 20; z += 3)
            {
                MaterialesBase.Caja("PilarBalaustO_" + z, portada, -7.8f, 1.32f, z, 0.68f, 2.54f, 0.68f, piedraClara, false);
                MaterialesBase.Caja("PilarBalaustE_" + z, portada, 7.8f, 1.32f, z, 0.68f, 2.54f, 0.68f, piedraClara, false);
                if (z < 20)
                {
                    for (int k = 1; k <= 2; k++)
                    {
                        MaterialesBase.Caja($"BarroteLlegO_{z}_{k}", portada, -7.8f, 1.88f, z + k, 0.06f, 0.72f, 0.06f, hierro, false);
                        MaterialesBase.Caja($"BarroteLlegE_{z}_{k}", portada, 7.8f, 1.88f, z + k, 0.06f, 0.72f, 0.06f, hierro, false);
                    }
                }
            }

            // Primer término y plano medio de la terraza de llegada: bancos de forja, macetas tropicales y faroles.
            InstanciarModelo3("Pasaje_Banco_Maceta", portada, new Vector3(-5.8f, 0f, 9.2f), 74f, "BancoMacetaLlegadaOeste");
            InstanciarModelo3("Pasaje_Banco_Maceta", portada, new Vector3(5.8f, 0f, 10.6f), -76f, "BancoMacetaLlegadaEste");
            FabricaDeModelos.Farol(portada, new Vector3(-6.4f, 0f, 13.8f), 25f);
            FabricaDeModelos.Farol(portada, new Vector3(6.4f, 0f, 13.8f), -25f);
            FabricaDeModelos.Farol(portada, new Vector3(-6.4f, 0f, 4.2f), 25f);
            FabricaDeModelos.Farol(portada, new Vector3(6.4f, 0f, 4.2f), -25f);

            // Machones monumentales articulados (con pilastras, hornacinas, ventanales altos y cornisa; alineados con ArcoSur_24).
            foreach (float sx in new[] { -1f, 1f })
            {
                string lado = sx < 0f ? "Oeste" : "Este";
                float cx = sx * 6.55f;
                MaterialesBase.Caja("MachonPortada" + lado, portada, cx, 4.1f, 23.4f, 2.9f, 8.2f, 1.32f, piedraClara);
                // Zócalo, pilastras de hierro flanqueando la cara sur y hornacina acristalada para romper el muro plano.
                MaterialesBase.Caja("ZocaloMachon" + lado, portada, cx, 0.65f, 22.72f, 3.05f, 1.30f, 0.24f, piedra, false);
                MaterialesBase.Caja("PilastraMachonInt" + lado, portada, cx - sx * 1.20f, 4.1f, 22.68f, 0.34f, 8.0f, 0.28f, hierro, false);
                MaterialesBase.Caja("PilastraMachonExt" + lado, portada, cx + sx * 1.20f, 4.1f, 22.68f, 0.34f, 8.0f, 0.28f, hierro, false);
                MaterialesBase.Caja("CornisaMedMachon" + lado, portada, cx, 4.12f, 22.68f, 3.10f, 0.28f, 0.36f, piedra, false);
                // Ventanal alto y escaparate-hornacina de bienvenida en la cara frontal del machón.
                MaterialesBase.Caja("MarcoHornacina" + lado, portada, cx, 5.75f, 22.70f, 1.68f, 2.35f, 0.16f, hierro, false);
                SinSombra(MaterialesBase.Caja("VidrioHornacina" + lado, portada, cx, 5.75f, 22.64f, 1.44f, 2.08f, 0.06f, vidrio, false));
                MaterialesBase.Caja("ParteluzHornacina" + lado, portada, cx, 5.75f, 22.60f, 0.09f, 2.15f, 0.08f, hierro, false);
                MaterialesBase.Caja("MarcoVitrinaPort" + lado, portada, cx, 2.55f, 22.70f, 1.62f, 2.10f, 0.18f, maderaOsc, false);
                MaterialesBase.Caja("FondoVitrinaPort" + lado, portada, cx, 2.55f, 22.64f, 1.38f, 1.84f, 0.08f, piedra, false);
                MaterialesBase.Caja("EstanteVitrinaPort" + lado, portada, cx, 2.25f, 22.58f, 1.34f, 0.08f, 0.22f, madera, false);
                MaterialesBase.Pieza(PrimitiveType.Cylinder, "JarronPort" + lado, portada,
                    new Vector3(cx, 2.58f, 22.58f), new Vector3(0.32f, 0.30f, 0.32f), laton, false);
            }
            MaterialesBase.Caja("FrisoPortada", portada, 0f, 8.15f, 23.4f, 16.4f, 0.90f, 1.44f, piedra);
            MaterialesBase.Caja("CornisaPortada", portada, 0f, 8.70f, 23.35f, 16.9f, 0.28f, 1.64f, hierro, false);
            MaterialesBase.Caja("CintaHierroPortada", portada, 0f, 7.52f, 22.66f, 10.2f, 0.24f, 0.16f, hierro, false);
            // Rosetón calado de hierro sobre la clave del arco de entrada.
            for (int k = 0; k < 8; k++)
            {
                float ang = k * 45f * Mathf.Deg2Rad;
                MaterialesBase.Caja("RayoRosetonPort_" + k, portada,
                    Mathf.Cos(ang) * 0.42f, 8.15f + Mathf.Sin(ang) * 0.42f, 22.62f,
                    0.56f, 0.08f, 0.10f, laton, false).localRotation = Quaternion.Euler(0f, 0f, k * 45f);
            }

            // Edificios vecinos de transición (Almacenes del Mundo 2 detrás y laterales de manzana en los flancos).
            FabricaDeModelos.Almacen(portada, new Vector3(-16.5f, 0f, -2.0f), 45f);
            FabricaDeModelos.Almacen(portada, new Vector3(16.5f, 0f, -2.0f), -45f);
            FabricaDeModelos.Almacen(portada, new Vector3(-15.2f, 0f, 18.0f), 12f);
            FabricaDeModelos.Almacen(portada, new Vector3(15.2f, 0f, 18.0f), -12f);
        }

        static void ConstruirVentanalAlto(Transform padre, float x, float z, float dirInterior, Material hierro, Material vidrio)
        {
            MaterialesBase.Caja("MarcoVentAlto_" + x + "_" + z, padre, x, 5.65f, z, 0.10f, 2.3f, 4.4f, hierro, false);
            SinSombra(MaterialesBase.Caja("VidrioVentAlto_" + x + "_" + z, padre, x + dirInterior * 0.04f, 5.65f, z, 0.04f, 2.05f, 4.0f, vidrio, false));
            MaterialesBase.Caja("ParteluzVent_" + x + "_" + z, padre, x + dirInterior * 0.07f, 5.65f, z, 0.06f, 2.15f, 0.08f, hierro, false);
        }

        static void ConstruirVentanalRotondaZ(Transform padre, float x, float z, float dirZ, Material hierro, Material vidrio, Material piedra)
        {
            MaterialesBase.Caja("ImpostaEnl_" + x + "_" + z, padre, x, 4.08f, z, 3.6f, 0.22f, 0.24f, piedra, false);
            MaterialesBase.Caja("MarcoVentEnl_" + x + "_" + z, padre, x, 5.65f, z, 2.85f, 2.25f, 0.10f, hierro, false);
            SinSombra(MaterialesBase.Caja("VidrioVentEnl_" + x + "_" + z, padre, x, 5.65f, z + dirZ * 0.04f, 2.55f, 1.98f, 0.04f, vidrio, false));
            MaterialesBase.Caja("ParteluzEnl_" + x + "_" + z, padre, x, 5.65f, z + dirZ * 0.07f, 0.08f, 2.08f, 0.06f, hierro, false);
        }

        static void ConstruirEscaparateAmbiente(
            Transform padre, float x, float z, float giroY,
            Material piedra, Material piedraClara, Material hierro, Material vidrio, Material maderaOsc, Material laton, int semilla)
        {
            Transform e = MaterialesBase.Contenedor("Escaparate_" + semilla, padre);
            e.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, giroY, 0f));

            // Vitrina honda abierta al frente (sin placa opaca tapando el interior) con zócalo, fondo oscuro, montantes y montante superior.
            MaterialesBase.Caja("Zocalo", e, 0f, 0.36f, -0.02f, 4.5f, 0.72f, 0.62f, piedra, false);
            MaterialesBase.Caja("Repisa", e, 0f, 0.75f, 0.02f, 4.6f, 0.08f, 0.74f, piedraClara, false);
            MaterialesBase.Caja("FondoOscuro", e, 0f, 2.20f, -0.32f, 4.25f, 2.86f, 0.10f, maderaOsc, false);
            MaterialesBase.Caja("TechoVitrina", e, 0f, 3.62f, -0.02f, 4.45f, 0.10f, 0.66f, maderaOsc, false);
            MaterialesBase.Caja("MontanteI", e, -2.06f, 2.20f, 0.24f, 0.12f, 2.92f, 0.16f, hierro, false);
            MaterialesBase.Caja("MontanteD", e, 2.06f, 2.20f, 0.24f, 0.12f, 2.92f, 0.16f, hierro, false);
            MaterialesBase.Caja("TravesanoS", e, 0f, 3.66f, 0.24f, 4.6f, 0.14f, 0.26f, hierro, false);
            MaterialesBase.Caja("TravesanoMontante", e, 0f, 3.16f, 0.24f, 4.10f, 0.07f, 0.08f, hierro, false);
            SinSombra(MaterialesBase.Caja("MontanteVidrioSup", e, 0f, 3.40f, 0.24f, 3.96f, 0.42f, 0.03f, vidrio, false));
            MaterialesBase.Caja("BarraLatonEsc", e, 0f, 0.84f, 0.28f, 3.96f, 0.04f, 0.04f, laton, false);

            // Contenido real dentro de cada escaparate: alterna modas (maniquí + sombreros) y relojería + postales repetidas.
            string prefabContenido = (semilla % 2 == 0) ? "Pasaje_Escaparate_Modas" : "Pasaje_Escaparate_Relojes";
            InstanciarModelo3(prefabContenido, e, new Vector3(0f, 0.79f, -0.04f), 0f, "ContenidoEscaparate", conColision: false, proyectarSombra: false);

            // Reflejo pintado de transeúntes y sombrilla sobre el vidrio del escaparate (sin proyectar sombra).
            float espejo = (semilla % 3 == 0) ? 180f : 0f;
            Transform reflejo = InstanciarModelo3("Pasaje_Reflejo_Transeunte", e, new Vector3(0f, 0.86f, 0.28f), espejo, "ReflejoTranseuntes", conColision: false, proyectarSombra: false);
            if (semilla % 3 == 1)
                reflejo.localPosition = new Vector3(0.22f, 0.86f, 0.28f);
        }

        static void ConstruirVistaMercadoDesdeMirador(Transform padre, MaterialesBase m)
        {
            // Tejados de hierro, puestos en plano medio y grúas del puerto al fondo visibles desde el mirador (z = 121).
            Transform vista = MaterialesBase.Contenedor("Vista hacia el Mercado", padre);
            vista.localPosition = new Vector3(11.8f, -2.1f, 121f);
            MaterialesBase.Caja("TerrazaBaja", vista, 8f, -0.5f, 0f, 24f, 1f, 32f, m.Claro, false);
            FabricaDeModelos.ArcoMercado(vista, new Vector3(3.6f, 3.4f, -4.6f));
            FabricaDeModelos.ArcoMercado(vista, new Vector3(3.6f, 3.4f, 4.6f));
            FabricaDeModelos.CubiertaMercado(vista, new Vector3(1.2f, 1.3f, 0f), 0f);
            MaterialesBase.Caja("ToldoLejanoA", vista, 1.8f, 1.2f, -5.8f, 3.8f, 0.14f, 2.4f, m.Toldo, false).localRotation = Quaternion.Euler(14f, 0f, 0f);
            MaterialesBase.Caja("ToldoLejanoB", vista, 1.8f, 1.2f, 5.8f, 3.8f, 0.14f, 2.4f, m.Toldo, false).localRotation = Quaternion.Euler(14f, 0f, 0f);
            // Plano de fondo al este: almacenes bajos, mástiles portuarios y colinas lejanas para dar profundidad al mirador.
            FabricaDeModelos.Almacen(vista, new Vector3(14.0f, 0f, -8.5f), -90f);
            FabricaDeModelos.Almacen(vista, new Vector3(14.0f, 0f, 8.5f), -90f);
            MaterialesBase.Caja("MastilPuertoA", vista, 19.5f, 5.6f, -3.5f, 0.22f, 11.2f, 0.22f, materialesM3["hierro"], false);
            MaterialesBase.Caja("MastilPuertoB", vista, 21.2f, 4.8f, 4.2f, 0.20f, 9.6f, 0.20f, materialesM3["hierro"], false);
            MaterialesBase.Caja("VergaPuertoA", vista, 19.5f, 8.6f, -3.5f, 0.14f, 0.14f, 5.2f, materialesM3["hierro"], false);
        }

        static void ConstruirCartelPostalYMirada(Transform raiz, MaterialesBase m)
        {
            Material hierro = materialesM3["hierro"];
            Material madera = materialesM3["madera"];
            Material maderaOsc = materialesM3["madera_oscura"];

            // ---- 1. Cartel de la figura de círculo cerrado en pose de POSTAL (oeste del pórtico, mirando a la llegada) ----
            // Con yaw = 148°, local +Z apunta a (+0.53, 0, -0.85): de cara directa hacia la cámara de llegada (z = 0.8..10.6).
            Transform cartelRaiz = MaterialesBase.Contenedor("Cartel: Figura de círculo cerrado (postal)", raiz);
            cartelRaiz.SetPositionAndRotation(new Vector3(-4.85f, 0f, 18.2f), Quaternion.Euler(0f, 148f, 0f));

            // Soporte de hierro parisino de cartelera anclada al suelo con pedestal de piedra.
            MaterialesBase.Caja("PedestalCartel", cartelRaiz, 0f, 0.42f, 0f, 2.72f, 0.84f, 0.56f, materialesM3["piedra"]);
            MaterialesBase.Caja("PosteCartelI", cartelRaiz, -1.24f, 2.24f, 0f, 0.14f, 3.66f, 0.18f, hierro, false);
            MaterialesBase.Caja("PosteCartelD", cartelRaiz, 1.24f, 2.24f, 0f, 0.14f, 3.66f, 0.18f, hierro, false);
            MaterialesBase.Caja("CornisaCartel", cartelRaiz, 0f, 4.08f, 0f, 2.88f, 0.24f, 0.36f, hierro, false);

            // Cara delantera en local +Z: marco magenta, fondo blanco, sello, palmera, silueta posando y CÍRCULO CERRADO nítido.
            Transform placa = MaterialesBase.Contenedor("CartelImpresoPostal", cartelRaiz);
            placa.localPosition = new Vector3(0f, 2.44f, 0.08f);
            MaterialesBase.Lamina(MaterialesBase.Caja("BordePostal", placa, 0f, 0f, 0f, 2.28f, 2.86f, 0.06f, m.Impreso, false), "cartel_carte");

            // ---- 2. Cómo la nombran los habitantes en El Pasaje: «la que posa» (gesto de encuadre + dibujo en caballete) ----
            // Con yaw = -150°, local +Z apunta a (-0.50, 0, -0.87): tanto el observador como el dibujo miran a la llegada.
            Transform mirada = MaterialesBase.Contenedor("Mirada: La que posa", raiz);
            mirada.SetPositionAndRotation(new Vector3(4.75f, 0f, 18.6f), Quaternion.Euler(0f, -150f, 0f));

            HabitanteEnEscena observador = MontarPersonajes.CrearHabitante(
                mirada, "Quien encuadra a la figura", "quien-encuadra-pasaje",
                new Vector3(-0.62f, 0f, 0.45f), 8f,
                new Vector3(-0.78f, 0f, 0.30f), 28f, m);
            // Gesto propio: algo inclinado hacia delante encuadrando con su visor.
            AplicarPosturaHabitante(observador.transform, inclinacionX: 11f, ladeadoZ: -4f, escalaY: 0.96f);

            // Visor rectangular de madera que sostiene hacia la llegada (gesto silencioso de «la que posa»).
            Transform visor = MaterialesBase.Contenedor("GestoVisorEncuadre", observador.transform);
            visor.localPosition = new Vector3(0f, 1.48f, 0.50f);
            MaterialesBase.Caja("VisorSup", visor, 0f, 0.17f, 0f, 0.46f, 0.045f, 0.045f, hierro, false);
            MaterialesBase.Caja("VisorInf", visor, 0f, -0.17f, 0f, 0.46f, 0.045f, 0.045f, hierro, false);
            MaterialesBase.Caja("VisorIzq", visor, -0.21f, 0f, 0f, 0.045f, 0.36f, 0.045f, hierro, false);
            MaterialesBase.Caja("VisorDer", visor, 0.21f, 0f, 0f, 0.045f, 0.36f, 0.045f, hierro, false);

            // Caballete callejero junto al observador con su cara dibujada (+Z) mirando directamente al jugador.
            Transform caballete = MaterialesBase.Contenedor("DibujoLaQuePosa", mirada);
            caballete.localPosition = new Vector3(0.68f, 0f, 0.05f);
            caballete.localRotation = Quaternion.Euler(0f, -8f, 0f);
            MaterialesBase.Caja("PataDibI", caballete, -0.42f, 0.85f, 0f, 0.06f, 1.72f, 0.06f, maderaOsc, false).localRotation = Quaternion.Euler(0f, 0f, -8f);
            MaterialesBase.Caja("PataDibD", caballete, 0.42f, 0.85f, 0f, 0.06f, 1.72f, 0.06f, maderaOsc, false).localRotation = Quaternion.Euler(0f, 0f, 8f);
            MaterialesBase.Caja("PataDibTras", caballete, 0f, 0.80f, -0.45f, 0.06f, 1.66f, 0.06f, maderaOsc, false).localRotation = Quaternion.Euler(18f, 0f, 0f);
            MaterialesBase.Caja("TableroDibujo", caballete, 0f, 1.40f, 0.06f, 1.24f, 0.98f, 0.05f, m.Papel, false);
            MaterialesBase.Caja("MarcoDibT", caballete, 0f, 1.75f, 0.105f, 0.96f, 0.045f, 0.02f, m.Tinta, false);
            MaterialesBase.Caja("MarcoDibB", caballete, 0f, 1.05f, 0.105f, 0.96f, 0.045f, 0.02f, m.Tinta, false);
            MaterialesBase.Caja("MarcoDibI", caballete, -0.46f, 1.40f, 0.105f, 0.045f, 0.74f, 0.02f, m.Tinta, false);
            MaterialesBase.Caja("MarcoDibD", caballete, 0.46f, 1.40f, 0.105f, 0.045f, 0.74f, 0.02f, m.Tinta, false);
            MaterialesBase.Caja("TrazoPoseCuerpo", caballete, 0f, 1.30f, 0.112f, 0.24f, 0.38f, 0.02f, m.Tinta, false).localRotation = Quaternion.Euler(0f, 0f, 8f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "TrazoPoseCabeza", caballete, new Vector3(0f, 1.58f, 0.112f), new Vector3(0.19f, 0.19f, 0.03f), m.Tinta, false);
            MaterialesBase.Caja("TrazoPoseBrazo", caballete, 0.20f, 1.40f, 0.112f, 0.24f, 0.055f, 0.02f, m.Tinta, false).localRotation = Quaternion.Euler(0f, 0f, 26f);
            MaterialesBase.Caja("RepisaDibujo", caballete, 0f, 0.89f, 0.10f, 1.30f, 0.06f, 0.12f, madera, false);

            // Segunda habitante a distinta profundidad y en perfil, apoyada junto a la barandilla de la terraza.
            HabitanteEnEscena paseante = MontarPersonajes.CrearHabitante(
                mirada, "Paseante del pasaje", "quien-mira-pasaje",
                new Vector3(-2.15f, 0f, 3.85f), -68f,
                new Vector3(-2.15f, 0f, 3.85f), -52f, m);
            AplicarPosturaHabitante(paseante.transform, inclinacionX: 8f, ladeadoZ: 6f, escalaY: 0.92f);
        }

        static void ConstruirSalidaCiudadAlta(Transform raiz, MaterialesBase m)
        {
            Material hierro = materialesM3["hierro"];
            Material piedra = materialesM3["piedra"];
            Material piedraClara = materialesM3["piedra_clara"];
            Material laton = materialesM3["laton"];

            Transform salida = MaterialesBase.Contenedor("Salida: Hacia la Ciudad Alta", raiz);
            salida.localPosition = new Vector3(0f, 0f, ZSalida);

            // Primer término: pórtico de hierro con pilastras molduradas, faroles laterales y medallón clave.
            MaterialesBase.Caja("PilarSalidaOeste", salida, -3.55f, 3.2f, 0f, 0.56f, 6.4f, 0.58f, hierro);
            MaterialesBase.Caja("PilarSalidaEste", salida, 3.55f, 3.2f, 0f, 0.56f, 6.4f, 0.58f, hierro);
            MaterialesBase.Caja("PedestalSalOeste", salida, -3.55f, 0.55f, 0f, 0.78f, 1.10f, 0.78f, piedra, false);
            MaterialesBase.Caja("PedestalSalEste", salida, 3.55f, 0.55f, 0f, 0.78f, 1.10f, 0.78f, piedra, false);
            MaterialesBase.Caja("DintelSalida", salida, 0f, 6.2f, 0f, 8.2f, 0.88f, 0.64f, piedra);
            MaterialesBase.Caja("CornisaSalida", salida, 0f, 6.72f, 0f, 8.6f, 0.22f, 0.78f, hierro, false);

            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.30f, 0f, 0f);
            ConstruirHojaRejaPasaje(hojaIzq, 1f, hierro);

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.30f, 0f, 0f);
            ConstruirHojaRejaPasaje(hojaDer, -1f, hierro);

            // Colisionador de cierre mientras no se haya rehecho la postal clave.
            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.6f, 4.4f, 0.42f);

            // Cinta impresa de Le Catalogue cruzando la reja cerrada (sujeta a los dos pilares laterales).
            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.90f, -0.20f, 6.8f, 0.48f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            // Dos medallones en el dintel enmarcados en latón: umbral («umbral-escaparate») a la izquierda y clave («postal-vendedora») a la derecha.
            MaterialesBase.Caja("MarcoMedallonSal_umbral", salida, -1.05f, 6.2f, -0.34f, 1.14f, 0.78f, 0.05f, laton, false);
            GameObject medUmbralImp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_umbral-escaparate", salida, -1.05f, 6.2f, -0.38f, 0.96f, 0.62f, 0.05f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform medUmbralPint = MaterialesBase.Contenedor("MedallonPintado_umbral-escaparate", salida);
            medUmbralPint.localPosition = new Vector3(-1.05f, 6.2f, -0.38f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoEscaparate", medUmbralPint, Vector3.zero, new Vector3(0.96f, 0.66f, 0.14f), m.Papel, false);
            MaterialesBase.Caja("MedallonMarcoEsc", medUmbralPint, 0f, 0f, -0.08f, 0.56f, 0.36f, 0.04f, m.Tinta, false);
            medUmbralPint.gameObject.SetActive(false);

            MaterialesBase.Caja("MarcoMedallonSal", salida, 1.05f, 6.2f, -0.34f, 1.14f, 0.78f, 0.05f, laton, false);
            GameObject medImp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_postal-vendedora", salida, 1.05f, 6.2f, -0.38f, 0.96f, 0.62f, 0.05f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            // La vendedora fuera del marco: cabeza, cuerpo y bandeja, sin el recuadro de la postal.
            Transform medClavePint = MaterialesBase.Contenedor("MedallonPintado_postal-vendedora", salida);
            medClavePint.localPosition = new Vector3(1.05f, 6.2f, -0.38f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoVendedora", medClavePint, Vector3.zero, new Vector3(0.96f, 0.68f, 0.16f), m.Papel, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonVendedoraCabeza", medClavePint, new Vector3(-0.06f, 0.16f, -0.09f), new Vector3(0.13f, 0.13f, 0.04f), m.Tinta, false);
            MaterialesBase.Caja("MedallonVendedoraCuerpo", medClavePint, -0.06f, -0.06f, -0.09f, 0.16f, 0.26f, 0.03f, m.Tinta, false);
            MaterialesBase.Caja("MedallonVendedoraBandeja", medClavePint, 0.14f, 0.01f, -0.09f, 0.28f, 0.05f, 0.03f, m.Tinta, false);
            GameObject medPint = medClavePint.gameObject;
            medPint.SetActive(false);

            var medallones = new[]
            {
                new MedallonDeSalida { idSigno = "umbral-escaparate", impreso = medUmbralImp, pintado = medUmbralPint.gameObject },
                new MedallonDeSalida { idSigno = "postal-vendedora", impreso = medImp, pintado = medPint },
            };

            // ---- Vista final con primer término, plano medio y fondo ----
            Transform vistaFinal = MaterialesBase.Contenedor("Vista final: Ciudad Alta", salida);
            // Primer término en la terraza de salida: bancos de forja, maceteros tropicales y faroles enmarcando el eje.
            InstanciarModelo3("Pasaje_Banco_Maceta", vistaFinal, new Vector3(-4.5f, 0f, 4.6f), 82f, "BancoSalidaOeste", conColision: false);
            InstanciarModelo3("Pasaje_Banco_Maceta", vistaFinal, new Vector3(4.5f, 0f, 4.6f), -82f, "BancoSalidaEste", conColision: false);
            FabricaDeModelos.Farol(vistaFinal, new Vector3(-4.8f, 0f, 9.6f), 20f);
            FabricaDeModelos.Farol(vistaFinal, new Vector3(4.8f, 0f, 9.6f), -20f);

            // Barandillas caladas de la terraza de salida.
            foreach (float sx in new[] { -5.8f, 5.8f })
            {
                MaterialesBase.Caja("MureteSal_" + sx, vistaFinal, sx, 0.42f, 5.6f, 0.42f, 0.84f, 11.4f, piedra, false);
                MaterialesBase.Caja("PasamanoSal_" + sx, vistaFinal, sx, 1.24f, 5.6f, 0.12f, 0.08f, 11.4f, hierro, false);
                for (int dz = 1; dz <= 10; dz += 2)
                    MaterialesBase.Caja($"BarroteSal_{sx}_{dz}", vistaFinal, sx, 1.02f, dz, 0.07f, 0.42f, 0.07f, hierro, false);
            }

            // Plano medio: escalinata monumental con zancas laterales, rellanos y faroles subiendo hacia la Ciudad Alta.
            for (int i = 0; i < 7; i++)
            {
                float yEsc = 0.22f + i * 0.42f;
                float zEsc = 11.6f + i * 1.45f;
                MaterialesBase.Caja("EscalonCiudadAlta_" + i, vistaFinal, 0f, yEsc, zEsc, 13.6f, 0.46f, 1.55f, piedraClara, false);
                // Zancas escalonadas a izquierda y derecha.
                MaterialesBase.Caja("ZancaOeste_" + i, vistaFinal, -7.2f, yEsc + 0.55f, zEsc, 0.72f, 1.45f, 1.58f, piedra, false);
                MaterialesBase.Caja("ZancaEste_" + i, vistaFinal, 7.2f, yEsc + 0.55f, zEsc, 0.72f, 1.45f, 1.58f, piedra, false);
            }
            FabricaDeModelos.Farol(vistaFinal, new Vector3(-7.2f, 3.6f, 20.5f), 0f);
            FabricaDeModelos.Farol(vistaFinal, new Vector3(7.2f, 3.6f, 20.5f), 0f);

            // Fondo monumental: plataforma alta + Biblioteca de Hierro (FBX articulado) + grúa portuaria + colinas del cuerpo tendido.
            MaterialesBase.Caja("BaseCiudadAlta", vistaFinal, 0f, 1.6f, 29.5f, 44f, 3.2f, 18f, piedra, false);
            InstanciarModelo3("Pasaje_Biblioteca_Remate", vistaFinal, new Vector3(0f, 3.2f, 31.5f), 0f, "BibliotecaDeHierroCiudadAlta", conColision: false);

            // Silueta de la grúa de la Ciudad Alta al flanco oeste y arcos de galería alta al este.
            MaterialesBase.Caja("MastilGrua", vistaFinal, -15.5f, 10.5f, 25f, 0.58f, 17f, 0.58f, hierro, false);
            MaterialesBase.Caja("PlumaGrua", vistaFinal, -10.8f, 18.0f, 25f, 11.8f, 0.48f, 0.48f, hierro, false).localRotation = Quaternion.Euler(0f, 0f, 12f);
            MaterialesBase.Caja("CableGrua", vistaFinal, -5.6f, 15.2f, 25f, 0.08f, 7.2f, 0.08f, hierro, false);
            FabricaDeModelos.Almacen(vistaFinal, new Vector3(17.5f, 3.2f, 28.0f), -25f);
            FabricaDeModelos.ColinasDeFondo(vistaFinal, new Vector3(0f, -1.5f, 150f));

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar(IdMundo, hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones, ZPasoCompletado);
            compSalida.ConfigurarDestino(NombreSiguiente, enDireccionLocal: false);
        }

        static void ConstruirHojaRejaPasaje(Transform pivote, float direccion, Material hierro)
        {
            const float ancho = 3.22f;
            MaterialesBase.Caja("BarraSup", pivote, direccion * ancho * 0.5f, 4.10f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraMed", pivote, direccion * ancho * 0.5f, 2.15f, 0f, ancho, 0.10f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraInf", pivote, direccion * ancho * 0.5f, 0.28f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            for (int i = 0; i <= 6; i++)
                MaterialesBase.Caja("Barrote_" + i, pivote, direccion * (0.18f + i * 0.48f), 2.20f, 0f, 0.07f, 4.10f, 0.07f, hierro, false);
        }

        static void ConstruirEncuadresPasaje(Transform raiz)
        {
            Transform enc = MaterialesBase.Contenedor("Encuadres", raiz);

            // 0. Vista amplia al llegar: primer término de bancos/macetas, pórtico con cartel y fuga de la galería.
            MaterialesBase.CrearEncuadre("Encuadre: Vista de llegada a El Pasaje", enc,
                new Vector3(0f, 3.5f, 6.5f), new Vector3(18f, 9f, 15f),
                new Vector3(0f, 0f, 6f), new Vector3(1.5f, 3.3f, 0.9f), new Vector3(-0.2f, 2.6f, 36.0f),
                48f, new Vector2(16f, 9f), 0);

            // 1. Pórtico de entrada: cartel de postal con círculo cerrado de frente y gesto «la que posa» + caballete.
            MaterialesBase.CrearEncuadre("Encuadre: Pórtico del cartel y la mirada", enc,
                new Vector3(0f, 3.5f, 18.0f), new Vector3(16f, 9f, 11f),
                new Vector3(0f, 0f, 16.5f), new Vector3(0.1f, 2.25f, 10.6f), new Vector3(-0.1f, 2.05f, 20.5f),
                50f, new Vector2(14f, 8f), 1);

            // 2. Entrada a la galería estrecha y primer tramo (Umbral del escaparate en z = 39).
            MaterialesBase.CrearEncuadre("Encuadre: Tramo del escaparate", enc,
                new Vector3(0f, 3.5f, 35.5f), new Vector3(12f, 9f, 27f),
                new Vector3(0f, 0f, 36f), new Vector3(2.2f, 2.9f, 23.5f), new Vector3(-1.2f, 2.2f, 43.0f),
                46f, new Vector2(14f, 8f), 2);

            // 3. Tramo medio de reflejos y café (Desarrollo «Exotique» en z = 63).
            MaterialesBase.CrearEncuadre("Encuadre: Tramo del café", enc,
                new Vector3(0f, 3.5f, 62.0f), new Vector3(12f, 9f, 32f),
                new Vector3(0f, 0f, 60f), new Vector3(-2.1f, 2.9f, 49.0f), new Vector3(1.0f, 2.2f, 68.0f),
                46f, new Vector2(14f, 8f), 3);

            // 4. Llegada y vista de la Rotonda del Estudio (Clave: postal de la vendedora en z = 95).
            MaterialesBase.CrearEncuadre("Encuadre: Rotonda del estudio", enc,
                new Vector3(0f, 4.0f, 91.5f), new Vector3(20f, 10f, 33f),
                new Vector3(0f, 0f, 93f), new Vector3(3.4f, 3.4f, 80.5f), new Vector3(-1.8f, 2.4f, 97.5f),
                48f, new Vector2(16f, 9f), 4);

            // 5. Tramo norte y mirador del toldo del mercado (Relectura en z = 121).
            MaterialesBase.CrearEncuadre("Encuadre: Tramo del mirador", enc,
                new Vector3(0f, 3.5f, 117.0f), new Vector3(14f, 9f, 24f),
                new Vector3(0f, 0f, 118f), new Vector3(-2.0f, 2.9f, 107.0f), new Vector3(1.4f, 2.2f, 124.5f),
                46f, new Vector2(14f, 8f), 5);

            // 6. Vista final amplia: reja abierta, bancos y macetas en primer término, escalinata y Biblioteca de Hierro al fondo.
            MaterialesBase.CrearEncuadre("Encuadre: Vista final hacia Ciudad Alta", enc,
                new Vector3(0f, 3.5f, 137.0f), new Vector3(18f, 9f, 20f),
                new Vector3(0f, 0f, 134f), new Vector3(2.2f, 3.1f, 124.8f), new Vector3(0f, 3.6f, 155.0f),
                48f, new Vector2(16f, 9f), 6);
        }

        /// <summary>
        /// Da gesto corporal distinto (inclinación del torso, ladeo y escala sutil) al habitante
        /// creado por <c>MontarPersonajes.CrearHabitante</c> sin interferir con <c>HabitanteEnEscena</c>.
        /// </summary>
        static void AplicarPosturaHabitante(Transform habitanteRaiz, float inclinacionX, float ladeadoZ, float escalaY = 1f)
        {
            if (!habitanteRaiz) return;
            habitanteRaiz.localScale = new Vector3(1f, escalaY, 1f);
            // Inclina cuerpo y cabeza respecto a la cadera sin alterar el transform raíz que anima HabitanteEnEscena.
            Transform cuerpo = habitanteRaiz.Find("Cuerpo");
            Transform cabeza = habitanteRaiz.Find("Cabeza");
            Quaternion gesto = Quaternion.Euler(inclinacionX, 0f, ladeadoZ);
            if (cuerpo) cuerpo.localRotation = gesto;
            if (cabeza)
            {
                Vector3 pivote = new(0f, 0.92f, 0f);
                Vector3 rel = cabeza.localPosition - pivote;
                cabeza.localPosition = pivote + gesto * rel;
                cabeza.localRotation = Quaternion.Euler(inclinacionX * 0.6f, 0f, ladeadoZ * 0.5f);
            }
        }

        static Transform SinSombra(Transform t)
        {
            if (!t) return t;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }
    }
}
