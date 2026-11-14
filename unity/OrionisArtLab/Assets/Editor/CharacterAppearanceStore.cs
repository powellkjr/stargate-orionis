using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEngine;

namespace Orionis.Editor
{
    public static class CharacterAppearanceStore
    {
        public static string DataPath=>Path.Combine(CharacterAppearanceBuilder.Root,"demos/shared/data/character-appearances.json");
        public static JObject Read(string path=null)=>JObject.Parse(File.ReadAllText(path??DataPath));
        public static void Validate(CharacterLook look,CharacterAppearanceLibrary library)
        {
            if(library.Find(look.head)?.kind!="head"||library.Find(look.body)?.kind!="body")throw new Exception("Select an available head and body.");
            if(!string.IsNullOrEmpty(look.bareHead)&&library.Find(look.bareHead)?.kind!="head")throw new Exception("Invalid bare head.");
            if(look.helmetState!="on"&&look.helmetState!="off")throw new Exception("Invalid helmet state.");
            if(!string.IsNullOrEmpty(look.skinColor)&&!ColorUtility.TryParseHtmlString(look.skinColor,out _))throw new Exception("Invalid skin tone.");
            if(!string.IsNullOrEmpty(look.hairColor)&&!ColorUtility.TryParseHtmlString(look.hairColor,out _))throw new Exception("Invalid hair color.");
            foreach(string color in new[]{look.bodyPrimaryColor,look.bodySecondaryColor})
                if(!string.IsNullOrEmpty(color)&&!ColorUtility.TryParseHtmlString(color,out _))throw new Exception("Invalid clothing channel color.");
            foreach(string field in CharacterAccessoryLibrary.Fields){string id=CharacterAccessoryLibrary.Get(look,field);if(!string.IsNullOrEmpty(id)&&library.accessories?.Find(field,id)==null)throw new Exception("Unknown or incompatible accessory for "+field+": "+id);}
            foreach(string kind in new[]{"head","body"})
            {
                string palette=kind=="head"?look.headPalette:look.bodyPalette,tint=kind=="head"?look.headTint:look.bodyTint;
                if(!ColorUtility.TryParseHtmlString(tint,out _))throw new Exception("Invalid "+kind+" color.");
                if(!string.IsNullOrEmpty(palette)&&(!library.palettes.Any(p=>p.id==palette)||!library.Find(kind=="head"?look.head:look.body).paletteCompatible))throw new Exception("Invalid palette for "+kind+".");
            }
            if(!Regex.IsMatch(look.portraitImage??"","^[a-zA-Z0-9_-]*$"))throw new Exception("Invalid portrait image name.");
            if(!string.IsNullOrEmpty(look.portraitId)&&!string.IsNullOrEmpty(look.portraitImage))throw new Exception("Choose one portrait source.");
        }
        public static JObject Save(string path,string bucket,string key,JToken expected,CharacterLook look)
        {
            if(bucket!="units"&&bucket!="npcs")throw new Exception("Invalid character group.");
            using var lease=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose);
            var data=Read(path);if((int)data["version"]!=1)throw new Exception("Unsupported appearance data version.");
            if(!JToken.DeepEquals(data[bucket]?[key],expected))throw new Exception("This character was changed elsewhere. Reload before saving.");
            if(look==null)((JObject)data[bucket]).Remove(key);else data[bucket][key]=JObject.FromObject(look);
            data["revision"]=(int)data["revision"]+1;
            string temp=path+".tmp";File.WriteAllText(temp,data.ToString(Formatting.Indented)+"\n");File.Replace(temp,path,null);return data;
        }
        public static object Verify()
        {
            string path=Path.Combine(Path.GetTempPath(),"orionis-appearance-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                File.WriteAllText(path,"{\"version\":1,\"revision\":0,\"units\":{},\"npcs\":{}}");
                var look=new CharacterLook{head="head",body="body"};
                var first=Save(path,"units","unit-1",null,look);var expected=first["units"]["unit-1"].DeepClone();
                Save(path,"npcs","mission-a/npc-1",null,new CharacterLook{head="other",body="body"});
                Save(path,"npcs","mission-b/npc-1",null,new CharacterLook{head="third",body="body"});
                look.head="edited";var saved=Save(path,"units","unit-1",expected,look);
                if((string)saved["npcs"]["mission-a/npc-1"]["head"]!="other"||(string)saved["npcs"]["mission-b/npc-1"]["head"]!="third")throw new Exception("NPC identity collision.");
                bool rejected=false;try{Save(path,"units","unit-1",expected,look);}catch(InvalidOperationException){rejected=true;}catch(Exception e){rejected=e.Message.Contains("changed elsewhere");}
                if(!rejected)throw new Exception("Stale save accepted.");
                saved=Save(path,"units","unit-1",saved["units"]["unit-1"].DeepClone(),null);
                if(saved["units"]["unit-1"]!=null||((JObject)saved["npcs"]).Count!=2)throw new Exception("Reset damaged other records.");
                return new{passed=true,checks=5,personnelRoundtrip=true,missionScopedNpcs=true,unrelatedEditsPreserved=true,staleSaveRejected=true,resetPreservesOthers=true};
            }
            finally{if(File.Exists(path))File.Delete(path);}
        }
    }
}
