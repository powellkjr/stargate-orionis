using UnityEditor;
namespace Orionis.RoomArtLab
{
    public static class MeshyWarehouseBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyWarehouse";
        public const string ScenePath = Folder + "/Scenes/WarehouseComparison.unity";
        private static MeshyTexturedBatchBuild Batch => new MeshyTexturedBatchBuild(Folder, "../../artwork/meshy-warehouse-2026-10-28", "WarehouseComparison", "MeshyWarehouse", "Meshy Warehouse", "Provisional art scale: container X=1.2m, rack/scanner height=2.2m.", 4.5f);
        [MenuItem("Orionis/Art/Meshy Warehouse/Build and validate")]
        public static void BuildAndValidate() => Batch.BuildAndValidate();
        [MenuItem("Orionis/Art/Meshy Warehouse/Validate prefabs")]
        public static MeshyTexturedBatchBuild.Report Validate() => Batch.Validate();
        [MenuItem("Orionis/Art/Meshy Warehouse/Open comparison")]
        public static void Open() => Batch.Open();
    }
}
