using UnityEditor;
namespace Orionis.RoomArtLab
{
    public static class MeshyScienceBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyScience";
        public const string ScenePath = Folder + "/Scenes/ScienceComparison.unity";
        private static MeshyTexturedBatchBuild Batch => new MeshyTexturedBatchBuild(Folder, "../../artwork/meshy-science-2026-10-30", "ScienceComparison", "MeshyScience", "Meshy Science", "Provisional art scale: equipment height 1.05–2.3m; see source manifest.", 4.5f, 16, 4, true);
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Science/Rebuild generated assets and check")]
        public static void BuildAndValidate() => Batch.BuildAndValidate();
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Science/Check generated prefabs")]
        public static MeshyTexturedBatchBuild.Report Validate() => Batch.Validate();
        [MenuItem("Orionis/General Art Lab/Props/Open Science Comparison")]
        public static void Open() => Batch.Open();
    }
}
