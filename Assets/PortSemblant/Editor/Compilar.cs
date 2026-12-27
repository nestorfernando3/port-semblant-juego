using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion
{
    public static class Compilar
    {
        [MenuItem("Port-Semblant/3. Compilar para Mac")]
        public static void Mac()
        {
            ConstruirIcono.Aplicar();
            IncluirShadersBuscadosPorNombre();
            BuildReport informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
                locationPathName = "Builds/Mac/Port-Semblant.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            });
            if (informe.summary.result != BuildResult.Succeeded)
                throw new Exception($"Compilación fallida: {informe.summary.totalErrors} errores.");
        }

        /// <summary>Nombres que el juego pide con <c>Shader.Find</c>: ningún material de escena los arrastra a la compilación.</summary>
        public static string[] ShadersBuscadosPorNombre() =>
            Directory.GetFiles("Assets/PortSemblant/Runtime", "*.cs", SearchOption.AllDirectories)
                .SelectMany(ruta => Regex.Matches(File.ReadAllText(ruta), "Shader\\.Find\\(\"([^\"]+)\"\\)").Cast<Match>())
                .Select(m => m.Groups[1].Value)
                .Distinct()
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

        public static bool EstaSiempreIncluido(Shader shader)
        {
            SerializedProperty lista = ListaDeSiempreIncluidos(out _);
            for (int i = 0; i < lista.arraySize; i++)
                if (lista.GetArrayElementAtIndex(i).objectReferenceValue == shader) return true;
            return false;
        }

        public static void IncluirShadersBuscadosPorNombre()
        {
            SerializedProperty lista = ListaDeSiempreIncluidos(out SerializedObject ajustes);
            foreach (string nombre in ShadersBuscadosPorNombre())
            {
                Shader shader = Shader.Find(nombre);
                if (!shader) throw new Exception($"No existe el shader '{nombre}' que busca el juego.");
                if (EstaSiempreIncluido(shader)) continue;
                lista.InsertArrayElementAtIndex(lista.arraySize);
                lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = shader;
                ajustes.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        static SerializedProperty ListaDeSiempreIncluidos(out SerializedObject ajustes)
        {
            ajustes = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            return ajustes.FindProperty("m_AlwaysIncludedShaders");
        }
    }
}
