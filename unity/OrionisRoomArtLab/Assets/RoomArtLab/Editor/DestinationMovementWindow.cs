using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public sealed class DestinationMovementWindow : EditorWindow
    {
        private sealed class Actor : IDisposable
        {
            public string Name, DestinationId;
            public DestinationActorMotion Motion;
            public DestinationActorVisual Visual;
            public void Dispose() => Visual?.Dispose();
        }
        [SerializeField] private string snapshot, roomId;
        [SerializeField] private bool receivingInterior;
        [SerializeField] private string furnishedRoomId;
        private float interiorSide;
        private RoomArtDefinition[] furnishedRooms;
        private bool Furnished => !string.IsNullOrEmpty(furnishedRoomId);
        private MissionMapDocument document;
        private RoomArtPreview preview;
        private ReceivingShift receivingShift;
        private readonly List<Actor> actors = new List<Actor>();
        private readonly SharedMarkerGathering gathering = new SharedMarkerGathering();
        private int primaryActor = -1;
        private float refillTime;
        private Vector2Int[] cells;
        private FurnitureNavigation.Obstacle[] furniture = Array.Empty<FurnitureNavigation.Obstacle>();
        private FurnitureNavigation navigation;
        private int selectedActor, selectedMarker, sequence;
        private Vector2 scroll;
        private float speed = .4f, turnSpeed = 180, startX = .5f, startY = .5f, startFacing;
        private bool paused, placeStart, orbiting;
        private string error;
        private double previousTime;
        private JObject Room => document?.Rooms.OfType<JObject>().FirstOrDefault(r => (string)r["stageId"] == roomId);
        private JObject[] Destinations => document == null ? Array.Empty<JObject>() : document.Markers.Where(m =>
            (string)m["stageId"] == roomId && document.Types.Any(t => (string)t["id"] == (string)m["typeId"] && (string)t["kind"] == "ACTOR_DESTINATION")).ToArray();
        private Actor Selected => actors.Count == 0 ? null : actors[Mathf.Clamp(selectedActor, 0, actors.Count - 1)];
        [MenuItem("Orionis/Art/Destination Movement Test")]
        public static void Open()
        {
            var window = GetWindow<DestinationMovementWindow>("Destination Movement Test");
            if (window.document == null) window.LoadDemo(); window.Show(); window.Focus();
        }
        public static void OpenSnapshot(string json, string stageId, string markerId = null)
        {
            var window = GetWindow<DestinationMovementWindow>("Destination Movement Test");
            window.LoadSnapshot(json, stageId, markerId); window.Show(); window.Focus();
        }
        public static void OpenFurnishedInterior(string roomId)
        {
            var window = GetWindow<DestinationMovementWindow>("Destination Movement Test");
            window.Try(() => window.LoadFurnishedInterior(roomId)); window.Show(); window.Focus();
        }
        public static void OpenReceivingInterior() => OpenFurnishedInterior(ReceivingInteriorPreview.RoomId);
        private void OnEnable()
        {
            titleContent = new GUIContent("Destination Movement Test");
            minSize = new Vector2(1100, 700); preview = new RoomArtPreview(); previousTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            if (Furnished) Try(() => LoadFurnishedInterior(furnishedRoomId));
            else if (receivingInterior) Try(LoadReceivingInterior);
            else if (!string.IsNullOrEmpty(snapshot)) LoadSnapshot(snapshot, roomId);
        }
        private void OnDisable()
        {
            EditorApplication.update -= Tick; ClearActors(); preview?.Dispose(); preview = null;
        }
        private void ClearActors() { receivingShift = null; gathering.Clear(); primaryActor = -1; foreach (var actor in actors) actor.Dispose(); actors.Clear(); selectedActor = sequence = 0; }
        public void LoadSnapshot(string json, string stageId = null, string markerId = null)
        {
            try {
                var next = new MissionMapDocument(json);
                string nextRoom = next.Rooms.Any(r => (string)r["stageId"] == stageId) ? stageId : (string)next.Rooms.First["stageId"];
                receivingInterior = false;
                furnishedRoomId = null;
                document = next; snapshot = next.Text; roomId = nextRoom; error = null; RebuildRoom();
                selectedMarker = Math.Max(0, Array.FindIndex(Destinations, m => (string)m["id"] == markerId));
            } catch (Exception ex) { error = ex.Message; }
        }
        public void LoadReceivingInterior() => LoadFurnishedInterior(ReceivingInteriorPreview.RoomId);
        public void LoadFurnishedInterior(string targetRoom) => LoadFurnishedInterior(targetRoom, false);
        private void LoadFurnishedInterior(string targetRoom, bool passing)
        {
            var catalog = RoomArtAssetCatalog.Load();
            furnishedRooms = RoomArtCatalog.Load().rooms;
            var definition = furnishedRooms.Single(room => room.id == targetRoom);
            var next = BaseRoomFurnishings.Build(definition, catalog, out var furnishings);
            if (!Furnished) preview.Yaw = 160;
            document = next; snapshot = next.Text; roomId = furnishedRoomId = targetRoom;
            receivingInterior = targetRoom == ReceivingInteriorPreview.RoomId;
            interiorSide = BaseRoomFurnishings.Side(definition);
            RebuildRoom();
            preview.SetPlacements(furnishings, catalog);
            if (!string.IsNullOrEmpty(preview.PlacementErrors)) throw new InvalidOperationException(preview.PlacementErrors);

            if (targetRoom == "hallway") {
                PlaceSelectedActor(new Vector2(.15f, interiorSide / 2), 90);
                MoveSelectedTo("east-door");
            }
            else if (!passing) {
                var shift = new ReceivingShift(ReceivingInteriorPreview.Stations(document));
                for (int worker = 0; worker < ReceivingShift.WorkerCount; worker++) {
                    if (worker > 0) AddActor();
                    var station = shift.StationFor(worker);
                    PlaceSelectedActor(station.Position, station.Facing);
                }
                receivingShift = shift;
            }
            else ReplayReceivingCrossing();
        }
        private void ReplayReceivingCrossing()
        {
            PlaceSelectedActor(ReceivingInteriorPreview.WorkPosition(document), 180);
            Selected.DestinationId = "workbench-use";
            Selected.Visual.StationaryPose = "Work";
            Selected.Visual.Update(Selected.Motion, 0);
            AddActor();
            PlaceSelectedActor(ReceivingInteriorPreview.West, 90);
            MoveSelectedTo("east-door");
            AddActor();
            PlaceSelectedActor(ReceivingInteriorPreview.East, 270);
            MoveSelectedTo("west-door");
        }
        public void LoadDemo()
        {
            // A disposable presentation example, never written into shared mission data.
            var root = new JObject {
                ["mission"] = new JObject { ["missionId"] = "lab-destination-demo", ["title"] = "Disposable direction test" },
                ["map"] = new JObject { ["width"] = 3, ["height"] = 2 },
                ["stages"] = new JArray(new JObject { ["stageId"] = "lab-room", ["cells"] = new JArray(
                    Enumerable.Range(0, 2).SelectMany(y => Enumerable.Range(0, 3).Select(x => new JObject { ["x"] = x, ["y"] = y }))) }),
                ["transitions"] = new JArray(), ["instances"] = new JArray(),
                ["mapPresentation"] = new JObject { ["version"] = 1, ["markerTypes"] = new JArray(new JObject {
                    ["id"] = "lab-destination", ["label"] = "Preview destination", ["kind"] = "ACTOR_DESTINATION", ["width"] = .5, ["depth"] = .5 }),
                    ["markers"] = new JArray(), ["doorAnchors"] = new JArray() }
            };
            var demo = new MissionMapDocument(root.ToString());
            foreach (var entry in new[] { ("North", .75, .65, 0), ("East", 2.25, .65, 90), ("South", 2.25, 1.35, 180), ("West", .75, 1.35, 270) })
                demo.PutMarker("lab-" + entry.Item1.ToLowerInvariant(), entry.Item1, "lab-destination", "lab-room", entry.Item2, entry.Item3, entry.Item4);
            LoadSnapshot(demo.Text, "lab-room");
        }
        public void LoadActorAvoidanceDemo()
        {
            LoadDemo(); var next = new MissionMapDocument(snapshot);
            next.PutMarker("lab-pass-east", "Pass east", "lab-destination", "lab-room", 2.5, 1, 90);
            next.PutMarker("lab-pass-west", "Pass west", "lab-destination", "lab-room", .5, 1, 270);
            LoadSnapshot(next.Text, "lab-room");
            PlaceSelectedActor(new Vector2(.5f, 1), 90); MoveSelectedTo("lab-pass-east");
            AddActor(); PlaceSelectedActor(new Vector2(2.5f, 1), 270); MoveSelectedTo("lab-pass-west");
        }
        public void LoadFurnitureDemo()
        {
            LoadDemo(); var next = new MissionMapDocument(snapshot);
            next.PutType("lab-table", "Preview table", "FURNITURE", .5, .85);
            next.PutMarker("lab-table", "Table obstacle", "lab-table", "lab-room", 1.4, .9, 15);
            LoadSnapshot(next.Text, "lab-room", "lab-east");
        }
        public void LoadGatheringDemo(bool withPrimary = false)
        {
            LoadDemo(); var next = new MissionMapDocument(snapshot);
            ((JArray)next.Presentation["markers"]).Clear();
            next.Root["map"]["width"] = 4; next.Root["map"]["height"] = 3;
            next.Rooms.First["cells"] = new JArray(Enumerable.Range(0, 3).SelectMany(y => Enumerable.Range(0, 4).Select(x => new JObject { ["x"] = x, ["y"] = y })));
            next.PutMarker("lab-gather", withPrimary ? "Machine work position" : "Party gathering", "lab-destination", "lab-room", 2, 1.5, 0);
            if (withPrimary) {
                next.PutType("lab-machine", "Preview machine", "FURNITURE", 2.4, .7);
                next.PutMarker("lab-machine", "Wide machine footprint", "lab-machine", "lab-room", 2, .95, 0);
            }
            LoadSnapshot(next.Text, "lab-room", "lab-gather");
            var starts = new[] { new Vector2(.5f, .5f), new Vector2(3.5f, .5f), new Vector2(.5f, 2.5f), new Vector2(3.5f, 2.5f) };
            for (int i = 0; i < 4; i++) { if (i > 0) AddActor(); PlaceSelectedActor(withPrimary && i == 0 ? new Vector2(2, 1.5f) : starts[i], 0); }
            primaryActor = withPrimary ? 0 : -1; selectedActor = withPrimary ? 0 : 3; ReadSpawn(); GatherAt("lab-gather");
        }
        public void GatherAt(string markerId)
        {
            receivingShift = null;
            var marker = Destinations.SingleOrDefault(m => (string)m["id"] == markerId);
            if (marker == null) throw new InvalidOperationException("Choose an actor destination in this room.");
            var type = document.Types.Single(t => (string)t["id"] == (string)marker["typeId"]);
            if (!MissionMapDocument.MarkerFits(Room, marker, type)) throw new InvalidOperationException("The marker footprint extends outside this room.");
            gathering.Begin(markerId, new Vector2((float)marker["x"], (float)marker["y"]), (float)marker["facing"],
                actors.Select(a => a.Motion).ToArray(), navigation, primaryActor >= 0 && primaryActor < actors.Count ? actors[primaryActor].Motion : null);
            foreach (var actor in actors) if (gathering.Contains(actor.Motion)) actor.DestinationId = markerId;
            selectedMarker = Array.FindIndex(Destinations, m => (string)m["id"] == markerId); paused = false; error = null; Repaint();
        }
        public void LoadRoomRoughIn()
        {
            if (document == null) return;
            var next = new MissionMapDocument(snapshot); MissionRoomRoughIn.Apply(next); LoadSnapshot(next.Text, roomId);
        }
        private void RebuildRoom()
        {
            ClearActors(); var b = MissionMapDocument.Bounds(Room);
            cells = Room["cells"].Select(c => new Vector2Int((int)c["x"] - b.x, (int)c["y"] - b.y)).OrderBy(c => c.y).ThenBy(c => c.x).ToArray();
            furniture = Furnished ? InteriorPreviewGeometry.NavigationObstacles(document, roomId, interiorSide, b.width) :
                FurnitureNavigation.Furniture(document, roomId);
            navigation = new FurnitureNavigation(cells, furniture);
            // Map Y grows south; preview +Z is north. Mirror cells around the north edge.
            int subdivisions = roomId == "hallway" ? 1 : 3;
            var renderCells = Furnished ? RoomArtLayouts.Cells(subdivisions, subdivisions) : cells;
            var previewCells = renderCells.Select(c => new Vector2Int(c.x, -c.y - 1)).ToArray();
            var doors = Furnished ? new[] {
                new RoomArtEdge(new Vector2Int(0, -(subdivisions + 1) / 2), RoomArtSide.West),
                new RoomArtEdge(new Vector2Int(subdivisions - 1, -(subdivisions + 1) / 2), RoomArtSide.East)
            } : Array.Empty<RoomArtEdge>();
            var modules = RoomArtTopology.Build(previewCells, doors,
                Furnished ? RoomArtTopology.CellSize * interiorSide / subdivisions : RoomArtTopology.CellSize);
            if (roomId == "hallway" && Furnished)
                modules = modules.Where(module => module.Side != RoomArtSide.West && module.Side != RoomArtSide.East).ToArray();
            preview.Rebuild(modules, 1);
            selectedMarker = 0; paused = placeStart = false; AddActor(); previousTime = EditorApplication.timeSinceStartup; Repaint();
        }
        public void AddActor()
        {
            receivingShift = null;
            try {
                if (Room == null) return;
                var candidates = cells.Select(c => (Vector2)c + Vector2.one * .5f).Concat(cells.SelectMany(c =>
                    Enumerable.Range(0, 8).SelectMany(y => Enumerable.Range(0, 8).Select(x => (Vector2)c + new Vector2((x + .5f) / 8, (y + .5f) / 8)))));
                var available = candidates.Where(p => navigation.CanStand(p) && gathering.Available(null, p) && actors.All(a => Vector2.Distance(a.Motion.Position, p) > ActorAvoidance.Separation)).Take(1).ToArray();
                if (available.Length == 0) throw new InvalidOperationException("No clear actor start fits between this room's furniture and walls.");
                var motion = new DestinationActorMotion(cells, available[0], 0, furniture);
                string name = "Preview actor " + (sequence + 1);
                var visual = new DestinationActorVisual(preview.ContentRoot, name); visual.Update(motion, 0);
                sequence++; actors.Add(new Actor { Name = name, Motion = motion, Visual = visual }); selectedActor = actors.Count - 1;
                ReadSpawn(); error = null;
            } catch (Exception ex) { error = ex.Message; }
        }
        private void ReadSpawn()
        {
            if (Selected == null) return; startX = Selected.Motion.Spawn.x; startY = Selected.Motion.Spawn.y; startFacing = Selected.Motion.SpawnFacing;
        }
        public void MoveSelectedTo(string markerId)
        {
            receivingShift = null;
            var marker = Destinations.SingleOrDefault(m => (string)m["id"] == markerId);
            if (marker == null || Selected == null) throw new InvalidOperationException("Choose an actor and an actor destination in this room.");
            var type = document.Types.Single(t => (string)t["id"] == (string)marker["typeId"]);
            if (!MissionMapDocument.MarkerFits(Room, marker, type)) throw new InvalidOperationException("The destination footprint extends outside this room. Fix it in the map editor first.");
            Selected.Motion.GoTo(new Vector2((float)marker["x"], (float)marker["y"]), (float)marker["facing"]);
            gathering.Release(Selected.Motion);
            selectedMarker = Array.FindIndex(Destinations, m => (string)m["id"] == markerId);
            Selected.DestinationId = markerId; paused = false; error = null; Repaint();
        }
        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup; float dt = Mathf.Clamp((float)(now - previousTime), 0, .1f); previousTime = now;
            if (preview == null || paused || actors.Count == 0) return;
            foreach (var actor in actors) {
                actor.Motion.Speed = speed; actor.Motion.TurnSpeed = turnSpeed;
            }
            refillTime += dt;
            if (refillTime >= .25f) { gathering.Refill(actors.Select(a => a.Motion).ToArray()); refillTime = 0; }
            var motions = actors.Select(a => a.Motion).ToArray();
            receivingShift?.Update(motions, dt);
            ActorAvoidance.Step(motions, dt);
            for (int index = 0; index < actors.Count; index++) {
                var actor = actors[index];
                if (Furnished) {
                    bool atStation = (actor.Motion.State == DestinationActorMotion.MotionState.Idle ||
                        actor.Motion.State == DestinationActorMotion.MotionState.Arrived) &&
                        document.Markers.Any(marker => (string)marker["id"] == actor.DestinationId && marker["furnitureMarkerId"] != null);
                    actor.Visual.StationaryPose = (receivingShift?.Working(index) ?? atStation) ? "Work" : "Idle";
                }
                actor.Visual.Update(actor.Motion, dt);
            }
            Repaint();
        }
        public void PlaceSelectedActor(Vector2 point, float facing) {
            if (Selected == null) return;
            receivingShift = null;
            ActorAvoidance.RequireSpace(actors.Select(a => a.Motion).ToArray(), Selected.Motion, point);
            if (!gathering.Available(Selected.Motion, point)) throw new InvalidOperationException("That position is reserved by another gathering actor.");
            Selected.Motion.Place(point, facing); gathering.Release(Selected.Motion); Selected.DestinationId = null; ReadSpawn(); Selected.Visual.Update(Selected.Motion, 0);
        }
        private void Try(Action action) { try { action(); error = null; Repaint(); } catch (Exception ex) { error = ex.Message; } }
        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                if (GUILayout.Button("Load mission…", EditorStyles.toolbarButton)) {
                    var path = EditorUtility.OpenFilePanel("Read mission destinations", Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld"), "json");
                    if (!string.IsNullOrEmpty(path)) Try(() => { MissionMapEditorWindow.ValidateFile(path); LoadSnapshot(File.ReadAllText(path)); });
                }
                if (GUILayout.Button("Demo room", EditorStyles.toolbarButton)) LoadDemo();
                if (GUILayout.Button("Actor avoidance demo", EditorStyles.toolbarButton)) LoadActorAvoidanceDemo();
                if (GUILayout.Button("Furniture demo", EditorStyles.toolbarButton)) LoadFurnitureDemo();
                if (GUILayout.Button("Gathering demo", EditorStyles.toolbarButton)) Try(() => LoadGatheringDemo());
                if (GUILayout.Button("Primary + party demo", EditorStyles.toolbarButton)) Try(() => LoadGatheringDemo(true));
                if (document != null && MissionRoomRoughIn.Available(document) && GUILayout.Button("Room rough-ins", EditorStyles.toolbarButton)) Try(LoadRoomRoughIn);
                paused = GUILayout.Toggle(paused, "Pause", EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace(); GUILayout.Label("Edit mode · disposable actors · no mission writes", EditorStyles.miniLabel);
            }
            GUILayout.BeginArea(new Rect(0, 24, 320, position.height - 24)); scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("DESTINATION MOVEMENT TEST", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Test destinations from the map editor's current draft or a loaded mission. All actors and movement here are disposable previews.", MessageType.Info);
            if (document != null && Room != null) DrawControls();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
            var rect = new Rect(326, 24, position.width - 326, position.height - 54);
            preview?.Draw(rect);
            if (document != null && Room != null) { DrawOverlays(rect); HandlePointer(rect); }
            GUI.Label(new Rect(336, position.height - 27, position.width - 345, 24), "North = +Z · facing clockwise from north · drag to orbit, wheel to zoom · cyan arrows show saved destinations", EditorStyles.miniLabel);
        }
        private void DrawControls()
        {
            if (Furnished && furnishedRooms != null) {
                int current = Array.FindIndex(furnishedRooms, room => room.id == furnishedRoomId);
                int next = EditorGUILayout.Popup("Furnished room", current, furnishedRooms.Select(room => room.name).ToArray());
                if (next >= 0 && next != current) {
                    Try(() => LoadFurnishedInterior(furnishedRooms[next].id));
                    return;
                }
            }
            EditorGUILayout.LabelField((string)document.Root["mission"]["title"], EditorStyles.boldLabel);
            if (Furnished && roomId != "hallway") {
                EditorGUILayout.HelpBox("Six preview workers and eight stations. Two stations stay free so workers can change assignments.", MessageType.None);
                if (GUILayout.Button("Restart six-worker rotation")) Try(() => LoadFurnishedInterior(furnishedRoomId));
                if (receivingInterior && GUILayout.Button("Replay doorway passing test"))
                    Try(() => LoadFurnishedInterior(ReceivingInteriorPreview.RoomId, true));
            }
            var ids = document.Rooms.Select(r => (string)r["stageId"]).ToArray(); int index = Array.IndexOf(ids, roomId);
            int chosen = EditorGUILayout.Popup("Room", index, ids);
            if (chosen != index && chosen >= 0) Try(() => { roomId = ids[chosen]; RebuildRoom(); });
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Add preview actor")) AddActor();
                using (new EditorGUI.DisabledScope(Selected == null)) if (GUILayout.Button("Remove actor")) {
                    receivingShift = null; gathering.Release(Selected.Motion);
                    if (primaryActor == selectedActor) primaryActor = -1; else if (primaryActor > selectedActor) primaryActor--;
                    Selected.Dispose(); actors.RemoveAt(selectedActor); selectedActor = Math.Max(0, actors.Count - 1); ReadSpawn();
                }
            }
            if (actors.Count > 0) {
                int actor = EditorGUILayout.Popup("Selected actor", selectedActor, actors.Select(a => a.Name).ToArray());
                if (actor != selectedActor) { selectedActor = actor; ReadSpawn(); }
            }
            var markers = Destinations;
            if (markers.Length == 0) EditorGUILayout.HelpBox("This room has no actor destinations. Add ACTOR_DESTINATION markers in Mission Map Editor, then click Test actor destinations there. Demo room works immediately.", MessageType.Warning);
            else {
                selectedMarker = EditorGUILayout.Popup("Destination", Mathf.Clamp(selectedMarker, 0, markers.Length - 1), markers.Select(m => (string)m["label"] + " · " + (string)m["id"]).ToArray());
                var m = markers[selectedMarker];
                EditorGUILayout.LabelField($"Local {(float)m["x"]:0.##}, {(float)m["y"]:0.##} · facing {(float)m["facing"]:0.#}°");
                using (new EditorGUI.DisabledScope(Selected == null)) if (GUILayout.Button("Move selected actor to destination", GUILayout.Height(30))) Try(() => MoveSelectedTo((string)m["id"]));
                primaryActor = EditorGUILayout.Popup("Primary actor", primaryActor + 1, new[] { "None - all face marker" }.Concat(actors.Select(a => a.Name)).ToArray()) - 1;
                if (GUILayout.Button("Gather party at marker (4 places)")) Try(() => GatherAt((string)m["id"]));
                EditorGUILayout.HelpBox("Six hex spots offer up to four party places. Primary keeps the exact work marker/facing; companions take clear hex spots and face inward. Extra actors wait; individual commands release reservations.", MessageType.None);
            }
            if (gathering.MarkerId != null) {
                EditorGUILayout.LabelField($"Gathering: {gathering.Reservations.Count} reserved / {gathering.Waiting.Count} waiting", EditorStyles.miniLabel);
                if (GUILayout.Button("Cancel gathering")) { foreach (var actor in actors.Where(a => gathering.Contains(a.Motion))) { actor.Motion.Stop(); actor.DestinationId = null; } gathering.Clear(); }
            }
            speed = EditorGUILayout.Slider("Speed (cells / second)", speed, .05f, 2);
            turnSpeed = EditorGUILayout.Slider("Turn (degrees / second)", turnSpeed, 30, 720);
            if (Selected != null) {
                var motion = Selected.Motion;
                EditorGUILayout.LabelField((gathering.Waiting.Contains(motion) ? "Waiting for gathering spot" : motion.IsYielding ? "Yielding" : motion.State.ToString()) + " · " + Selected.Visual.ClipState, EditorStyles.boldLabel);
                if (gathering.Reservations.TryGetValue(motion, out var reserved)) EditorGUILayout.LabelField(reserved.IsPrimary ? "Primary - exact work position" : $"Reserved spot {reserved.Position.x:0.##}, {reserved.Position.y:0.##}", EditorStyles.miniLabel);
                if (!string.IsNullOrEmpty(Selected.DestinationId)) EditorGUILayout.LabelField("Command: " + Selected.DestinationId, EditorStyles.miniLabel);
                EditorGUILayout.LabelField($"Position {motion.Position.x:0.###}, {motion.Position.y:0.###}");
                EditorGUILayout.LabelField($"Facing {motion.Facing:0.##}° · target {motion.TargetFacing:0.##}°");
                EditorGUILayout.LabelField($"Facing error {Mathf.Abs(Mathf.DeltaAngle(motion.Facing, motion.TargetFacing)):0.###}°");
                using (new EditorGUILayout.HorizontalScope()) {
                    if (GUILayout.Button("Stop")) { receivingShift = null; gathering.Release(motion); motion.Stop(); Selected.DestinationId = null; Selected.Visual.Update(motion, 0); }
                    if (GUILayout.Button("Reset to start")) Try(() => PlaceSelectedActor(motion.Spawn, motion.SpawnFacing));
                }
                EditorGUILayout.Space(); EditorGUILayout.LabelField("Actor start", EditorStyles.boldLabel);
                startX = EditorGUILayout.FloatField("Local X", startX); startY = EditorGUILayout.FloatField("Local Y", startY); startFacing = EditorGUILayout.FloatField("Facing", startFacing);
                if (GUILayout.Button("Place / reset selected actor")) Try(() => PlaceSelectedActor(new Vector2(startX, startY), startFacing));
                placeStart = GUILayout.Toggle(placeStart, "Click floor to set actor start");
            }
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
            preview.Yaw = EditorGUILayout.Slider("Orbit", preview.Yaw, -180, 180); preview.Pitch = EditorGUILayout.Slider("Pitch", preview.Pitch, 20, 90);
            preview.Zoom = EditorGUILayout.Slider("Zoom", preview.Zoom, .35f, 2);
            EditorGUILayout.HelpBox("Furniture footprints block movement with 0.1-cell actor clearance (0.4 world units). Routes stay within this room. Blocked starts/destinations are rejected. Actors detour around each other or yield when blocked, with 0.22-cell separation. Occupied destinations wait until clear. Door access and campaign navigation are separate. Speed is a lab control.", MessageType.None);
        }
        private void DrawOverlays(Rect rect)
        {
            Handles.BeginGUI();
            foreach (var marker in document.Markers.Where(m => (string)m["stageId"] == roomId)) {
                var type = document.Types.FirstOrDefault(t => (string)t["id"] == (string)marker["typeId"]); if (type == null) continue;
                bool destination = (string)type["kind"] == "ACTOR_DESTINATION";
                var local = new Vector2((float)marker["x"], (float)marker["y"]); var world = DestinationActorMotion.World(local);
                Color color = MissionMapDocument.MarkerFits(Room, marker, type) ? destination ? Color.cyan : new Color(1, .7f, .25f) : Color.red;
                Handles.color = color; float facing = (float)marker["facing"];
                var p = preview.ProjectPoint(rect, world); var tip = preview.ProjectPoint(rect, world + DestinationActorMotion.Forward(facing) * 1.3f);
                Handles.DrawAAPolyLine(3, p, tip); var v = (p - tip).normalized;
                Handles.DrawAAPolyLine(3, tip + (Vector2)(Quaternion.Euler(0, 0, 25) * v) * 9, tip, tip + (Vector2)(Quaternion.Euler(0, 0, -25) * v) * 9);
                float w = (float)type["width"] * RoomArtTopology.CellSize / 2, d = (float)type["depth"] * RoomArtTopology.CellSize / 2;
                var rotation = Quaternion.Euler(0, facing, 0);
                var corners = new[] { new Vector3(-w, 0, -d), new Vector3(w, 0, -d), new Vector3(w, 0, d), new Vector3(-w, 0, d), new Vector3(-w, 0, -d) };
                var projected = corners.Select(c => (Vector3)preview.ProjectPoint(rect, world + rotation * c)).ToArray();
                if (!destination) { Handles.color = new Color(color.r, color.g, color.b, .22f); Handles.DrawAAConvexPolygon(projected.Take(4).ToArray()); }
                Handles.color = color; Handles.DrawAAPolyLine(2, projected);
                if (rect.Contains(p)) GUI.Label(new Rect(p.x + 7, p.y + 6, 160, 24), (string)marker["label"] + $" · {facing:0.#}°", EditorStyles.whiteMiniLabel);
            }
            foreach (var actor in actors) {
                if (gathering.Reservations.TryGetValue(actor.Motion, out var spot)) {
                    var point = preview.ProjectPoint(rect, DestinationActorMotion.World(spot.Position));
                    var center = preview.ProjectPoint(rect, DestinationActorMotion.World(gathering.Center));
                    Handles.color = spot.IsPrimary ? Color.magenta : Color.green;
                    Handles.DrawWireDisc(new Vector3(point.x, point.y, 0), Vector3.forward, 9);
                    if (!spot.IsPrimary) Handles.DrawAAPolyLine(1, point, center);
                    GUI.Label(new Rect(point.x + 10, point.y - 16, 120, 20), spot.IsPrimary ? "Primary" : "Spot " + (actors.IndexOf(actor) + 1), EditorStyles.whiteMiniLabel);
                }
                if (actor == Selected && actor.Motion.Route.Count > 0) {
                    Handles.color = new Color(.45f, .85f, 1);
                    Handles.DrawAAPolyLine(2, new[] { actor.Motion.RouteOrigin }.Concat(actor.Motion.Route).Select(p => (Vector3)preview.ProjectPoint(rect, DestinationActorMotion.World(p))).ToArray());
                }
                var root = actor.Visual.Root; var world = root.transform.localPosition;
                Handles.color = actor == Selected ? Color.yellow : Color.white;
                Handles.DrawAAPolyLine(3, preview.ProjectPoint(rect, world), preview.ProjectPoint(rect, world + root.transform.forward * 1.2f));
                var p = preview.ProjectPoint(rect, world + Vector3.up * 2);
                if (rect.Contains(p)) GUI.Label(new Rect(p.x - 50, p.y - 20, 180, 22), actor.Name + " · " + (gathering.Waiting.Contains(actor.Motion) ? "Waiting" : actor.Motion.IsYielding ? "Yielding" : actor.Motion.State.ToString()), EditorStyles.whiteMiniLabel);
            }
            Handles.EndGUI();
        }
        private void HandlePointer(Rect rect)
        {
            var ev = Event.current;
            if (ev.type == EventType.MouseUp) orbiting = false;
            if (!rect.Contains(ev.mousePosition)) return;
            if (ev.type == EventType.ScrollWheel) { preview.Zoom = Mathf.Clamp(preview.Zoom * Mathf.Pow(1.06f, ev.delta.y), .35f, 2); ev.Use(); Repaint(); }
            if (ev.type == EventType.MouseDown && ev.button == 0) {
                if (placeStart && Selected != null) {
                    if (preview.TryFloor(rect, ev.mousePosition, out var point)) Try(() => PlaceSelectedActor(DestinationActorMotion.Local(point), startFacing));
                    ev.Use(); return;
                }
                orbiting = true; ev.Use();
            }
            if (ev.type == EventType.MouseDrag && orbiting) { preview.Yaw += ev.delta.x * .4f; preview.Pitch = Mathf.Clamp(preview.Pitch + ev.delta.y * .3f, 20, 90); ev.Use(); Repaint(); }
        }
    }
}
