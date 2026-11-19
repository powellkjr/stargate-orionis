using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.ArtLab;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEngine;

namespace Orionis.Editor
{
    public static class AccessoryFitStore
    {
        public static string DataPath => Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"manual-fits.json");
        static JObject Read(string path) => File.Exists(path)?JObject.Parse(File.ReadAllText(path)):
            new JObject{["version"]=1,["revision"]=0,["fits"]=new JArray()};

        public static JToken Record(string id,string head,string path=null) => Read(path??DataPath)["fits"]
            .FirstOrDefault(row=>(string)row["id"]==id&&((string)row["head"]??"")==head)?.DeepClone();

        public static CharacterAccessoryFit[] LoadCombined(string manualPath=null)
        {
            string path=Path.Combine(HeadAccessoryArtLabBuilder.Evidence,"fit-adjustments.json");
            var automatic=Read(path)["fits"].ToObject<CharacterAccessoryFit[]>().Where(fit=>!fit.manual);
            var manual=Read(manualPath??DataPath)["fits"].ToObject<CharacterAccessoryFit[]>();
            foreach(var fit in manual){fit.manual=true;Validate(fit);}
            return automatic.Concat(manual).ToArray();
        }

        public static void Validate(CharacterAccessoryFit fit)
        {
            if(string.IsNullOrEmpty(fit.id))throw new Exception("Select an accessory before saving.");
            foreach(var value in new[]{fit.position,fit.rotation,fit.scale,fit.pivot})
                if(!float.IsFinite(value.x)||!float.IsFinite(value.y)||!float.IsFinite(value.z))throw new Exception("Fit values must be finite.");
            if(fit.scale.x<.01f||fit.scale.y<.01f||fit.scale.z<.01f)throw new Exception("Each scale axis must be at least 0.01.");
        }

        public static void Save(CharacterAccessoryFit fit,JToken expected,string path=null)
        {
            Validate(fit);fit.manual=true;fit.head??="";path??=DataPath;
            if(expected?.Type==JTokenType.Null)expected=null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var lease=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose);
            var data=Read(path);var rows=(JArray)data["fits"];
            var current=rows.FirstOrDefault(row=>(string)row["id"]==fit.id&&((string)row["head"]??"")==fit.head);
            if(!JToken.DeepEquals(current,expected))throw new Exception("This fit changed elsewhere. Reload saved before saving again.");
            var replacement=current is JObject existing?(JObject)existing.DeepClone():new JObject();
            var fields=JObject.Parse(JsonUtility.ToJson(fit));
            foreach(var property in fields.Properties())replacement[property.Name]=property.Value.DeepClone();
            if(current==null)rows.Add(replacement);else current.Replace(replacement);
            data["revision"]=(int)data["revision"]+1;
            string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temporary,data.ToString()+"\n");
                if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
            }finally{if(File.Exists(temporary))File.Delete(temporary);}
        }

        public static void ApplyToCatalogs()
        {
            var fits=LoadCombined();
            var catalog=AssetDatabase.LoadAssetAtPath<HeadAccessoryCatalog>(HeadAccessoryArtLabBuilder.CatalogPath);
            catalog.fits=fits;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            var library=CharacterAppearanceLibrary.Load();library.accessories.fits=fits;
            EditorUtility.SetDirty(library.accessories);AssetDatabase.SaveAssetIfDirty(library.accessories);
            CharacterAppearanceBuilder.WriteDependencies(library);
            // Game Content Lab reloads the shared prepared library independently.
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();
            if(Application.isPlaying&&view?.parts?.headAccessories!=null)
                foreach(string slot in HeadAccessoryPreview.Slots){string id=view.parts.headAccessories.Selected(slot);if(!string.IsNullOrEmpty(id))view.parts.headAccessories.Select(slot,id);}
        }
    }
}
