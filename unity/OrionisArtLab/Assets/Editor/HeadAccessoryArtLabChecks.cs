using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.ArtLab;
namespace Orionis.Editor
{
    public static class HeadAccessoryArtLabChecks
    {
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        static Texture2D HairImage(GameActionPreview view,HeadAccessoryPreview controls,string file,bool debug)
        {
            var renderers=controls.instances["Hair"].GetComponentsInChildren<Renderer>();var objects=renderers.Select(r=>r.gameObject).ToArray();var layers=objects.Select(o=>o.layer).ToArray();
            var saved=renderers.Select(r=>{var p=new MaterialPropertyBlock();r.GetPropertyBlock(p);return p;}).ToArray();
            var camera=view.previewCamera;var target=camera.targetTexture;var rect=camera.rect;int mask=camera.cullingMask;var background=camera.backgroundColor;var position=camera.transform.position;var rotation=camera.transform.rotation;float size=camera.orthographicSize;
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(512,512,24);var image=new Texture2D(512,512,TextureFormat.RGB24,false);
            try
            {
                for(int i=0;i<objects.Length;i++){objects[i].layer=30;var p=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(p);p.SetFloat("_DebugHair",debug?1:0);renderers[i].SetPropertyBlock(p);}
                var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                camera.cullingMask=1<<30;camera.backgroundColor=new Color(.12f,.16f,.20f);camera.rect=new Rect(0,0,1,1);camera.targetTexture=rt;camera.orthographicSize=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z))*.72f;
                camera.transform.position=bounds.center+new Vector3(-1,.2f,-1).normalized*3;camera.transform.LookAt(bounds.center);camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,512,512),0,0);image.Apply();File.WriteAllBytes(Path.Combine(HeadAccessoryArtLabBuilder.Evidence,file),image.EncodeToPNG());return image;
            }
            finally
            {
                for(int i=0;i<objects.Length;i++){objects[i].layer=layers[i];renderers[i].SetPropertyBlock(saved[i]);}
                camera.targetTexture=target;camera.rect=rect;camera.cullingMask=mask;camera.backgroundColor=background;camera.transform.SetPositionAndRotation(position,rotation);camera.orthographicSize=size;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
            }
        }
        public static object Verify()
        {
            Require(EditorApplication.isPlaying,"Play the installed Art Lab first.");var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();var c=view.parts.headAccessories;Require(c!=null&&c.catalog.entries.Length==32,"Accessory integration missing.");
            var shaderErrors=ShaderUtil.GetShaderMessages(c.catalog.hairMaterial.shader).Where(m=>m.severity.ToString()=="Error").ToArray();Require(shaderErrors.Length==0,"Hair shader compile error.");
            string materialState=EditorJsonUtility.ToJson(c.catalog.hairMaterial);int profession=view.ProfessionIndex;var results=new JArray();float maxTieChange=0;int tiePixels=0;
            string[] ids={"accessory-01-short-crop-hair","accessory-07-ponytail-hair","accessory-09-rectangular-glasses","accessory-14-goatee","headgear-01-combat-helmet","headgear-05-single-ear-headset","headgear-09-engineering-hard-hat","headgear-14-military-respirator"};
            Directory.CreateDirectory(HeadAccessoryArtLabBuilder.Evidence);
            try
            {
                for(int index=0;index<ids.Length;index++)
                {
                    c.Clear();var entry=c.catalog.entries.Single(e=>e.id==ids[index]);c.Select(entry.slot,entry.id);var holder=c.instances[entry.slot];
                    view.parts.SelectHead(Array.IndexOf(view.parts.heads,index%2==0?"TS_Head_00_unequipped":"Generated_Head_01_Female"));view.parts.SelectBody(Array.IndexOf(view.parts.bodies,index%2==0?"TS_Body_07_unequipped":"Generated_Body_01_Light_Field_Technician"));
                    int action=index%2==0?0:Array.FindIndex(view.actions,a=>a.auxiliaryRig);view.SelectAction(action);view.Sample(.1f);var start=holder.transform.TransformPoint(new Vector3(0,0,2.5f));view.Sample(.65f);
                    Require(c.Selected(entry.slot)==entry.id&&holder.activeInHierarchy,"Choice lost through model/action swap: "+entry.id);Require(holder.transform.parent==c.Head,"Wrong attachment bone.");
                    var expected=c.Head.localToWorldMatrix*c.actorToHeadRest;float error=Enumerable.Range(0,4).Max(i=>Vector4.Distance(expected.GetColumn(i),holder.transform.localToWorldMatrix.GetColumn(i)));Require(error<.002f,"Attachment offset drift: "+entry.id);
                    if(entry.recolorable)
                    {
                        c.SetHairColor(new Color(.87f,.67f,.32f));var block=new MaterialPropertyBlock();holder.GetComponentInChildren<Renderer>().GetPropertyBlock(block);Require(block.GetFloat("_ApplyHair")==1,"Hair replacement missing.");
                    }
                    if(entry.id=="accessory-07-ponytail-hair")
                    {
                        c.SetHairColor(new Color(.08f,.07f,.06f));var dark=HairImage(view,c,"ponytail-black.png",false);c.SetHairColor(new Color(.87f,.67f,.32f));var blond=HairImage(view,c,"ponytail-blond.png",false);var mask=HairImage(view,c,"ponytail-mask.png",true);
                        try
                        {
                            var a=dark.GetPixels32();var b=blond.GetPixels32();var m=mask.GetPixels32();int hair=0;float response=0;
                            for(int p=0;p<a.Length;p++){float d=Mathf.Max(Mathf.Abs(a[p].r-b[p].r),Mathf.Abs(a[p].g-b[p].g),Mathf.Abs(a[p].b-b[p].b))/255f;if(m[p].r<1&&m[p].g<1&&m[p].b<1){tiePixels++;maxTieChange=Mathf.Max(maxTieChange,d);}if(m[p].r>254&&m[p].g>254&&m[p].b>254){hair++;response+=d;}}
                            Require(hair>100&&response/hair>.10f,"Hair color is not visibly changing.");Require(tiePixels>20&&maxTieChange<=2/255f,"Hair recolor leaked into ties/bands.");
                        }
                        finally{UnityEngine.Object.DestroyImmediate(dark);UnityEngine.Object.DestroyImmediate(blond);UnityEngine.Object.DestroyImmediate(mask);}
                    }
                    if(entry.slot=="Eyewear")
                    {
                        var renderer=holder.GetComponentInChildren<Renderer>();var material=renderer.sharedMaterial;c.Select("Hair",ids[0]);c.SetHairColor(Color.red);var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);Require(block.isEmpty&&renderer.sharedMaterial==material,"Eyewear color changed with hair.");c.Select("Eyewear","");Require(c.Selected("Hair")==ids[0],"Removing eyewear removed hair.");
                    }
                    c.Select(entry.slot,"");Require(c.Selected(entry.slot)==""&&!holder.activeSelf,"Remove did not hide the accessory.");results.Add(new JObject{["id"]=entry.id,["pack"]=entry.pack,["attachmentError"]=error,["headMotion"]=Vector3.Distance(start,holder.transform.TransformPoint(new Vector3(0,0,2.5f))),["passed"]=true});
                }
                view.SelectProfession(profession);Require(c.instances.Count==0&&!c.recolorHair,"Profession reset retained accessories/colors.");Require(EditorJsonUtility.ToJson(c.catalog.hairMaterial)==materialState,"Shared hair material changed.");
                var report=new JObject{["passed"]=true,["checkedPerPack"]=4,["items"]=results.Count,["tiePixels"]=tiePixels,["maximumTieColorChange"]=maxTieChange,["sharedMaterialUnchanged"]=true,["results"]=results};File.WriteAllText(Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"validation.json"),report.ToString());return report;
            }
            finally{view.SelectProfession(profession);}
        }
    }
}
