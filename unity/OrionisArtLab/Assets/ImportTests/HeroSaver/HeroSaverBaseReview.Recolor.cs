using System;
using System.Collections.Generic;
using UnityEngine;

namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  const string PilotHairCapture = "2026-11-14T02-32-55-559Z";
  const string PilotShirtCapture = "2026-11-15T03-56-01-301Z";
  const string RecolorResources = "HeroSaverRecolor/";
  readonly Dictionary<Texture, RenderTexture> recolorAtlases = new();
  Material recolorBlit;
  Texture pilotHairAtlas;
  bool recolorEnabled, previewRecolorMask;
  string skinColor = "#A66A53", hairColor = "#7656AC";

  public bool LoadRecolorPilot()
  {
   if (!moduleCatalog) return false;
   var options = moduleCatalog.options;
   int shirt = Array.FindIndex(options, o => o.slot == "Chest" && o.capture == PilotShirtCapture && o.label == "shirtArcaneMachinist");
   int hair = Array.FindIndex(options, o => o.slot == "Hair" && o.capture == PilotHairCapture && o.label == "halfPonytailShort");
   if (shirt < 0 || hair < 0) return false;
   var hairParts = options[CanonicalOption(hair)].parts;
   pilotHairAtlas = hairParts[0].material.GetTexture("_BaseMap");
   SelectOutfit(-1, 0);
   SelectModule("Chest", shirt, 0);
   SelectModule("Hair", hair, 0);
   foreach (string slot in new[] { "Legs", "Feet" })
   {
    int part = Array.FindIndex(options, o => o.slot == slot && o.capture == PilotShirtCapture);
    if (part >= 0) SelectModule(slot, part, 0);
   }
   recolorEnabled = true;
   SetDisplay(0);
   return true;
  }

  void DrawRecolorPilot()
  {
   GUILayout.BeginHorizontal();
   if (GUILayout.Button(new GUIContent("Load recolor sample", "Replaces the male preview outfit with the pilot shirt, pants, boots and half ponytail.")))
    LoadRecolorPilot();
   if (recolorEnabled)
   {
    GUILayout.Label("Skin", GUILayout.Width(30));
    string skin = GUILayout.TextField(skinColor, 7, GUILayout.Width(65));
    GUILayout.Label("Hair", GUILayout.Width(30));
    string hair = GUILayout.TextField(hairColor, 7, GUILayout.Width(65));
    bool mask = GUILayout.Toggle(previewRecolorMask, "Masks");
    if (skin != skinColor || hair != hairColor || mask != previewRecolorMask)
    {
     skinColor = skin;
     hairColor = hair;
     previewRecolorMask = mask;
     ClearRecolorAtlases();
     SetDisplay(0);
    }
    if (GUILayout.Button("Source colors", GUILayout.Width(105)))
    {
     recolorEnabled = false;
     previewRecolorMask = false;
     ClearRecolorAtlases();
     SetDisplay(0);
    }
   }
   GUILayout.EndHorizontal();
  }

  void ApplyRecolorPilot(Renderer renderer, Material[] sourceMaterials, MaterialPropertyBlock block)
  {
   if (!recolorEnabled || displayMode != 0 || !renderer.transform.IsChildOf(pivots[0])) return;
   for (int i = 0; i < sourceMaterials.Length; i++)
   {
    var material = sourceMaterials[i];
    if (!material || !material.HasProperty("_BaseMap")) continue;
    var source = material.GetTexture("_BaseMap");
    if (!source) continue;
    bool isHair = source == pilotHairAtlas;
    string maskName = isHair ? "half-ponytail"
     : source.name == "face-colorAtlasMap" ? "male-face"
     : source.name == "bodyUpper-colorAtlasMap" ? "male-upper"
     : source.name == "bodyLower-colorAtlasMap" || source.name == "05_unnamed_5-colorAtlasMap" ? "male-lower"
     : source.name == "humanEarLowerL-colorAtlasMap" || source.name == "humanEarLowerR-colorAtlasMap" ? "male-ears"
     : null;
    if (maskName == null) continue;
    bool validColor = ColorUtility.TryParseHtmlString(isHair ? hairColor : skinColor, out var color);
    if (!previewRecolorMask && !validColor) continue;
    if (!recolorAtlases.TryGetValue(source, out var atlas))
    {
     var mask = Resources.Load<Texture2D>(RecolorResources + maskName);
     var shader = Resources.Load<Shader>(RecolorResources + "RecolorAtlas");
     if (!mask || !shader || !shader.isSupported) continue;
     if (!recolorBlit) recolorBlit = new Material(shader);
     atlas = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32)
     {
      name = "HeroSaver " + maskName + " preview",
      wrapMode = source.wrapMode,
      filterMode = source.filterMode,
      useMipMap = true,
      autoGenerateMips = true
     };
     recolorBlit.SetTexture("_RegionMask", mask);
     recolorBlit.SetColor("_Target", color);
     recolorBlit.SetColor("_Reference", isHair ? new Color(.13f,.09f,.07f) : new Color(.88f,.65f,.50f));
     recolorBlit.SetColor("_MaskColor", isHair ? Color.magenta : Color.cyan);
     recolorBlit.SetFloat("_ShowMask", previewRecolorMask ? 1 : 0);
     var previous = RenderTexture.active;
     try { Graphics.Blit(source, atlas, recolorBlit); }
     finally { RenderTexture.active = previous; }
     recolorAtlases.Add(source, atlas);
    }
    block.SetTexture("_BaseMap", atlas);
    renderer.SetPropertyBlock(block, i);
    block.Clear();
    block.SetFloat("_Smoothness", gloss);
   }
  }

  void ClearRecolorAtlases()
  {
   foreach (var atlas in recolorAtlases.Values) { atlas.Release(); Destroy(atlas); }
   recolorAtlases.Clear();
  }
 }
}
