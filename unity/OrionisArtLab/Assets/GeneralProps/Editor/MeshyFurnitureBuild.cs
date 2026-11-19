using UnityEditor;
namespace Orionis.RoomArtLab
{
    public static class MeshyFurnitureBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyFurniture";
        public const string ScenePath = Folder + "/Scenes/FurnitureComparison.unity";
        private static MeshyTexturedBatchBuild Batch => new MeshyTexturedBatchBuild(Folder, "../../artwork/meshy-furniture-2026-10-27", "FurnitureComparison", "MeshyFurniture", "Meshy Furniture", "Scale is provisional art scale: bed X=2.1m, other categories X=2.0m.", 3.4f);
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Furniture/Rebuild generated assets and check")]
        public static void BuildAndValidate() => Batch.BuildAndValidate();
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Furniture/Check generated prefabs")]
        public static MeshyTexturedBatchBuild.Report Validate() => Batch.Validate();
        [MenuItem("Orionis/General Art Lab/Props/Open Furniture Comparison")]
        public static void Open() => Batch.Open();
    }
}
