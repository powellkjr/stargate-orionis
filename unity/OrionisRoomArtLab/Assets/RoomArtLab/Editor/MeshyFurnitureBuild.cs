using UnityEditor;
namespace Orionis.RoomArtLab
{
    public static class MeshyFurnitureBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyFurniture";
        public const string ScenePath = Folder + "/Scenes/FurnitureComparison.unity";
        private static MeshyTexturedBatchBuild Batch => new MeshyTexturedBatchBuild(Folder, "../../artwork/meshy-furniture-2026-10-27", "FurnitureComparison", "MeshyFurniture", "Meshy Furniture", "Scale is provisional art scale: bed X=2.1m, other categories X=2.0m.", 3.4f);
        [MenuItem("Orionis/Art/Meshy Furniture/Build and validate")]
        public static void BuildAndValidate() => Batch.BuildAndValidate();
        [MenuItem("Orionis/Art/Meshy Furniture/Validate prefabs")]
        public static MeshyTexturedBatchBuild.Report Validate() => Batch.Validate();
        [MenuItem("Orionis/Art/Meshy Furniture/Open comparison")]
        public static void Open() => Batch.Open();
    }
}
