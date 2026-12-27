using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Los cuatro signos interactivos de El Pasaje (Desmontar · Mediodía · Acrílico):
    /// umbral (escaparate con reflejo), desarrollo (taza «Exotique» con rastro al saco del mundo 2),
    /// clave (postal grande y reconocible de la vendedora que se desmonta en panorama pintado con dos usos y paletas)
    /// y relectura opcional (un toldo del mercado desde el mirador).
    ///
    /// Cada cartel cuelga o apoya en un soporte visible; al desmontar, el impreso grande cede al acrílico
    /// dejando un recorte pequeño y ladeado en una esquina para que mande el dibujo pintado a brocha;
    /// los habitantes tienen gestos y profundidades propios y la figura encuadra al margen sin tapar nada.
    /// </summary>
    public sealed partial class ConstruirMundo3
    {
        const string CarpetaMallas3 = CarpetaModelos3 + "Mallas/";

        // ---- 1. UMBRAL: Escaparate con reflejo (Desmontar · oeste, z = 39.0) ----
        static void ConstruirUmbralEscaparate(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform u = MaterialesBase.Contenedor("Umbral: El escaparate con reflejo", raiz);
            u.SetPositionAndRotation(new Vector3(-4.55f, 0f, 39.0f), Quaternion.Euler(0f, 90f, 0f));

            Material hierro = materialesM3["hierro"];
            Material laton = materialesM3["laton"];

            // Escaparate con vitrina abierta y hoja de espejo inclinada, retranqueado a z = -0.45.
            InstanciarModelo3("Pasaje_Escaparate_Reflejo", u, new Vector3(-0.20f, 0f, -0.45f), 0f, "EscaparateReflejo", conColision: false);

            // Soporte visible de hierro forjado que cuelga el cartel desde la cornisa del escaparate (nada flota).
            Transform soporteCartel = MaterialesBase.Contenedor("SoporteColganteEscaparate", u);
            foreach (float sx in new[] { -0.82f, 0.32f })
            {
                MaterialesBase.Caja("BrazoSopEsc_" + sx, soporteCartel, sx, 3.38f, 0.24f, 0.06f, 0.06f, 0.72f, hierro, false);
                MaterialesBase.Caja("TiranteSopEsc_" + sx, soporteCartel, sx, 2.98f, 0.56f, 0.045f, 0.84f, 0.045f, hierro, false);
                MaterialesBase.Caja("AnillaSopEsc_" + sx, soporteCartel, sx, 2.86f, 0.58f, 0.10f, 0.10f, 0.08f, laton, false);
            }

            // Cartel de vitrina ampliable, inclinado (-12° en X) para recibir a plena luz el sol cenital de mediodía.
            Transform letrero = MaterialesBase.Contenedor("LetreroEscaparate", u);
            Transform planoCartel = MaterialesBase.Contenedor("PlanoEscaparate", letrero);
            planoCartel.localPosition = new Vector3(-0.25f, 2.38f, 0.58f);
            planoCartel.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            Transform marcoAmpliable = MaterialesBase.Caja("MarcoAmpliableEscaparate", planoCartel, 0f, 0f, -0.046f, 1.54f, 1.04f, 0.024f, matMarcoAcrilico, false);

            // Imagen impresa original: OriginalGrande (capa 4) cede ante el acrílico al desmontar;
            // OriginalRecorte (capa 3, oculto detrás antes de desmontar) queda pequeño y ladeado sobre el acrílico.
            Transform imagenOriginal = MaterialesBase.Contenedor("ImagenOriginalEscaparate", planoCartel);
            imagenOriginal.localPosition = new Vector3(0f, 0f, 0.040f);

            Transform origGrande = MaterialesBase.Contenedor("OriginalGrandeEscaparate", imagenOriginal);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaEscaparateImp", origGrande, 0f, 0f, 0.040f, 1.44f, 0.94f, 0.022f, m.Impreso, false), "eventail");

            Transform origRecorte = CrearRecorteSubordinado(
                imagenOriginal, "OriginalRecorteEscaparate",
                new Vector3(-0.32f, -0.15f, 0.002f), new Vector3(0f, 0f, -13f), 0.34f, m, "eventail");

            // Dos trozos pintados a brocha (capa 1, detrás del mural rehecho) que brotan al unir cada parte del reflejo.
            Transform trozoTrastienda = MaterialesBase.Contenedor("TrozoPintadoTrastienda", planoCartel);
            MaterialesBase.Caja("AlaTrastienda", trozoTrastienda, -1.24f, 0f, -0.022f, 0.92f, 1.12f, 0.020f, matTrozoLienzo, false);
            AnadirTrazoPincel(trozoTrastienda, "CruzTrastA", new[] { new Vector2(-1.58f, -0.40f), new Vector2(-1.24f, 0.02f), new Vector2(-0.88f, 0.42f) }, 0.055f, -0.010f, m.Tinta);
            AnadirTrazoPincel(trozoTrastienda, "CruzTrastB", new[] { new Vector2(-0.88f, -0.40f), new Vector2(-1.24f, 0.00f), new Vector2(-1.58f, 0.42f) }, 0.055f, -0.009f, m.Tinta);
            trozoTrastienda.gameObject.SetActive(false);

            Transform trozoBastidor = MaterialesBase.Contenedor("TrozoPintadoBastidor", planoCartel);
            MaterialesBase.Caja("AlaBastidor", trozoBastidor, 1.24f, 0f, -0.022f, 0.92f, 1.12f, 0.020f, matTrozoPrimario, false);
            AnadirTrazoPincel(trozoBastidor, "ReflejoAlaA", new[] { new Vector2(0.92f, -0.34f), new Vector2(1.24f, 0.08f), new Vector2(1.56f, 0.42f) }, 0.065f, -0.010f, matTrozoLienzo);
            AnadirTrazoPincel(trozoBastidor, "ReflejoAlaB", new[] { new Vector2(1.10f, -0.36f), new Vector2(1.48f, 0.14f) }, 0.045f, -0.009f, matTrozoAcento);
            trozoBastidor.gameObject.SetActive(false);

            // Parte 1: reflejo de la trastienda (sobre la hoja-espejo inclinada del escaparate, derecha local).
            Transform parteTrastienda = MaterialesBase.Contenedor("Parte: Reflejo de trastienda", u);
            parteTrastienda.localPosition = new Vector3(1.16f, 1.55f, 0.45f);
            parteTrastienda.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.05f, 1.65f, 0.45f));

            // Parte 2: bastidor real sin maquillar que asoma por el costado izquierdo del escaparate.
            Transform parteBastidor = InstanciarModelo3("Pasaje_Trastienda_Bastidor", u, new Vector3(-1.82f, 0f, 0.45f), 26f, "Parte: Bastidor oculto", conColision: false);

            // Persona: quien limpia el cristal (de perfil tres cuartos hacia el espejo, inclinada limpiando).
            HabitanteEnEscena persona = MontarPersonajes.CrearHabitante(
                u, "Quien limpia el cristal", "quien-limpia-cristal",
                new Vector3(1.88f, 0f, 0.72f), -48f,
                new Vector3(1.58f, 0f, 1.02f), -72f, m);
            AplicarPosturaHabitante(persona.transform, inclinacionX: 9f, ladeadoZ: -5f, escalaY: 0.96f);

            // Visual rehecho en acrílico vivo (capa 2, delante de los trozos y detrás del recorte subordinado).
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: escaparate", planoCartel);
            MaterialesBase.Caja("LienzoRehEscaparate", rehecho, 0f, 0f, 0.006f, 3.46f, 1.44f, 0.020f, matAcrilico3, false);
            // Bandas amplias de brocha plana en azul vidrio, ocre vivo y verde botella.
            AnadirTrazoPincel(rehecho, "BandaEscAzul", new[] { new Vector2(-1.66f, 0.44f), new Vector2(0f, 0.50f), new Vector2(1.66f, 0.38f) }, 0.24f, 0.019f, matAcrilico0);
            AnadirTrazoPincel(rehecho, "BandaEscVerde", new[] { new Vector2(-1.64f, -0.46f), new Vector2(0.10f, -0.40f), new Vector2(1.66f, -0.48f) }, 0.22f, 0.019f, matAcrilico2);
            AnadirTrazoPincel(rehecho, "ManchaEscOcre", new[] { new Vector2(0.05f, -0.18f), new Vector2(0.78f, 0.14f), new Vector2(1.48f, 0.28f) }, 0.30f, 0.020f, matAcrilico1);
            // Dibujo a pincel del bastidor cruzado (izquierda), arco de espejo con destello (derecha) y gesto de paño.
            AnadirTrazoPincel(rehecho, "DibBastidorI", new[] { new Vector2(-1.50f, -0.52f), new Vector2(-1.48f, 0.50f) }, 0.048f, 0.024f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibBastidorD", new[] { new Vector2(-0.82f, -0.52f), new Vector2(-0.84f, 0.50f) }, 0.048f, 0.024f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibBastCruzA", new[] { new Vector2(-1.48f, -0.46f), new Vector2(-0.84f, 0.44f) }, 0.040f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibBastCruzB", new[] { new Vector2(-0.84f, -0.46f), new Vector2(-1.48f, 0.44f) }, 0.040f, 0.026f, matAcrilicoTinta);
            // Arco curvo de espejo limpio y doble pasada de paño en el lado derecho.
            AnadirTrazoPincel(rehecho, "DibArcoEspejo", new[]
            {
                new Vector2(0.32f, -0.48f), new Vector2(0.34f, 0.22f), new Vector2(0.62f, 0.50f),
                new Vector2(1.02f, 0.50f), new Vector2(1.28f, 0.22f), new Vector2(1.30f, -0.48f),
            }, 0.052f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibBrilloPanoA", new[] { new Vector2(0.50f, -0.14f), new Vector2(0.82f, 0.14f), new Vector2(1.12f, 0.30f) }, 0.062f, 0.028f, matAcrilico3);
            AnadirTrazoPincel(rehecho, "DibBrilloPanoB", new[] { new Vector2(0.58f, -0.34f), new Vector2(0.90f, -0.12f), new Vector2(1.16f, 0.04f) }, 0.046f, 0.028f, matAcrilico3);

            // Solo OriginalGrande cede al color; OriginalRecorte permanece siempre activo dentro de imagenOriginal.
            ZonaDeColor zona = MaterialesBase.Zona(u, "umbral-escaparate", new Vector3(0.2f, 1.4f, 0.6f), 4.6f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(origGrande), PaletaEscaparate);
            zona.Tecnica = TecnicaDeColor.Acrilico;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes3(u, new Vector3(-0.25f, 3.48f, 0.78f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto3(letrero.gameObject, "umbral-escaparate", TipoElementoSigno.Signo, new Vector3(-0.25f, 2.38f, 0.76f));
            PuntoDeElemento pTrastienda = AnadirPunto3(parteTrastienda.gameObject, "parte-reflejo-trastienda", TipoElementoSigno.Parte, new Vector3(0f, 0.15f, 0.22f));
            PuntoDeElemento pBastidor = AnadirPunto3(parteBastidor.gameObject, "parte-reflejo-bastidor", TipoElementoSigno.Parte, new Vector3(0f, 1.25f, 0.25f));
            PuntoDeElemento pPersona = AnadirPunto3(persona.gameObject, "quien-limpia-cristal", TipoElementoSigno.Persona, new Vector3(0f, 1.42f, 0f));

            // Centro de activación al margen lateral (x = -3.35): holgura superior a 2.9 m, vista estable y cero solape con la figura.
            var enc = u.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, parteTrastienda, parteBastidor, persona.transform, sopFormas },
                new Vector3(-3.35f, 0f, 3.65f), 5.6f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = u.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pTrastienda, pBastidor, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-limpia-cristal",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = persona,
                    },
                },
                sopFormas, sopAbs, letrero: imagenOriginal);

            enEscena.PrepararDesmontar(marcoAmpliable, imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-reflejo-trastienda", trozoPintado = trozoTrastienda.gameObject, ensancharMarco = new Vector3(0.84f, 0.18f, 0f) },
                new ParteEnEscena { idParte = "parte-reflejo-bastidor", trozoPintado = trozoBastidor.gameObject, ensancharMarco = new Vector3(0.84f, 0.18f, 0f) },
            });
            _ = origRecorte;
        }

        // ---- 2. DESARROLLO: La taza «Exotique» (Desmontar + Rastrear + saco del mundo 2 · este, z = 63.0) ----
        static void ConstruirDesarrolloTaza(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform d = MaterialesBase.Contenedor("Desarrollo: La taza Exotique", raiz);
            d.SetPositionAndRotation(new Vector3(4.55f, 0f, 63.0f), Quaternion.Euler(0f, -90f, 0f));

            Material hierro = materialesM3["hierro"];
            Material laton = materialesM3["laton"];
            Material cuerda = materialesM3["cuerda"];

            InstanciarModelo3("Pasaje_Mostrador_Cafe", d, new Vector3(-0.35f, 0f, -0.30f), 0f, "MostradorCafe", conColision: false);
            InstanciarModelo3("Pasaje_Taza_Cafe", d, new Vector3(0.18f, 0.98f, -0.18f), 14f, "TazaEscultura", conColision: false, proyectarSombra: false);

            // Soporte visible de hierro forjado anclado al muro del café sosteniendo el letrero (nada flota).
            Transform soporteTaza = MaterialesBase.Contenedor("SoporteColganteExotique", d);
            foreach (float sx in new[] { -0.50f, 0.70f })
            {
                MaterialesBase.Caja("BrazoSopTaza_" + sx, soporteTaza, sx, 3.42f, -0.10f, 0.06f, 0.06f, 1.38f, hierro, false);
                MaterialesBase.Caja("TiranteSopTaza_" + sx, soporteTaza, sx, 3.00f, 0.56f, 0.045f, 0.88f, 0.045f, hierro, false);
                MaterialesBase.Caja("AnillaSopTaza_" + sx, soporteTaza, sx, 2.88f, 0.57f, 0.10f, 0.10f, 0.08f, laton, false);
            }

            // Cartel impreso «Exotique» encima de la barra, inclinado -12° para recibir a plena luz el sol de mediodía.
            Transform letrero = MaterialesBase.Contenedor("LetreroExotique", d);
            Transform planoCartel = MaterialesBase.Contenedor("PlanoExotique", letrero);
            planoCartel.localPosition = new Vector3(0.10f, 2.40f, 0.56f);
            planoCartel.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            Transform marcoAmpliable = MaterialesBase.Caja("MarcoAmpliableTaza", planoCartel, 0f, 0f, -0.046f, 1.56f, 1.00f, 0.024f, matMarcoAcrilico, false);

            Transform imagenOriginal = MaterialesBase.Contenedor("ImagenOriginalExotique", planoCartel);
            imagenOriginal.localPosition = new Vector3(0f, 0f, 0.040f);

            Transform origGrande = MaterialesBase.Contenedor("OriginalGrandeExotique", imagenOriginal);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaExotiqueImp", origGrande, 0f, 0f, 0.040f, 1.46f, 0.90f, 0.022f, m.Impreso, false), "exotique");

            Transform origRecorte = CrearRecorteSubordinado(
                imagenOriginal, "OriginalRecorteExotique",
                new Vector3(0.22f, 0.12f, 0.002f), new Vector3(0f, 0f, 12f), 0.33f, m, "exotique");

            // Dos trozos pintados (capa 1, detrás del mural rehecho) que amplían el letrero al unir lavado y rotulista.
            Transform trozoLavado = MaterialesBase.Contenedor("TrozoPintadoLavado", planoCartel);
            MaterialesBase.Caja("AlaLavado", trozoLavado, -1.24f, 0f, -0.022f, 0.90f, 1.08f, 0.020f, matTrozoLienzo, false);
            AnadirTrazoPincel(trozoLavado, "OlaLavadoA", new[] { new Vector2(-1.60f, -0.18f), new Vector2(-1.40f, -0.04f), new Vector2(-1.20f, -0.18f), new Vector2(-0.98f, -0.04f) }, 0.065f, -0.010f, matTrozoAcento);
            AnadirTrazoPincel(trozoLavado, "OlaLavadoB", new[] { new Vector2(-1.58f, -0.36f), new Vector2(-1.32f, -0.24f), new Vector2(-0.98f, -0.36f) }, 0.052f, -0.009f, m.Tinta);
            trozoLavado.gameObject.SetActive(false);

            Transform trozoRotulista = MaterialesBase.Contenedor("TrozoPintadoRotulista", planoCartel);
            MaterialesBase.Caja("AlaRotulista", trozoRotulista, 1.24f, 0f, -0.022f, 0.90f, 1.08f, 0.020f, matTrozoPrimario, false);
            AnadirTrazoPincel(trozoRotulista, "BrochaRot", new[] { new Vector2(0.92f, -0.32f), new Vector2(1.26f, 0.04f), new Vector2(1.56f, 0.38f) }, 0.060f, -0.010f, m.Tinta);
            trozoRotulista.gameObject.SetActive(false);

            // Rastro del café (Rastrear): granos derramados, luego molino y saco de café del Mundo 2.
            Transform hGrano = MaterialesBase.Contenedor("Huella: Granos derramados", d);
            hGrano.localPosition = new Vector3(0.56f, 0.99f, 0.16f);
            for (int k = 0; k < 4; k++)
                MaterialesBase.Pieza(PrimitiveType.Sphere, "Grano_" + k, hGrano,
                    new Vector3(-0.14f + k * 0.10f, 0.04f, (k % 2 == 0 ? -0.06f : 0.07f)),
                    new Vector3(0.11f, 0.07f, 0.09f), materialesM3["madera_oscura"], false);

            Transform hMolino = InstanciarModelo3("Pasaje_Molino_Cafe", d, new Vector3(1.38f, 0.98f, 0.04f), -22f, "Huella: Molino de café", conColision: false, proyectarSombra: false);
            hMolino.gameObject.SetActive(false);

            // Saco de café traído del Mundo 2 con marbete atado al cordel del cuello (sin hueco flotante).
            Transform sacoRaiz = MaterialesBase.Contenedor("Cosa: Saco del Mundo 2", d);
            sacoRaiz.localPosition = new Vector3(2.22f, 0f, 0.28f);
            InstanciarModelo3("Pasaje_Saco_Cafe", sacoRaiz, Vector3.zero, -28f, "SacoCafeModelo", conColision: false);

            // Cuerda de amarre uniendo el marbete directamente al cuello del saco (y = 0.94).
            MaterialesBase.Caja("CordelMarbeteSaco", sacoRaiz, 0f, 0.95f, 0.18f, 0.03f, 0.16f, 0.12f, cuerda, false);

            Transform visualSacoRehecho = MaterialesBase.Contenedor("SacoRehechoM2", sacoRaiz);
            MaterialesBase.Caja("EtiquetaPintadaSaco", visualSacoRehecho, 0f, 0.88f, 0.26f, 0.56f, 0.24f, 0.03f, matAcrilico2, false);
            visualSacoRehecho.gameObject.SetActive(false);

            Transform visualSacoRehechoUsoB = MaterialesBase.Contenedor("SacoRehechoM2Carga", sacoRaiz);
            MaterialesBase.Caja("MarbetePuertoSaco", visualSacoRehechoUsoB, 0f, 0.88f, 0.26f, 0.62f, 0.26f, 0.03f, matAcrilico0, false)
                .localRotation = Quaternion.Euler(0f, 0f, -6f);
            MaterialesBase.Caja("BandaPuertoSaco", visualSacoRehechoUsoB, 0f, 0.88f, 0.28f, 0.44f, 0.08f, 0.02f, matAcrilico1, false)
                .localRotation = Quaternion.Euler(0f, 0f, -6f);
            visualSacoRehechoUsoB.gameObject.SetActive(false);

            Transform visualSacoGrisalla = MaterialesBase.Contenedor("SacoGrisallaM2", sacoRaiz);
            MaterialesBase.Caja("PrecintoGrisSaco", visualSacoGrisalla, 0f, 0.88f, 0.26f, 0.50f, 0.20f, 0.03f, m.Medio, false);

            ZonaDeColor zonaOrigenM2 = MaterialesBase.Zona(sacoRaiz, "origen-saco-mundo-2", new Vector3(0f, 0.6f, 0f), 0.90f,
                visualSacoRehecho.gameObject, Array.Empty<Renderer>(), PaletaOrigenSacoM2);
            zonaOrigenM2.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            // Parte 1 (Desmontar): pila de lavado y platos de quien la lava (izquierda del mostrador).
            Transform parteLavado = MaterialesBase.Contenedor("Parte: Pila de lavado", d);
            parteLavado.localPosition = new Vector3(-1.32f, 1.24f, 0.06f);
            parteLavado.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(0.95f, 0.65f, 0.65f));

            // Parte 2 (Desmontar): atril alto y plantilla de quien puso el nombre «Exotique».
            Transform parteRotulista = MaterialesBase.Contenedor("Parte: Quien puso el nombre", d);
            parteRotulista.localPosition = new Vector3(1.66f, 0f, -0.18f);
            MaterialesBase.Caja("AtrilRotulista", parteRotulista, 0f, 1.05f, 0f, 0.72f, 2.10f, 0.44f, materialesM3["madera"], false);
            MaterialesBase.Caja("PlantillaNombre", parteRotulista, 0f, 2.28f, 0.18f, 0.86f, 0.52f, 0.05f, materialesM3["papel_m3"], false)
                .localRotation = Quaternion.Euler(-12f, 0f, 0f);
            MaterialesBase.Caja("BandaPlantilla", parteRotulista, 0f, 2.28f, 0.22f, 0.58f, 0.12f, 0.02f, m.Tinta, false)
                .localRotation = Quaternion.Euler(-12f, 0f, 0f);

            // Personas con gestos y profundidades diferenciadas: quien lava agachada de perfil sobre la pila,
            // y quien puso el nombre tras la barra inclinado sobre la plantilla.
            HabitanteEnEscena quienLava = MontarPersonajes.CrearHabitante(
                d, "Quien lava las tazas", "quien-lava-tazas",
                new Vector3(-2.35f, 0f, 0.35f), 62f,
                new Vector3(-2.12f, 0f, 0.78f), 40f, m);
            AplicarPosturaHabitante(quienLava.transform, inclinacionX: 16f, ladeadoZ: 4f, escalaY: 0.94f);

            HabitanteEnEscena quienNombro = MontarPersonajes.CrearHabitante(
                d, "Quien puso el nombre", "quien-puso-nombre",
                new Vector3(1.12f, 0f, -0.92f), -26f,
                new Vector3(1.26f, 0f, -0.82f), -44f, m);
            AplicarPosturaHabitante(quienNombro.transform, inclinacionX: 10f, ladeadoZ: -5f, escalaY: 1.04f);

            // Visual rehecho en acrílico vivo (capa 2): dibujo a pincel de taza humeante, ondas de lavado y saco.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: taza Exotique", planoCartel);
            MaterialesBase.Caja("LienzoRehTaza", rehecho, 0f, 0f, 0.006f, 3.46f, 1.44f, 0.020f, matAcrilico3, false);
            AnadirTrazoPincel(rehecho, "BandaTazaTurq", new[] { new Vector2(-1.66f, -0.44f), new Vector2(-0.30f, -0.34f), new Vector2(1.66f, -0.46f) }, 0.26f, 0.019f, matAcrilico1);
            AnadirTrazoPincel(rehecho, "BandaTazaOcre", new[] { new Vector2(-1.64f, 0.44f), new Vector2(0.0f, 0.50f), new Vector2(1.64f, 0.40f) }, 0.20f, 0.019f, matAcrilico2);
            // Taza humeante pintada a pulso en el flanco izquierdo.
            AnadirTrazoPincel(rehecho, "DibTazaCuerpo", new[]
            {
                new Vector2(-1.26f, 0.14f), new Vector2(-1.18f, -0.22f), new Vector2(-0.80f, -0.28f),
                new Vector2(-0.52f, -0.20f), new Vector2(-0.46f, 0.14f),
            }, 0.068f, 0.024f, matAcrilico0);
            AnadirTrazoPincel(rehecho, "DibTazaBorde", new[] { new Vector2(-1.30f, 0.14f), new Vector2(-0.86f, 0.19f), new Vector2(-0.42f, 0.14f) }, 0.048f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibTazaAsa", new[] { new Vector2(-0.46f, 0.08f), new Vector2(-0.26f, 0.02f), new Vector2(-0.30f, -0.14f), new Vector2(-0.52f, -0.14f) }, 0.042f, 0.024f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibVaporA", new[] { new Vector2(-1.02f, 0.24f), new Vector2(-1.10f, 0.38f), new Vector2(-0.96f, 0.54f) }, 0.036f, 0.026f, matAcrilico1);
            AnadirTrazoPincel(rehecho, "DibVaporB", new[] { new Vector2(-0.74f, 0.24f), new Vector2(-0.64f, 0.40f), new Vector2(-0.78f, 0.56f) }, 0.036f, 0.026f, matAcrilico1);
            // Saco de café atado pintado en el flanco derecho (deja hueco limpio al recorte en el centro).
            AnadirTrazoPincel(rehecho, "DibSacoContorno", new[]
            {
                new Vector2(0.84f, 0.22f), new Vector2(0.66f, -0.16f), new Vector2(0.86f, -0.44f),
                new Vector2(1.34f, -0.44f), new Vector2(1.52f, -0.14f), new Vector2(1.32f, 0.22f),
            }, 0.060f, 0.024f, matAcrilico0);
            AnadirTrazoPincel(rehecho, "DibSacoCuello", new[] { new Vector2(0.88f, 0.22f), new Vector2(1.08f, 0.36f), new Vector2(1.30f, 0.22f) }, 0.052f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibOndaLavado", new[] { new Vector2(-1.58f, -0.34f), new Vector2(-1.30f, -0.22f), new Vector2(-1.02f, -0.36f), new Vector2(-0.74f, -0.24f) }, 0.044f, 0.028f, matAcrilico3);

            ZonaDeColor zona = MaterialesBase.Zona(d, "taza-exotique", new Vector3(0.0f, 1.4f, 0.4f), 4.6f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(origGrande), PaletaTaza);
            zona.Tecnica = TecnicaDeColor.Acrilico;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes3(d, new Vector3(0.10f, 3.60f, 0.72f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto3(letrero.gameObject, "taza-exotique", TipoElementoSigno.Signo, new Vector3(0.10f, 2.40f, 0.74f));
            PuntoDeElemento pH1 = AnadirPunto3(hGrano.gameObject, "huella-grano", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0.22f));
            PuntoDeElemento pH2 = AnadirPunto3(hMolino.gameObject, "huella-molino", TipoElementoSigno.Huella, new Vector3(0f, 0.38f, 0.32f));
            PuntoDeElemento pSaco = AnadirPunto3(sacoRaiz.gameObject, "saco-cafe-almacenes", TipoElementoSigno.Cosa, new Vector3(0f, 0.85f, 0.28f));
            pSaco.ConfigurarOrigenOtroMundo("mundo-2", "clave-saco-cafe", visualSacoRehecho.gameObject, visualSacoGrisalla.gameObject, zonaOrigenM2, visualSacoRehechoUsoB.gameObject);
            PuntoDeElemento pLavado = AnadirPunto3(parteLavado.gameObject, "parte-lavado", TipoElementoSigno.Parte, new Vector3(0f, 0.34f, 0.32f));
            PuntoDeElemento pRotulista = AnadirPunto3(parteRotulista.gameObject, "parte-rotulista", TipoElementoSigno.Parte, new Vector3(0f, 2.30f, 0.28f));
            PuntoDeElemento pPersona = AnadirPunto3(quienLava.gameObject, "quien-lava-tazas", TipoElementoSigno.Persona, new Vector3(0f, 1.40f, 0f));

            var enc = d.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, hGrano, sacoRaiz, parteLavado, parteRotulista, quienLava.transform, sopFormas },
                new Vector3(2.95f, 0f, 3.70f), 5.6f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = d.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pH1, pH2, pSaco, pLavado, pRotulista, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-lava-tazas",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = quienLava,
                    },
                },
                sopFormas, sopAbs, habVecinos: new[] { quienNombro }, letrero: imagenOriginal);

            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-grano", visual = hGrano.gameObject, punto = pH1, objetivoCuadro = hGrano },
                new HuellaEnEscena { idHuella = "huella-molino", visual = hMolino.gameObject, punto = pH2, objetivoCuadro = hMolino },
            });
            enEscena.PrepararDesmontar(marcoAmpliable, imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-lavado", trozoPintado = trozoLavado.gameObject, ensancharMarco = new Vector3(0.84f, 0.16f, 0f) },
                new ParteEnEscena { idParte = "parte-rotulista", trozoPintado = trozoRotulista.gameObject, ensancharMarco = new Vector3(0.84f, 0.16f, 0f) },
            });
            _ = origRecorte;
        }

        // ---- 3. CLAVE: La postal de la vendedora (Desmontar · 2 usos y 2 paletas · Rotonda central, z = 95.0) ----
        struct NucleoPostalClave
        {
            public Transform parteTelon;
            public Transform letrero;
            public Transform planoPostal;
            public Transform marcoAmpliable;
            public Transform imagenOriginal;
            public Transform origGrande;
            public Transform parteFotografo;
            public Transform parteCarga;
            public HabitanteEnEscena vendedora;
            public HabitanteEnEscena taller;
            public GameObject rehechoVendedora;
            public GameObject rehechoTaller;
        }

        static NucleoPostalClave ConstruirNucleoClavePostal(Transform k, MaterialesBase m, bool compactoRegreso)
        {
            if (prefabsM3.Count == 0 || materialesM3.Count == 0 || !matAcrilico0)
                PrepararModelosMundo3();

            // Parte 2 (al fondo): telón pintado en bastidor con poleas, horizonte curvo y botes de pintura.
            Transform parteTelon = InstanciarModelo3("Pasaje_Telon_Estudio", k,
                new Vector3(0f, 0f, compactoRegreso ? -1.40f : -1.65f), 0f, "Parte: Telón pintado", conColision: false);

            // Caballete ancho central del signo clave (repisa en y = 1.40, pinza en y = 3.16; apoya toda la postal y el tríptico).
            InstanciarModelo3("Pasaje_Postal_Marco", k, new Vector3(0f, 0f, 0.24f), 0f, "CaballetePostal", conColision: false);

            // Postal ampliable apoyada sobre la repisa del caballete e inclinada -12° hacia el óculo cenital.
            Transform letrero = MaterialesBase.Contenedor("PostalAmpliable", k);
            Transform planoPostal = MaterialesBase.Contenedor("PlanoPostal", letrero);
            planoPostal.localPosition = new Vector3(0f, 2.26f, 0.64f);
            planoPostal.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            Transform marcoAmpliable = MaterialesBase.Caja("MarcoAmpliablePostal", planoPostal, 0f, 0f, -0.046f, 1.92f, 1.38f, 0.024f, matMarcoAcrilico, false);

            // ---- Imagen impresa ORIGINAL de la postal (GRANDE 1.78 x 1.24 m y escena reconocible) ----
            Transform imagenOriginal = MaterialesBase.Contenedor("ImagenOriginalPostal", planoPostal);
            imagenOriginal.localPosition = new Vector3(0f, 0f, 0.040f);

            Transform origGrande = MaterialesBase.Contenedor("OriginalGrandePostal", imagenOriginal);
            ConstruirEscenaPostalImpresa(origGrande, 1.0f, 0.040f, m);

            // Recorte subordinado (capa 3: 0.34x, ladeado -13°, plano en XY para evitar cualquier corte en Z).
            // Oculto 100 % detrás de OriginalGrande antes de desmontar; queda visible sobre el acrílico al desmontar.
            Transform origRecorte = MaterialesBase.Contenedor("OriginalRecortePostal", imagenOriginal);
            origRecorte.localPosition = new Vector3(-0.42f, -0.22f, 0.002f);
            origRecorte.localRotation = Quaternion.Euler(0f, 0f, -13f);
            origRecorte.localScale = Vector3.one * 0.34f;
            MaterialesBase.Caja("SombraDespegueRecorte", origRecorte, 0.04f, -0.04f, -0.006f, 1.84f, 1.30f, 0.008f, m.ImpresoNegro, false);
            ConstruirEscenaPostalImpresa(origRecorte, 1.0f, 0.006f, m);

            // Elementos alrededor del estudio: cámara a la derecha (-X) y carga real de la vendedora a la izquierda (+X).
            float xCam = compactoRegreso ? -2.55f : -2.75f;
            float zCam = compactoRegreso ? 0.72f : -0.55f;
            float xCarga = compactoRegreso ? 2.65f : 3.75f;
            float zCarga = compactoRegreso ? 0.55f : -0.55f;
            Transform parteFotografo = InstanciarModelo3("Pasaje_Camara_Estudio", k, new Vector3(xCam, 0f, zCam), 28f, "Parte: Cámara y fotógrafo", conColision: false);
            Transform parteCarga = InstanciarModelo3("Pasaje_Carga_Vendedora", k, new Vector3(xCarga, 0f, zCarga), -18f, "Parte: Carga real de la vendedora", conColision: false);

            // Uso 1: La vendedora (en el flanco exterior izquierdo junto a su carga real y al expositor, libre de solapes).
            HabitanteEnEscena vendedora = MontarPersonajes.CrearHabitante(
                k, "La vendedora de la postal", "la-vendedora",
                new Vector3(compactoRegreso ? 1.85f : 5.05f, 0f, compactoRegreso ? 1.05f : 1.75f), -18f,
                new Vector3(compactoRegreso ? 2.05f : 5.12f, 0f, compactoRegreso ? 1.40f : 1.92f), -64f, m);
            AplicarPosturaHabitante(vendedora.transform, inclinacionX: 7f, ladeadoZ: -3f, escalaY: 0.98f);

            // Uso 2: Quien pintó el telón (en el flanco interior izquierdo del caballete, junto a su taburete y botes de pintura).
            HabitanteEnEscena taller = MontarPersonajes.CrearHabitante(
                k, "Quien pintó el telón", "taller-telon",
                new Vector3(compactoRegreso ? -1.85f : 2.30f, 0f, compactoRegreso ? -0.55f : 1.05f), 28f,
                new Vector3(compactoRegreso ? -1.95f : 2.35f, 0f, compactoRegreso ? 0.10f : 1.12f), 48f, m);
            AplicarPosturaHabitante(taller.transform, inclinacionX: 18f, ladeadoZ: 5f, escalaY: 0.92f);

            // ---- Obra panorámica rehecha en ACRÍLICO VIVO (_SoloConColor = 1): 3.84 x 2.02 m ----
            Transform rehechoVendedora = MaterialesBase.Contenedor("Rehecho: la vendedora", planoPostal);
            ConstruirMuralVendedora(rehechoVendedora);

            Transform rehechoTaller = MaterialesBase.Contenedor("Rehecho: taller del telón", planoPostal);
            ConstruirMuralTaller(rehechoTaller);

            return new NucleoPostalClave
            {
                parteTelon = parteTelon,
                letrero = letrero,
                planoPostal = planoPostal,
                marcoAmpliable = marcoAmpliable,
                imagenOriginal = imagenOriginal,
                origGrande = origGrande,
                parteFotografo = parteFotografo,
                parteCarga = parteCarga,
                vendedora = vendedora,
                taller = taller,
                rehechoVendedora = rehechoVendedora.gameObject,
                rehechoTaller = rehechoTaller.gameObject,
            };
        }

        internal static ResultadoSignoDeRegreso ConstruirSignoClaveParaRegreso(Transform padre, MaterialesBase m)
        {
            NucleoPostalClave n = ConstruirNucleoClavePostal(padre, m, compactoRegreso: true);
            return new ResultadoSignoDeRegreso
            {
                UsoA = n.rehechoVendedora,
                UsoB = n.rehechoTaller,
                ImpresosBase = MaterialesBase.ImpresosDe(n.origGrande),
                HabitantesUsoA = new[] { n.vendedora },
                HabitantesUsoB = new[] { n.taller },
                AlcanceZona = 4.5f,
                CentroZonaLocal = new Vector3(0.0f, 1.5f, 0.5f),
            };
        }

        static void ConstruirClavePostal(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform k = MaterialesBase.Contenedor("Clave: La postal de la vendedora", raiz);
            k.SetPositionAndRotation(new Vector3(-5.60f, 0f, ZCentroRotonda), Quaternion.Euler(0f, 90f, 0f));

            NucleoPostalClave n = ConstruirNucleoClavePostal(k, m, compactoRegreso: false);

            // ---- Tres alas pintadas (capa 1, detrás del panorama rehecho) que abren el marco al enlazar partes ----
            // Ala izquierda (parte-fotografo): cámara de fuelle sobre trípode y paraguas difusor.
            Transform trozoFotografo = MaterialesBase.Contenedor("TrozoPintadoFotografo", n.planoPostal);
            MaterialesBase.Caja("AlaIzqFotografo", trozoFotografo, -1.40f, 0f, -0.022f, 1.04f, 1.34f, 0.020f, matTrozoPrimario, false);
            AnadirTrazoPincel(trozoFotografo, "TrzFuelle", new[] { new Vector2(-1.68f, 0.14f), new Vector2(-1.26f, 0.14f) }, 0.19f, -0.010f, m.Tinta);
            AnadirTrazoPincel(trozoFotografo, "TrzPataI", new[] { new Vector2(-1.46f, -0.04f), new Vector2(-1.74f, -0.54f) }, 0.040f, -0.010f, m.Tinta);
            AnadirTrazoPincel(trozoFotografo, "TrzPataD", new[] { new Vector2(-1.44f, -0.04f), new Vector2(-1.16f, -0.54f) }, 0.040f, -0.010f, m.Tinta);
            AnadirTrazoPincel(trozoFotografo, "TrzParaguas", new[] { new Vector2(-1.82f, 0.38f), new Vector2(-1.54f, 0.56f), new Vector2(-1.22f, 0.40f) }, 0.068f, -0.009f, matTrozoLienzo);
            trozoFotografo.gameObject.SetActive(false);

            // Ala superior (parte-telon): barra de poleas, cuerdas de izado y borde del telón de taller.
            Transform trozoTelon = MaterialesBase.Contenedor("TrozoPintadoTelon", n.planoPostal);
            MaterialesBase.Caja("AlaSupTelon", trozoTelon, 0f, 0.88f, -0.022f, 2.74f, 0.56f, 0.020f, matTrozoLienzo, false);
            AnadirTrazoPincel(trozoTelon, "TrzBarraTelon", new[] { new Vector2(-1.26f, 1.00f), new Vector2(0f, 1.03f), new Vector2(1.26f, 1.00f) }, 0.048f, -0.010f, m.Tinta);
            AnadirTrazoPincel(trozoTelon, "TrzCuerdaIzq", new[] { new Vector2(-1.02f, 1.00f), new Vector2(-1.02f, 0.68f) }, 0.032f, -0.009f, matTrozoAcento);
            AnadirTrazoPincel(trozoTelon, "TrzCuerdaDer", new[] { new Vector2(1.02f, 1.00f), new Vector2(1.02f, 0.68f) }, 0.032f, -0.009f, matTrozoAcento);
            trozoTelon.gameObject.SetActive(false);

            // Ala derecha (parte-carga): cajas de oficio, cesta y balanza colgante.
            Transform trozoCarga = MaterialesBase.Contenedor("TrozoPintadoCarga", n.planoPostal);
            MaterialesBase.Caja("AlaDerCarga", trozoCarga, 1.40f, 0f, -0.022f, 1.04f, 1.34f, 0.020f, matTrozoAcento, false);
            AnadirTrazoPincel(trozoCarga, "TrzCajas", new[] { new Vector2(1.02f, -0.34f), new Vector2(1.56f, -0.34f) }, 0.22f, -0.010f, matTrozoLienzo);
            AnadirTrazoPincel(trozoCarga, "TrzBalanzaBrazo", new[] { new Vector2(1.08f, 0.34f), new Vector2(1.74f, 0.38f) }, 0.040f, -0.009f, m.Tinta);
            AnadirTrazoPincel(trozoCarga, "TrzBalanzaPlato", new[] { new Vector2(1.52f, 0.04f), new Vector2(1.66f, -0.02f), new Vector2(1.80f, 0.04f) }, 0.055f, -0.009f, m.Tinta);
            trozoCarga.gameObject.SetActive(false);

            // Fotógrafo despejado a la derecha del trípode y respuesta clara (expositor giratorio) tras la vendedora.
            HabitanteEnEscena fotografo = MontarPersonajes.CrearHabitante(
                k, "Quien fotografía", "quien-fotografia",
                new Vector3(-3.25f, 0f, 1.05f), 36f,
                new Vector3(-3.30f, 0f, 1.30f), 88f, m);
            AplicarPosturaHabitante(fotografo.transform, inclinacionX: 22f, ladeadoZ: -4f, escalaY: 0.93f);

            InstanciarModelo3("Pasaje_Expositor_Postales", k, new Vector3(5.45f, 0f, -0.45f), -54f, "Respuesta clara: Encargo unico y pilas repetidas", conColision: false);

            // Zonas de color en Acrílico: solo OriginalGrande cede al color, dejando OriginalRecorte pequeño y ladeado.
            Renderer[] impresosGrandes = MaterialesBase.ImpresosDe(n.origGrande);
            ZonaDeColor zonaVendedora = MaterialesBase.Zona(k, "la-vendedora", new Vector3(0.7f, 1.5f, 0.8f), 6.2f,
                n.rehechoVendedora, impresosGrandes, PaletaVendedora);
            zonaVendedora.Tecnica = TecnicaDeColor.Acrilico;

            ZonaDeColor zonaTaller = MaterialesBase.Zona(k, "taller-telon", new Vector3(-0.6f, 1.5f, -0.3f), 6.2f,
                n.rehechoTaller, impresosGrandes, PaletaTaller);
            zonaTaller.Tecnica = TecnicaDeColor.Acrilico;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes3(k, new Vector3(0f, 4.02f, 0.84f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto3(n.letrero.gameObject, "postal-vendedora", TipoElementoSigno.Signo, new Vector3(0f, 2.26f, 0.88f));
            PuntoDeElemento pFoto = AnadirPunto3(n.parteFotografo.gameObject, "parte-fotografo", TipoElementoSigno.Parte, new Vector3(0f, 1.54f, 0.25f));
            PuntoDeElemento pTelon = AnadirPunto3(n.parteTelon.gameObject, "parte-telon", TipoElementoSigno.Parte, new Vector3(-1.85f, 2.95f, 0.60f));
            PuntoDeElemento pCarga = AnadirPunto3(n.parteCarga.gameObject, "parte-carga", TipoElementoSigno.Parte, new Vector3(0f, 1.15f, 0.20f));
            PuntoDeElemento pVendedora = AnadirPunto3(n.vendedora.gameObject, "la-vendedora", TipoElementoSigno.Persona, new Vector3(0f, 1.44f, 0f));
            PuntoDeElemento pTaller = AnadirPunto3(n.taller.gameObject, "taller-telon", TipoElementoSigno.Persona, new Vector3(0f, 1.36f, 0f));

            // Centro de activación en el flanco despejado de la rotonda (x = -4.40): holgura 4.5 m, cero oclusión de la figura.
            var enc = k.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { n.letrero, n.parteFotografo, fotografo.transform, n.parteTelon, n.parteCarga, n.vendedora.transform, n.taller.transform, sopFormas },
                new Vector3(-4.40f, 0f, 4.40f), 6.4f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = k.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pFoto, pTelon, pCarga, pVendedora, pTaller },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "la-vendedora",
                        zona = zonaVendedora,
                        visualRehecho = n.rehechoVendedora,
                        habitante = n.vendedora,
                    },
                    new VarianteVisualDeUso
                    {
                        idPersona = "taller-telon",
                        zona = zonaTaller,
                        visualRehecho = n.rehechoTaller,
                        habitante = n.taller,
                    },
                },
                sopFormas, sopAbs, habVecinos: new[] { fotografo }, letrero: n.imagenOriginal);

            enEscena.PrepararDesmontar(n.marcoAmpliable, n.imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-fotografo", trozoPintado = trozoFotografo.gameObject, ensancharMarco = new Vector3(0.86f, 0.14f, 0f) },
                new ParteEnEscena { idParte = "parte-telon", trozoPintado = trozoTelon.gameObject, ensancharMarco = new Vector3(0.46f, 0.44f, 0f) },
                new ParteEnEscena { idParte = "parte-carga", trozoPintado = trozoCarga.gameObject, ensancharMarco = new Vector3(0.86f, 0.14f, 0f) },
            });
        }

        // ---- 4. RELECTURA OPCIONAL: Un toldo del mercado (mirador este, z = 121.0) ----
        static void ConstruirRelecturaToldo(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Relectura: Un toldo del mercado", raiz);
            r.SetPositionAndRotation(new Vector3(4.65f, 0f, 121.0f), Quaternion.Euler(0f, -90f, 0f));

            Material hierro = materialesM3["hierro"];
            Material laton = materialesM3["laton"];

            // Balcón con barandilla y toldo articulado del mercado retranqueado a z = -0.75.
            InstanciarModelo3("Pasaje_Toldo_Balcon", r, new Vector3(0f, 0f, -0.75f), 0f, "ToldoBalconMercado", conColision: false);

            // Soporte visible de hierro uniendo la cenefa al borde delantero del toldo (nada flota).
            Transform soporteToldo = MaterialesBase.Contenedor("SoporteColganteToldo", r);
            foreach (float sx in new[] { -0.76f, 0.76f })
            {
                MaterialesBase.Caja("BrazoSopToldo_" + sx, soporteToldo, sx, 2.86f, 0.48f, 0.055f, 0.055f, 0.28f, hierro, false);
                MaterialesBase.Caja("TiranteSopToldo_" + sx, soporteToldo, sx, 2.74f, 0.56f, 0.045f, 0.30f, 0.045f, laton, false);
            }

            // Cenefa ampliable del toldo, inclinada -12° hacia el sol cenital de mediodía.
            Transform letrero = MaterialesBase.Contenedor("CenefaRelecturaToldo", r);
            Transform planoCartel = MaterialesBase.Contenedor("PlanoToldo", letrero);
            planoCartel.localPosition = new Vector3(0f, 2.38f, 0.58f);
            planoCartel.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            Transform marcoAmpliable = MaterialesBase.Caja("MarcoAmpliableToldo", planoCartel, 0f, 0f, -0.046f, 1.54f, 0.94f, 0.024f, matMarcoAcrilico, false);

            Transform imagenOriginal = MaterialesBase.Contenedor("ImagenOriginalToldo", planoCartel);
            imagenOriginal.localPosition = new Vector3(0f, 0f, 0.040f);

            Transform origGrande = MaterialesBase.Contenedor("OriginalGrandeToldo", imagenOriginal);
            MaterialesBase.Lamina(MaterialesBase.Caja("CenefaImpresaToldo", origGrande, 0f, 0f, 0.040f, 1.44f, 0.82f, 0.022f, m.Impreso, false), "cenefa");

            Transform origRecorte = CrearRecorteSubordinado(
                imagenOriginal, "OriginalRecorteToldo",
                new Vector3(0.22f, 0.10f, 0.002f), new Vector3(0f, 0f, 12f), 0.32f, m, "cenefa");

            // Indicador entre mundos del estado previo del toldo en el Mundo 1, asentado sobre la viga superior del toldo.
            Transform visualM1Rehecho = MaterialesBase.Contenedor("TrazaToldoMundo1Rehecho", r);
            MaterialesBase.Caja("BandaAcuarelaM1", visualM1Rehecho, 0f, 2.86f, 0.44f, 2.30f, 0.16f, 0.05f, matAcrilico1, false);
            visualM1Rehecho.gameObject.SetActive(false);

            Transform visualM1Grisalla = MaterialesBase.Contenedor("TrazaToldoMundo1Grisalla", r);
            MaterialesBase.Caja("BandaGrisM1", visualM1Grisalla, 0f, 2.86f, 0.44f, 2.30f, 0.14f, 0.05f, m.Medio, false);

            ZonaDeColor zonaOrigenM1 = MaterialesBase.Zona(r, "origen-toldo-mundo-1", new Vector3(0f, 2.86f, 0.35f), 0.95f,
                visualM1Rehecho.gameObject, Array.Empty<Renderer>(), PaletaOrigenToldoM1);
            zonaOrigenM1.Tecnica = TecnicaDeColor.Acuarela;

            // Trozos pintados (capa 1, detrás del mural rehecho) que amplían la cenefa del toldo al desmontar costura y herrajes.
            Transform trozoCostura = MaterialesBase.Contenedor("TrozoPintadoCostura", planoCartel);
            MaterialesBase.Caja("AlaCostura", trozoCostura, -1.24f, 0f, -0.022f, 0.90f, 1.02f, 0.020f, matTrozoLienzo, false);
            AnadirTrazoPincel(trozoCostura, "HiloCostAla", new[] { new Vector2(-1.58f, -0.22f), new Vector2(-1.26f, 0.16f), new Vector2(-0.92f, -0.14f) }, 0.048f, -0.010f, m.Tinta);
            trozoCostura.gameObject.SetActive(false);

            Transform trozoBrazo = MaterialesBase.Contenedor("TrozoPintadoBrazo", planoCartel);
            MaterialesBase.Caja("AlaBrazo", trozoBrazo, 1.24f, 0f, -0.022f, 0.90f, 1.02f, 0.020f, matTrozoPrimario, false);
            AnadirTrazoPincel(trozoBrazo, "BrazoForjaAla", new[] { new Vector2(0.92f, 0.28f), new Vector2(1.28f, -0.02f), new Vector2(1.56f, -0.32f) }, 0.052f, -0.010f, m.Tinta);
            trozoBrazo.gameObject.SetActive(false);

            // Escuadra de hierro forjado empotrada en la pilastra norte del mirador (x = -2.95) para colgar la cenefa gemela sin que flote.
            Transform soporteGemela = MaterialesBase.Contenedor("EscuadraAdornoToldo", r);
            MaterialesBase.Caja("PlacaMuroAdorno", soporteGemela, -2.92f, 2.66f, 0.36f, 0.10f, 0.66f, 0.14f, hierro, false);
            MaterialesBase.Caja("BrazoHorizAdorno", soporteGemela, -2.42f, 2.94f, 0.42f, 1.04f, 0.06f, 0.06f, hierro, false);
            MaterialesBase.Caja("JabalconAdorno", soporteGemela, -2.66f, 2.52f, 0.42f, 0.06f, 0.78f, 0.06f, hierro, false)
                .localRotation = Quaternion.Euler(0f, 0f, -44f);
            MaterialesBase.Caja("VarillaAdornoI", soporteGemela, -2.54f, 2.82f, 0.44f, 0.035f, 0.28f, 0.035f, laton, false);
            MaterialesBase.Caja("VarillaAdornoD", soporteGemela, -2.14f, 2.82f, 0.44f, 0.035f, 0.28f, 0.035f, laton, false);

            // Cenefa rígida vecina de catálogo (colgada de EscuadraAdornoToldo, despejada arriba de la costurera).
            Transform gemela = MaterialesBase.Contenedor("Toldo adorno pasaje", r);
            gemela.localPosition = new Vector3(-2.34f, 2.62f, 0.46f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaAdornoToldo", gemela, 0f, 0f, 0f, 0.72f, 0.42f, 0.05f, m.Impreso, false), "toile_gemela");

            // Parte 1: rollo de lona cosida sobre banco de costura (izquierda).
            Transform parteCostura = MaterialesBase.Contenedor("Parte: Costura y lona", r);
            parteCostura.localPosition = new Vector3(-1.26f, 0f, 0.28f);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "RolloLonaCosida", parteCostura, new Vector3(0f, 0.92f, 0f), new Vector3(0.42f, 0.75f, 0.42f), materialesM3["tela_toldo"], false)
                .localRotation = Quaternion.Euler(0f, 0f, 82f);
            MaterialesBase.Caja("BancoCostura", parteCostura, 0f, 0.38f, 0f, 0.92f, 0.76f, 0.56f, materialesM3["madera"], false);

            // Parte 2: brazo plegable forjado y manivela (derecha, ampliamente separado de la persona).
            Transform parteBrazo = MaterialesBase.Contenedor("Parte: Brazo de hierro", r);
            parteBrazo.localPosition = new Vector3(1.94f, 1.38f, 0.22f);
            MaterialesBase.Caja("AnclajeBrazo", parteBrazo, 0f, 0f, 0f, 0.28f, 0.68f, 0.22f, hierro, false);
            MaterialesBase.Caja("ManivelaBrazo", parteBrazo, 0f, -0.45f, 0.12f, 0.08f, 0.85f, 0.08f, laton, false)
                .localRotation = Quaternion.Euler(0f, 0f, 18f);

            // Persona: quien cose el toldo, inclinada de perfil hacia la costura y el brazo de hierro (separada de ambos).
            HabitanteEnEscena persona = MontarPersonajes.CrearHabitante(
                r, "Quien cose el toldo", "quien-cose-toldo",
                new Vector3(0.92f, 0f, 0.82f), -52f,
                new Vector3(0.58f, 0f, 1.10f), -28f, m);
            AplicarPosturaHabitante(persona.transform, inclinacionX: 16f, ladeadoZ: -4f, escalaY: 0.94f);

            // Visual rehecho en acrílico vivo (capa 2): franjas festoneadas de toldo, aguja con hilo y brazo forjado.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: toldo del mercado", planoCartel);
            MaterialesBase.Caja("LienzoRehToldo", rehecho, 0f, 0f, 0.006f, 3.46f, 1.38f, 0.020f, matAcrilico3, false);
            for (int i = 0; i < 6; i++)
            {
                float bx = -1.36f + i * 0.544f;
                Material matFranja = (i % 3 == 0) ? matAcrilico0 : ((i % 3 == 1) ? matAcrilico1 : matAcrilico2);
                AnadirTrazoPincel(rehecho, "FranjaPincel_" + i, new[] { new Vector2(bx, 0.56f), new Vector2(bx + 0.02f, 0f), new Vector2(bx - 0.02f, -0.48f) }, 0.18f, 0.019f, matFranja);
            }
            // Festón ondulado inferior pintado a brocha.
            var feston = new Vector2[13];
            for (int i = 0; i < 13; i++)
            {
                float fx = -1.62f + i * 0.27f;
                float fy = (i % 2 == 0) ? -0.44f : -0.60f;
                feston[i] = new Vector2(fx, fy);
            }
            AnadirTrazoPincel(rehecho, "FestonToldo", feston, 0.056f, 0.025f, matAcrilicoTinta);
            // Aguja curva e hilo pespunteado a la izquierda y brazo articulado forjado a la derecha.
            AnadirTrazoPincel(rehecho, "DibAguja", new[] { new Vector2(-1.46f, -0.08f), new Vector2(-0.84f, 0.36f) }, 0.044f, 0.027f, matAcrilicoTinta);
            AnadirTrazoPincel(rehecho, "DibHiloCosido", new[] { new Vector2(-1.44f, -0.06f), new Vector2(-1.14f, -0.26f), new Vector2(-0.78f, -0.04f), new Vector2(-0.44f, -0.24f) }, 0.034f, 0.027f, matAcrilico3);
            AnadirTrazoPincel(rehecho, "DibBrazoToldo", new[] { new Vector2(0.80f, 0.34f), new Vector2(1.18f, 0.08f), new Vector2(1.52f, -0.24f) }, 0.056f, 0.027f, matAcrilicoTinta);

            ZonaDeColor zona = MaterialesBase.Zona(r, "relectura-toldo", new Vector3(0f, 1.5f, 0.4f), 4.6f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(origGrande), PaletaRelecturaToldo);
            zona.Tecnica = TecnicaDeColor.Acrilico;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes3(r, new Vector3(0f, 3.60f, 0.78f), new Vector3(3.15f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto3(letrero.gameObject, "relectura-toldo", TipoElementoSigno.Signo, new Vector3(0f, 2.40f, 0.76f));
            pSigno.ConfigurarOrigenOtroMundo("mundo-1", "toldos", visualM1Rehecho.gameObject, visualM1Grisalla.gameObject, zonaOrigenM1);
            PuntoDeElemento pGemela = AnadirPunto3(gemela.gameObject, "toldo-adorno-pasaje", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.12f), 0.16f);
            PuntoDeElemento pCostura = AnadirPunto3(parteCostura.gameObject, "parte-costura-lona", TipoElementoSigno.Parte, new Vector3(0f, 1.05f, 0.22f));
            PuntoDeElemento pBrazo = AnadirPunto3(parteBrazo.gameObject, "parte-brazo-hierro", TipoElementoSigno.Parte, new Vector3(0f, 0.05f, 0.18f));
            PuntoDeElemento pPersona = AnadirPunto3(persona.gameObject, "quien-cose-toldo", TipoElementoSigno.Persona, new Vector3(0f, 1.40f, 0f));

            // Centro de activación en el flanco despejado (x = +3.10): holgura 3.6 m, vista estable en cualquier aspecto
            // (resuelve definitivamente el salto de cámara tras Distinguir en PruebasMundo3.RecorridoCompletoMundo3ConRaton).
            var enc = r.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, gemela, parteCostura, parteBrazo, persona.transform, sopFormas },
                new Vector3(3.10f, 0f, 3.60f), 5.8f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = r.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pGemela, pCostura, pBrazo, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-cose-toldo",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = persona,
                    },
                },
                sopFormas, sopAbs, gemela, letrero: imagenOriginal);

            enEscena.PrepararDesmontar(marcoAmpliable, imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-costura-lona", trozoPintado = trozoCostura.gameObject, ensancharMarco = new Vector3(0.84f, 0.16f, 0f) },
                new ParteEnEscena { idParte = "parte-brazo-hierro", trozoPintado = trozoBrazo.gameObject, ensancharMarco = new Vector3(0.84f, 0.16f, 0f) },
            });
            _ = origRecorte;
        }

        // ---- Escena impresa reconocible de la postal de la vendedora (antes de desmontar y en recorte subordinado) ----
        static void ConstruirEscenaPostalImpresa(Transform padre, float esc, float zBase, MaterialesBase m)
        {
            MaterialesBase.Lamina(MaterialesBase.Caja("PostalMarcoImp", padre, 0f, 0f, zBase, 1.78f * esc, 1.24f * esc, 0.022f, m.Impreso, false), "postal_vendeuse");
        }

        // ---- Mural panorámico Uso 1 (la vendedora): 3.92 x 2.02 m en carmín, verde esmeralda, crema y piedra cálida ----
        static void ConstruirMuralVendedora(Transform padre)
        {
            // Gran lienzo panorámico (capa 2) que absorbe los trozos y abre el cuadro hacia la calle, el estudio y el oficio.
            MaterialesBase.Caja("PanoramaFondoVend", padre, 0f, 0.21f, 0.006f, 3.92f, 2.02f, 0.020f, matAcrilico2, false);
            // Grandes pasadas planas de acrílico (carmín vivo y verde esmeralda hondo) con ritmo de brocha ancha.
            AnadirTrazoPincel(padre, "VendCieloCarmin", new[] { new Vector2(-1.88f, 0.90f), new Vector2(-0.10f, 0.98f), new Vector2(1.88f, 0.86f) }, 0.34f, 0.019f, matAcrilico0);
            AnadirTrazoPincel(padre, "VendSueloVerde", new[] { new Vector2(-1.88f, -0.58f), new Vector2(0.05f, -0.50f), new Vector2(1.88f, -0.60f) }, 0.34f, 0.019f, matAcrilico1);
            AnadirTrazoPincel(padre, "VendCampoMedio", new[] { new Vector2(-1.84f, 0.16f), new Vector2(0.0f, 0.24f), new Vector2(1.84f, 0.12f) }, 0.38f, 0.020f, matAcrilico3);

            // Fondo de la galería y calle recortadas fuera de la postal: tres arcos altos de hierro y lucernario arriba.
            for (int a = -1; a <= 1; a++)
            {
                float cx = a * 1.14f;
                AnadirTrazoPincel(padre, "VendArcoGal_" + (a + 1), new[]
                {
                    new Vector2(cx - 0.44f, 0.16f), new Vector2(cx - 0.42f, 0.72f), new Vector2(cx, 1.00f),
                    new Vector2(cx + 0.42f, 0.72f), new Vector2(cx + 0.44f, 0.16f),
                }, 0.042f, 0.024f, matAcrilicoTinta);
            }

            // Lado de estudio recortado: cámara de fuelle sobre trípode y paraguas difusor dibujados a pincel.
            AnadirTrazoPincel(padre, "VendCamFuelle", new[] { new Vector2(-1.68f, 0.22f), new Vector2(-1.14f, 0.24f) }, 0.22f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "VendCamLente", new[] { new Vector2(-1.14f, 0.24f), new Vector2(-0.94f, 0.26f) }, 0.10f, 0.028f, matAcrilico1);
            AnadirTrazoPincel(padre, "VendCamPataI", new[] { new Vector2(-1.44f, 0.04f), new Vector2(-1.78f, -0.70f) }, 0.046f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "VendCamPataD", new[] { new Vector2(-1.40f, 0.04f), new Vector2(-1.10f, -0.70f) }, 0.046f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "VendParaguas", new[] { new Vector2(-1.84f, 0.60f), new Vector2(-1.48f, 0.86f), new Vector2(-1.08f, 0.64f) }, 0.085f, 0.028f, matAcrilico2);

            // Centro-oficio: la vendedora de pie y libre (ya no en pose rígida) junto a sus cajas, cesta y balanza.
            AnadirTrazoPincel(padre, "VendFiguraFalda", new[] { new Vector2(0.18f, -0.70f), new Vector2(0.28f, -0.14f), new Vector2(0.42f, 0.28f) }, 0.24f, 0.026f, matAcrilico0);
            AnadirTrazoPincel(padre, "VendFiguraHombro", new[] { new Vector2(0.18f, 0.28f), new Vector2(0.42f, 0.40f), new Vector2(0.68f, 0.24f) }, 0.11f, 0.028f, matAcrilico1);
            AnadirTrazoPincel(padre, "VendFiguraCabeza", new[] { new Vector2(0.34f, 0.56f), new Vector2(0.43f, 0.58f), new Vector2(0.51f, 0.54f) }, 0.14f, 0.030f, matAcrilicoTinta);
            // Brazo extendido hacia su propia balanza y mercancía.
            AnadirTrazoPincel(padre, "VendFiguraBrazo", new[] { new Vector2(0.54f, 0.28f), new Vector2(0.86f, 0.20f), new Vector2(1.12f, 0.28f) }, 0.060f, 0.030f, matAcrilicoTinta);

            // Oficio y carga: cesta tejida, cajas y balanza romana con plato.
            AnadirTrazoPincel(padre, "VendCesta", new[] { new Vector2(0.84f, -0.10f), new Vector2(0.92f, -0.62f), new Vector2(1.58f, -0.62f), new Vector2(1.68f, -0.10f) }, 0.080f, 0.028f, matAcrilico0);
            AnadirTrazoPincel(padre, "VendCestaTrama", new[] { new Vector2(0.92f, -0.34f), new Vector2(1.26f, -0.28f), new Vector2(1.60f, -0.34f) }, 0.048f, 0.030f, matAcrilico2);
            AnadirTrazoPincel(padre, "VendBalanzaMastil", new[] { new Vector2(1.26f, -0.62f), new Vector2(1.26f, 0.72f) }, 0.046f, 0.028f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "VendBalanzaBrazo", new[] { new Vector2(0.84f, 0.62f), new Vector2(1.26f, 0.68f), new Vector2(1.76f, 0.60f) }, 0.048f, 0.030f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "VendBalanzaPlato", new[] { new Vector2(1.50f, 0.20f), new Vector2(1.68f, 0.10f), new Vector2(1.86f, 0.20f) }, 0.068f, 0.030f, matAcrilico1);
        }

        // ---- Mural panorámico Uso 2 (taller del telón): 3.92 x 2.02 m en violeta, amarillo cadmio, cerúleo y alabastro ----
        static void ConstruirMuralTaller(Transform padre)
        {
            MaterialesBase.Caja("PanoramaFondoTaller", padre, 0f, 0.21f, 0.006f, 3.92f, 2.02f, 0.020f, matAcrilico3, false);
            // Grandes ondas de cielo cerúleo, horizonte violeta y sol amarillo cadmio desbordando el marco.
            AnadirTrazoPincel(padre, "TallCieloAzul", new[] { new Vector2(-1.88f, 0.80f), new Vector2(0f, 0.94f), new Vector2(1.88f, 0.74f) }, 0.36f, 0.019f, matAcrilico2);
            AnadirTrazoPincel(padre, "TallMarVioleta", new[] { new Vector2(-1.88f, -0.44f), new Vector2(-0.55f, -0.22f), new Vector2(0.65f, -0.54f), new Vector2(1.88f, -0.30f) }, 0.34f, 0.019f, matAcrilico0);
            AnadirTrazoPincel(padre, "TallSolAmarilloA", new[] { new Vector2(0.48f, 0.56f), new Vector2(0.72f, 0.60f), new Vector2(0.94f, 0.52f) }, 0.24f, 0.024f, matAcrilico1);
            AnadirTrazoPincel(padre, "TallSolAmarilloB", new[] { new Vector2(0.68f, 0.34f), new Vector2(0.72f, 0.56f), new Vector2(0.74f, 0.78f) }, 0.22f, 0.025f, matAcrilico1);

            // Barra de poleas y cuerdas del bastidor pintadas arriba.
            AnadirTrazoPincel(padre, "TallBarraSup", new[] { new Vector2(-1.78f, 1.04f), new Vector2(0f, 1.07f), new Vector2(1.78f, 1.04f) }, 0.056f, 0.026f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "TallCuerdaI", new[] { new Vector2(-1.48f, 1.04f), new Vector2(-1.48f, -0.70f) }, 0.036f, 0.026f, matAcrilico1);
            AnadirTrazoPincel(padre, "TallCuerdaD", new[] { new Vector2(1.48f, 1.04f), new Vector2(1.48f, -0.14f) }, 0.036f, 0.026f, matAcrilico1);

            // Brochas anchas de pintor y palmera libre a brocha.
            AnadirTrazoPincel(padre, "TallBrochaA", new[] { new Vector2(-1.56f, -0.50f), new Vector2(-1.12f, 0.20f), new Vector2(-0.76f, 0.76f) }, 0.095f, 0.028f, matAcrilico1);
            AnadirTrazoPincel(padre, "TallBrochaB", new[] { new Vector2(-1.20f, -0.58f), new Vector2(-0.64f, 0.14f), new Vector2(-0.24f, 0.64f) }, 0.075f, 0.028f, matAcrilico0);
            AnadirTrazoPincel(padre, "TallPalmaLibreA", new[] { new Vector2(-0.46f, 0.34f), new Vector2(-0.08f, 0.72f), new Vector2(0.32f, 0.58f) }, 0.070f, 0.029f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "TallPalmaLibreB", new[] { new Vector2(-0.46f, 0.34f), new Vector2(-0.78f, 0.68f), new Vector2(-1.18f, 0.54f) }, 0.070f, 0.029f, matAcrilicoTinta);

            // Cartela luminosa con la firma caligráfica del taller en el ángulo inferior.
            MaterialesBase.Caja("CartelaFirmaTaller", padre, 1.16f, -0.52f, 0.023f, 1.04f, 0.44f, 0.008f, matAcrilico1, false);
            AnadirTrazoPincel(padre, "FirmaTallerTrazoA", new[]
            {
                new Vector2(0.76f, -0.56f), new Vector2(0.92f, -0.40f), new Vector2(1.06f, -0.58f),
                new Vector2(1.24f, -0.38f), new Vector2(1.42f, -0.54f), new Vector2(1.56f, -0.42f),
            }, 0.040f, 0.029f, matAcrilicoTinta);
            AnadirTrazoPincel(padre, "FirmaTallerRubrica", new[]
            {
                new Vector2(0.78f, -0.66f), new Vector2(1.18f, -0.62f), new Vector2(1.58f, -0.68f),
            }, 0.028f, 0.031f, matAcrilico0);
        }

        static Transform CrearRecorteSubordinado(
            Transform padre, string nombre, Vector3 posLocal, Vector3 rotEuler, float escala, MaterialesBase m, string lamina)
        {
            Transform rec = MaterialesBase.Contenedor(nombre, padre);
            rec.localPosition = posLocal;
            rec.localRotation = Quaternion.Euler(rotEuler);
            rec.localScale = Vector3.one * escala;
            MaterialesBase.Caja("SombraRecorte", rec, 0.04f, -0.04f, -0.006f, 1.48f, 0.96f, 0.008f, m.ImpresoNegro, false);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaRecorte", rec, 0f, 0f, 0.006f, 1.44f, 0.90f, 0.016f, m.Impreso, false), lamina);
            return rec;
        }

        static Transform AnadirTrazoPincel(Transform padre, string nombre, Vector2[] puntos, float semiancho, float zLocal, Material mat)
        {
            Mesh malla = CrearMallaTrazo3("Trazo3_" + nombre, puntos, semiancho);
            return MaterialesBase.Malla(nombre, padre, malla, new Vector3(0f, 0f, zLocal), 0f, Vector3.one, mat);
        }

        /// <summary>
        /// Genera una malla de pincelada plana orgánica en el plano XY (normal +Z) guardada en
        /// <c>Assets/PortSemblant/Modelos/Mundo3/Mallas/</c> para que los letreros rehechos sean dibujos y no cajas.
        /// </summary>
        static Mesh CrearMallaTrazo3(string nombre, Vector2[] puntos, float semiancho)
        {
            if (puntos == null || puntos.Length < 2)
                throw new ArgumentException("Un trazo necesita al menos 2 puntos.", nameof(puntos));

            // Subdivide la polilínea con suavizado Chaikin para trazos fluidos de pincel plano.
            var curva = new List<Vector2>(puntos);
            for (int paso = 0; paso < 2; paso++)
            {
                var sig = new List<Vector2>(curva.Count * 2) { curva[0] };
                for (int i = 0; i < curva.Count - 1; i++)
                {
                    sig.Add(Vector2.Lerp(curva[i], curva[i + 1], 0.25f));
                    sig.Add(Vector2.Lerp(curva[i], curva[i + 1], 0.75f));
                }
                sig.Add(curva[curva.Count - 1]);
                curva = sig;
            }

            int n = curva.Count;
            var verts = new Vector3[n * 2];
            var norms = new Vector3[n * 2];
            var tris = new int[(n - 1) * 6];

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / (n - 1);
                Vector2 dir = i == 0 ? (curva[1] - curva[0])
                    : (i == n - 1 ? (curva[n - 1] - curva[n - 2]) : (curva[i + 1] - curva[i - 1]));
                if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
                dir.Normalize();
                Vector2 perp = new(-dir.y, dir.x);

                // Pincel plano de acrílico: cuerpo lleno, leve pulso manual y remate ligeramente afinado en puntas.
                float perfil = 0.72f + 0.34f * Mathf.Sin(u * Mathf.PI) + 0.06f * Mathf.Sin(u * 13.7f);
                float hw = semiancho * perfil;

                Vector2 pIzq = curva[i] + perp * hw;
                Vector2 pDer = curva[i] - perp * hw;
                verts[i * 2] = new Vector3(pIzq.x, pIzq.y, 0f);
                verts[i * 2 + 1] = new Vector3(pDer.x, pDer.y, 0f);
                norms[i * 2] = Vector3.forward;
                norms[i * 2 + 1] = Vector3.forward;
            }

            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2, q = i * 6;
                tris[q] = a; tris[q + 1] = a + 1; tris[q + 2] = a + 2;
                tris[q + 3] = a + 1; tris[q + 4] = a + 3; tris[q + 5] = a + 2;
            }

            var malla = new Mesh { name = nombre, vertices = verts, triangles = tris, normals = norms };
            malla.RecalculateBounds();

            Directory.CreateDirectory(CarpetaMallas3);
            string ruta = CarpetaMallas3 + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa)
            {
                AssetDatabase.CreateAsset(malla, ruta);
                return malla;
            }
            EditorUtility.CopySerialized(malla, previa);
            return previa;
        }

        static (Transform sopFormas, Transform sopAbs) CrearSoportes3(Transform padre, Vector3 posFormas, Vector3 tamReserva)
        {
            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", padre);
            sopFormas.localPosition = posFormas;
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(tamReserva, new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", padre);
            sopAbs.localPosition = posFormas + new Vector3(0f, -0.62f, 0.08f);
            return (sopFormas, sopAbs);
        }

        static PuntoDeElemento AnadirPunto3(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala = 0.18f)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }
    }
}
