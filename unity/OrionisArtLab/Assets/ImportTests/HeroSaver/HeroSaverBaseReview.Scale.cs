using System;
using System.Linq;
using UnityEngine;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  // The scene builder records the rest height before animation or inspection.
  [SerializeField, Min(.01f)] float authoredPreviewHeight = 1.8f;
  public float AuthoredPreviewHeight { get => authoredPreviewHeight; set => authoredPreviewHeight = value; }
  readonly System.Collections.Generic.Dictionary<Transform, Vector3> originalScales = new();

  void ApplyGameScale()
  {
   if(originalScales.Count != 0) return;
   float factor = Orionis.Scale.GameScale.ReferenceHeight / authoredPreviewHeight;
   var roots=rest.Concat((source??Array.Empty<Animator>()).Where(a=>a).Select(a=>a.gameObject)).Concat((corrected??Array.Empty<Animator>()).Where(a=>a).Select(a=>a.gameObject)).Concat((repaired??Array.Empty<Animator>()).Where(a=>a).Select(a=>a.gameObject)).Concat(repairedRest??Array.Empty<GameObject>());
   foreach(var root in roots.Where(r=>r).Distinct())
   {
    var target = root.transform;
    originalScales.Add(target, target.localScale);
    target.localScale *= factor;
   }
  }

  void RestoreGameScale()
  {
   foreach(var entry in originalScales)
    if(entry.Key) entry.Key.localScale = entry.Value;
   originalScales.Clear();
  }
 }
}
