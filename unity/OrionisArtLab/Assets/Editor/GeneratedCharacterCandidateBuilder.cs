using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.ArtLab;

namespace Orionis.Editor
{
    // Independent static studies. Never changes a purchased mesh, rig or material.
    public static class GeneratedCharacterCandidateBuilder
    {
        public const string Output="Assets/Orionis/Art/GeneratedCharacters";
        static string Evidence=>Path.GetFullPath("../../artwork/meshy-character-candidates-2026-10-29");
        static readonly string[] BodyLabels={"01 · Light Field Technician","02 · Standard Field Engineer","03 · Heavy Maintenance Technician","04 · Field Research Scientist","05 · Laboratory Scientist","06 · Advanced Research Specialist","07 · Field Liaison","08 · Diplomatic Officer","09 · Senior Diplomatic Envoy"};
        public static void Build(CharacterPartsPanel panel)
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Stop character lab Play before building candidates.");
            Require(new DirectoryInfo(Application.dataPath).Parent.Name=="OrionisArtLab","Wrong project.");
            panel.candidateRoot=new GameObject("Generated character candidates · static fitting studies");
            panel.candidateHeads=BuildPack("heads",panel.candidateRoot.transform);
            panel.candidateBodies=BuildPack("outfits",panel.candidateRoot.transform);
            panel.candidateBodyLabels=BodyLabels;
        }
        static GameObject[] BuildPack(string pack,Transform parent)
        {
            string folder=Output+"/"+pack;
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(Evidence,pack,"manifest.json")));
            Require(manifest.assets.Length==9,"Expected a 3x3 batch: "+pack);
            foreach(string filename in new[]{"base-color.jpg","metallic-smoothness.png","normal.jpg"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(folder+"/Textures/"+filename);
                Require(importer!=null,"Missing candidate texture: "+filename);
                importer.textureType=filename=="normal.jpg"?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=filename=="base-color.jpg";importer.convertToNormalmap=false;
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            string materialPath=folder+"/Candidate.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/Textures/base-color.jpg"));
            material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/Textures/metallic-smoothness.png"));
            material.SetFloat("_Metallic",1);material.SetFloat("_Smoothness",1);material.SetFloat("_SmoothnessTextureChannel",0);
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/Textures/normal.jpg"));
            material.SetFloat("_BumpScale",1);material.SetFloat("_Cull",0);
            material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(material);
            if(pack=="heads")
            {
                // Skin should use the original Toon material's nonmetallic .15
                // smoothness, not Meshy's metallic/gloss atlas. Keep UV details exact.
                material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.15f);
                material.SetFloat("_BumpScale",.35f);material.SetColor("_BaseColor",Color.white);
                material.SetTexture("_BaseMap",MatchedHeadAlbedo(folder));
            }
            Directory.CreateDirectory(folder+"/Prefabs");AssetDatabase.Refresh();
            return manifest.assets.Select(entry=>
            {
                string modelPath=folder+"/Models/"+entry.id+".fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);
                Require(importer!=null,"Missing candidate FBX: "+entry.id);
                importer.animationType=ModelImporterAnimationType.None;importer.importAnimation=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.isReadable=true;
                importer.globalScale=1;importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);instance.name=entry.id;
                try
                {
                    Require(instance.GetComponentsInChildren<Animator>(true).Length==0,"Unexpected rig.");
                    var renderers=instance.GetComponentsInChildren<Renderer>(true);
                    Require(renderers.Length==1&&renderers[0] is MeshRenderer,"Expected one static renderer.");
                    renderers[0].sharedMaterials=new[]{material};
                    var mesh=instance.GetComponentInChildren<MeshFilter>().sharedMesh;
                    Require(mesh.triangles.Length/3==entry.triangles,"Triangle count changed: "+entry.id);
                    var bounds=renderers[0].bounds;
                    var expected=new Vector3(entry.dimensions_unity[0],entry.dimensions_unity[1],entry.dimensions_unity[2]);
                    Require((bounds.size-expected).magnitude<.001f,"FBX dimensions differ: "+entry.id+" actual "+bounds.size+" expected "+expected);
                    Require(Mathf.Abs(bounds.min.y-entry.study_minimum_blender[2])<.001f,"Character-space height changed: "+entry.id);
                    string prefabPath=folder+"/Prefabs/"+entry.id+".prefab";
                    var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
                    Require(prefab!=null,"Could not save candidate prefab.");
                    var staged=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
                    staged.name=pack=="heads"?"Female head "+entry.id.Substring(entry.id.Length-2):entry.id;
                    staged.SetActive(false);return staged;
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }).ToArray();
        }
        static Texture2D MatchedHeadAlbedo(string folder)
        {
            string sourcePath=folder+"/Textures/base-color.jpg",path=folder+"/Textures/base-color-matched.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(sourcePath);importer.isReadable=true;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);var pixels=source.GetPixels32();
            int changed=0;float maxDelta=0;
            for(int i=0;i<pixels.Length;i++)
            {
                var original=pixels[i];float r=original.r/255f,g=original.g/255f,b=original.b/255f;
                // Restrict the restrained correction to warm skin pixels. Whites,
                // eye details and dark brows retain the original decoded values.
                float skin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.10f,r-g))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.09f,g-b))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.25f,r));
                float highlight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.9f,.2126f*r+.7152f*g+.0722f*b));
                var corrected=new Color(Mathf.Clamp01((r+.012f)*(1-.035f*highlight)),g*.98f*(1-.035f*highlight),b*.96f*(1-.035f*highlight),original.a/255f);
                var value=(Color32)Color.Lerp((Color)original,corrected,skin);pixels[i]=value;
                float delta=Mathf.Max(Mathf.Abs(value.r-original.r),Mathf.Max(Mathf.Abs(value.g-original.g),Mathf.Abs(value.b-original.b)))/255f;
                if(delta>0)changed++;maxDelta=Mathf.Max(maxDelta,delta);
            }
            var output=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,true);
            try{output.SetPixels32(pixels);output.Apply();File.WriteAllBytes(path,output.EncodeToPNG());}
            finally{UnityEngine.Object.DestroyImmediate(output);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var matched=(TextureImporter)AssetImporter.GetAtPath(path);matched.sRGBTexture=true;matched.maxTextureSize=2048;matched.textureCompression=TextureImporterCompression.Uncompressed;matched.SaveAndReimport();
            File.WriteAllText(Path.Combine(Evidence,"heads/skin-appearance-validation.json"),JsonUtility.ToJson(new SkinResult{width=source.width,height=source.height,changedPixels=changed,totalPixels=pixels.Length,maxChannelDelta=maxDelta,originalAtlasPreserved=true,uvFeaturePositionsPreserved=true,metallic=0,smoothness=.15f,normalScale=.35f},true));
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Verify()
        {
            RiggedCharacterCandidateBuilder.VerifyModular();
        }
        static void Capture(GameActionPreview view,string filename)
        {
            var camera=view.previewCamera;var previous=RenderTexture.active;
            var target=camera.targetTexture;var rect=camera.rect;
            var texture=RenderTexture.GetTemporary(1000,1000,24);var image=new Texture2D(1000,1000,TextureFormat.RGB24,false);
            try
            {
                camera.rect=new Rect(0,0,1,1);camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;
                image.ReadPixels(new Rect(0,0,1000,1000),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(Evidence,filename),image.EncodeToPNG());
                var pixels=image.GetPixels32();
                Require(pixels.Count(p=>Math.Max(p.r,Math.Max(p.g,p.b))>70)>400,"Candidate not visible in capture: "+filename);
                Require(pixels.Count(p=>p.r>220&&p.b>220&&p.g<35)<30,"Candidate shader failed: "+filename);
            }
            finally{camera.targetTexture=target;camera.rect=rect;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(texture);UnityEngine.Object.DestroyImmediate(image);}
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        [Serializable] class Manifest{public Entry[] assets;}
        [Serializable] class Entry{public string id;public int triangles;public float[] dimensions_unity,study_minimum_blender;}
        [Serializable] class Result{public bool passed,staticUnrigged,textureMaps,originalPartsRestored;public int heads,bodies;}
        [Serializable] class SkinResult{public int width,height,changedPixels,totalPixels;public float maxChannelDelta,metallic,smoothness,normalScale;public bool originalAtlasPreserved,uvFeaturePositionsPreserved;}
    }
}
