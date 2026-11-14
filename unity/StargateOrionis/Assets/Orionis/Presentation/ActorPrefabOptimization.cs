using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Orionis.Presentation
{
    // Only modular mesh leaves are expendable. Skeletons, proxies, attachments,
    // Animators, colliders and LOD configuration retain their authored identities.
    public static class ActorPrefabOptimization
    {
        public static bool Part(string name)=>name.StartsWith("TS_Head_",StringComparison.Ordinal)||name.StartsWith("TS_Body_",StringComparison.Ordinal)||name.StartsWith("Generated_Head_",StringComparison.Ordinal)||name.StartsWith("Generated_Body_",StringComparison.Ordinal);
        public static int Prepare(GameObject root,bool immediate=false)
        {
            var protectedBones=new HashSet<Transform>();
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){foreach(var bone in skin.bones)if(bone!=null)protectedBones.Add(bone);if(skin.rootBone!=null)protectedBones.Add(skin.rootBone);}
            var lodRenderers=new HashSet<Renderer>(root.GetComponentsInChildren<LODGroup>(true).SelectMany(g=>g.GetLODs()).SelectMany(l=>l.renderers));
            int removed=0;
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                if(t==root.transform||!Part(t.name)||t.childCount!=0||protectedBones.Contains(t))continue;
                var components=t.GetComponents<Component>();
                if(components.Any(c=>!(c is Transform)&&!(c is MeshFilter)&&!(c is Renderer)))continue;
                var renderers=t.GetComponents<Renderer>();if(renderers.Any(r=>r.enabled||lodRenderers.Contains(r)))continue;
                if(immediate)UnityEngine.Object.DestroyImmediate(t.gameObject);else UnityEngine.Object.Destroy(t.gameObject);removed++;
            }
            return removed;
        }
    }
}
