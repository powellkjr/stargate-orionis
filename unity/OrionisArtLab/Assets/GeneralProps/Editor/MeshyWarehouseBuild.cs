using UnityEditor;
namespace Orionis.RoomArtLab
{
    public static class MeshyWarehouseBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyWarehouse";
        public const string ScenePath = Folder + "/Scenes/WarehouseComparison.unity";
        private static MeshyTexturedBatchBuild Batch => new MeshyTexturedBatchBuild(Folder, "../../artwork/meshy-warehouse-2026-10-28", "WarehouseComparison", "MeshyWarehouse", "Meshy Warehouse", "Provisional art scale: container X=1.2m, rack/scanner height=2.2m.", 4.5f);
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Warehouse/Rebuild generated assets and check")]
        public static void BuildAndValidate() => Batch.BuildAndValidate();
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Warehouse/Check generated prefabs")]
        public static MeshyTexturedBatchBuild.Report Validate() => Batch.Validate();
        [MenuItem("Orionis/General Art Lab/Props/Open Warehouse Comparison")]
        public static void Open() => Batch.Open();
    }
}
