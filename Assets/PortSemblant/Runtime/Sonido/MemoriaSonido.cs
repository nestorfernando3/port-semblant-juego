using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Controla la permanencia en memoria de los <see cref="AudioClip"/> en tiempo de ejecución:
    /// carga bajo demanda los clips del mundo activo y descarga los de mundos que no están cargados.
    /// En modo editor no descarga nunca para no interferir con pruebas ni inspección de muestras.
    /// </summary>
    public static class MemoriaSonido
    {
        static readonly Dictionary<AudioClip, int> referencias = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarAlArrancar() => referencias.Clear();

        public static void Retener(AudioClip clip)
        {
            if (!clip || !Application.isPlaying) return;
            referencias.TryGetValue(clip, out int actual);
            referencias[clip] = actual + 1;
            AsegurarCargado(clip);
        }

        public static void RetenerTodos(AudioClip[] clips)
        {
            if (clips == null || !Application.isPlaying) return;
            for (int i = 0; i < clips.Length; i++) Retener(clips[i]);
        }

        public static void Liberar(AudioClip clip)
        {
            if (!clip || !Application.isPlaying) return;
            if (!referencias.TryGetValue(clip, out int actual))
            {
                DescargarSiSinUso(clip);
                return;
            }
            actual--;
            if (actual > 0)
            {
                referencias[clip] = actual;
                return;
            }
            referencias.Remove(clip);
            if (clip.loadState == AudioDataLoadState.Loaded)
                clip.UnloadAudioData();
        }

        public static void LiberarTodos(AudioClip[] clips)
        {
            if (clips == null || !Application.isPlaying) return;
            for (int i = 0; i < clips.Length; i++) Liberar(clips[i]);
        }

        public static void AsegurarCargado(AudioClip clip)
        {
            if (!clip || !Application.isPlaying) return;
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
        }

        public static void DescargarSiSinUso(AudioClip clip)
        {
            if (!clip || !Application.isPlaying) return;
            if (referencias.TryGetValue(clip, out int actual) && actual > 0) return;
            if (clip.loadState == AudioDataLoadState.Loaded)
                clip.UnloadAudioData();
        }

        public static void DescargarTodosSiSinUso(AudioClip[] clips)
        {
            if (clips == null || !Application.isPlaying) return;
            for (int i = 0; i < clips.Length; i++) DescargarSiSinUso(clips[i]);
        }

        public static int ReferenciasActivas(AudioClip clip) =>
            clip && referencias.TryGetValue(clip, out int n) ? n : 0;
    }
}
