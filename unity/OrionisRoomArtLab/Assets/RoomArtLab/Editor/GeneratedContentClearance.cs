using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    // Uses the same clearance and continuous route checks as the movement lab.
    // Missing furniture data is reported, never replaced with invented blockers.
    public static class GeneratedContentClearance
    {
        public static JObject Check(JObject binding)
        {
            var errors = new JArray(); int checkedRoutes = 0, furnitureCount = 0, actorCount = 0;
            if ((string)binding?["status"] != "READY_FOR_CLEARANCE")
                return new JObject { ["status"] = "BLOCKED", ["diagnostics"] = new JArray("Content compatibility must pass first.") };
            var doc = new MissionMapDocument(binding["mission"].ToString());
            foreach (JObject room in doc.Rooms) {
                string id = (string)room["stageId"]; var bounds = MissionMapDocument.Bounds(room);
                var origin = new Vector2(bounds.x, bounds.y);
                var cells = room["cells"].Select(c => new Vector2Int((int)c["x"] - bounds.x, (int)c["y"] - bounds.y)).ToArray();
                var furniture = FurnitureNavigation.Furniture(doc, id); furnitureCount += furniture.Length;
                var nav = new FurnitureNavigation(cells, furniture);
                var doors = new List<Vector2>();
                foreach (var edge in doc.Doors) {
                    bool from = (string)edge["fromStageId"] == id;
                    if (!from && (string)edge["toStageId"] != id) continue;
                    var anchor = doc.Anchors.Single(a => (string)a["transitionId"] == (string)edge["transitionId"]);
                    var c = anchor[from ? "fromCell" : "toCell"];
                    doors.Add(new Vector2((float)c["x"] + .5f, (float)c["y"] + .5f) - origin);
                }
                var actors = binding["instances"].Where(i => (string)i["stageId"] == id && (string)i["kind"] == "PERSON")
                    .Select(i => (id: (string)i["instanceId"], point: new Vector2((float)i["position"]["x"], (float)i["position"]["y"]) - origin)).ToArray();
                actorCount += actors.Length;
                for (int a = 0; a < actors.Length; a++) for (int b = a + 1; b < actors.Length; b++)
                    if (Vector2.Distance(actors[a].point, actors[b].point) < ActorAvoidance.Separation)
                        errors.Add(id + ": actor overlap " + actors[a].id + " / " + actors[b].id);
                foreach (var point in doors) if (!nav.CanStand(point)) errors.Add(id + ": door approach blocked by furniture or wall clearance.");
                var destinations = doc.Markers.Where(m => (string)m["stageId"] == id && doc.Types.Any(t => (string)t["id"] == (string)m["typeId"] && (string)t["kind"] == "ACTOR_DESTINATION"))
                    .Select(m => (id: (string)m["id"], point: new Vector2((float)m["x"], (float)m["y"]))).Concat(actors)
                    .Concat((binding["optionalDestinations"] as JArray ?? new JArray()).Where(p => (string)p["stageId"] == id)
                        .Select(p => (id: (string)p["id"], point: new Vector2((float)p["position"]["x"], (float)p["position"]["y"]) - origin))).ToArray();
                Vector2 start = doors.Count > 0 ? doors[0] : (Vector2)cells[0] + Vector2.one * .5f;
                foreach (var target in destinations.Concat(doors.Select((p, i) => (id: "door " + i, point: p)))) {
                    try {
                        // Other parked actors are physical obstacles; exclude the
                        // actor occupying its own conversation destination.
                        var obstacles = furniture.Concat(actors.Where(a => a.id != target.id).Select(a =>
                            new FurnitureNavigation.Obstacle(a.point, Vector2.one * FurnitureNavigation.DefaultClearance * 2, 0)));
                        new FurnitureNavigation(cells, obstacles).Plan(start, target.point); checkedRoutes++;
                    } catch (Exception exception) { errors.Add(id + " / " + target.id + ": " + exception.Message); }
                }
            }
            return new JObject { ["status"] = errors.Count == 0 ? "PASSED" : "BLOCKED", ["diagnostics"] = errors,
                ["routes"] = checkedRoutes, ["furniture"] = furnitureCount, ["actors"] = actorCount,
                ["notes"] = new JArray("Static clearance only; dynamic party traffic remains a gameplay acceptance check.",
                    furnitureCount == 0 ? "Source has no furniture footprints. Unspecified game furnishings are not certified." : "Only source-authored furniture footprints are checked.") };
        }
    }
}
