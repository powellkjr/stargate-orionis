using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public sealed class OffworldMapGeneratorWindow : EditorWindow
    {
        [SerializeField] private string source = "demos/shared/data/offworld/missing-operative-001.finalized.json";
        [SerializeField] private string seed = "104729", serializedResult;
        [SerializeField] private int pattern, view;
        [SerializeField] private bool optionalGeography;
        [SerializeField] private string optionalRecipe;
        private static readonly string[] Patterns = { "HALLWAY", "ADJACENT", "OPEN" };
        private JObject result;
        private MissionMapDocument document;
        private RoomArtPreview preview;
        private Vector2 scroll;
        private string error, batch;
        public JObject Result => result;

        [MenuItem("Orionis/Art/Offworld Map Generator")]
        public static void Open()
        {
            var window = GetWindow<OffworldMapGeneratorWindow>("Offworld Map Generator");
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            minSize = new Vector2(1050, 680);
            wantsMouseMove = true;
            preview = new RoomArtPreview();
            if (!string.IsNullOrEmpty(serializedResult)) {
                try { Accept(JObject.Parse(serializedResult)); }
                catch (Exception exception) { error = exception.Message; }
            }
        }

        private void OnDisable() { preview?.Dispose(); preview = null; }

        private static string Quote(string value)
        {
            if (value.Contains('"') || value.Contains('\r') || value.Contains('\n'))
                throw new ArgumentException("Paths and seeds must not contain quotes or line breaks.");
            return "\"" + value + "\"";
        }

        public static JObject RunGenerator(string sourcePath, string generationSeed, string mode, bool batch = false, string content = null, bool enrich = false, string realization = null)
        {
            if (!Patterns.Contains(mode)) throw new ArgumentException("Unknown map pattern.");
            var root = MissionMapEditorWindow.RepositoryRoot;
            var arguments = Quote(Path.Combine(root, "unity/tools/offworld-map-generator.mjs")) +
                " --source " + Quote(Path.GetFullPath(Path.Combine(root, sourcePath))) +
                " --seed " + Quote(generationSeed) + " --pattern " + mode + (batch ? " --count 100" : "") +
                (content == null ? "" : " --content " + Quote(content)) + (enrich ? " --enrich authored" : "") +
                (enrich && !string.IsNullOrEmpty(realization) ? " --realization " + Quote(realization) : "");
            using var process = Process.Start(new ProcessStartInfo("node", arguments) {
                WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            });
            if (process == null) throw new InvalidOperationException("Could not start Node for generation.");
            var output = process.StandardOutput.ReadToEndAsync();
            var diagnostics = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(30000)) {
                process.Kill();
                throw new InvalidOperationException("Generation exceeded the lab's 30-second limit.");
            }
            string json = output.GetAwaiter().GetResult();
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidOperationException(diagnostics.GetAwaiter().GetResult());
            var response = JObject.Parse(json);
            if (process.ExitCode != 0 && response["status"] == null && response["failures"] == null)
                throw new InvalidOperationException(diagnostics.GetAwaiter().GetResult());
            return response;
        }

        public void Generate(string sourcePath, string generationSeed, string mode)
        {
            var generated = RunGenerator(sourcePath, generationSeed, mode, false, null, optionalGeography, optionalRecipe);
            source = sourcePath; seed = generationSeed; pattern = Array.IndexOf(Patterns, mode);
            Accept(generated);
        }

        public void GenerateEnriched(string sourcePath, string generationSeed, string recipeInstanceId = null)
        {
            optionalGeography = true; optionalRecipe = recipeInstanceId;
            Generate(sourcePath, generationSeed, Patterns[pattern]);
        }

        public void GenerateContent(string sourcePath, string generationSeed, bool compatible)
        {
            source = sourcePath; seed = generationSeed;
            if (compatible) pattern = Array.IndexOf(Patterns, "ADJACENT");
            Accept(RunGenerator(sourcePath, generationSeed, compatible ? "ADJACENT" : Patterns[pattern], false, compatible ? "compatible" : "review", optionalGeography, optionalRecipe));
            if ((string)result?["binding"]?["status"] == "READY_FOR_CLEARANCE") {
                result["binding"]["clearance"] = GeneratedContentClearance.Check((JObject)result["binding"]);
                serializedResult = result.ToString();
            }
        }

        public void ExportHandoff(string path)
        {
            if ((string)result?["binding"]?["status"] != "READY_FOR_CLEARANCE") throw new InvalidOperationException("Content compatibility has not passed.");
            var binding = (JObject)result["binding"];
            binding["clearance"] = GeneratedContentClearance.Check(binding);
            if ((string)binding["clearance"]["status"] != "PASSED") throw new InvalidOperationException("Clearance has not passed.");
            string root = MissionMapEditorWindow.RepositoryRoot;
            string input = Path.GetFullPath(Path.Combine(root, source)), destination = Path.GetFullPath(path);
            string report = destination + ".review.json";
            if (string.Equals(input, destination, StringComparison.OrdinalIgnoreCase) || File.Exists(destination) || File.Exists(report))
                throw new InvalidOperationException("Choose a new handoff file; source missions and existing files are preserved.");
            using var sha = System.Security.Cryptography.SHA256.Create();
            string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(input))).Replace("-", "").ToLowerInvariant();
            if (hash != (string)result["provenance"]["sourceSha256"]) throw new InvalidOperationException("Source changed; regenerate the content review.");
            foreach (var fingerprint in result["trace"]?["enrichment"]?["sourceFingerprints"] as JArray ?? new JArray()) {
                string dependency = Path.Combine(root, (string)fingerprint["path"]);
                string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(dependency))).Replace("-", "").ToLowerInvariant();
                if (actual != (string)fingerprint["sha256"]) throw new InvalidOperationException("Enrichment authority changed; regenerate the review: " + fingerprint["path"]);
            }
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string temporaryReport = temporary + ".review.json"; bool created = false;
            try {
                File.WriteAllText(temporary, binding["mission"].ToString() + "\n");
                MissionMapEditorWindow.ValidateFile(temporary);
                serializedResult = result.ToString();
                File.WriteAllText(temporaryReport, serializedResult + "\n");
                File.Move(temporary, destination); created = true;
                File.Move(temporaryReport, report);
            } catch { if (created) File.Delete(destination); throw; }
            finally { if (File.Exists(temporary)) File.Delete(temporary); if (File.Exists(temporaryReport)) File.Delete(temporaryReport); }
        }

        private void Accept(JObject generated)
        {
            result = generated; serializedResult = generated.ToString(); document = null;
            error = (string)result["status"] == "VALID" ? null : string.Join("\n", result["trace"]["diagnostics"].Values<string>());
            if (error != null) return;
            document = new MissionMapDocument(((string)result["binding"]?["status"] == "READY_FOR_CLEARANCE" ? result["binding"]["mission"] : result["document"]).ToString());
            var modules = new List<RoomArtModule>();
            bool open = (string)result["request"]["pattern"] == "OPEN";
            foreach (var stage in document.Rooms.OfType<JObject>()) {
                string id = (string)stage["stageId"];
                var cells = stage["cells"].Select(cell => new Vector2Int((int)cell["x"], -(int)cell["y"] - 1)).ToArray();
                var doors = new List<RoomArtEdge>();
                foreach (var transition in document.Doors.OfType<JObject>()) {
                    if (IsBlocked((string)transition["transitionId"])) continue;
                    bool from = (string)transition["fromStageId"] == id;
                    if (!from && (string)transition["toStageId"] != id) continue;
                    var anchor = document.Anchors.Single(a => (string)a["transitionId"] == (string)transition["transitionId"]);
                    var cell = anchor[from ? "fromCell" : "toCell"];
                    var side = (RoomArtSide)Enum.Parse(typeof(RoomArtSide), (string)transition[from ? "directionFrom" : "directionTo"], true);
                    doors.Add(new RoomArtEdge(new Vector2Int((int)cell["x"], -(int)cell["y"] - 1), side));
                }
                modules.AddRange(RoomArtTopology.Build(cells, doors).Where(module => !open || module.Role == RoomArtRole.Floor));
            }
            preview.Rebuild(modules, 1);
        }

        private void Try(Action action)
        {
            try { error = null; action(); }
            catch (Exception exception) { error = exception.Message; }
            Repaint();
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove) Repaint();
            const float sidebar = 330;
            GUILayout.BeginArea(new Rect(0, 0, sidebar, position.height));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("OFFWORLD MAP GENERATOR · M1", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Lab geometry and content review. Compatible export creates a separate mission copy; it never installs or changes the active mission.", MessageType.Info);
            source = EditorGUILayout.TextField("Authored source", source);
            if (GUILayout.Button("Choose authored source…")) {
                var path = EditorUtility.OpenFilePanel("Stage requirements from authored mission",
                    Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld"), "json");
                if (!string.IsNullOrEmpty(path)) source = path;
            }
            seed = EditorGUILayout.TextField("Seed", seed);
            pattern = EditorGUILayout.Popup("Pattern", pattern, Patterns);
            optionalGeography = EditorGUILayout.Toggle("Authored optional geography", optionalGeography);
            if (result?["trace"]?["enrichment"] is JObject enrichment) {
                EditorGUILayout.LabelField("M2 enrichment", (string)enrichment["status"]);
                EditorGUILayout.HelpBox("Uses the existing shared Mission Author catalogs and admission. This is a geometry/Recipe-reference review, not a second authoring engine or method execution.", MessageType.Info);
                var recipes = enrichment["registry"]["entries"].SelectMany(e => e["realizations"]).Select(r => (string)r["recipeInstanceId"]).Distinct().OrderBy(id => id, StringComparer.Ordinal).ToArray();
                var choices = new[] { "Seeded authored method" }.Concat(recipes).ToArray();
                int selected = Array.IndexOf(recipes, optionalRecipe) + 1;
                int next = EditorGUILayout.Popup("Realization reference", Mathf.Max(0, selected), choices);
                optionalRecipe = next == 0 ? null : recipes[next - 1];
                foreach (string diagnostic in enrichment["diagnostics"].Values<string>()) EditorGUILayout.LabelField(diagnostic, EditorStyles.wordWrappedMiniLabel);
                foreach (var addition in enrichment["additions"]) {
                    var method = addition["realization"]; var recipe = method["recipe"];
                    EditorGUILayout.LabelField(addition["stageId"] + " / " + addition["environmentId"] + " / " + addition["cells"].Count() + " optional cells", EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.LabelField(method["recipeInstanceId"] + " / " + recipe["profession"] + " " + recipe["minimumTier"] + " / " + recipe["requiredToolService"], EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.LabelField("Authored condition: " + recipe["requiresState"], EditorStyles.wordWrappedMiniLabel);
                }
            }
            if (GUILayout.Button("Generate nominal map", GUILayout.Height(30))) Try(() => Generate(source, seed, Patterns[pattern]));
            if (GUILayout.Button("Review content on selected pattern")) Try(() => GenerateContent(source, seed, false));
            if (GUILayout.Button("Find compatible authored layout")) Try(() => GenerateContent(source, seed, true));
            if (result?["binding"] is JObject binding) {
                EditorGUILayout.LabelField("Content binding", (string)binding["status"]);
                foreach (string diagnostic in binding["diagnostics"].Values<string>()) EditorGUILayout.HelpBox(diagnostic, MessageType.Warning);
                if (binding["clearance"] is JObject clearance) {
                    EditorGUILayout.LabelField("Static clearance", (string)clearance["status"]);
                    foreach (string note in clearance["notes"]?.Values<string>() ?? Enumerable.Empty<string>()) EditorGUILayout.LabelField(note, EditorStyles.wordWrappedMiniLabel);
                    foreach (string diagnostic in clearance["diagnostics"].Values<string>()) EditorGUILayout.HelpBox(diagnostic, MessageType.Warning);
                }
                using (new EditorGUI.DisabledScope((string)binding["clearance"]?["status"] != "PASSED"))
                    if (GUILayout.Button("Export reviewed mission copy…")) Try(() => {
                        string path = EditorUtility.SaveFilePanel("New reviewed mission copy (not installed)", Path.Combine(MissionMapEditorWindow.RepositoryRoot, ".testing"), "generated-mission-review", "json");
                        if (!string.IsNullOrEmpty(path)) ExportHandoff(path);
                    });
            }
            if (GUILayout.Button("Next seed")) {
                seed = long.TryParse(seed, out long number) && number < long.MaxValue ? (number + 1).ToString() : seed + "-next";
                Try(() => Generate(source, seed, Patterns[pattern]));
            }
            if (GUILayout.Button("Validate 100 seeds per pattern")) Try(() => {
                var summary = RunGenerator(source, seed, Patterns[pattern], true);
                batch = summary["passed"] + " / " + summary["total"] + " layouts passed.";
                if ((int)summary["failed"] > 0) error = summary["failures"].ToString();
            });
            if (!string.IsNullOrEmpty(batch)) EditorGUILayout.HelpBox(batch, MessageType.Info);
            view = GUILayout.Toolbar(view, new[] { "Stage map", "3D preview" });
            if (view == 1) {
                preview.Yaw = EditorGUILayout.Slider("Yaw", preview.Yaw, -180, 180);
                preview.Pitch = EditorGUILayout.Slider("Pitch", preview.Pitch, 15, 90);
                preview.Zoom = EditorGUILayout.Slider("Zoom", preview.Zoom, .35f, 3);
            }
            if (result != null) {
                EditorGUILayout.LabelField("Status", (string)result["status"]);
                EditorGUILayout.LabelField("Algorithm", (string)result["trace"]["algorithm"]);
                if (document != null) {
                    EditorGUILayout.LabelField("Generated seed", (string)result["request"]["seed"]);
                    EditorGUILayout.LabelField("Generated pattern", (string)result["request"]["pattern"]);
                    EditorGUILayout.LabelField("Required major Stages", document.Rooms.Count.ToString());
                    EditorGUILayout.LabelField("Nominal connections", document.Doors.Count.ToString());
                    if (result["trace"]?["hallways"] is JObject halls) {
                        EditorGUILayout.LabelField("Junction cells", halls["junctions"].Count().ToString());
                        EditorGUILayout.LabelField("Hidden passages", halls["hiddenPassages"].Count().ToString());
                        EditorGUILayout.LabelField("Blocked doors", halls["blockedDoorIds"].Count().ToString());
                        EditorGUILayout.HelpBox("Blue: main hall. Teal: branches. Gold: hidden routes. Red: blocked doors. Blocked rooms remain reachable through hidden passages. Preview states only; no gameplay locks are authored.", MessageType.Info);
                    }
                    EditorGUILayout.LabelField("Map cells", document.Root["map"]["width"] + " × " + document.Root["map"]["height"]);
                    EditorGUILayout.LabelField("Entry", (string)result["request"]["entryStageId"]);
                    EditorGUILayout.LabelField("Source hash", ((string)result["provenance"]?["sourceSha256"])?.Substring(0, 12));
                    foreach (var stage in document.Rooms.OfType<JObject>())
                        EditorGUILayout.LabelField((string)stage["stageId"] + " · required / reachable", EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.Space();
                    foreach (var edge in document.Doors)
                        EditorGUILayout.LabelField(edge["fromStageId"] + " → " + edge["toStageId"] + " · " + edge["directionFrom"] +
                            (IsBlocked((string)edge["transitionId"]) ? " · BLOCKED" : IsHidden((string)edge["transitionId"]) ? " · HIDDEN" : ""), EditorStyles.wordWrappedMiniLabel);
                }
            }
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
            var canvas = new Rect(sidebar + 8, 8, position.width - sidebar - 16, position.height - 16);
            if (document == null) GUI.Box(canvas, "Choose a source and generate a map.");
            else if (view == 1) preview.Draw(canvas);
            else DrawMap(canvas);
        }

        private bool IsBlocked(string id) => result?["trace"]?["hallways"]?["blockedDoorIds"]?.Values<string>().Contains(id) == true;
        private bool IsHidden(string id) => result?["trace"]?["hallways"]?["hiddenPassages"]?.Any(p => (string)p["transitionId"] == id) == true;

        private void DrawMap(Rect canvas)
        {
            GUI.Box(canvas, GUIContent.none);
            int width = (int)document.Root["map"]["width"], height = (int)document.Root["map"]["height"];
            float scale = Mathf.Min((canvas.width - 20) / width, (canvas.height - 20) / height);
            var origin = new Vector2(canvas.center.x - width * scale / 2, canvas.center.y - height * scale / 2);
            int index = 0;
            string hover = "Hover a cell for Stage coordinates.";
            foreach (var stage in document.Rooms.OfType<JObject>()) {
                var color = Color.HSVToRGB(index++ * .618034f % 1, .38f, .64f);
                foreach (var cell in stage["cells"]) {
                    var rect = new Rect(origin.x + (int)cell["x"] * scale, origin.y + (int)cell["y"] * scale, scale - .6f, scale - .6f);
                    EditorGUI.DrawRect(rect, color);
                    if (rect.Contains(Event.current.mousePosition)) hover = stage["stageId"] + " · cell " + cell["x"] + ", " + cell["y"];
                }
                var room = result["trace"]["placements"].Single(p => (string)p["stageId"] == (string)stage["stageId"])["room"];
                var label = new Rect(origin.x + (int)room["x"] * scale + 2, origin.y + (int)room["y"] * scale + 2,
                    Mathf.Max(95, (int)room["width"] * scale - 4), 35);
                GUI.Label(label, (string)stage["stageId"], EditorStyles.whiteMiniLabel);
            }
            Handles.BeginGUI();
            Vector3 Point(JToken c) => new Vector3(origin.x + ((int)c["x"] + .5f) * scale, origin.y + ((int)c["y"] + .5f) * scale, 0);
            if (result["trace"]?["enrichment"]?["additions"] is JArray additions) {
                foreach (var addition in additions) foreach (var c in addition["cells"]) {
                    var cell = new Rect(origin.x + (int)c["x"] * scale, origin.y + (int)c["y"] * scale, scale - .6f, scale - .6f);
                    EditorGUI.DrawRect(cell, new Color(.48f, .72f, .32f));
                    if (cell.Contains(Event.current.mousePosition)) hover = "Optional recess / " + addition["environmentId"] + " / " + addition["realization"]["recipeInstanceId"];
                }
            }
            if (result["trace"]?["hallways"] is JObject halls) {
                void PaintCells(JToken cells, Color color) {
                    foreach (var c in cells) EditorGUI.DrawRect(new Rect(origin.x + (int)c["x"] * scale,
                        origin.y + (int)c["y"] * scale, scale - .6f, scale - .6f), color);
                }
                PaintCells(halls["ordinaryCells"], new Color(.23f, .44f, .5f));
                PaintCells(halls["mainPath"], new Color(.12f, .65f, .76f));
                foreach (var passage in halls["hiddenPassages"]) {
                    Handles.color = new Color(.95f, .75f, .35f);
                    var cells = passage["cells"].ToArray();
                    for (int i = 1; i < cells.Length; i++) Handles.DrawDottedLine(Point(cells[i - 1]), Point(cells[i]), 4);
                }
                Handles.color = Color.white;
                foreach (var junction in halls["junctions"]) Handles.DrawSolidDisc(Point(junction), Vector3.forward, Mathf.Max(2, scale * .17f));
            }
            foreach (var anchor in document.Anchors) {
                string id = (string)anchor["transitionId"];
                Handles.color = IsBlocked(id) ? new Color(.96f, .25f, .32f) : IsHidden(id) ? new Color(.95f, .75f, .35f) : new Color(.4f, .95f, .8f);
                Handles.DrawAAPolyLine(4, Point(anchor["fromCell"]), Point(anchor["toCell"]));
                if (IsBlocked(id)) {
                    var center = (Point(anchor["fromCell"]) + Point(anchor["toCell"])) / 2;
                    var delta = (Point(anchor["toCell"]) - Point(anchor["fromCell"])).normalized;
                    var across = new Vector3(-delta.y, delta.x, 0) * Mathf.Max(4, scale * .4f);
                    Handles.DrawAAPolyLine(5, center - across, center + across);
                }
            }
            Handles.EndGUI();
            if (result["binding"]?["instances"] is JArray subjects) {
                Handles.BeginGUI();
                if (result["binding"]?["mission"]?["mapPresentation"] is JObject presentation) {
                    foreach (var marker in presentation["markers"]) {
                        var type = presentation["markerTypes"].Single(t => (string)t["id"] == (string)marker["typeId"]);
                        var room = document.Room((string)marker["stageId"]); var bounds = MissionMapDocument.Bounds(room);
                        float x = bounds.x + (float)marker["x"], y = bounds.y + (float)marker["y"];
                        var center = new Vector3(origin.x + x * scale, origin.y + y * scale, 0);
                        Handles.color = (string)type["kind"] == "FURNITURE" ? new Color(.8f, .6f, 1) : Color.green;
                        float angle = (float)marker["facing"] * Mathf.Deg2Rad;
                        Vector3 Corner(float cx, float cy) => center + new Vector3(cx * Mathf.Cos(angle) - cy * Mathf.Sin(angle), cx * Mathf.Sin(angle) + cy * Mathf.Cos(angle), 0) * scale;
                        float w = (float)type["width"] / 2, h = (float)type["depth"] / 2;
                        Handles.DrawAAPolyLine(2, Corner(-w, -h), Corner(w, -h), Corner(w, h), Corner(-w, h), Corner(-w, -h));
                        if (Vector2.Distance(center, Event.current.mousePosition) < 9) hover = marker["id"] + " · " + type["kind"];
                    }
                }
                foreach (var subject in subjects) {
                    var p = subject["position"];
                    var point = new Vector3(origin.x + (float)p["x"] * scale, origin.y + (float)p["y"] * scale, 0);
                    Handles.color = (string)subject["kind"] == "PERSON" ? Color.white : new Color(.9f, .65f, 1);
                    Handles.DrawSolidDisc(point, Vector3.forward, Mathf.Max(2, scale * .10f));
                    if (Vector2.Distance(point, Event.current.mousePosition) < 9) hover = subject["instanceId"] + " · " + subject["positionSource"];
                }
                Handles.EndGUI();
            }
            GUI.Label(new Rect(canvas.x + 8, canvas.yMax - 25, canvas.width - 16, 22), hover, EditorStyles.whiteMiniLabel);
        }
    }
}
