using System.Collections.Generic;

namespace NonsensicalKit.Core.Editor
{
    public enum NonsensicalKitPackageHost
    {
        GitCode,
        GitHub
    }

    public enum NonsensicalKitPackageSourceKind
    {
        Missing,
        Git,
        Local,
        Other
    }

    public readonly struct NonsensicalKitTrackedPackage
    {
        public readonly string DisplayName;
        public readonly string PackageId;
        public readonly string GitCodeUrl;
        public readonly string GitHubUrl;

        public NonsensicalKitTrackedPackage(string displayName, string packageId, string gitCodeUrl, string gitHubUrl)
        {
            DisplayName = displayName;
            PackageId = packageId;
            GitCodeUrl = gitCodeUrl;
            GitHubUrl = gitHubUrl;
        }

        public bool IsCore => PackageId == "com.nonsensicallab.nonsensicalkit.core";

        public string GetUrl(NonsensicalKitPackageHost host)
        {
            return host == NonsensicalKitPackageHost.GitHub ? GitHubUrl : GitCodeUrl;
        }

        public static string BuildGitUrl(string baseUrl, string revision)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return baseUrl;
            }

            string trimmed = baseUrl.Trim();
            if (string.IsNullOrWhiteSpace(revision))
            {
                return trimmed;
            }

            int hashIndex = trimmed.IndexOf('#');
            if (hashIndex >= 0)
            {
                trimmed = trimmed.Substring(0, hashIndex);
            }

            return trimmed + "#" + revision.Trim();
        }
    }

    public sealed class NonsensicalKitPackageStatus
    {
        public NonsensicalKitTrackedPackage Package;
        public NonsensicalKitPackageSourceKind Kind;
        public string CurrentValue;
    }

    public sealed class NonsensicalKitConvertResult
    {
        public bool Success;
        public string Message;
        public readonly List<string> ChangedPackageIds = new List<string>();
    }

    public static class NonsensicalKitTrackedPackages
    {
        public const string GitHubRoot = "https://github.com/NonsensicalHub/NonsensicalKit.git";
        public const string GitCodeRoot = "https://gitcode.com/NonsensicalLab/NonsensicalKit.git";

        public static readonly NonsensicalKitTrackedPackage[] All =
        {
            Create("Core", "core"),
            Create("Setting", "setting"),
            Create("DagLogic", "daglogic"),
            Create("UGUI", "ugui"),
            Create("WebGL", "webgl"),
            Create("Gameplay", "gameplay"),
            Create("DigitalTwin", "digitaltwin"),
            Create("Warehouse", "warehouse"),
            Create("ScriptAnimation", "scriptanimation"),
            Create("WarehouseSimulation", "warehousesimulation"),
            Create("Practicum", "practicum"),
            Create("VisualMotion", "visualmotion"),
            Create("Visualization", "visualization"),
            Create("Frame", "frame"),
            Create("Frame.WMS", "frame.wms"),
        };

        private const string IdPrefix = "com.nonsensicallab.nonsensicalkit.";

        private static NonsensicalKitTrackedPackage Create(string displayName, string suffix)
        {
            string packageId = IdPrefix + suffix;
            return new NonsensicalKitTrackedPackage(displayName, packageId, PackageUrl(GitCodeRoot, packageId), PackageUrl(GitHubRoot, packageId));
        }

        public static string PackageUrl(string root, string packageId)
        {
            return root + "?path=" + packageId;
        }
    }
}
