using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.CharacterArt;
namespace Orionis.Editor
{
    public static class HeadBodyAlignmentChecks
    {
        static readonly string[] Heads={"Generated_Head_10_Variant","Generated_Head_13_Variant","Generated_Head_18_Variant","Generated_Head_25_Variant"};
        static readonly string[] Bodies={"TS_Body_07_unequipped","Generated_Body_01_Light_Field_Technician"};
        public static string Folder=>Path.Combine(ContentLabPaths.HeadGridEvidence,"alignment");
        public static object Review(string phase)
        {
            if(phase!="before"&&phase!="after")throw new Exception("Invalid review phase.");
            string original=CharacterAppearanceStore.Read().ToString();var rows=new JArray();Directory.CreateDirectory(Path.Combine(Folder,phase));
            for(int h=0;h<4;h++)for(int b=0;b<2;b++)foreach(bool bent in new[]{false,true}){
                var look=new CharacterLook{head=Heads[h],body=Bodies[b],bodyPalette=b==0?"blue":"",skinColor="#C9976D",bodyTint="#3B4C57",helmetState="off"};
                string prefix=Path.Combine(Folder,phase,$"head-{h+1:00}-body-{b+1}-{(bent?"bent":"rest")}");
                PersonnelAppearanceWindow.CaptureNeckAlignment(look,prefix,bent);
                rows.Add(new JObject{["head"]=Heads[h],["body"]=Bodies[b],["pose"]=bent?"pitch-down-25":"rest",["prefix"]=prefix});
            }
            if(CharacterAppearanceStore.Read().ToString()!=original)throw new Exception("Alignment review changed saved appearances.");
            var report=new JObject{["phase"]=phase,["heads"]=4,["bodiesPerHead"]=2,["posesPerPair"]=2,["viewsPerPose"]=3,["canonicalDataUnchanged"]=true,["cases"]=rows};
            File.WriteAllText(Path.Combine(Folder,phase+"-review.json"),report.ToString());return report;
        }
        public static object Reference()
        {
            for(int b=0;b<2;b++)foreach(bool bent in new[]{false,true}){
                var look=new CharacterLook{head="TS_Head_00_unequipped",body=Bodies[b],bodyPalette=b==0?"blue":"",skinColor="#C9976D",bodyTint="#3B4C57",helmetState="off"};
                PersonnelAppearanceWindow.CaptureNeckAlignment(look,Path.Combine(Folder,"before",$"reference-body-{b+1}-{(bent?"bent":"rest")}"),bent);
            }
            return new{nativeReference=true,sourceUnchanged=true};
        }
        static Texture2D Read(Texture source)
        {
            var target=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var active=RenderTexture.active;
            try{Graphics.Blit(source,target);RenderTexture.active=target;var image=new Texture2D(source.width,source.height,TextureFormat.RGB24,false,true);image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);image.Apply();return image;}
            finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
        public static object Export()
        {
            var library=CharacterAppearanceLibrary.Load();var parts=new JArray();var images=new Dictionary<Texture,Texture2D>();
            string[] bodies={"TS_Body_07_unequipped","TS_Body_01_infantry","Generated_Body_01_Light_Field_Technician","Generated_Body_05_Laboratory_Scientist"};
            try{
                foreach(var part in library.parts.Where(p=>p.kind=="head"||bodies.Contains(p.id))){
                    var mesh=part.mesh;var skin=new List<int>();var uv=mesh.uv;var colors=mesh.colors32;
                    if(part.kind=="body")for(int sub=0;sub<mesh.subMeshCount;sub++){
                        var mat=part.materials[Math.Min(sub,part.materials.Length-1)];var texture=mat.GetTexture("_SkinMask");if(!images.TryGetValue(texture,out var image)){image=Read(texture);images[texture]=image;}
                        var triangles=mesh.GetTriangles(sub);
                        for(int i=0;i<triangles.Length;i+=3){int a=triangles[i],b=triangles[i+1],c=triangles[i+2];var center=(uv[a]+uv[b]+uv[c])/3;
                            if((colors[a].r+colors[b].r+colors[c].r)/3f>128&&image.GetPixelBilinear(center.x,center.y).r>.5f)skin.AddRange(new[]{a,b,c});
                        }
                    }
                    parts.Add(new JObject{["id"]=part.id,["kind"]=part.kind,["vertices"]=JArray.FromObject(mesh.vertices.Select(v=>new[]{v.x,v.y,v.z})),["triangles"]=JArray.FromObject(mesh.triangles),["skinTriangles"]=JArray.FromObject(skin),["bones"]=JArray.FromObject(part.bones),["bindposes"]=JArray.FromObject(mesh.bindposes.Select(m=>Enumerable.Range(0,16).Select(i=>m[i]).ToArray())),["weights"]=JArray.FromObject(mesh.boneWeights.Select(w=>new[]{new[]{(double)w.boneIndex0,w.weight0},new[]{(double)w.boneIndex1,w.weight1},new[]{(double)w.boneIndex2,w.weight2},new[]{(double)w.boneIndex3,w.weight3}}))});
                }
                Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"source-geometry.json"),new JObject{["parts"]=parts}.ToString(Newtonsoft.Json.Formatting.None));
                return new{parts=parts.Count,readOnly=true};
            }finally{foreach(var image in images.Values)UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
