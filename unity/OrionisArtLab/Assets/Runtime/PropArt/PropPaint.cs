using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.PropArt
{
    [Serializable] public sealed class PropPaintEntry
    {
        public string id; public GameObject prefab; public Material material; public string[] meshNames; public Mesh[] meshes;
        public bool accent;
    }
    public static class PropPaint
    {
        static PropPaintEntry[] entries;
        static Dictionary<Mesh,PropPaintEntry> meshEntries;static Dictionary<string,PropPaintEntry> idEntries;
        static TextAsset settings;static string previousSettings;static JObject settingsData;static int settingsFrame=-1;
        public static PropPaintEntry[] Entries => entries ??= Resources.LoadAll<PropPaintCatalog>("PropColors").SelectMany(c => c.entries).GroupBy(e=>e.id).Select(group=>group.First()).ToArray();
        public static void Reload() { entries = null; meshEntries=null; idEntries=null; settings=null; settingsData=null; previousSettings=null; settingsFrame=-1; }
        public static PropPaintEntry Find(string id) { if(idEntries==null){idEntries=Entries.GroupBy(e=>e.id).ToDictionary(g=>g.Key,g=>g.First());meshEntries=new Dictionary<Mesh,PropPaintEntry>();foreach(var e in Entries)foreach(var mesh in e.meshes??Array.Empty<Mesh>())if(mesh&&!meshEntries.ContainsKey(mesh))meshEntries.Add(mesh,e);}return id!=null&&idEntries.TryGetValue(id,out var entry)?entry:null; }
        public static (string paint, string accent) Saved(string id)
        {
            if(!settings)settings=Resources.Load<TextAsset>("PropColors/settings");if(!settings)return("","");
            if(settingsData==null||!Application.isPlaying||settingsFrame!=Time.frameCount){string text=settings.text;if(text!=previousSettings){settingsData=JObject.Parse(text);previousSettings=text;}settingsFrame=Time.frameCount;}
            var entry=settingsData["assets"]?[id];
            return ((string)entry?["paint"] ?? "", (string)entry?["accent"] ?? "");
        }
        public static void Apply(GameObject root, string id = null, string paint = null, string accent = null)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) {
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : null;
                var entry = Find(id);
                if(entry==null&&mesh)meshEntries.TryGetValue(mesh,out entry);
                entry ??= mesh?Find(mesh.name):null;entry ??= Find(renderer.name);
                if (entry == null || !entry.material) continue;
                var saved = paint==null||accent==null?Saved(entry.id):("",""); string primary = paint ?? saved.Item1, secondary = accent ?? saved.Item2;
                bool usePaint = ColorUtility.TryParseHtmlString(primary, out var color), useAccent = ColorUtility.TryParseHtmlString(secondary, out var trim);
                // Keep the original material/rendering when no replacement is selected.
                var owner = renderer.GetComponent<PropPaintOriginal>();
                if (!owner && !usePaint && !useAccent) continue;
                if (!owner) { owner = renderer.gameObject.AddComponent<PropPaintOriginal>(); owner.original = renderer.sharedMaterials; }
                if(usePaint||useAccent){if(owner.paint==primary&&owner.accent==secondary&&renderer.sharedMaterial==entry.material)continue;owner.paint=primary;owner.accent=secondary;}
                if (!usePaint && !useAccent) { renderer.sharedMaterials = owner.original; renderer.SetPropertyBlock(null); owner.paint=owner.accent=null; continue; }
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => entry.material).ToArray();
                var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                block.SetFloat("_ApplyPaint", usePaint ? 1 : 0); block.SetFloat("_ApplyAccent", useAccent && entry.accent ? 1 : 0);
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                block.SetColor("_PaintColor", linear ? color.linear : color); block.SetColor("_AccentColor", linear ? trim.linear : trim);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
