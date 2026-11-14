using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Orionis.Editor
{
    public static class CharacterColorRegionBuilder
    {
        const string Folder=CharacterAppearanceBuilder.Folder+"/ColorRegions";
        sealed class Region{public Texture2D mask;public Color reference;}
        static readonly Dictionary<string,Region> regions=new Dictionary<string,Region>();
        static bool pilot;
        static readonly Vector2[] NativeHair={new Vector2(0,9),new Vector2(8,0),new Vector2(62,0),new Vector2(91,11),new Vector2(94,17),new Vector2(58,24),new Vector2(52,28),new Vector2(58,40),new Vector2(51,53),new Vector2(46,44),new Vector2(31,43),new Vector2(31,62),new Vector2(0,71)};
        static bool Inside(Vector2 point,Vector2[] polygon){bool inside=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){var a=polygon[i];var b=polygon[j];if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
        public static void Begin(bool pilotOnly=false){pilot=pilotOnly;regions.Clear();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();}
        static Texture2D Read(Texture source)
        {
            var target=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var active=RenderTexture.active;
            try{Graphics.Blit(source,target);RenderTexture.active=target;var image=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,false);image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);image.Apply();return image;}
            finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
        static Region BuildRegion(string family,Texture source)
        {
            if(regions.TryGetValue(family,out var cached))return cached;
            var image=Read(source);var pixels=image.GetPixels32();var mask=new Texture2D(image.width,image.height,TextureFormat.RGB24,false,true);var values=new Color32[pixels.Length];var colors=new List<Color>();
            bool nativeHead=family=="native-head";
            for(int i=0;i<pixels.Length;i++)
            {
                Color c=pixels[i];Color.RGBToHSV(c,out float h,out float s,out float v);
                float hue=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.035f,h))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(family.StartsWith("native")?.13f:.105f,family.StartsWith("native")?.145f:.12f,h)));
                float saturation=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.24f,s));
                float brightness=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.28f,v));
                float value=hue*saturation*brightness;
                if(family.StartsWith("generated-head")){
                    hue=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.02f,h))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.18f,h)));
                    saturation=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.15f,s));
                    brightness=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.06f,v));
                    value=hue*saturation*brightness;
                }
                // Semantic regions must be solid inside skin. Fractional hue
                // confidence would retain the old skin hue across whole faces.
                value=value>.55f?1:0;
                if(family=="native-body"){
                    float x=(i%image.width)*1024f/image.width,y=(image.height-1-i/image.width)*1024f/image.height;
                    // The shared hand island contains tan fingers and knuckle
                    // openings surrounded by warm-lit black glove fabric.
                    if(x<95&&y>=545&&y<700)
                        value=h>.025f&&h<.105f&&s>.42f&&v>.13f?1:0;
                }
                if(nativeHead){
                    // Purchased atlas: three side-profile face islands. Exclude the
                    // brown scalp hair explicitly; its hue overlaps shaded skin.
                    float x=(i%image.width)*1024f/image.width,y=(image.height-1-i/image.width)*1024f/image.height;
                    bool face=(x<100&&!Inside(new Vector2(x,y),NativeHair))||
                        (x>=100&&x<204&&y>43&&!(x<135&&y<81))||
                        (x>=400&&x<507&&y>43&&!(x<433&&y<78));
                    if(!face||y>135)value=0;
                }
                if(family=="native-hair"){
                    float x=(i%image.width)*1024f/image.width,y=(image.height-1-i/image.width)*1024f/image.height;
                    bool scalp=x<100&&Inside(new Vector2(x,y),NativeHair);
                    bool sideburn=((x>=100&&x<135&&y>43&&y<81)||(x>=400&&x<433&&y>43&&y<78))&&h>.025f&&h<.14f&&s>.25f&&v<.65f;
                    value=scalp||sideburn?1:0;
                }
                byte b=(byte)Mathf.RoundToInt(value*255);values[i]=new Color32(b,b,b,255);if(value>.8f)colors.Add(c);
            }
            if(colors.Count==0)throw new Exception("No skin pixels for "+family);
            colors.Sort((a,b)=>a.grayscale.CompareTo(b.grayscale));Color reference=colors[(int)(colors.Count*.7f)];
            mask.SetPixels32(values);mask.Apply();string path=Folder+"/"+family+(family=="native-hair"?"-mask.png":"-skin.png");File.WriteAllBytes(path,mask.EncodeToPNG());UnityEngine.Object.DestroyImmediate(mask);UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.mipmapEnabled=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var region=new Region{mask=AssetDatabase.LoadAssetAtPath<Texture2D>(path),reference=reference};regions[family]=region;return region;
        }
        public static void ApplyVertexRegions(string id,string kind,Mesh mesh,string[] bones)
        {
            bool body=kind=="body";
            var weights=mesh.boneWeights;
            var handBones=new HashSet<int>();
            if(body&&bones!=null)
                for(int index=0;index<bones.Length;index++)
                    if(bones[index].EndsWith(" Hand",StringComparison.Ordinal))handBones.Add(index);
            mesh.colors32=mesh.vertices.Select((vertex,index)=>{
                bool skin=kind=="head"||(Mathf.Abs(vertex.x)>.38f&&vertex.y>1.45f)||(Mathf.Abs(vertex.x)<.26f&&vertex.y>1.92f&&Mathf.Abs(vertex.z)<.26f);
                var weight=weights[index];
                float handWeight=(handBones.Contains(weight.boneIndex0)?weight.weight0:0)
                    +(handBones.Contains(weight.boneIndex1)?weight.weight1:0)
                    +(handBones.Contains(weight.boneIndex2)?weight.weight2:0)
                    +(handBones.Contains(weight.boneIndex3)?weight.weight3:0);
                return new Color32((byte)(skin?255:0),(byte)(handWeight>.5f?255:0),0,255);
            }).ToArray();
            EditorUtility.SetDirty(mesh);
        }
        public static Material[] Prepare(string id,string kind,Mesh mesh,Material[] originals,string[] bones=null)
        {
            if(pilot&&!new[]{"TS_Head_00_unequipped","TS_Body_01_infantry","TS_Body_07_unequipped","Generated_Head_01_Female","Generated_Body_01_Light_Field_Technician"}.Contains(id))return originals;
            bool native=id.StartsWith("TS_",StringComparison.Ordinal);string family=(native?"native-":"generated-")+kind;
            var source=native?AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_blue.tga"):
                originals.Select(m=>m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):m.mainTexture).First(t=>t!=null) as Texture2D;
            if(!native)family+="-"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            var region=BuildRegion(family,source);
            var bakedHair=native&&kind=="head"?BuildRegion("native-hair",source):null;
            ApplyVertexRegions(id,kind,mesh,bones);
            var shader=Shader.Find("Orionis/Character Color Regions");if(shader==null)throw new Exception("Character region shader missing.");
            var materials=originals.Select((original,index)=>{
                string path=Folder+"/"+id+"-"+index+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
                Texture Property(string name)=>original.HasProperty(name)?original.GetTexture(name):null;
                float Number(string name,float fallback)=>original.HasProperty(name)?original.GetFloat(name):fallback;
                material.SetTexture("_BaseMap",Property("_BaseMap")??original.mainTexture);material.SetColor("_BaseColor",original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):Color.white);
                // Store source swatches in sRGB; runtime adapts to the consuming project's color space.
                Color reference=region.reference;
                material.SetTexture("_SkinMask",region.mask);material.SetColor("_SkinReference",reference);material.SetColor("_SkinColor",reference);material.SetFloat("_ApplySkin",0);material.SetColor("_ClothingTint",Color.white);
                material.SetTexture("_HairMask",bakedHair?.mask);material.SetColor("_HairReference",bakedHair?.reference??Color.white);material.SetFloat("_ApplyHair",0);
                material.SetTexture("_BumpMap",Property("_BumpMap"));material.SetFloat("_BumpScale",Number("_BumpScale",1));material.SetTexture("_MetallicGlossMap",Property("_MetallicGlossMap"));material.SetFloat("_UseMetallicMap",Property("_MetallicGlossMap")!=null?1:0);
                material.SetFloat("_Metallic",Number("_Metallic",0));material.SetFloat("_Smoothness",Number("_Smoothness",.15f));material.SetFloat("_SourceLit",original.shader.name.Contains("Unlit")?0:1);EditorUtility.SetDirty(material);return material;
            }).ToArray();
            if(kind=="body")BodyClothingBuilder.Apply(id,materials);
            return materials;
        }
    }
}
