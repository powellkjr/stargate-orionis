using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Orionis.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace Orionis.Editor
{
    public static class GameMapArtBuilder
    {
        public static void UpdatePrototypeGround()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<GameMapArt>("Assets/Orionis/Resources/GameMapArt/catalog.asset");
            const string source="Assets/Synty/PolygonPrototype/Prefabs/Generic/";
            catalog.yardGrass=AssetDatabase.LoadAssetAtPath<GameObject>(source+"SM_Generic_Grass_Patch_01.prefab");
            catalog.yardRocks=AssetDatabase.LoadAssetAtPath<GameObject>(source+"SM_Generic_Small_Rocks_01.prefab");
            if(!catalog.yardGrass||!catalog.yardRocks)throw new InvalidOperationException("Installed Polygon Prototype ground prefabs are missing.");
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        }
        [MenuItem("Orionis/Art/Build game Meshy materials and catalog")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
            var shader=Shader.Find("Universal Render Pipeline/Lit")??throw new InvalidOperationException("URP Lit missing");
            foreach(var pack in new[]{"MeshyGates","MeshyFurniture","MeshyWarehouse","MeshyScience"}){
                string root="Assets/Orionis/Art/"+pack;
                foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{root+"/Materials"})){
                    var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));material.shader=shader;material.SetColor("_BaseColor",pack=="MeshyGates"?new Color(.5f,.5f,.5f):Color.white);material.SetFloat("_Cull",(float)CullMode.Off);material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.25f);
                    if(pack!="MeshyGates"){
                        foreach(var file in new[]{"base-color.jpg","normal.jpg","metallic-smoothness.png"}){string p=root+"/Textures/"+file;var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.textureType=file=="normal.jpg"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=file=="base-color.jpg";importer.SaveAndReimport();}
                        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"/Textures/base-color.jpg"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"/Textures/normal.jpg"));material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"/Textures/metallic-smoothness.png"));material.SetFloat("_BumpScale",1);material.SetFloat("_Smoothness",1);material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }EditorUtility.SetDirty(material);
                }
            }
            const string catalogPath="Assets/Orionis/Resources/GameMapArt/catalog.asset";Directory.CreateDirectory(Path.GetDirectoryName(catalogPath));
            var catalog=AssetDatabase.LoadAssetAtPath<GameMapArt>(catalogPath);if(catalog==null){catalog=ScriptableObject.CreateInstance<GameMapArt>();AssetDatabase.CreateAsset(catalog,catalogPath);}
            catalog.alternatives=new[]{"MeshyGates","MeshyFurniture","MeshyWarehouse","MeshyScience"}.SelectMany(pack=>AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Orionis/Art/"+pack+"/Prefabs"})).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Select(p=>new MapArtChoice{id=p.name,prefab=p}).OrderBy(p=>p.id).ToArray();
            if(catalog.alternatives.Length!=43)throw new InvalidOperationException("Expected forty-three prepared alternatives");
            var assignments=JObject.Parse(File.ReadAllText("../OrionisRoomArtLab/ProjectSettings/RoomArtAssignments.json"))["assignments"];
            var targets=new[]{("warehouse","storage-rack",false),("material_storage","storage-rack",false),("supply_storage","storage-rack",false),("equipment_storage","storage-rack",false),("ration_storage","storage-rack",false),("receiving","cargo-scanner",false),("analysis","cargo-scanner",false),("workshop","storage-rack",false),("maintenance","storage-rack",false),("stage-hidden-store","storage-rack",true),("stage-outer-yard","cargo-container",true),("stage-processing","cargo-scanner",true),("stage-analysis-lab","cargo-scanner",true),("relay-courtyard","cargo-container",true),("relay-maintenance-shelter","cargo-container",true)};
            var placements=new List<MapArtPlacement>();
            foreach(var (target,family,mission) in targets){string key=mission?"mission:"+(target.StartsWith("relay-")?"last-transmission-001":"missing-operative-001")+":"+target:"base:"+target;var allowed=assignments.Where(a=>(string)a["roomId"]==key).Select(a=>(string)a["assetId"]).Where(a=>a.Contains("/MeshyWarehouse/Prefabs/"+family+"__")).Select(Path.GetFileNameWithoutExtension).ToArray();string choice=catalog.warehouse?.FirstOrDefault(p=>p.target==target&&p.mission==mission&&allowed.Contains(p.id))?.id??allowed.FirstOrDefault(a=>a.EndsWith("__military"))??allowed.FirstOrDefault();if(choice!=null)placements.Add(new MapArtPlacement{target=target,id=choice,mission=mission});}
            catalog.warehouse=placements.ToArray();
            var science=JObject.Parse(File.ReadAllText("Assets/Orionis/Art/MeshyScience/Data/game-placements.json"));
            catalog.science=science["placements"].ToObject<MapArtPlacement[]>();catalog.objects=science["objects"].ToObject<MapArtObject[]>();
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            foreach(var choice in catalog.alternatives){if(choice.prefab.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.sharedMesh==null)||choice.prefab.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterials.Any(m=>m==null||m.shader!=shader)))throw new InvalidOperationException("Unresolved Meshy dependency: "+choice.id);}
        }
    }
}
