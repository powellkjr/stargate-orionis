using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Orionis.RoomArtLab
{
    // Author-only top-down editor. Does not touch scenes, campaign state or another Editor.
    public sealed class MissionMapEditorWindow : EditorWindow
    {
        [SerializeField] private string draft, loadedPath, diskText, savedDraft;
        [SerializeField] private string selectedKind = "room", selectedId, selectedType;
        [SerializeField] private float zoom = 42;
        [SerializeField] private Vector2 pan = new Vector2(35, 35);
        [SerializeField] private bool instanceLabels;
        private MissionMapDocument document;
        public bool HasDocument => document != null;
        private JObject catalog;
        private Vector2 sidebarScroll;
        private string error, status, newRoomId = "stage-new-room", newDoorId = "door-new", newTypeId = "destination";
        private int tool, stageArchetype, doorArchetype, fromRoom, toRoom, direction, boundary;
        private string typeLabel = "Destination", typeKind = "ACTOR_DESTINATION";
        private float typeWidth = .5f, typeDepth = .5f;
        private int roomX, roomY, roomWidth = 2, roomHeight = 2;
        private string roomLabel = "", markerLabel = "", markerBinding = "", markerFurniture = "";
        private float markerX, markerY, markerFacing;
        private bool dragging, panning;
        private Vector2 dragStart, dragCurrent, dragOffset;
        private int canvasControl;
        private string[] StageArchetypes => catalog?["archetypes"]?["stage"] is JObject stages ? stages.Properties().Select(p => p.Name).ToArray() : Array.Empty<string>();
        private string[] DoorArchetypes => catalog?["archetypes"]?["transition"] is JObject doors ? doors.Properties().Select(p => p.Name).ToArray() : Array.Empty<string>();
        public static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
        [MenuItem("Orionis/Art/Mission Map Editor")]
        public static void Open() => GetWindow<MissionMapEditorWindow>("Mission Map Editor");
        private void OnEnable()
        {
            minSize = new Vector2(1040, 640); saveChangesMessage = "Save mission map edits before closing?";
            try {
                catalog = JObject.Parse(File.ReadAllText(Path.Combine(RepositoryRoot, "demos/shared/data/offworld/archetypes.json")));
                if (!string.IsNullOrEmpty(draft)) document = new MissionMapDocument(draft);
                hasUnsavedChanges = !string.IsNullOrEmpty(draft) && draft != savedDraft;
                Undo.undoRedoPerformed += OnUndo; ReadSelection();
            } catch (Exception ex) { error = ex.Message; }
        }
        private void OnDisable() { Undo.undoRedoPerformed -= OnUndo; CancelGesture(); }
        private void OnUndo()
        {
            try { document = new MissionMapDocument(draft); hasUnsavedChanges = draft != savedDraft; ReadSelection(); Repaint(); }
            catch (Exception ex) { error = ex.Message; }
        }
        private void Apply(string label, Action<MissionMapDocument> edit)
        {
            try {
                var candidate = new MissionMapDocument(document.Text); edit(candidate);
                Undo.RecordObject(this, label); document = candidate; draft = candidate.Text;
                hasUnsavedChanges = draft != savedDraft; error = null; status = "Unsaved edits. Validate before saving.";
                ReadSelection(); Repaint();
            } catch (Exception ex) { error = ex.Message; Repaint(); }
        }
        private bool CanReplaceDraft()
        {
            if (!hasUnsavedChanges) return true;
            int choice = EditorUtility.DisplayDialogComplex("Unsaved mission map", "Save the current mission before loading another file?", "Save", "Cancel", "Discard edits");
            return choice == 2 || choice == 0 && SaveFile(false);
        }
        public bool LoadFile(string path)
        {
            try {
                ValidateFile(path); string text = File.ReadAllText(path); var next = new MissionMapDocument(text);
                Undo.ClearUndo(this); document = next; loadedPath = Path.GetFullPath(path); diskText = text;
                draft = savedDraft = next.Text; hasUnsavedChanges = false;
                selectedKind = "room"; selectedId = MissionMapDocument.Id(next.Rooms.First, "stageId");
                selectedType = next.Types.Select(t => (string)t["id"]).FirstOrDefault();
                error = null; status = "Loaded and validated " + Path.GetFileName(path); ReadSelection(); Frame(); Repaint(); return true;
            } catch (Exception ex) { error = ex.Message; return false; }
        }
        public static string ValidateFile(string path)
        {
            var start = new ProcessStartInfo {
                FileName = "node", WorkingDirectory = RepositoryRoot, UseShellExecute = false,
                CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                Arguments = Quote(Path.Combine(RepositoryRoot, "unity/tools/mission-map-editor.mjs")) + " validate " + Quote(Path.GetFullPath(path))
            };
            using (var process = Process.Start(start)) {
                var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(30000)) { process.Kill(); throw new IOException("Mission validation timed out; nothing was saved."); }
                var output = stdout.GetAwaiter().GetResult(); var errors = stderr.GetAwaiter().GetResult();
                if (process.ExitCode != 0) throw new InvalidDataException(errors.Trim());
                return output.Trim();
            }
        }
        private static string Quote(string value) => "\"" + value.Replace("\\", "/").Replace("\"", "\\\"") + "\"";
        private bool SaveFile(bool saveAs)
        {
            if (document == null) return false;
            string path = loadedPath;
            if (saveAs || string.IsNullOrEmpty(path)) path = EditorUtility.SaveFilePanel("Save authored mission JSON", Path.GetDirectoryName(loadedPath) ?? RepositoryRoot, Path.GetFileName(loadedPath), "json");
            if (string.IsNullOrEmpty(path)) return false;
            try {
                bool same = string.Equals(Path.GetFullPath(path), loadedPath, StringComparison.OrdinalIgnoreCase);
                // Save As must not overwrite another mission without an explicit destination choice.
                if (!same && File.Exists(path) && !EditorUtility.DisplayDialog("Replace mission file?", path + "\nA .map-editor.bak backup will be retained.", "Replace", "Cancel")) return false;
                document.Save(path, same ? diskText : null, p => ValidateFile(p));
                loadedPath = Path.GetFullPath(path); diskText = File.ReadAllText(path); savedDraft = draft = document.Text;
                hasUnsavedChanges = false; error = null; status = "Saved validated mission. Existing destination retained as .map-editor.bak."; return true;
            } catch (Exception ex) { error = ex.Message; return false; }
        }
        public override void SaveChanges() { if (SaveFile(false)) base.SaveChanges(); }
        public override void DiscardChanges() { hasUnsavedChanges = false; base.DiscardChanges(); }
        private void ValidateDraft()
        {
            string path = Path.Combine(Application.dataPath, "../Library/MissionMapEditor/validate.json");
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, document.Text);
                status = "Validation passed: " + ValidateFile(path); error = null;
            } catch (Exception ex) { error = ex.Message; }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
        private void Frame()
        {
            if (document == null) return;
            zoom = Mathf.Clamp(Mathf.Min((position.width - 430) / (float)document.Root["map"]["width"], (position.height - 140) / (float)document.Root["map"]["height"]), 8, 100);
            pan = new Vector2(35, 35); Repaint();
        }
        private void Select(string kind, string id)
        {
            selectedKind = kind; selectedId = id; ReadSelection(); GUI.FocusControl(null); Repaint();
        }
        private void ReadSelection()
        {
            if (document == null) return;
            if (selectedKind == "room") {
                var room = document.Rooms.OfType<JObject>().FirstOrDefault(r => (string)r["stageId"] == selectedId);
                if (room == null) return; var b = MissionMapDocument.Bounds(room);
                roomX = b.x; roomY = b.y; roomWidth = b.width; roomHeight = b.height; roomLabel = (string)room["playerLabel"] ?? "";
            } else if (selectedKind == "marker") {
                var m = document.Markers.FirstOrDefault(r => (string)r["id"] == selectedId); if (m == null) return;
                markerLabel = (string)m["label"]; selectedType = (string)m["typeId"]; markerBinding = (string)m["instanceId"] ?? "";
                markerFurniture = (string)m["furnitureMarkerId"] ?? "";
                markerX = (float)m["x"]; markerY = (float)m["y"]; markerFacing = (float)m["facing"];
            } else if (selectedKind == "door") {
                var d = document.Doors.OfType<JObject>().FirstOrDefault(r => (string)r["transitionId"] == selectedId); if (d == null) return;
                var rooms = document.Rooms.Select(r => (string)r["stageId"]).ToArray();
                fromRoom = Array.IndexOf(rooms, (string)d["fromStageId"]); toRoom = Array.IndexOf(rooms, (string)d["toStageId"]);
                direction = Array.IndexOf(MissionMapDocument.Directions, (string)d["directionFrom"]); boundary = 0;
                var edges = document.Boundaries(rooms[fromRoom], rooms[toRoom], MissionMapDocument.Directions[direction]).ToArray();
                var anchor = document.Anchors.FirstOrDefault(a => (string)a["transitionId"] == selectedId);
                if (anchor != null) boundary = Math.Max(0, Array.FindIndex(edges, a => JToken.DeepEquals(a["fromCell"], anchor["fromCell"])));
            }
        }
        private void OnGUI()
        {
            canvasControl = GUIUtility.GetControlID("MissionMapCanvas".GetHashCode(), FocusType.Passive);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                if (GUILayout.Button("Load mission…", EditorStyles.toolbarButton) && CanReplaceDraft()) {
                    var path = EditorUtility.OpenFilePanel("Load authored mission", Path.Combine(RepositoryRoot, "demos/shared/data/offworld"), "json");
                    if (!string.IsNullOrEmpty(path)) LoadFile(path);
                }
                using (new EditorGUI.DisabledScope(document == null)) {
                    if (GUILayout.Button("Save", EditorStyles.toolbarButton)) SaveFile(false);
                    if (GUILayout.Button("Save As…", EditorStyles.toolbarButton)) SaveFile(true);
                    if (GUILayout.Button("Validate", EditorStyles.toolbarButton)) ValidateDraft();
                    if (GUILayout.Button("Frame map", EditorStyles.toolbarButton)) Frame();
                    if (GUILayout.Button("Test actor destinations", EditorStyles.toolbarButton)) OpenMovementTest();
                    if (MissionRoomRoughIn.Available(document) && GUILayout.Button("Rough in rooms", EditorStyles.toolbarButton)) ApplyRoomRoughIn();
                    instanceLabels = GUILayout.Toggle(instanceLabels, "Instance labels", EditorStyles.toolbarButton);
                }
                GUILayout.FlexibleSpace(); GUILayout.Label(hasUnsavedChanges ? "● Unsaved" : "Saved", EditorStyles.miniLabel);
            }
            var side = new Rect(0, 22, 365, position.height - 22);
            var canvas = new Rect(370, 22, position.width - 370, position.height - 22);
            GUILayout.BeginArea(side); sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);
            EditorGUILayout.LabelField("MISSION MAP EDITOR", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Author view: all rooms and authored actors are visible here. Edits affect mission JSON only; gameplay and live saves are not operated.", MessageType.Info);
            if (document == null) EditorGUILayout.HelpBox("Load an existing authored mission to begin. Save As makes a separate editable mission copy.", MessageType.Info);
            else DrawInspector();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
            DrawCanvas(canvas); HandleCanvas(canvas);
        }
        private static int Popup(string label, int value, string[] values) => values.Length == 0 ? 0 : EditorGUILayout.Popup(label, Mathf.Clamp(value, 0, values.Length - 1), values);
        private void DrawInspector()
        {
            GUILayout.Label((string)document.Root["mission"]["title"], EditorStyles.boldLabel);
            EditorGUILayout.LabelField(Path.GetFileName(loadedPath), EditorStyles.miniLabel);
            var map = document.Root["map"];
            int width = EditorGUILayout.DelayedIntField("Map width (cells)", (int)map["width"]), height = EditorGUILayout.DelayedIntField("Map height (cells)", (int)map["height"]);
            if (width != (int)map["width"] || height != (int)map["height"]) Apply("Resize mission map", d => {
                if (width < 1 || height < 1 || d.Rooms.SelectMany(r => r["cells"]).Any(c => (int)c["x"] >= width || (int)c["y"] >= height)) throw new InvalidOperationException("Map dimensions must contain every room.");
                d.Root["map"]["width"] = width; d.Root["map"]["height"] = height;
            });
            tool = GUILayout.Toolbar(tool, new[] { "Select / move", "Place marker", "Add room" });
            EditorGUILayout.HelpBox("Click to select; drag rooms by whole cells and markers by ¼ cell. Middle-drag pans; wheel zooms. Ctrl+Z / Ctrl+Y undo/redo. Apply room dimensions to resize.", MessageType.None);
            var roomIds = document.Rooms.Select(r => (string)r["stageId"]).ToArray();
            int selectedRoom = selectedKind == "room" ? Array.IndexOf(roomIds, selectedId) : -1;
            int chosenRoom = EditorGUILayout.Popup("Room", selectedRoom, roomIds);
            if (chosenRoom != selectedRoom && chosenRoom >= 0) Select("room", roomIds[chosenRoom]);
            if (selectedKind == "room" && roomIds.Contains(selectedId)) DrawRoom(document.Room(selectedId));
            if (selectedKind == "marker") DrawMarker();
            DrawDoors(roomIds); DrawTypes();
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Add room", EditorStyles.boldLabel);
            newRoomId = EditorGUILayout.TextField("New stable room ID", newRoomId);
            stageArchetype = Popup("Authored room archetype", stageArchetype, StageArchetypes);
            if (tool == 2) EditorGUILayout.HelpBox("Click empty map space to add a 2×2 room. Resize it in the room inspector. Archetypes come from the shared catalog.", MessageType.Info);
            EditorGUILayout.LabelField("Markers in selected room", EditorStyles.boldLabel);
            string stageId = selectedKind == "room" ? selectedId : (string)document.Markers.FirstOrDefault(m => (string)m["id"] == selectedId)?["stageId"];
            foreach (var marker in document.Markers.Where(m => stageId == null || (string)m["stageId"] == stageId).ToArray())
                if (GUILayout.Button((string)marker["id"] + " · " + (string)marker["label"])) Select("marker", (string)marker["id"]);
        }
        private void DrawRoom(JObject room)
        {
            EditorGUILayout.LabelField("Room geometry", EditorStyles.boldLabel);
            roomLabel = EditorGUILayout.TextField("Room label", roomLabel);
            roomX = EditorGUILayout.IntField("Grid X", roomX); roomY = EditorGUILayout.IntField("Grid Y (south +)", roomY);
            roomWidth = EditorGUILayout.IntField("Width", roomWidth); roomHeight = EditorGUILayout.IntField("Height", roomHeight);
            if (GUILayout.Button("Apply rectangular footprint / label")) Apply("Edit mission room", d => {
                d.ResizeRoom(selectedId, roomX, roomY, roomWidth, roomHeight);
                if (string.IsNullOrWhiteSpace(roomLabel)) d.Room(selectedId).Remove("playerLabel"); else d.Room(selectedId)["playerLabel"] = roomLabel;
            });
            EditorGUILayout.HelpBox("Moving carries explicit instance positions and room-local markers. Resizing may invalidate doors/footprints: fix these before Save. Referenced rooms cannot be deleted.", MessageType.None);
            if (GUILayout.Button("Remove selected room")) { string id = selectedId; Apply("Remove mission room", d => d.RemoveRoom(id)); }
            foreach (var instance in document.Instances.OfType<JObject>().Where(i => (string)i["stageId"] == (string)room["stageId"] && i["mapPosition"] is JObject).ToArray()) {
                EditorGUILayout.LabelField((string)instance["instanceId"], EditorStyles.miniBoldLabel);
                float x = EditorGUILayout.DelayedFloatField("Instance global X", (float)instance["mapPosition"]["x"]);
                float y = EditorGUILayout.DelayedFloatField("Instance global Y", (float)instance["mapPosition"]["y"]);
                if (x != (float)instance["mapPosition"]["x"] || y != (float)instance["mapPosition"]["y"]) {
                    string id = (string)instance["instanceId"];
                    Apply("Move authored instance", d => {
                        if (!MissionMapDocument.Contains(d.Room((string)room["stageId"]), x, y)) throw new InvalidOperationException("Instance must remain inside its Stage.");
                        var i = d.Instances.OfType<JObject>().Single(t => (string)t["instanceId"] == id);
                        i["mapPosition"]["x"] = x; i["mapPosition"]["y"] = y;
                    });
                }
            }
        }
        private void DrawMarker()
        {
            var marker = document.Markers.FirstOrDefault(m => (string)m["id"] == selectedId); if (marker == null) return;
            EditorGUILayout.LabelField("Marker: " + selectedId, EditorStyles.boldLabel);
            markerLabel = EditorGUILayout.TextField("Label", markerLabel);
            markerX = EditorGUILayout.FloatField("Local X", markerX); markerY = EditorGUILayout.FloatField("Local Y", markerY);
            markerFacing = EditorGUILayout.FloatField("Facing (0 north)", markerFacing);
            markerBinding = EditorGUILayout.TextField("Bound instance ID (optional)", markerBinding);
            var furniture = new[] { "" }.Concat(document.Markers.Where(m => (string)m["stageId"] == (string)marker["stageId"] && document.Types.Any(t =>
                (string)t["id"] == (string)m["typeId"] && (string)t["kind"] == "FURNITURE")).Select(m => (string)m["id"])).ToArray();
            int linkIndex = EditorGUILayout.Popup("Furniture target", Math.Max(0, Array.IndexOf(furniture, markerFurniture)), furniture.Select(id => id == "" ? "None" : id).ToArray());
            markerFurniture = furniture[linkIndex];
            if (markerFurniture != "" && GUILayout.Button("Face linked furniture")) {
                var target = document.Markers.Single(m => (string)m["id"] == markerFurniture);
                markerFacing = Mathf.Repeat(Mathf.Atan2((float)target["x"] - markerX, -((float)target["y"] - markerY)) * Mathf.Rad2Deg, 360);
            }
            var types = document.Types.Select(t => (string)t["id"]).ToArray(); int index = Array.IndexOf(types, selectedType);
            index = Popup("Marker type", index, types); if (types.Length > 0) selectedType = types[index];
            if (GUILayout.Button("Apply marker")) Apply("Edit mission marker", d => {
                d.PutMarker(selectedId, markerLabel, selectedType, (string)marker["stageId"], markerX, markerY, markerFacing, markerBinding); d.LinkFurniture(selectedId, markerFurniture);
            });
            if (GUILayout.Button("Remove marker")) Apply("Remove mission marker", d => d.RemoveMarker(selectedId));
        }
        public bool ApplyRoomRoughIn()
        {
            if (document == null) return false;
            bool applied = false; Apply("Rough in mission rooms", d => { MissionRoomRoughIn.Apply(d); applied = true; }); return applied;
        }
        public void OpenMovementTest(string stageId = null)
        {
            if (document == null) return;
            string stage = stageId ?? (selectedKind == "room" ? selectedId : (string)document.Markers.FirstOrDefault(m => (string)m["id"] == selectedId)?["stageId"]);
            DestinationMovementWindow.OpenSnapshot(document.Text, stage, selectedKind == "marker" ? selectedId : null);
        }
        private void DrawTypes()
        {
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Named marker types", EditorStyles.boldLabel);
            var types = document.Types.Select(t => (string)t["id"]).ToArray();
            int index = Array.IndexOf(types, selectedType), next = EditorGUILayout.Popup("Placement type", index, types);
            if (next != index && next >= 0) {
                selectedType = types[next]; var t = document.Types.Single(v => (string)v["id"] == selectedType);
                newTypeId = selectedType; typeLabel = (string)t["label"]; typeKind = (string)t["kind"];
                typeWidth = (float)t["width"]; typeDepth = (float)t["depth"];
            }
            if (types.Contains(selectedType) && GUILayout.Button("Load selected type settings")) {
                var t = document.Types.Single(v => (string)v["id"] == selectedType);
                newTypeId = selectedType; typeLabel = (string)t["label"]; typeKind = (string)t["kind"];
                typeWidth = (float)t["width"]; typeDepth = (float)t["depth"];
            }
            newTypeId = EditorGUILayout.TextField("Type ID (new or existing)", newTypeId);
            typeLabel = EditorGUILayout.TextField("Type name", typeLabel);
            typeKind = EditorGUILayout.Popup("Kind", typeKind == "FURNITURE" ? 1 : 0, new[] { "Actor destination", "Furniture footprint" }) == 1 ? "FURNITURE" : "ACTOR_DESTINATION";
            typeWidth = EditorGUILayout.FloatField("Width (cells)", typeWidth); typeDepth = EditorGUILayout.FloatField("Depth (cells)", typeDepth);
            if (GUILayout.Button("Create / update named type")) {
                Apply("Edit marker type", d => d.PutType(newTypeId, typeLabel, typeKind, typeWidth, typeDepth));
                if (document.Types.Any(t => (string)t["id"] == newTypeId)) selectedType = newTypeId;
            }
            if (types.Contains(selectedType) && GUILayout.Button("Remove selected type")) Apply("Remove marker type", d => d.RemoveType(selectedType));
            EditorGUILayout.HelpBox("Types are art metadata. Furniture size is a footprint, not a Service or collision rule. Actor destination markers store position/facing; runtime movement integration is separate.", MessageType.None);
        }
        private void DrawDoors(string[] rooms)
        {
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Doors / connections", EditorStyles.boldLabel);
            var doors = document.Doors.Select(d => (string)d["transitionId"]).ToArray();
            int index = selectedKind == "door" ? Array.IndexOf(doors, selectedId) : -1;
            int next = EditorGUILayout.Popup("Existing door", index, doors);
            if (next != index && next >= 0) Select("door", doors[next]);
            bool editing = selectedKind == "door" && doors.Contains(selectedId);
            if (editing) EditorGUILayout.LabelField(selectedId, EditorStyles.miniBoldLabel);
            else newDoorId = EditorGUILayout.TextField("New door ID", newDoorId);
            if (!editing) doorArchetype = Popup("Authored door archetype", doorArchetype, DoorArchetypes);
            fromRoom = Popup("From room", fromRoom, rooms); toRoom = Popup("To room", toRoom, rooms);
            direction = Popup("Direction from", direction, MissionMapDocument.Directions);
            JObject[] edges = rooms.Length < 2 || fromRoom == toRoom ? Array.Empty<JObject>() : document.Boundaries(rooms[fromRoom], rooms[toRoom], MissionMapDocument.Directions[direction]).ToArray();
            boundary = Popup("Boundary cell", boundary, edges.Select(e => e["fromCell"].ToString(Newtonsoft.Json.Formatting.None)).ToArray());
            using (new EditorGUI.DisabledScope(edges.Length == 0))
                if (GUILayout.Button(editing ? "Apply door endpoints / anchor" : "Add door")) {
                    string id = editing ? selectedId : newDoorId;
                    if (!editing && doors.Contains(id)) error = "Door ID already exists. Select it to edit.";
                    else { Apply("Edit mission door", d => d.SetDoor(id, DoorArchetypes[Mathf.Clamp(doorArchetype, 0, DoorArchetypes.Length - 1)], rooms[fromRoom], rooms[toRoom], MissionMapDocument.Directions[direction], boundary)); Select("door", id); }
                }
            if (edges.Length == 0) EditorGUILayout.HelpBox("Choose two touching rooms and their shared cardinal side.", MessageType.Warning);
            if (editing) {
                if (GUILayout.Button("Remove door")) Apply("Remove mission door", d => d.RemoveDoor(selectedId));
                if (GUILayout.Button("New door…")) { selectedKind = "room"; selectedId = rooms.FirstOrDefault(); ReadSelection(); }
            }
            EditorGUILayout.HelpBox("Existing locks, access rules and reveal conditions are preserved. Exact boundary anchors are editor metadata; game renderers still use their existing door placement.", MessageType.None);
        }
        private Vector2 ToScreen(Vector2 world, Rect rect) => rect.position + pan + world * zoom;
        private Vector2 ToWorld(Vector2 point, Rect rect) => (point - rect.position - pan) / zoom;
        private static Color RoomColor(int index) => Color.HSVToRGB((index * .137f + .53f) % 1, .4f, .48f);
        private void DrawCanvas(Rect rect)
        {
            GUI.Box(rect, GUIContent.none); if (document == null) return;
            GUI.BeginClip(rect); var local = new Rect(0, 0, rect.width, rect.height);
            int mapWidth = (int)document.Root["map"]["width"], mapHeight = (int)document.Root["map"]["height"];
            var origin = ToScreen(Vector2.zero, local);
            EditorGUI.DrawRect(new Rect(origin, new Vector2(mapWidth * zoom, mapHeight * zoom)), new Color(.12f, .14f, .17f));
            Handles.BeginGUI(); Handles.color = new Color(.28f, .31f, .34f);
            for (int x = Math.Max(0, Mathf.FloorToInt(-pan.x / zoom)); x <= Math.Min(mapWidth, Mathf.CeilToInt((rect.width - pan.x) / zoom)); x++)
                Handles.DrawLine(ToScreen(new Vector2(x, 0), local), ToScreen(new Vector2(x, mapHeight), local));
            for (int y = Math.Max(0, Mathf.FloorToInt(-pan.y / zoom)); y <= Math.Min(mapHeight, Mathf.CeilToInt((rect.height - pan.y) / zoom)); y++)
                Handles.DrawLine(ToScreen(new Vector2(0, y), local), ToScreen(new Vector2(mapWidth, y), local));
            int roomIndex = 0;
            foreach (JObject room in document.Rooms) {
                string id = (string)room["stageId"]; bool selected = selectedKind == "room" && selectedId == id;
                foreach (var cell in room["cells"]) {
                    var cellRect = new Rect(ToScreen(new Vector2((float)cell["x"], (float)cell["y"]), local), Vector2.one * zoom);
                    EditorGUI.DrawRect(new Rect(cellRect.x + 1, cellRect.y + 1, zoom - 2, zoom - 2), selected ? new Color(.27f, .57f, .72f) : RoomColor(roomIndex));
                }
                var b = MissionMapDocument.Bounds(room); var label = ToScreen(new Vector2(b.x, b.y), local);
                string title = (string)room["playerLabel"] ?? (id.StartsWith("stage-", StringComparison.Ordinal) ? id.Substring(6) : id).Replace('-', ' ');
                var labelRect = new Rect(label.x + 3, label.y + 2, Math.Max(1, b.width * zoom - 6), 18);
                EditorGUI.DrawRect(labelRect, new Color(.08f, .10f, .12f, .75f));
                GUI.Label(labelRect, new GUIContent(title, id), EditorStyles.whiteMiniLabel); roomIndex++;
            }
            foreach (JObject door in document.Doors) DrawDoor(door, local);
            foreach (var instance in document.Instances.OfType<JObject>().Where(i => i["mapPosition"] is JObject)) {
                var p = ToScreen(new Vector2((float)instance["mapPosition"]["x"], (float)instance["mapPosition"]["y"]), local);
                EditorGUI.DrawRect(new Rect(p.x - 2, p.y - 2, 4, 4), Color.white);
                GUI.Label(new Rect(p.x - 5, p.y - 5, 10, 10), new GUIContent("", (string)instance["instanceId"]));
                if (instanceLabels && zoom >= 32) GUI.Label(new Rect(p.x + 3, p.y, 190, 18), (string)instance["instanceId"], EditorStyles.whiteMiniLabel);
            }
            foreach (var marker in document.Markers) DrawMarkerOnMap(marker, local);
            if (dragging && !panning) {
                var p = ToScreen(dragCurrent, local); Handles.color = Color.white;
                Handles.DrawWireDisc(new Vector3(p.x, p.y, 0), Vector3.forward, 9);
            }
            Handles.EndGUI(); GUI.EndClip();
            GUI.Label(new Rect(rect.x + 8, rect.yMax - 28, rect.width - 16, 22), "N ↑   Cyan: actor destination   Amber: furniture footprint   Red: invalid placement   All units: map cells", EditorStyles.miniLabel);
        }
        private void DrawDoor(JObject door, Rect rect)
        {
            string id = (string)door["transitionId"];
            var edges = document.Boundaries((string)door["fromStageId"], (string)door["toStageId"], (string)door["directionFrom"]).ToArray();
            var anchor = document.Anchors.FirstOrDefault(a => (string)a["transitionId"] == id) ?? edges.FirstOrDefault();
            if (anchor == null) {
                var a = MissionMapDocument.Bounds(document.Room((string)door["fromStageId"])); var b = MissionMapDocument.Bounds(document.Room((string)door["toStageId"]));
                Handles.color = Color.red; Handles.DrawDottedLine(ToScreen(new Vector2(a.x + .5f, a.y + .5f), rect), ToScreen(new Vector2(b.x + .5f, b.y + .5f), rect), 4); return;
            }
            var from = anchor["fromCell"]; var to = anchor["toCell"];
            var point = ToScreen(new Vector2(((float)from["x"] + (float)to["x"] + 1) / 2, ((float)from["y"] + (float)to["y"] + 1) / 2), rect);
            var box = new Rect(point.x - 7, point.y - 7, 14, 14);
            EditorGUI.DrawRect(box, selectedKind == "door" && selectedId == id ? Color.yellow : Color.green);
            if (GUI.Button(box, new GUIContent("", id), GUIStyle.none)) Select("door", id);
        }
        private void DrawMarkerOnMap(JObject marker, Rect rect)
        {
            var room = document.Room((string)marker["stageId"]); var b = MissionMapDocument.Bounds(room);
            var type = document.Types.FirstOrDefault(t => (string)t["id"] == (string)marker["typeId"]); if (type == null) return;
            var p = ToScreen(new Vector2(b.x + (float)marker["x"], b.y + (float)marker["y"]), rect);
            bool selected = selectedKind == "marker" && selectedId == (string)marker["id"];
            var color = MissionMapDocument.MarkerFits(room, marker, type) ? (string)type["kind"] == "FURNITURE" ? new Color(1, .68f, .22f) : Color.cyan : Color.red;
            float a = (float)marker["facing"] * Mathf.Deg2Rad, w = (float)type["width"] * zoom / 2, d = (float)type["depth"] * zoom / 2;
            Vector3 Corner(float x, float y) => p + new Vector2(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a));
            var corners = new[] { Corner(-w, -d), Corner(w, -d), Corner(w, d), Corner(-w, d), Corner(-w, -d) };
            Handles.color = new Color(color.r, color.g, color.b, .18f); Handles.DrawAAConvexPolygon(corners.Take(4).ToArray());
            Handles.color = selected ? Color.white : color; Handles.DrawAAPolyLine(selected ? 3 : 2, corners);
            var tip = p + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Math.Max(14, zoom * .4f);
            Handles.DrawAAPolyLine(2, p, tip); Handles.DrawWireDisc(new Vector3(p.x, p.y, 0), Vector3.forward, 4);
            GUI.Label(new Rect(p.x + 6, p.y + 4, 200, 22), (string)marker["label"], EditorStyles.whiteMiniLabel);
        }
        private void CancelGesture()
        {
            dragging = panning = false; if (GUIUtility.hotControl == canvasControl) GUIUtility.hotControl = 0;
        }
        private void HandleCanvas(Rect rect)
        {
            if (document == null) return;
            var ev = Event.current;
            if (dragging && (ev.type == EventType.Ignore || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)) { CancelGesture(); ev.Use(); Repaint(); return; }
            if (dragging && ev.type == EventType.MouseUp) {
                bool wasPan = panning; CancelGesture();
                if (!wasPan && Vector2.Distance(dragStart, dragCurrent) > .01f) {
                    if (selectedKind == "room") {
                        var b = MissionMapDocument.Bounds(document.Room(selectedId)); int dx = Mathf.RoundToInt(dragCurrent.x - dragStart.x), dy = Mathf.RoundToInt(dragCurrent.y - dragStart.y);
                        Apply("Move mission room", d => d.ResizeRoom(selectedId, b.x + dx, b.y + dy, b.width, b.height));
                    } else if (selectedKind == "marker") {
                        var marker = document.Markers.Single(m => (string)m["id"] == selectedId); var b = MissionMapDocument.Bounds(document.Room((string)marker["stageId"]));
                        float x = Mathf.Round((dragCurrent.x + dragOffset.x - b.x) * 4) / 4, y = Mathf.Round((dragCurrent.y + dragOffset.y - b.y) * 4) / 4;
                        Apply("Move mission marker", d => d.PutMarker(selectedId, (string)marker["label"], (string)marker["typeId"], (string)marker["stageId"], x, y, (float)marker["facing"], (string)marker["instanceId"]));
                    }
                }
                ev.Use(); Repaint(); return;
            }
            if (dragging && ev.type == EventType.MouseDrag) {
                if (panning) pan += ev.delta; else dragCurrent = ToWorld(ev.mousePosition, rect);
                ev.Use(); Repaint(); return;
            }
            if (!rect.Contains(ev.mousePosition)) return;
            var point = ToWorld(ev.mousePosition, rect);
            if (ev.type == EventType.ScrollWheel) {
                zoom = Mathf.Clamp(zoom * Mathf.Pow(1.1f, -ev.delta.y), 6, 160); pan = ev.mousePosition - rect.position - point * zoom; ev.Use(); Repaint(); return;
            }
            if (ev.type != EventType.MouseDown) return;
            if (ev.button == 2 || ev.button == 0 && ev.alt) { dragging = panning = true; GUIUtility.hotControl = canvasControl; ev.Use(); return; }
            if (ev.button != 0) return;
            var room = document.Rooms.OfType<JObject>().LastOrDefault(r => MissionMapDocument.Contains(r, point.x, point.y));
            if (tool == 2) {
                if (room == null) {
                    string id = newRoomId; Apply("Add mission room", d => d.AddRoom(id, StageArchetypes[stageArchetype], Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y), 2, 2));
                    if (document.Rooms.Any(r => (string)r["stageId"] == id)) { Select("room", id); tool = 0; newRoomId = "stage-" + Guid.NewGuid().ToString("N").Substring(0, 8); }
                }
                ev.Use(); return;
            }
            if (tool == 1 && room != null) {
                var b = MissionMapDocument.Bounds(room); string id = "marker-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                Apply("Place mission marker", d => d.PutMarker(id, document.Types.FirstOrDefault(t => (string)t["id"] == selectedType)?["label"]?.Value<string>() ?? "Marker", selectedType, (string)room["stageId"], Mathf.Round((point.x - b.x) * 4) / 4, Mathf.Round((point.y - b.y) * 4) / 4, 0));
                if (document.Markers.Any(m => (string)m["id"] == id)) Select("marker", id); ev.Use(); return;
            }
            var hit = document.Markers.LastOrDefault(m => {
                var b = MissionMapDocument.Bounds(document.Room((string)m["stageId"]));
                return Vector2.Distance(new Vector2(b.x + (float)m["x"], b.y + (float)m["y"]), point) * zoom < 13;
            });
            if (hit != null) {
                Select("marker", (string)hit["id"]); var b = MissionMapDocument.Bounds(document.Room((string)hit["stageId"]));
                dragOffset = new Vector2(b.x + (float)hit["x"], b.y + (float)hit["y"]) - point;
            } else if (room != null) Select("room", (string)room["stageId"]); else return;
            dragStart = dragCurrent = point; dragging = true; panning = false; GUIUtility.hotControl = canvasControl; ev.Use();
        }
    }
}
