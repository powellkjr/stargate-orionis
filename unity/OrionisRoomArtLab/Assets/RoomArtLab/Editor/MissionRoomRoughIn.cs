using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Orionis.RoomArtLab
{
    public static class MissionRoomRoughIn
    {
        public static string SourcePath(MissionMapDocument document)
        {
            string id = (string)document.Root["mission"]?["missionId"];
            if (string.IsNullOrEmpty(id) || !Regex.IsMatch(id, "^[A-Za-z0-9_-]+$")) return null;
            return Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/map-presentation", id + ".json");
        }
        public static bool Available(MissionMapDocument document)
        {
            var path = SourcePath(document); return path != null && File.Exists(path);
        }
        public static int Apply(MissionMapDocument document)
        {
            var path = SourcePath(document);
            if (path == null || !File.Exists(path)) throw new InvalidOperationException("No room sketch is authored for this mission.");
            var rough = JObject.Parse(File.ReadAllText(path));
            if ((int?)rough["version"] != 1) throw new InvalidDataException("Unsupported room sketch version.");
            foreach (var type in rough["markerTypes"].OfType<JObject>())
                if (!document.Types.Any(t => (string)t["id"] == (string)type["id"]))
                    document.PutType((string)type["id"], (string)type["label"], (string)type["kind"], (double)type["width"], (double)type["depth"]);
            int added = 0; var linked = new System.Collections.Generic.List<JObject>();
            foreach (var marker in rough["markers"].OfType<JObject>()) {
                if (document.Markers.Any(m => (string)m["id"] == (string)marker["id"])) continue;
                var room = document.Rooms.OfType<JObject>().FirstOrDefault(r => (string)r["stageId"] == (string)marker["stageId"]);
                if (room == null) continue; // An author may have removed a source room in this draft.
                var type = document.Types.Single(t => (string)t["id"] == (string)marker["typeId"]);
                if (!MissionMapDocument.MarkerFits(room, marker, type)) throw new InvalidOperationException("Sketch no longer fits edited room: " + (string)marker["id"] + ". Resize/reposition its markers in the original footprint first.");
                document.PutMarker((string)marker["id"], (string)marker["label"], (string)marker["typeId"], (string)marker["stageId"],
                    (double)marker["x"], (double)marker["y"], (double)marker["facing"], (string)marker["instanceId"]); added++; linked.Add(marker);
            }
            foreach (var marker in linked.Where(m => m["furnitureMarkerId"] != null)) document.LinkFurniture((string)marker["id"], (string)marker["furnitureMarkerId"]);
            return added;
        }
    }
}
