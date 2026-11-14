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

        public static JObject RunGenerator(string sourcePath, string generationSeed, string mode, bool batch = false)
        {
            if (!Patterns.Contains(mode)) throw new ArgumentException("Unknown map pattern.");
            var root = MissionMapEditorWindow.RepositoryRoot;
            var arguments = Quote(Path.Combine(root, "unity/tools/offworld-map-generator.mjs")) +
                " --source " + Quote(Path.GetFullPath(Path.Combine(root, sourcePath))) +
                " --seed " + Quote(generationSeed) + " --pattern " + mode + (batch ? " --count 100" : "");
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
            var generated = RunGenerator(sourcePath, generationSeed, mode);
            source = sourcePath; seed = generationSeed; pattern = Array.IndexOf(Patterns, mode);
            Accept(generated);
        }

        private void Accept(JObject generated)
        {
            result = generated; serializedResult = generated.ToString(); document = null;
            error = (string)result["status"] == "VALID" ? null : string.Join("\n", result["trace"]["diagnostics"].Values<string>());
            if (error != null) return;
            document = new MissionMapDocument(result["document"].ToString());
            var modules = new List<RoomArtModule>();
            bool open = (string)result["request"]["pattern"] == "OPEN";
            foreach (var stage in document.Rooms.OfType<JObject>()) {
                string id = (string)stage["stageId"];
                var cells = stage["cells"].Select(cell => new Vector2Int((int)cell["x"], -(int)cell["y"] - 1)).ToArray();
                var doors = new List<RoomArtEdge>();
                foreach (var transition in document.Doors.OfType<JObject>()) {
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
            EditorGUILayout.HelpBox("Topology preview. Mission content and objective feasibility require a binding pass.", MessageType.Info);
            source = EditorGUILayout.TextField("Authored source", source);
            if (GUILayout.Button("Choose authored source…")) {
                var path = EditorUtility.OpenFilePanel("Stage requirements from authored mission",
                    Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld"), "json");
                if (!string.IsNullOrEmpty(path)) source = path;
            }
            seed = EditorGUILayout.TextField("Seed", seed);
            pattern = EditorGUILayout.Popup("Pattern", pattern, Patterns);
            if (GUILayout.Button("Generate nominal map", GUILayout.Height(30))) Try(() => Generate(source, seed, Patterns[pattern]));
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
                    EditorGUILayout.LabelField("Map cells", document.Root["map"]["width"] + " × " + document.Root["map"]["height"]);
                    EditorGUILayout.LabelField("Entry", (string)result["request"]["entryStageId"]);
                    EditorGUILayout.LabelField("Source hash", ((string)result["provenance"]?["sourceSha256"])?.Substring(0, 12));
                    foreach (var stage in document.Rooms.OfType<JObject>())
                        EditorGUILayout.LabelField((string)stage["stageId"] + " · required / reachable", EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.Space();
                    foreach (var edge in document.Doors)
                        EditorGUILayout.LabelField(edge["fromStageId"] + " → " + edge["toStageId"] + " · " + edge["directionFrom"], EditorStyles.wordWrappedMiniLabel);
                }
            }
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.EndScrollView(); GUILayout.EndArea();
            var canvas = new Rect(sidebar + 8, 8, position.width - sidebar - 16, position.height - 16);
            if (document == null) GUI.Box(canvas, "Choose a source and generate a map.");
            else if (view == 1) preview.Draw(canvas);
            else DrawMap(canvas);
        }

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
            Handles.color = Color.yellow;
            foreach (var anchor in document.Anchors) {
                Vector3 Point(JToken c) => new Vector3(origin.x + ((int)c["x"] + .5f) * scale, origin.y + ((int)c["y"] + .5f) * scale, 0);
                Handles.DrawAAPolyLine(4, Point(anchor["fromCell"]), Point(anchor["toCell"]));
            }
            Handles.EndGUI();
            GUI.Label(new Rect(canvas.x + 8, canvas.yMax - 25, canvas.width - 16, 22), hover, EditorStyles.whiteMiniLabel);
        }
    }
}
