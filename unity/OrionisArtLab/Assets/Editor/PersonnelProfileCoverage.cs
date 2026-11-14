using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEngine;

namespace Orionis.Editor
{
    public sealed partial class PersonnelAppearanceWindow
    {
        // Uses a disposable preview window; existing user's editor draft is never opened or saved.
        public static object FillMissingModelPortraits(int limit = 8)
        {
            if (new DirectoryInfo(Application.dataPath).Parent.Name != "OrionisArtLab") throw new Exception("Use the independent character lab.");
            string output = Path.Combine(Root, "artwork/personnel-configuration/profile-coverage");
            string portraits = Path.Combine(Root, "artwork/personnel-configuration/portraits");
            Directory.CreateDirectory(output); Directory.CreateDirectory(portraits);
            string backup = Path.Combine(output, "before-character-appearances.json");
            if (!File.Exists(backup)) File.Copy(CharacterAppearanceStore.DataPath, backup);
            string reportPath = Path.Combine(output, "captures.json");
            var captures = File.Exists(reportPath) ? JArray.Parse(File.ReadAllText(reportPath)) : new JArray();
            var window = CreateInstance<PersonnelAppearanceWindow>();
            int rendered = 0, retained = 0, total = 0;
            try {
                if (window.index == null || window.library == null) throw new Exception("Personnel index/library is unavailable: " + window.status);
                foreach (var person in window.index.units.Concat(window.index.npcs)) {
                    total++;
                    var expected = CharacterAppearanceStore.Read()[person.kind]?[person.key]?.DeepClone();
                    var saved = expected?.ToObject<CharacterLook>() ?? window.DefaultLook(person);
                    CharacterAppearanceStore.Validate(saved, window.library);
                    string existing = string.IsNullOrEmpty(saved.portraitImage) ? "" : Path.Combine(portraits, saved.portraitImage + ".png");
                    if (existing != "" && File.Exists(existing) && new FileInfo(existing).Length > 1000) { retained++; continue; }
                    if (rendered >= limit) continue;
                    var renderLook = JsonUtility.FromJson<CharacterLook>(JsonUtility.ToJson(saved));
                    if (string.IsNullOrEmpty(renderLook.bareHead)) renderLook.bareHead = (string)window.bindings["heads"]?[renderLook.head]?["bareHead"] ?? "";
                    window.look = renderLook; window.CapturePortrait();
                    if (window.pendingPortrait == null || window.pendingPortrait.Length < 10000 || window.customPortrait.GetPixels32().Select(p => (p.r << 16) | (p.g << 8) | p.b).Distinct().Count() < 100)
                        throw new Exception("Blank model portrait: " + person.key);
                    string image = window.look.portraitImage;
                    File.WriteAllBytes(Path.Combine(portraits, image + ".png"), window.pendingPortrait);
                    // Only the image source changes on existing records. Keep actual helmet/equipment choices.
                    saved.portraitImage = image; saved.portraitId = "";
                    CharacterAppearanceStore.Save(CharacterAppearanceStore.DataPath, person.kind, person.key, expected, saved);
                    captures.Add(new JObject { ["kind"] = person.kind, ["key"] = person.key, ["label"] = person.label,
                        ["portraitImage"] = image, ["createdLook"] = expected == null,
                        ["savedLook"] = JObject.FromObject(saved), ["portraitLook"] = JObject.FromObject(CharacterAppearanceLibrary.WithoutHelmet(renderLook)) });
                    File.WriteAllText(reportPath, captures.ToString()); rendered++;
                }
                return new { passed = true, total, retained, rendered, remaining = total - retained - rendered, helmetOff = true, existingPortraitsPreserved = true };
            } finally { DestroyImmediate(window); }
        }
    }
}
