using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;

namespace PickleVerse.EditorTools
{
    public sealed class RenderPipelineBuildCacheReset : IPreprocessBuildWithReport
    {
        // Run before CorePreprocessBuild takes ownership of the build data.
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            // The cache can outlive the temporary URP asset created by SettingsRuntime in Play Mode.
            CoreBuildData.instance.Dispose();
        }
    }
}
