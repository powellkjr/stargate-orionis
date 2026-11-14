using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Orionis.RoomArtLab
{
    // Edit the original JSON tree, not a partial DTO: unowned gameplay fields survive.
    public sealed class MissionMapDocument
    {
        public JObject Root { get; private set; }
        public JArray Rooms => (JArray)Root["stages"];
        public JArray Doors => (JArray)Root["transitions"];
        public JArray Instances => (JArray)Root["instances"];
        public JObject Presentation => Root["mapPresentation"] as JObject;
        public IEnumerable<JObject> Types => (Presentation?["markerTypes"] as JArray ?? new JArray()).OfType<JObject>();
        public IEnumerable<JObject> Markers => (Presentation?["markers"] as JArray ?? new JArray()).OfType<JObject>();
        public IEnumerable<JObject> Anchors => (Presentation?["doorAnchors"] as JArray ?? new JArray()).OfType<JObject>();
        public string Text => Root.ToString(Formatting.Indented) + "\n";
        public MissionMapDocument(string text)
        {
            using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                Root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            foreach (var field in new[] { "stages", "transitions", "instances" })
                if (!(Root[field] is JArray)) throw new InvalidDataException("Expected authored mission array: " + field);
            if (!(Root["map"] is JObject) || !(Root["mission"] is JObject))
                throw new InvalidDataException("Load an authored Offworld mission, not a semantic Draft or campaign save.");
            if (Root["mapPresentation"] != null && (!(Root["mapPresentation"] is JObject) || (int?)Root["mapPresentation"]["version"] != 1))
                throw new InvalidDataException("Unsupported mapPresentation version; the file has not been changed.");
        }
        public JObject Room(string id) => Rooms.OfType<JObject>().Single(r => (string)r["stageId"] == id);
        public JObject Door(string id) => Doors.OfType<JObject>().Single(r => (string)r["transitionId"] == id);
        public static string Id(JToken row, string key) => (string)row?[key] ?? "";
        public static (int x, int y, int width, int height) Bounds(JObject room)
        {
            var cells = room["cells"].OfType<JObject>().ToArray();
            int x = cells.Min(c => (int)c["x"]), y = cells.Min(c => (int)c["y"]);
            return (x, y, cells.Max(c => (int)c["x"]) - x + 1, cells.Max(c => (int)c["y"]) - y + 1);
        }
        public static bool Contains(JObject room, double x, double y) => room["cells"].Any(c =>
            (int)c["x"] == Math.Floor(x) && (int)c["y"] == Math.Floor(y));
        private JObject Metadata()
        {
            if (Presentation == null) Root["mapPresentation"] = new JObject {
                ["version"] = 1, ["markerTypes"] = new JArray(), ["markers"] = new JArray(), ["doorAnchors"] = new JArray()
            };
            return Presentation;
        }
        private static void RequireId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException("Enter a stable, nonempty ID.");
        }
        private void Dependency(string group, string id)
        {
            if (!(Root["archetypeDependencies"] is JObject)) Root["archetypeDependencies"] = new JObject();
            var deps = (JObject)Root["archetypeDependencies"];
            if (!(deps[group] is JArray)) deps[group] = new JArray();
            if (!deps[group].Values<string>().Contains(id)) ((JArray)deps[group]).Add(id);
        }
        public void AddRoom(string id, string archetype, int x, int y, int width, int height)
        {
            RequireId(id);
            if (Rooms.Any(r => (string)r["stageId"] == id)) throw new InvalidOperationException("Room ID already exists.");
            var room = new JObject { ["stageId"] = id, ["archetypeId"] = archetype,
                ["initialVisibility"] = "HIDDEN", ["initialSecurityState"] = "UNKNOWN", ["knownShapeAtStart"] = false,
                ["cells"] = new JArray(), ["instanceIds"] = new JArray(), ["observationIds"] = new JArray(),
                ["interactionTargetIds"] = new JArray(), ["incidentIds"] = new JArray() };
            SetRectangle(room, x, y, width, height); Rooms.Add(room); Dependency("stage", archetype);
        }
        private void SetRectangle(JObject room, int x, int y, int width, int height)
        {
            if (width < 1 || height < 1 || (long)width * height > 65536 || x < 0 || y < 0 ||
                (long)x + width > (int)Root["map"]["width"] || (long)y + height > (int)Root["map"]["height"])
                throw new InvalidOperationException("Room must fit inside the map with positive dimensions (at most 65,536 edited cells).");
            if (Rooms.OfType<JObject>().Where(r => !ReferenceEquals(r, room)).Any(r => r["cells"].Any(c =>
                (int)c["x"] >= x && (int)c["x"] < x + width && (int)c["y"] >= y && (int)c["y"] < y + height)))
                throw new InvalidOperationException("Rooms cannot overlap.");
            var cells = new JArray();
            for (int yy = y; yy < y + height; yy++) for (int xx = x; xx < x + width; xx++)
                cells.Add(new JObject { ["x"] = xx, ["y"] = yy });
            room["cells"] = cells;
        }
        public void ResizeRoom(string id, int x, int y, int width, int height)
        {
            var room = Room(id); var before = Bounds(room);
            int dx = x - before.x, dy = y - before.y;
            if (width == before.width && height == before.height) {
                var cells = (JArray)room["cells"].DeepClone();
                foreach (var c in cells) { c["x"] = (int)c["x"] + dx; c["y"] = (int)c["y"] + dy; }
                if (cells.Any(c => (int)c["x"] < 0 || (int)c["y"] < 0 || (int)c["x"] >= (int)Root["map"]["width"] || (int)c["y"] >= (int)Root["map"]["height"]) ||
                    Rooms.OfType<JObject>().Where(r => !ReferenceEquals(r, room)).Any(r => r["cells"].Any(c => cells.Any(n => (int)n["x"] == (int)c["x"] && (int)n["y"] == (int)c["y"]))))
                    throw new InvalidOperationException("Moved room must stay within the map without overlapping another room.");
                room["cells"] = cells;
            } else SetRectangle(room, x, y, width, height);
            foreach (var instance in Instances.OfType<JObject>().Where(i => (string)i["stageId"] == id && i["mapPosition"] is JObject)) {
                instance["mapPosition"]["x"] = (double)instance["mapPosition"]["x"] + dx;
                instance["mapPosition"]["y"] = (double)instance["mapPosition"]["y"] + dy;
            }
            foreach (var anchor in Anchors) {
                var door = Door((string)anchor["transitionId"]);
                foreach (var end in new[] { ("fromStageId", "fromCell"), ("toStageId", "toCell") })
                    if ((string)door[end.Item1] == id) {
                        anchor[end.Item2]["x"] = (int)anchor[end.Item2]["x"] + dx;
                        anchor[end.Item2]["y"] = (int)anchor[end.Item2]["y"] + dy;
                    }
            }
            // Marker coordinates are room-local, so moving a room carries its markers.
        }
        private IEnumerable<string> References(string id, JToken excluded)
        {
            return Root.Descendants().OfType<JValue>().Where(v => v.Type == JTokenType.String && (string)v == id &&
                !v.Ancestors().Contains(excluded) && !v.Ancestors().Contains(Presentation)).Select(v => v.Path);
        }
        public void RemoveRoom(string id)
        {
            var room = Room(id); var references = References(id, room).ToArray();
            if (references.Length > 0) throw new InvalidOperationException("Room is referenced; remove/reassign these authored links first:\n" + string.Join("\n", references.Take(12)));
            foreach (var marker in Markers.Where(m => (string)m["stageId"] == id).ToArray()) marker.Remove();
            room.Remove();
        }
        public static readonly string[] Directions = { "NORTH", "EAST", "SOUTH", "WEST" };
        public static (int x, int y) Delta(string direction)
        {
            switch (direction) { case "NORTH": return (0, -1); case "EAST": return (1, 0); case "SOUTH": return (0, 1); case "WEST": return (-1, 0); default: throw new InvalidOperationException("Unknown direction."); }
        }
        public IEnumerable<JObject> Boundaries(string fromId, string toId, string direction)
        {
            var delta = Delta(direction); var to = Room(toId);
            foreach (var cell in Room(fromId)["cells"]) {
                int x = (int)cell["x"], y = (int)cell["y"];
                if (Contains(to, x + delta.x, y + delta.y)) yield return new JObject {
                    ["fromCell"] = cell.DeepClone(), ["toCell"] = new JObject { ["x"] = x + delta.x, ["y"] = y + delta.y }
                };
            }
        }
        public void SetDoor(string id, string archetype, string fromId, string toId, string direction, int boundary = 0)
        {
            RequireId(id);
            if (fromId == toId) throw new InvalidOperationException("A door must connect two different rooms.");
            var edges = Boundaries(fromId, toId, direction).ToArray();
            if (boundary < 0 || boundary >= edges.Length) throw new InvalidOperationException("Rooms must share an edge in the selected direction.");
            var door = Doors.OfType<JObject>().SingleOrDefault(d => (string)d["transitionId"] == id);
            if (door == null) { door = new JObject { ["transitionId"] = id, ["archetypeId"] = archetype }; Doors.Add(door); Dependency("transition", archetype); }
            door["fromStageId"] = fromId; door["toStageId"] = toId; door["directionFrom"] = direction;
            door["directionTo"] = Directions[(Array.IndexOf(Directions, direction) + 2) % 4];
            var metadata = Metadata();
            foreach (var old in Anchors.Where(a => (string)a["transitionId"] == id).ToArray()) old.Remove();
            var anchor = edges[boundary]; anchor["transitionId"] = id; ((JArray)metadata["doorAnchors"]).Add(anchor);
        }
        public void RemoveDoor(string id)
        {
            var door = Door(id); var references = References(id, door).ToArray();
            if (references.Length > 0) throw new InvalidOperationException("Door is referenced by authored content:\n" + string.Join("\n", references.Take(12)));
            foreach (var a in Anchors.Where(a => (string)a["transitionId"] == id).ToArray()) a.Remove();
            door.Remove();
        }
        public void PutType(string id, string label, string kind, double width, double depth)
        {
            RequireId(id);
            if (kind != "ACTOR_DESTINATION" && kind != "FURNITURE") throw new InvalidOperationException("Unknown marker kind.");
            if (string.IsNullOrWhiteSpace(label) || !Finite(width) || !Finite(depth) || width <= 0 || depth <= 0)
                throw new InvalidOperationException("Types need a name and positive finite width/depth in map cells.");
            var metadata = Metadata(); var type = Types.SingleOrDefault(t => (string)t["id"] == id);
            if (type == null) { type = new JObject { ["id"] = id }; ((JArray)metadata["markerTypes"]).Add(type); }
            type["label"] = label; type["kind"] = kind; type["width"] = width; type["depth"] = depth;
        }
        public void RemoveType(string id)
        {
            if (Markers.Any(m => (string)m["typeId"] == id)) throw new InvalidOperationException("Reassign/remove markers using this type first.");
            Types.Single(t => (string)t["id"] == id).Remove();
        }
        public void PutMarker(string id, string label, string typeId, string stageId, double x, double y, double facing, string instanceId = null)
        {
            RequireId(id); var room = Room(stageId);
            if (!Types.Any(t => (string)t["id"] == typeId)) throw new InvalidOperationException("Select an existing marker type.");
            if (!Finite(x) || !Finite(y) || !Finite(facing)) throw new InvalidOperationException("Marker coordinates/facing must be finite.");
            if (!string.IsNullOrEmpty(instanceId) && !Instances.Any(i => (string)i["instanceId"] == instanceId && (string)i["stageId"] == stageId))
                throw new InvalidOperationException("The bound instance must belong to the marker's room.");
            var bounds = Bounds(room);
            if (!Contains(room, bounds.x + x, bounds.y + y)) throw new InvalidOperationException("Marker center must be inside its room.");
            var metadata = Metadata(); var marker = Markers.SingleOrDefault(m => (string)m["id"] == id);
            if (marker == null) { marker = new JObject { ["id"] = id }; ((JArray)metadata["markers"]).Add(marker); }
            marker["label"] = label; marker["typeId"] = typeId; marker["stageId"] = stageId;
            marker["x"] = x; marker["y"] = y; marker["facing"] = ((facing % 360) + 360) % 360;
            if (string.IsNullOrEmpty(instanceId)) marker.Remove("instanceId"); else marker["instanceId"] = instanceId;
        }
        public static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        public void LinkFurniture(string markerId, string furnitureId)
        {
            var marker = Markers.Single(m => (string)m["id"] == markerId);
            if (string.IsNullOrEmpty(furnitureId)) { marker.Remove("furnitureMarkerId"); return; }
            var target = Markers.FirstOrDefault(m => (string)m["id"] == furnitureId);
            if (target == null || (string)target["stageId"] != (string)marker["stageId"] ||
                !Types.Any(t => (string)t["id"] == (string)target["typeId"] && (string)t["kind"] == "FURNITURE") ||
                !Types.Any(t => (string)t["id"] == (string)marker["typeId"] && (string)t["kind"] == "ACTOR_DESTINATION"))
                throw new InvalidOperationException("An actor approach must link to a furniture marker in the same room.");
            marker["furnitureMarkerId"] = furnitureId;
        }
        public void RemoveMarker(string id)
        {
            if (Markers.Any(m => (string)m["furnitureMarkerId"] == id)) throw new InvalidOperationException("Clear or reassign the interaction positions linked to this furniture first.");
            Markers.Single(m => (string)m["id"] == id).Remove();
        }
        public static bool MarkerFits(JObject room, JObject marker, JObject type)
        {
            var b = Bounds(room); double x = b.x + (double)marker["x"], y = b.y + (double)marker["y"];
            double a = (double)marker["facing"] * Math.PI / 180, w = (double)type["width"] / 2, d = (double)type["depth"] / 2;
            // A rotated footprint must be covered by the union of room cells, including concave rooms.
            for (int yy = b.y; yy < b.y + b.height; yy++) for (int xx = b.x; xx < b.x + b.width; xx++) {
                if (Contains(room, xx, yy)) continue;
                if (RectOverlaps(x, y, w, d, a, xx + .5, yy + .5)) return false;
            }
            double ex = Math.Abs(Math.Cos(a)) * w + Math.Abs(Math.Sin(a)) * d;
            double ey = Math.Abs(Math.Sin(a)) * w + Math.Abs(Math.Cos(a)) * d;
            return x - ex >= b.x - 1e-6 && y - ey >= b.y - 1e-6 && x + ex <= b.x + b.width + 1e-6 && y + ey <= b.y + b.height + 1e-6;
        }
        private static bool RectOverlaps(double x, double y, double w, double d, double a, double cx, double cy)
        {
            double c = Math.Cos(a), s = Math.Sin(a), dx = cx - x, dy = cy - y;
            const double epsilon = 1e-6;
            return Math.Abs(dx) < Math.Abs(c) * w + Math.Abs(s) * d + .5 - epsilon &&
                Math.Abs(dy) < Math.Abs(s) * w + Math.Abs(c) * d + .5 - epsilon &&
                Math.Abs(dx * c + dy * s) < w + .5 * (Math.Abs(c) + Math.Abs(s)) - epsilon &&
                Math.Abs(-dx * s + dy * c) < d + .5 * (Math.Abs(c) + Math.Abs(s)) - epsilon;
        }
        public void Save(string path, string expectedText, Action<string> validateFile)
        {
            // Validate the draft before replacing anything; refuse stale writes to the loaded source.
            var original = File.Exists(path) ? File.ReadAllText(path) : null;
            if (expectedText != null && original != expectedText) throw new IOException("File changed since Load/Save. Load the newer file or Save As another name.");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(temporary, Text, new System.Text.UTF8Encoding(false)); validateFile(temporary);
                if ((File.Exists(path) ? File.ReadAllText(path) : null) != original) throw new IOException("Destination changed during validation. Save cancelled.");
                if (original == null) File.Move(temporary, path);
                else File.Replace(temporary, path, path + ".map-editor.bak");
            } finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
