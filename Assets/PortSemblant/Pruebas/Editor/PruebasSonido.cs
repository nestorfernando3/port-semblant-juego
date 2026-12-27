using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Edicion;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasSonido
    {
        static readonly string[] Candidatas =
        {
            "simulacro_a_vitrina",
            "simulacro_b_altavoz",
            "simulacro_c_espejo",
        };

        [Test]
        public void NingunWavSaturaYTodosSonMono48kHz()
        {
            string[] archivos = Directory.GetFiles("Assets/PortSemblant/Sonido", "*.wav", SearchOption.AllDirectories);
            Assert.That(archivos.Length, Is.GreaterThanOrEqualTo(39), "Faltan recursos WAV en Assets/PortSemblant/Sonido.");

            foreach (string ruta in archivos)
            {
                string rutaAsset = ruta.Replace('\\', '/');
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(rutaAsset);
                Assert.That(clip, Is.Not.Null, $"No se pudo cargar {rutaAsset}.");
                Assert.That(clip.channels, Is.EqualTo(1), $"{rutaAsset} debe ser mono.");
                Assert.That(clip.frequency, Is.EqualTo(48000), $"{rutaAsset} debe estar a 48 kHz.");
                Assert.That(clip.samples, Is.GreaterThan(0), $"{rutaAsset} está vacío.");

                var datos = new float[clip.samples];
                Assert.That(clip.GetData(datos, 0), Is.True, $"No se pudieron leer muestras de {rutaAsset}.");

                float pico = 0f;
                double suma = 0.0;
                for (int i = 0; i < datos.Length; i++)
                {
                    float a = Mathf.Abs(datos[i]);
                    if (a > pico) pico = a;
                    suma += datos[i];
                }
                Assert.That(pico, Is.LessThan(0.92f), $"{rutaAsset} satura o se acerca demasiado al techo ({pico:F4}).");
                Assert.That(pico, Is.GreaterThan(0.05f), $"{rutaAsset} suena demasiado bajo ({pico:F4}).");
                Assert.That(Math.Abs(suma / datos.Length), Is.LessThan(0.005), $"{rutaAsset} tiene desplazamiento DC.");
            }
        }

        [TestCaseSource(nameof(Candidatas))]
        public void ElBucleDelSimulacroEsIdenticoSinClicEnElCorte(string nombre)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ConstruirSonido.Carpeta + nombre + ".wav");
            Assert.That(clip, Is.Not.Null);

            var datos = new float[clip.samples];
            Assert.That(clip.GetData(datos, 0), Is.True);

            // Salto en la costura final-inicio: en un bucle exacto es casi nulo.
            float salto = Mathf.Abs(datos[0] - datos[^1]);
            Assert.That(salto, Is.LessThan(0.005f), $"{nombre} presenta salto en el corte ({salto:F5}).");

            // Comprueba también que el estudio de dos vueltas en Estudios/sonido repite muestra a muestra.
            string estudio = "Estudios/sonido/" + nombre.Replace("simulacro_", "candidata_") + ".wav";
            Assert.That(File.Exists(estudio), Is.True, $"Falta el estudio {estudio}.");
            short[] pcm = LeerPcm16(estudio);
            Assert.That(pcm.Length, Is.EqualTo(clip.samples * 2), $"{estudio} debe contener dos vueltas exactas.");
            int mitad = pcm.Length / 2;
            for (int i = 0; i < mitad; i++)
                Assert.That(pcm[i + mitad], Is.EqualTo(pcm[i]), $"Diferencia en la muestra {i} de {estudio}.");
        }

        [Test]
        public void DosPasadasConSemillasDistintasDifierenYUnaPasadaNoRepiteSecuencia()
        {
            int[] familias = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2 };
            var pasadaA = Recolectar(new SecuenciadorVivo(12, familias, 101), 90);
            var pasadaB = Recolectar(new SecuenciadorVivo(12, familias, 202), 90);

            int diferencias = 0;
            for (int i = 0; i < pasadaA.Count; i++)
            {
                if (pasadaA[i].Indice != pasadaB[i].Indice
                    || Mathf.Abs(pasadaA[i].Espera - pasadaB[i].Espera) > 0.001f
                    || Mathf.Abs(pasadaA[i].Altura - pasadaB[i].Altura) > 0.001f)
                    diferencias++;
            }
            Assert.That(diferencias, Is.GreaterThan(75), "Dos semillas distintas produjeron secuencias demasiado parecidas.");

            // Dentro de una misma pasada: nunca repite la misma pieza seguida ni un trigrama contiguo.
            VerificarSinRepeticion(pasadaA);
            VerificarSinRepeticion(pasadaB);

            // Verifica además variación real de tiempo, altura e intensidad.
            Assert.That(pasadaA.Select(e => e.Espera).Max() - pasadaA.Select(e => e.Espera).Min(), Is.GreaterThan(0.6f));
            Assert.That(pasadaA.Select(e => e.Altura).Max() - pasadaA.Select(e => e.Altura).Min(), Is.GreaterThan(0.15f));
            Assert.That(pasadaA.Select(e => e.Intensidad).Max() - pasadaA.Select(e => e.Intensidad).Min(), Is.GreaterThan(0.30f));
        }

        [Test]
        public void ElAvisoRespondeGradualmenteASuValor()
        {
            var go = new GameObject("Prueba Aviso");
            try
            {
                var aviso = go.AddComponent<AvisoSimulacro>();
                AudioClip[] clips = Candidatas.Select(c => AssetDatabase.LoadAssetAtPath<AudioClip>(ConstruirSonido.Carpeta + c + ".wav")).ToArray();
                aviso.Preparar(clips, CandidataSimulacro.Altavoz);

                aviso.Valor = 0f;
                aviso.Avanzar(1f);
                Assert.That(aviso.VolumenActual, Is.EqualTo(0f));
                Assert.That(aviso.EstaSonando, Is.False);

                aviso.Valor = 0.5f;
                aviso.Avanzar(0.15f);
                float enTransito = aviso.VolumenActual;
                Assert.That(enTransito, Is.GreaterThan(0f));
                aviso.Avanzar(1f);
                float medio = aviso.VolumenActual;
                Assert.That(medio, Is.GreaterThan(enTransito));
                Assert.That(aviso.EstaSonando, Is.True);

                aviso.Valor = 1f;
                aviso.Avanzar(1f);
                float maximo = aviso.VolumenActual;
                Assert.That(maximo, Is.GreaterThan(medio));

                aviso.Valor = 0f;
                aviso.Avanzar(1f);
                Assert.That(aviso.VolumenActual, Is.EqualTo(0f));
                Assert.That(aviso.EstaSonando, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MontarSonidoEnganchaEscenasSinGuardarYApagaSimulacroAlCompletarZona()
        {
            DateTime modBase = File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Base.unity");
            DateTime modMuelle = File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Muelle.unity");
            DateTime modMercado = File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Mercado.unity");

            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);

            ConstruirSonido.MontarSonido();
            // Llamarlo dos veces no duplica objetos.
            ConstruirSonido.MontarSonido();

            Assert.That(Object.FindObjectsByType<AmbienteCiudad>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<AvisoSimulacro>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<PasosFigura>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<SonidoSimulacro>(FindObjectsSortMode.None).Length, Is.EqualTo(4));

            SonidoPuesto[] puestos = Object.FindObjectsByType<SonidoPuesto>(FindObjectsSortMode.None);
            Assert.That(puestos.Length, Is.EqualTo(4));
            SonidoPuesto puesto = puestos.FirstOrDefault(p => p.Enlaces.Length == 2);
            Assert.That(puesto, Is.Not.Null, "El puesto de quien seca debe tener dos zonas enlazadas.");
            Assert.That(puesto.Enlaces.Length, Is.EqualTo(2));
            Assert.That(puesto.Simulacro.EstaSonando, Is.True);

            // Al completar cada zona (secador y pescador), ya no suena el simulacro y el sonido vivo queda pleno.
            foreach (SonidoPuesto.EnlaceZona enlace in puesto.Enlaces)
            {
                enlace.Zona.Fijar(enlace.Zona.Total);
                puesto.Sincronizar();
                Assert.That(enlace.Zona.Completada, Is.True);
                Assert.That(puesto.Simulacro.EstaSonando, Is.False, "El simulacro siguió sonando tras completar la zona.");
                Assert.That(puesto.Simulacro.VolumenActual, Is.EqualTo(0f));
                Assert.That(enlace.Vivo.Presencia, Is.EqualTo(1f).Within(0.001f));

                enlace.Zona.Retirar();
                puesto.Sincronizar();
                Assert.That(puesto.Simulacro.EstaSonando, Is.True);
                Assert.That(enlace.Vivo.Presencia, Is.EqualTo(0f));
            }

            // Ninguna escena fue guardada en disco por MontarSonido.
            Assert.That(File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Base.unity"), Is.EqualTo(modBase));
            Assert.That(File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Muelle.unity"), Is.EqualTo(modMuelle));
            Assert.That(File.GetLastWriteTimeUtc(ConstruirEscenas.Carpeta + "Mercado.unity"), Is.EqualTo(modMercado));

            // Deja el editor limpio para pruebas posteriores.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void AmbienteYPasosDistinguenLugaresYSuperficies()
        {
            Assert.That(PasosFigura.ClasificarNombre("Embarcadero"), Is.EqualTo(SuperficiePaso.Madera));
            Assert.That(PasosFigura.ClasificarNombre("Explanada"), Is.EqualTo(SuperficiePaso.Piedra));
            Assert.That(PasosFigura.ClasificarNombre("Suelo"), Is.EqualTo(SuperficiePaso.Piedra));

            var go = new GameObject("Prueba Ambiente");
            try
            {
                var amb = go.AddComponent<AmbienteCiudad>();
                amb.ActualizarConPosicion(-40f);
                Assert.That(amb.PesoMuelle, Is.EqualTo(1f).Within(0.001f));
                Assert.That(amb.PesoMercado, Is.EqualTo(0f).Within(0.001f));

                amb.ActualizarConPosicion(25f);
                Assert.That(amb.PesoMuelle, Is.EqualTo(0f).Within(0.001f));
                Assert.That(amb.PesoMercado, Is.EqualTo(1f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static List<EventoVivo> Recolectar(SecuenciadorVivo sec, int n)
        {
            var lista = new List<EventoVivo>(n);
            for (int i = 0; i < n; i++) lista.Add(sec.Siguiente());
            return lista;
        }

        static void VerificarSinRepeticion(List<EventoVivo> eventos)
        {
            var trigramas = new HashSet<(int, int, int)>();
            for (int i = 1; i < eventos.Count; i++)
                Assert.That(eventos[i].Indice, Is.Not.EqualTo(eventos[i - 1].Indice), $"Repetición inmediata en paso {i}.");
            for (int i = 2; i < eventos.Count; i++)
            {
                var tri = (eventos[i - 2].Indice, eventos[i - 1].Indice, eventos[i].Indice);
                Assert.That(trigramas.Add(tri), Is.True, $"Se repitió el trigrama {tri} en paso {i}.");
            }
        }

        static short[] LeerPcm16(string ruta)
        {
            byte[] bytes = File.ReadAllBytes(ruta);
            int pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                int tam = BitConverter.ToInt32(bytes, pos + 4);
                pos += 8;
                if (id == "data")
                {
                    var muestras = new short[tam / 2];
                    Buffer.BlockCopy(bytes, pos, muestras, 0, tam);
                    return muestras;
                }
                pos += tam + (tam & 1);
            }
            throw new InvalidDataException($"No se encontró bloque data en {ruta}");
        }
    }
}
