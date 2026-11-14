using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public static class ReceivingInteriorPreview
    {
        public const string RoomId = "receiving";
        public const string PresetId = "lab-receiving-interior";
        public const int Size = 3;
        public const float InteriorSide = 2.5f;
        public const float PreviewCellSize = RoomArtTopology.CellSize * InteriorSide / Size;
        public static readonly Vector2 West = new Vector2(.22f, InteriorSide / 2);
        public static readonly Vector2 East = new Vector2(InteriorSide - .22f, InteriorSide / 2);

        public static MissionMapDocument Build(RoomArtAssetCatalog catalog, out RoomArtPlacement[] furnishings)
        {
            var document = InteriorPreviewGeometry.Create(PresetId, RoomId, "Receiving · 1×1 base tile / 2.5×2.5 interior", Size);
            document.PutMarker("west-door", "West doorway", "interior-stop", RoomId, West.x, West.y, 270);
            document.PutMarker("east-door", "East doorway", "interior-stop", RoomId, East.x, East.y, 90);
            using var props = new RoomArtPropLibrary();
            furnishings = new[] {
                Furnish("storage-rack__military", "wall-rack", "Wall storage", new Vector2(.65f, InteriorSide), 180),
                Furnish("inspection-table__military", "workbench", "Inspection workbench", new Vector2(1.86f, InteriorSide), 180),
                Furnish("cargo-scanner__military", "scanner", "Intake scanner", new Vector2(.49f, 0), 0, .19f),
                Furnish("data-processing-terminal__science", "terminal", "Manifest terminal", new Vector2(1.25f, 0), 0),
                Furnish("scientific-equipment-cabinet__science", "cabinet", "Equipment cabinet", new Vector2(2.01f, 0), 0),
                Furnish("instrument-rack__science", "tool-rack", "Tool rack", new Vector2(0, .76f), 270),
                Furnish("cargo-container__military", "staging", "Staged cargo", new Vector2(InteriorSide, .76f), 90),
                Furnish("fabrication-workbench__military", "packing", "Packing bench", new Vector2(0, 1.78f), 270)
            };
            return document;

            RoomArtPlacement Furnish(string prefab, string id, string label, Vector2 wall, int facing, float offset = 0) =>
                InteriorPreviewGeometry.AlongWall(document, RoomId, catalog, props, prefab, id, label, wall, facing, offset);
        }

        public static Vector2 WorkPosition(MissionMapDocument document)
        {
            var marker = document.Markers.Single(m => (string)m["id"] == "workbench-use");
            return new Vector2((float)marker["x"], (float)marker["y"]);
        }

        public static FurnitureNavigation.Obstacle[] NavigationObstacles(MissionMapDocument document) =>
            InteriorPreviewGeometry.NavigationObstacles(document, RoomId, InteriorSide, Size);

        public static (Vector2 Position, float Facing)[] Stations(MissionMapDocument document) => InteriorPreviewGeometry.Stations(document);

        public static RoomArtEdge[] DoorEdges => new[] {
            new RoomArtEdge(new Vector2Int(0, -2), RoomArtSide.West),
            new RoomArtEdge(new Vector2Int(Size - 1, -2), RoomArtSide.East)
        };
    }
}
