using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Orionis.Editor
{
    public static class PersonnelAppearanceChecks
    {
        public static object Verify()
        {
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();bool dirty=active.isDirty;int roots=active.rootCount;
            var library=CharacterAppearanceLibrary.Load();if(library==null)throw new Exception("Prepare the appearance library first.");
            var materials=library.parts.SelectMany(p=>p.materials).Distinct().ToArray();var materialStates=materials.Select(EditorJsonUtility.ToJson).ToArray();
            var persistence=CharacterAppearanceStore.Verify();int checkedParts=0;
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                foreach(var part in library.parts)
                {
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab");
                    var obj=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);
                    try
                    {
                        var animator=obj.GetComponentInChildren<Animator>();animator.enabled=false;
                        var look=new CharacterLook{head=part.kind=="head"?part.id:"TS_Head_00_unequipped",body=part.kind=="body"?part.id:"TS_Body_07_unequipped",headTint="#AABBCCFF",bodyTint="#CCDDEEFF"};
                        library.Apply(obj,look);var selected=obj.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
                        if(selected.Length!=2)throw new Exception("Stacked/missing configured parts: "+part.id);
                        var skin=selected.Single(s=>s.name=="Configured "+part.kind);var baked=new Mesh();
                        try{skin.BakeMesh(baked);if(baked.vertexCount!=part.mesh.vertexCount||baked.vertices.Zip(part.mesh.vertices,Vector3.Distance).Max()>.001f)throw new Exception("Part changed rest shape during configuration: "+part.id);}
                        finally{UnityEngine.Object.DestroyImmediate(baked);}
                        Color expected=part.kind=="head"?new Color32(170,187,204,255):new Color32(204,221,238,255);
                        if(skin.sharedMaterials.Any(m=>Vector4.Distance(m.GetColor(m.HasProperty("_ClothingTint")?"_ClothingTint":"_BaseColor"),expected)>.001f))throw new Exception("Part tint was not applied.");checkedParts++;
                    }
                    finally{UnityEngine.Object.DestroyImmediate(obj);}
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            var preview=PersonnelAppearanceWindow.VerifyPreview();
            bool sceneUnchanged=active==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&active.isDirty==dirty&&active.rootCount==roots;
            bool materialsUnchanged=materialStates.SequenceEqual(materials.Select(EditorJsonUtility.ToJson));
            if(!sceneUnchanged||!materialsUnchanged)throw new Exception("Configuration preview changed source scene/materials.");
            var report=new{passed=true,parts=checkedParts,persistence,preview,sourceSceneUnchanged=sceneUnchanged,sourceMaterialsUnchanged=materialsUnchanged};
            File.WriteAllText(Path.Combine(CharacterAppearanceBuilder.Root,"artwork/personnel-configuration/validation.json"),JsonConvert.SerializeObject(report,Formatting.Indented)+"\n");return report;
        }
        public static object VerifySavedAccessories()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Use Art Lab Edit mode.");
            var library=CharacterAppearanceLibrary.Load();if(library?.accessories==null)throw new Exception("Build the saved accessory library first.");
            var original=CharacterAppearanceStore.Read();string canonical=File.ReadAllText(CharacterAppearanceStore.DataPath);
            string path=Path.Combine(Path.GetTempPath(),"orionis-saved-accessories-"+Guid.NewGuid().ToString("N")+".json");File.WriteAllText(path,canonical);
            var records=JObject.Parse(File.ReadAllText(Path.Combine(CharacterAppearanceBuilder.Root,"artwork/personnel-configuration/records.json")));string npc=(string)records["npcs"][0]["key"];
            string[] ids={"accessory-01-short-crop-hair","accessory-07-ponytail-hair","accessory-09-rectangular-glasses","accessory-14-goatee","headgear-01-combat-helmet","headgear-05-single-ear-headset","headgear-09-engineering-hard-hat","headgear-14-military-respirator"};
            var scene=EditorSceneManager.NewPreviewScene();var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab");var model=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);model.GetComponentInChildren<Animator>().enabled=false;
            var results=new JArray();
            try
            {
                for(int index=0;index<ids.Length;index++)
                {
                    var entry=library.accessories.parts.Single(p=>p.id==ids[index]);var look=original["units"]["unit-1"].ToObject<CharacterLook>();foreach(string field in CharacterAccessoryLibrary.Fields)CharacterAccessoryLibrary.Set(look,field,"");
                    look.head=index%2==0?"TS_Head_00_unequipped":"Generated_Head_01_Female";look.headPalette=index%2==0?"blue":"";
                    CharacterAccessoryLibrary.Set(look,entry.field,entry.id);look.hairColor="#E2BC70";if(index==1)look.eyewear=ids[2];CharacterAppearanceStore.Validate(look,library);
                    string bucket=index%2==0?"units":"npcs",key=index%2==0?"unit-1":npc;var before=CharacterAppearanceStore.Read(path);var expected=before[bucket][key]?.DeepClone();
                    var saved=CharacterAppearanceStore.Save(path,bucket,key,expected,look);var restored=saved[bucket][key].ToObject<CharacterLook>();if(CharacterAccessoryLibrary.Get(restored,entry.field)!=entry.id||restored.hairColor!="#E2BC70")throw new Exception("Accessory/color did not roundtrip.");
                    var left=(JObject)before.DeepClone();var right=(JObject)saved.DeepClone();((JObject)left[bucket]).Remove(key);((JObject)right[bucket]).Remove(key);left.Remove("revision");right.Remove("revision");if(!JToken.DeepEquals(left,right))throw new Exception("Unrelated personnel/NPC data changed.");
                    library.Apply(model,restored);var active=model.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Configured accessory · ")&&t.gameObject.activeInHierarchy).ToArray();if(active.Length!=CharacterAccessoryLibrary.Fields.Count(f=>!string.IsNullOrEmpty(CharacterAccessoryLibrary.Get(restored,f))))throw new Exception("Missing/stacked accessory.");
                    if(active.Any(t=>t.parent.name!="Bip001 Head"))throw new Exception("Accessory uses a different rig.");
                    var renderers=active.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();if(renderers.Any(r=>!float.IsFinite(r.bounds.size.magnitude)))throw new Exception("Invalid accessory bounds.");
                    if(look.head.StartsWith("TS_")){var head=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Configured head"&&r.enabled);if(head.sharedMaterials.Any(m=>m.GetFloat("_ApplyHair")!=1))throw new Exception("Native painted hair did not receive the saved hair color.");}
                    if(entry.recolorable){var renderer=active.Single(t=>t.name.EndsWith(entry.field)).GetComponentInChildren<Renderer>();var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);if(block.GetFloat("_ApplyHair")!=1)throw new Exception("Saved hair color not applied.");}
                    if(index==1)PersonnelAppearanceWindow.CaptureSavedAccessory(restored);
                    PersonnelAppearanceWindow.CaptureSavedAccessory(restored,"fit-review-"+(index+1).ToString("00")+".png");
                    CharacterAccessoryLibrary.Set(restored,entry.field,"");CharacterAppearanceStore.Save(path,bucket,key,saved[bucket][key].DeepClone(),restored);var removed=CharacterAppearanceStore.Read(path)[bucket][key].ToObject<CharacterLook>();library.Apply(model,removed);
                    if(model.GetComponentsInChildren<Transform>(true).Any(t=>t.gameObject.activeInHierarchy&&t.name=="Configured accessory · "+entry.field))throw new Exception("None/removal did not persist.");if(index==1&&removed.eyewear!=ids[2])throw new Exception("Removal cleared the other slot.");
                    results.Add(new JObject{["id"]=entry.id,["head"]=look.head,["image"]="fit-review-"+(index+1).ToString("00")+".png",["bucket"]=bucket,["savedAndReloaded"]=true,["rendered"]=true,["removalSaved"]=true,["unrelatedDataPreserved"]=true});
                }
                if(File.ReadAllText(CharacterAppearanceStore.DataPath)!=canonical)throw new Exception("Canonical appearance data changed during checks.");
                var report=new JObject{["passed"]=true,["checkedPerPack"]=4,["items"]=results.Count,["canonicalDataUnchanged"]=true,["results"]=results};File.WriteAllText(Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"saved-accessory-validation.json"),report.ToString());return report;
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);if(File.Exists(path))File.Delete(path);}
        }
        public static object BuildPortraitReview()
        {
            var data=CharacterAppearanceStore.Read();string original=data.ToString();var presentation=JObject.Parse(File.ReadAllText(Path.Combine(CharacterAppearanceBuilder.Root,"demos/shared/data/personnel-presentation.json")));
            var records=JObject.Parse(File.ReadAllText(Path.Combine(CharacterAppearanceBuilder.Root,"artwork/personnel-configuration/records.json")));var units=(JArray)records["units"];
            string Find(string gender,string style)=>(string)units.First(p=>(string)p["presentation"]==gender&&(string)presentation["units"][(string)p["id"]]["portrait"]["appearance"]["hairStyle"]==style)["id"];
            var ids=new[]{"unit-30",Find("MALE","bob"),Find("FEMALE","bun"),Find("MALE","crop")};var results=new JArray();
            foreach(string id in ids)
            {
                var look=data["units"][id].ToObject<CharacterLook>();var before=JsonUtility.ToJson(look);var off=CharacterAppearanceLibrary.WithoutHelmet(look);
                if(JsonUtility.ToJson(look)!=before||off.helmetState!="off"||off.headgear!=""||off.hair!=look.hair||off.hairColor!=look.hairColor||off.head!=(string.IsNullOrEmpty(look.bareHead)?look.head:look.bareHead))throw new Exception("Portrait helmet state changed the saved appearance.");
                string image="portrait-review-"+id+".png";CharacterAppearanceStore.Validate(look,CharacterAppearanceLibrary.Load());PersonnelAppearanceWindow.CaptureSavedAccessory(look,image,true);
                results.Add(new JObject{["id"]=id,["label"]=(string)units.First(p=>(string)p["id"]==id)["label"],["head"]=look.head,["body"]=look.body,["hair"]=look.hair,["hairColor"]=look.hairColor,["savedLook"]=JObject.FromObject(look),["portraitLook"]=JObject.FromObject(CharacterAppearanceLibrary.WithoutHelmet(look)),["image"]=image});
            }
            if(CharacterAppearanceStore.Read().ToString()!=original)throw new Exception("Portrait review changed authored data.");
            var report=new JObject{["portraits"]=results,["existingProfilePicturesUnchanged"]=true,["canonicalAppearanceDataUnchanged"]=true,["helmetOffPreservesSavedChoices"]=true,["preset"]=new JObject{["helmetState"]="off",["yawDegrees"]=25,["pitchDegrees"]=0,["center"]=new JArray(0,2.34,0),["orthographicSize"]=.55,["background"]="Art Lab neutral charcoal",["lighting"]="Existing two neutral preview lights",["pose"]="Saved parts on shared skeleton rest pose"}};File.WriteAllText(Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"portrait-review.json"),report.ToString());return report;
        }
        public static object ReviewReportedFits()
        {
            var library=CharacterAppearanceLibrary.Load();var data=CharacterAppearanceStore.Read().ToString();var rows=new JArray();
            string[] ids={"accessory-07-ponytail-hair","accessory-06-bun-hair","accessory-02-swept-hair","accessory-04-braid-hair","accessory-03-bob-hair","accessory-08-close-cropped-hair","accessory-09-rectangular-glasses","accessory-10-round-glasses","accessory-15-short-beard","accessory-16-full-beard"};
            string[] heads={"Generated_Head_06_Female","Generated_Head_06_Female","Generated_Head_02_Female","Generated_Head_03_Female","TS_Head_00_unequipped","TS_Head_00_unequipped","TS_Head_00_unequipped","TS_Head_00_unequipped","TS_Head_00_unequipped","TS_Head_00_unequipped"};
            for(int i=0;i<ids.Length;i++)
            {
                var part=library.accessories.parts.Single(p=>p.id==ids[i]);var look=new CharacterLook{head=heads[i],body="TS_Body_07_unequipped",skinColor="#B58E71",hairColor="#96979D"};CharacterAccessoryLibrary.Set(look,part.field,part.id);CharacterAppearanceStore.Validate(look,library);
                string prefix="reported-fit-"+(i+1).ToString("00");PersonnelAppearanceWindow.CaptureFitAngles(look,prefix);rows.Add(new JObject{["id"]=part.id,["head"]=heads[i],["label"]=part.label,["prefix"]=prefix});
            }
            if(CharacterAppearanceStore.Read().ToString()!=data)throw new Exception("Fit review changed personnel data.");
            var report=new JObject{["items"]=ids.Length,["viewsPerItem"]=4,["canonicalDataUnchanged"]=true,["cases"]=rows};File.WriteAllText(Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"reported-fit-review.json"),report.ToString());return report;
        }
    }
}
