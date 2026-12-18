namespace NonsensicalKit.Core
{
    /// <summary>
    /// Tools/NonsensicalKit 菜单排序。
    /// Unity 未写 priority 时默认为 1000，同一级会随程序集加载顺序变化。
    /// 相邻项差值大于 10 会插入分隔线。模块间距 100，分组间距 20。
    /// </summary>
    public static class NonsensicalKitMenu
    {
        public const string Root = "Tools/NonsensicalKit";

        public static class Core
        {
            public const int ConfigCreateObject = 100;
            public const int ConfigInit = 101;
            public const int ConfigDefaultFont = 102;
            public const int ConfigTmpChinese = 103;
            public const int ConfigSettingJson = 104;
            public const int ConfigPrefs = 105;

            public const int ProjectPackageManager = 120;
            public const int ProjectUpdater = 121;
            public const int ProjectMemo = 122;
            public const int ProjectRefresh = 123;
            public const int ProjectPersistentData = 124;
            public const int ProjectAssetBundle = 125;

            public const int CheckMissingReference = 140;
            public const int CheckLostScripts = 141;
            public const int CheckDuplicateName = 142;
            public const int CheckAggregatorEnum = 143;
            public const int CheckLogFilter = 144;

            public const int EditGuiStyle = 160;
            public const int EditNameCopier = 161;
            public const int EditNameSort = 162;
            public const int EditDag = 163;

            public const int BatchRename = 180;
            public const int BatchMount = 181;
            public const int BatchComponent = 182;
            public const int BatchMeshCollider = 183;
            public const int BatchBoxCollider = 184;
            public const int BatchBoxColliderChildren = 185;
            public const int BatchClearBoxCollider = 186;
        }

        public static class Ugui
        {
            public const int CreateListTable = 200;
            public const int AutoAnchor = 201;
            public const int PrefabFont = 202;
            public const int ScrollTable = 203;
            public const int ScrollView = 204;
            public const int ScrollViewMk2 = 205;
            public const int ScrollViewEx = 206;
        }

        public static class Frame
        {
            public const int EditJsonBinding = 300;
            public const int EditMqtt = 301;
            public const int EditReverseClip = 302;
            public const int EditComponentCopier = 303;
            public const int EditWindowExample = 304;

            public const int ResourceGitImport = 320;
            public const int ResourceThumbnail = 321;
            public const int ResourceLibVlc = 322;

            public const int HikvisionMapImport = 340;
            public const int HikvisionApiTest = 341;
            public const int HikvisionClampGizmo = 342;
        }

        public static class DigitalTwin
        {
            public const int AnchorEditor = 400;
            public const int StationDirection = 401;
        }

        public static class ScriptAnimation
        {
            public const int PathNetworkGraph = 500;
            public const int ClipDurationSync = 501;
            public const int TimelineAudit = 502;
            public const int AlignCargoSwap = 503;
        }

        public static class CineShot
        {
            public const int ShotLibrary = 600;
            public const int Storyboard = 601;
            public const int ClipConfig = 602;
            public const int DuplicateVariant = 603;
            public const int Capability = 604;
        }

        public static class WarehouseSimulation
        {
            public const int ConfigDefault = 700;
            public const int ConfigConveyorMap = 701;

            public const int UiAddToolkit = 720;
            public const int UiSwitchToolkit = 721;

            public const int SceneCreateFromJson = 740;
            public const int SceneImportJson = 741;
            public const int SceneExportJson = 742;

            public const int TestAll = 760;
            public const int TestZoneKernel = 761;
            public const int TestScenarioJson = 762;
        }

        public static class Simulation
        {
            public const int VectorVisualizer = 800;
        }
    }
}
