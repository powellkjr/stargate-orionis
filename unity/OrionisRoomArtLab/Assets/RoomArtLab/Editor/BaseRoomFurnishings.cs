using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public static class BaseRoomFurnishings
    {
        private static readonly (string Label, string Prefab) Rack = ("Storage rack", "storage-rack__military");
        private static readonly (string Label, string Prefab) Crate = ("Cargo container", "cargo-container__military");
        private static readonly (string Label, string Prefab) Shelf = ("Shelving", "SM_Gen_Prop_Shelf_01");
        private static readonly (string Label, string Prefab) Desk = ("Console desk", "scientific-workstation__science");
        private static readonly (string Label, string Prefab) Terminal = ("Data terminal", "data-processing-terminal__science");
        private static readonly (string Label, string Prefab) Console = ("Control console", "research-console__science");
        private static readonly (string Label, string Prefab) Cabinet = ("Equipment cabinet", "scientific-equipment-cabinet__science");
        private static readonly (string Label, string Prefab) Tools = ("Tool rack", "instrument-rack__science");
        private static readonly (string Label, string Prefab) Bench = ("Work bench", "fabrication-workbench__military");
        private static readonly (string Label, string Prefab) Inspection = ("Inspection table", "inspection-table__military");
        private static readonly (string Label, string Prefab) Scanner = ("Cargo scanner", "cargo-scanner__military");
        private static readonly (string Label, string Prefab) Analyzer = ("Specimen analyzer", "specimen-analyzer__science");
        private static readonly (string Label, string Prefab) Samples = ("Specimen cabinet", "specimen-storage-cabinet__science");
        private static readonly (string Label, string Prefab) LabTable = ("Analysis table", "analysis-table__science");
        private static readonly (string Label, string Prefab) Tester = ("Materials tester", "materials-tester__science");
        private static readonly (string Label, string Prefab) Power = ("Power apparatus", "energy-research-apparatus__science");
        private static readonly (string Label, string Prefab) Bed = ("Bed", "medical-bed__utilitarian");
        private static readonly (string Label, string Prefab) Seat = ("Seat", "SM_Gen_Prop_Chair_01");
        private static readonly (string Label, string Prefab) Table = ("Table", "SM_Gen_Prop_Table_01");
        private static readonly (string Label, string Prefab) Rations = ("Ration sacks", "SM_Gen_Prop_Sack_Stack_01");
        private static readonly (string Label, string Prefab) Drum = ("Material drum", "SM_Gen_Prop_Barrel_Metal_01");

        // Presentation choices only. Room definitions, staffing and services live in the canonical catalog.
        private static readonly Dictionary<string, (string Label, string Prefab)[]> StationsByRoom = new() {
            ["analysis"] = new[] { Analyzer, ("Chemical analysis station", "chemical-analysis-station__science"), Desk, LabTable, Inspection, Samples, Tester, Tools },
            ["containment"] = new[] { Samples, ("Containment chamber", "scanning-chamber__science"), Samples, Inspection, Cabinet, Terminal, Crate, Cabinet },
            ["data_storage"] = new[] { Terminal, Terminal, Cabinet, Desk, Console, Shelf, Terminal, Cabinet },
            ["equipment_storage"] = new[] { Rack, Cabinet, Rack, Inspection, Crate, Rack, Crate, Tools },
            ["holding"] = new[] { Seat, Seat, Terminal, Bed, Table, Cabinet, Seat, Seat },
            ["infirmary"] = new[] { Bed, Analyzer, Bed, ("Sample bench", "sample-preparation-bench__science"), Bed, Samples, Desk, Cabinet },
            ["living_quarters"] = new[] { Bed, Bed, Bed, Table, Table, Seat, Shelf, Seat },
            ["maintenance"] = new[] { Tools, Bench, Power, Inspection, Bench, Cabinet, Rack, Terminal },
            ["material_storage"] = new[] { Rack, Crate, Rack, Drum, Inspection, Drum, Rack, Crate },
            ["generator"] = new[] { Power, Console, Power, Bench, Power, Tools, Cabinet, Terminal },
            ["ration_storage"] = new[] { Shelf, Rations, Shelf, Table, Rations, Crate, Shelf, Rations },
            ["research"] = new[] { Console, Desk, ("Experimental apparatus", "experimental-apparatus__science"), LabTable, ("Artifact pedestal", "artifact-examination-pedestal__science"), Tools, Cabinet, Terminal },
            ["response_room"] = new[] { Desk, Console, Cabinet, Table, Seat, Rack, Terminal, Seat },
            ["supply_storage"] = new[] { Rack, Crate, Rack, Inspection, Crate, Rack, Crate, Shelf },
            ["tech_platform"] = new[] { Tester, ("Experimental apparatus", "experimental-apparatus__science"), Power, LabTable, Bench, Tools, Cabinet, Terminal },
            ["workshop"] = new[] { Bench, Tester, Bench, Inspection, Bench, Tools, Rack, Cabinet },
            ["ready_room"] = new[] { Cabinet, Console, Cabinet, Table, Seat, Rack, Crate, Seat },
            ["warehouse"] = new[] { Rack, Scanner, Rack, Inspection, Crate, Rack, Crate, Rack },
            ["communications"] = new[] { Desk, Console, Desk, Terminal, Console, Cabinet, Terminal, Cabinet },
            ["gate_room"] = new[] { Console, Terminal, Desk, Inspection, Crate, Tools, Cabinet, Terminal },
            ["cultural_platform"] = new[] { Seat, ("Display plinth", "SM_Gen_Prop_Plinth_01"), Seat, Table, Table, Seat, Seat, ("Display plinth", "SM_Gen_Prop_Plinth_01") }
        };

        public static float Side(RoomArtDefinition room) => room.id == "hallway" ? .5f :
            room.width == 1 ? ReceivingInteriorPreview.InteriorSide : room.width;

        public static MissionMapDocument Build(RoomArtDefinition room, RoomArtAssetCatalog catalog, out RoomArtPlacement[] furnishings)
        {
            if (room.id == ReceivingInteriorPreview.RoomId) return ReceivingInteriorPreview.Build(catalog, out furnishings);
            float side = Side(room);
            var document = InteriorPreviewGeometry.Create("lab-base-interior", room.id, room.name + " · furnished interior", Mathf.CeilToInt(side));
            using var props = new RoomArtPropLibrary();
            document.PutMarker("west-door", "West entry", "interior-stop", room.id, .15f, side / 2, 270);
            document.PutMarker("east-door", "East entry", "interior-stop", room.id, side - .15f, side / 2, 90);
            if (room.id == "hallway") {
                var light = InteriorPreviewGeometry.Feature(document, room.id, catalog, props, "SM_Gen_Prop_Light_Wall_01",
                    "hall-light", "Wall light", new Vector2(.25f, .035f), .16f, .045f);
                light.position += Vector3.up * 1.35f;
                furnishings = new[] { light };
                return document;
            }

            var slots = new[] {
                (new Vector2(side * .196f, 0), 0, .14f), (new Vector2(side / 2, 0), 0, 0f), (new Vector2(side * .804f, 0), 0, -.12f),
                (new Vector2(side * (room.id == "cultural_platform" ? .36f : .26f), side), 180, 0f), (new Vector2(side * .744f, side), 180, 0f),
                (new Vector2(0, side * .304f), 270, 0f), (new Vector2(side, side * .304f), 90, 0f),
                (new Vector2(0, side * .712f), 270, 0f)
            };
            var layout = new List<RoomArtPlacement>();
            var choices = StationsByRoom[room.id];
            for (int index = 0; index < slots.Length; index++) {
                var (wall, facing, offset) = slots[index];
                var (label, prefab) = choices[index];
                if (choices.Count(item => item.Label == label) > 1) label += " " + (index + 1);
                layout.Add(InteriorPreviewGeometry.AlongWall(document, room.id, catalog, props, prefab, $"station-{index + 1}",
                    label, wall, facing, offset, room.id == "cultural_platform" ? .50f : .67f));
            }
            if (room.id == "gate_room")
                layout.Add(InteriorPreviewGeometry.Feature(document, room.id, catalog, props, "stargate-platform__concept-01",
                    "gate-feature", "Stargate", new Vector2(side / 2, side * .44f), 1.38f, .65f));
            if (room.id == "cultural_platform")
                layout.Add(InteriorPreviewGeometry.Feature(document, room.id, catalog, props, "SM_Gen_Prop_Statue_01",
                    "display-feature", "Central display", new Vector2(side / 2, side / 2), .26f, .26f));
            furnishings = layout.ToArray();
            return document;
        }
    }
}
