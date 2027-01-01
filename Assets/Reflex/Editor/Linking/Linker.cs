using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.UnityLinker;
using UnityEngine;

// https://github.com/jilleJr/Newtonsoft.Json-for-Unity/wiki/Embed-link.xml-in-UPM-package
namespace Reflex.Editor.Linking
{
    internal sealed class Linker : IUnityLinkerProcessor
    {
        private const string PackageLinkXmlPath = "Packages/com.younesebrahimy.reflex/Resources/link.xml";
        private const string AssetsLinkXmlPath = "Assets/Reflex/Resources/link.xml";

        public int callbackOrder { get; }

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            var packageInfo = PackageInfo.FindForAssembly(typeof(Linker).Assembly);
            if (packageInfo != null)
            {
                var resolvedLinkXmlPath = Path.GetFullPath(Path.Combine(packageInfo.resolvedPath, "Resources", "link.xml"));
                if (File.Exists(resolvedLinkXmlPath))
                {
                    return resolvedLinkXmlPath;
                }
            }

            var packageCandidate = Path.GetFullPath(PackageLinkXmlPath);
            if (File.Exists(packageCandidate))
            {
                return packageCandidate;
            }

            var assetsCandidate = Path.GetFullPath(AssetsLinkXmlPath);
            if (File.Exists(assetsCandidate))
            {
                return assetsCandidate;
            }

            Debug.LogWarning("[Reflex] Could not locate link.xml for UnityLinker.");
            return null;
        }
    }
}