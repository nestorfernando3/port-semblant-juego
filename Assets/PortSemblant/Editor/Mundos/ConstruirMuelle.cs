using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye la escena del muelle y el prólogo mínimo (la pared iluminada con el cartel de círculo cerrado),
    /// conectando los prefabs portuarios y las colinas del cuerpo tendido en el horizonte.
    /// </summary>
    public static class ConstruirMuelle
    {
        public static void Ejecutar(MaterialesBase m)
        {
            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Muelle").transform;

            MaterialesBase.Caja("Mar", raiz, 0f, -2.6f, -60f, 420f, 1f, 420f, m.Mar);
            MaterialesBase.Caja("Explanada", raiz, 0f, -1.5f, -8f, 64f, 3f, 36f, m.Claro);

            // Embarcadero en 9 módulos de 4 m (z = -61..-25), cara superior exacta en y = 0.
            // Cada módulo conserva «Embarcadero» en su nombre para que PasosFigura detecte madera.
            Transform embarcadero = MaterialesBase.Contenedor("Embarcadero", raiz);
            for (int i = 0; i < 9; i++)
            {
                float z = -59f + i * 4f;
                FabricaDeModelos.TablonesEmbarcadero(embarcadero, new Vector3(0f, -0.6f, z), $"Embarcadero_Tablones_{i}");
                FabricaDeModelos.Pilote(embarcadero, new Vector3(-2.42f, -2.62f, z), i * 47f);
                FabricaDeModelos.Pilote(embarcadero, new Vector3(2.42f, -2.62f, z), -i * 53f + 30f);
            }

            // Barandas invisibles: la figura no debe caer al mar.
            MaterialesBase.Limite("Límite izquierdo", raiz, -2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite derecho", raiz, 2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite del mar", raiz, 0f, -61f, 5.4f, 0.2f);
            MaterialesBase.Limite("Límite explanada izq.", raiz, -17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite explanada der.", raiz, 17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite oeste", raiz, -32f, -8f, 0.2f, 36f);
            MaterialesBase.Limite("Límite este", raiz, 32f, -8f, 0.2f, 36f);

            Transform bolardos = MaterialesBase.Contenedor("Bolardos", raiz);
            for (int i = 0; i < 6; i++)
                FabricaDeModelos.Bolardo(bolardos, new Vector3(-15f + i * 6f, 0f, -24.6f), i * 27f - 15f);
            FabricaDeModelos.Bolardo(bolardos, new Vector3(-2.15f, 0f, -59.8f), 18f);
            FabricaDeModelos.Bolardo(bolardos, new Vector3(2.15f, 0f, -59.8f), -22f);

            // Faroles apagados en el cantil y junto a los almacenes, despejando el corredor y las vistas de cámara.
            Transform faroles = MaterialesBase.Contenedor("Faroles", raiz);
            FabricaDeModelos.Farol(faroles, new Vector3(-11.8f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(11.8f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(-15.5f, 0f, -10.0f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(15.5f, 0f, -10.0f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-11.2f, 0f, 3.8f), 75f);
            FabricaDeModelos.Farol(faroles, new Vector3(11.2f, 0f, 3.8f), -75f);

            // Prólogo mínimo: única pared iluminada junto al embarcadero con el cartel de la figura de círculo cerrado.
            // Orientada hacia quien llega (-28°) para recibir el único destello de luz antes del amanecer.
            FabricaDeModelos.CartelPrologo(raiz, new Vector3(-4.4f, 0f, -47.0f), -28f, m);

            // Barcos portuarios y zepelines tomados de «City Lights».
            Transform flota = MaterialesBase.Contenedor("Barcos", raiz);
            FabricaDeModelos.Barco(flota, new Vector3(-26f, -2.85f, -52f), 12f);
            FabricaDeModelos.Barco(flota, new Vector3(36f, -2.85f, -68f), -162f);
            FabricaDeModelos.Barco(flota, new Vector3(-46f, -2.85f, -84f), 26f, proyectarSombra: false);

            Transform zepelines = MaterialesBase.Contenedor("Zepelines", raiz);
            ConstruirMundo4.CrearZepelinImpreso(
                zepelines, new Vector3(-38f, 44f, 70f), -14f, "ZepelinMuelle_0", m, inclinacionZ: -8f);
            ConstruirMundo4.CrearZepelinImpreso(
                zepelines, new Vector3(36f, 53f, 100f), 18f, "ZepelinMuelle_1", m, inclinacionZ: -8f);

            // Almacenes: segundo mundo, aquí fachada portuaria mirando hacia la explanada.
            Transform almacenes = MaterialesBase.Contenedor("Almacenes", raiz);
            for (int i = 0; i < 3; i++)
            {
                float z = -18f + i * 10.5f;
                FabricaDeModelos.Almacen(almacenes, new Vector3(-25f, 0f, z), 90f);
                FabricaDeModelos.Almacen(almacenes, new Vector3(25f, 0f, z), -90f);
            }

            // Grupos de carga portuaria (cajas, redes, cestas y sogas) pegados a cantiles y almacenes.
            VestirExplanada(raiz, m);

            // La ciudad descansa sobre un cuerpo tendido: las colinas sustituyen los bloques provisionales de casas.
            MaterialesBase.Caja("Terreno", raiz, 0f, -1.6f, 152f, 420f, 3f, 212f, m.Claro);
            FabricaDeModelos.ColinasDeFondo(raiz, new Vector3(0f, 0f, 264f));

            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);
            MaterialesBase.CrearEncuadre("Encuadre: Embarcadero", encuadres,
                new Vector3(0f, 3f, -52.5f), new Vector3(10f, 8f, 21f),
                new Vector3(0f, 0f, -56f), new Vector3(-0.9f, 3.1f, -66.5f), new Vector3(-0.2f, 2.0f, -26.0f),
                44f, new Vector2(16f, 9f), 0);
            MaterialesBase.CrearEncuadre("Encuadre: Entrada de la explanada", encuadres,
                new Vector3(0f, 3f, -30.5f), new Vector3(68f, 8f, 25f),
                new Vector3(0f, 0f, -31f), new Vector3(6.0f, 3.8f, -51.5f), new Vector3(-0.5f, 1.9f, -24.0f),
                46f, new Vector2(18f, 10f), 1);
            MaterialesBase.CrearEncuadre("Encuadre: Explanada", encuadres,
                new Vector3(0f, 3f, -7.0f), new Vector3(68f, 8f, 24f),
                new Vector3(0f, 0f, -7f), new Vector3(-5.0f, 4.1f, -29.5f), new Vector3(0.4f, 1.7f, 3.0f),
                46f, new Vector2(18f, 10f), 2);

            MaterialesBase.GuardarEscena(escena, "Muelle");
        }

        static void VestirExplanada(Transform raiz, MaterialesBase m)
        {
            Transform carga = MaterialesBase.Contenedor("Carga portuaria", raiz);

            // Cantil oeste: cajas, red tendida y rollo de soga (separados de almacenes en |x| >= 18,5 y entre sí).
            FabricaDeModelos.Cajas(carga, new Vector3(-13.8f, 0f, -21.0f), 22f);
            FabricaDeModelos.Red(carga, new Vector3(-11.4f, 0f, -21.8f), 14f);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-12.5f, 0f, -22.8f), 10f, m);

            // Frente de los almacenes oeste (despejados de la visera en x = -18,5).
            FabricaDeModelos.Cajas(carga, new Vector3(-17.1f, 0f, -14.0f), -18f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(-15.5f, 0f, -13.2f), 24f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-15.5f, 0f, -14.9f), -30f, m);

            FabricaDeModelos.Cajas(carga, new Vector3(-17.0f, 0f, -3.5f), 12f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(-15.3f, 0f, -2.5f), -15f, m);

            // Cantil este: cajas, red de pesca y soga.
            FabricaDeModelos.Cajas(carga, new Vector3(13.6f, 0f, -21.0f), -26f);
            FabricaDeModelos.Red(carga, new Vector3(11.3f, 0f, -21.7f), -18f);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(12.2f, 0f, -22.8f), 32f, m);

            // Frente de los almacenes este (despejados de la visera en x = +18,5).
            FabricaDeModelos.Cajas(carga, new Vector3(17.1f, 0f, -13.0f), 16f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(15.4f, 0f, -12.1f), -20f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(15.6f, 0f, -13.9f), 15f, m);

            FabricaDeModelos.Cajas(carga, new Vector3(17.0f, 0f, -1.8f), -14f);
            FabricaDeModelos.Red(carga, new Vector3(15.2f, 0f, -0.8f), -108f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(15.4f, 0f, -2.9f), 40f, m);

            // Flanco este ante la entrada del mercado (equilibra el umbral de las dos cestas al oeste).
            FabricaDeModelos.Cajas(carga, new Vector3(10.8f, 0f, 5.8f), -32f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(9.1f, 0f, 4.9f), 12f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(9.4f, 0f, 6.9f), -18f, m);
        }
    }
}
