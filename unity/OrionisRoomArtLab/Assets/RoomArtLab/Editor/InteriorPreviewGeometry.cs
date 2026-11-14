using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public static class InteriorPreviewGeometry
    {
        public const float WorkClearance = FurnitureNavigation.DefaultClearance + .025f;
        private const float WallGap = .06f;

        public static MissionMapDocument Create(string preset, string roomId, string title, int size)
        {
            var document = new MissionMapDocument(new JObject {
                ["mission"] = new JObject { ["missionId"] = preset, ["title"] = title },
                ["map"] = new JObject { ["width"] = size, ["height"] = size },
                ["stages"] = new JArray(new JObject { ["stageId"] = roomId,
                    ["cells"] = new JArray(RoomArtLayouts.Cells(size, size).Select(c => new JObject { ["x"] = c.x, ["y"] = c.y })) }),
                ["transitions"] = new JArray(), ["instances"] = new JArray()
            }.ToString());
            document.PutType("interior-stop", "Work position", "ACTOR_DESTINATION", .2, .2);
            return document;
        }

        public static RoomArtPlacement AlongWall(MissionMapDocument document, string roomId, RoomArtAssetCatalog catalog,
            RoomArtPropLibrary library, string prefab, string id, string label, Vector2 wall, int facing,
            float tangentOffset = 0, float maxWidth = .67f)
        {
            var (asset, footprint, scale) = Measure(catalog, library, prefab, maxWidth, .32f);
            var inward = -Vector2FromFacing(facing);
            var center = wall + inward * (WallGap + footprint.y / 2);
            var approach = wall + inward * (WallGap + footprint.y + WorkClearance) +
                new Vector2(inward.y, -inward.x) * tangentOffset;
            var prop = Place(document, roomId, id, label, asset, footprint, scale, center, (facing + 180) % 360);
            document.PutMarker(id + "-use", "Use " + label, "interior-stop", roomId, approach.x, approach.y, facing);
            document.LinkFurniture(id + "-use", id);
            return prop;
        }

        public static RoomArtPlacement Feature(MissionMapDocument document, string roomId, RoomArtAssetCatalog catalog,
            RoomArtPropLibrary library, string prefab, string id, string label, Vector2 position, float width, float depth)
        {
            var (asset, footprint, scale) = Measure(catalog, library, prefab, width, depth);
            return Place(document, roomId, id, label, asset, footprint, scale, position, 0);
        }

        private static Vector2 Vector2FromFacing(int facing)
        {
            switch (facing) {
                case 0: return Vector2.down;
                case 90: return Vector2.right;
                case 180: return Vector2.up;
                default: return Vector2.left;
            }
        }

        private static (RoomArtAsset Asset, Vector2 Footprint, float Scale) Measure(RoomArtAssetCatalog catalog,
            RoomArtPropLibrary library, string prefab, float width, float depth)
        {
            var asset = catalog.assets.Single(a => a.id.EndsWith("/" + prefab + ".prefab", StringComparison.Ordinal));
            var model = library.Build(asset);
            try {
                var bounds = RoomArtPropLibrary.Bounds(model).size;
                const float cell = RoomArtTopology.CellSize;
                float scale = Mathf.Min(1, width * cell / bounds.x, depth * cell / bounds.z);
                return (asset, new Vector2(bounds.x, bounds.z) * (scale / cell), scale);
            } finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        private static RoomArtPlacement Place(MissionMapDocument document, string roomId, string id, string label,
            RoomArtAsset asset, Vector2 footprint, float scale, Vector2 center, int facing)
        {
            document.PutType(id, label, "FURNITURE", footprint.x, footprint.y);
            document.PutMarker(id, label, id, roomId, center.x, center.y, facing);
            return new RoomArtPlacement { id = id, assetId = asset.id, scale = scale, yaw = facing,
                position = DestinationActorMotion.World(center) };
        }

        public static FurnitureNavigation.Obstacle[] NavigationObstacles(MissionMapDocument document, string roomId, float side, int size)
        {
            var furniture = FurnitureNavigation.Furniture(document, roomId);
            if (side == size) return furniture;
            float strip = size - side;
            float center = side + strip / 2;
            return furniture.Concat(new[] {
                new FurnitureNavigation.Obstacle(new Vector2(center, size / 2f), new Vector2(strip, size), 0),
                new FurnitureNavigation.Obstacle(new Vector2(size / 2f, center), new Vector2(size, strip), 0)
            }).ToArray();
        }

        public static (Vector2 Position, float Facing)[] Stations(MissionMapDocument document) =>
            document.Markers.Where(marker => marker["furnitureMarkerId"] != null)
                .Select(marker => (new Vector2((float)marker["x"], (float)marker["y"]), (float)marker["facing"])).ToArray();
    }
}
