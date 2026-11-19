using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.CharacterArt;
namespace Orionis.Editor
{
    public static class HeadGridPersonnelChecks
    {
        static readonly string[] Heads={"Generated_Head_10_Variant","Generated_Head_13_Variant","Generated_Head_18_Variant","Generated_Head_25_Variant"};
        static readonly string[] Bodies={"TS_Body_01_infantry","Generated_Body_01_Light_Field_Technician","TS_Body_07_unequipped","Generated_Body_05_Laboratory_Scientist"};
        public static object ReviewPersonnel()
        {
            var library=CharacterAppearanceLibrary.Load();string original=CharacterAppearanceStore.Read().ToString();var rows=new JArray();
            string temp=Path.Combine(Path.GetTempPath(),"orionis-head-grid-"+Guid.NewGuid().ToString("N")+".json");File.WriteAllText(temp,original);
            string[] hair={"accessory-01-short-crop-hair","accessory-03-bob-hair","accessory-02-swept-hair","accessory-07-ponytail-hair"};
            string[] skin={"#8D5B3C","#DDA87F","#C9976D","#B58E71"};
            try{
                for(int i=0;i<4;i++){
                    var look=new CharacterLook{head=Heads[i],body=Bodies[i],bodyPalette=Bodies[i].StartsWith("TS_")?"blue":"",skinColor=skin[i],bodyTint="#3B4C57",hair=hair[i],hairColor="#64412B",helmetState="off"};
                    if(i==0)look.eyewear="accessory-09-rectangular-glasses";if(i==2)look.facialHair="accessory-15-short-beard";
                    CharacterAppearanceStore.Validate(look,library);
                    string bucket=i%2==0?"units":"npcs";var data=CharacterAppearanceStore.Read(temp);string key=((JObject)data[bucket]).Properties().First().Name;
                    var saved=CharacterAppearanceStore.Save(temp,bucket,key,data[bucket][key],look);var restored=saved[bucket][key].ToObject<CharacterLook>();
                    if(restored.head!=Heads[i]||restored.hair!=hair[i]||restored.skinColor!=skin[i])throw new Exception("Head-grid save/reload lost appearance fields.");
                    string prefix=Path.Combine(ContentLabPaths.HeadGridEvidence,"review/personnel-"+(i+1).ToString("00"));
                    PersonnelAppearanceWindow.CaptureSavedAccessory(restored,prefix+".png",true);PersonnelAppearanceWindow.CaptureFitAngles(restored,prefix);
                    rows.Add(new JObject{["head"]=Heads[i],["body"]=Bodies[i],["hair"]=hair[i],["skin"]=skin[i],["bucket"]=bucket,["prefix"]=prefix});
                }
                if(CharacterAppearanceStore.Read().ToString()!=original)throw new Exception("Head-grid review changed canonical appearances.");
                var report=new JObject{["passed"]=true,["detailedHeads"]=4,["allAvailableHeads"]=library.parts.Count(p=>p.kind=="head"),["allAvailableBodies"]=library.parts.Count(p=>p.kind=="body"),["canonicalChoicesUnchanged"]=true,["personnelAndNpcRoundtrip"]=true,["cases"]=rows};
                File.WriteAllText(Path.Combine(ContentLabPaths.HeadGridEvidence,"personnel-validation.json"),report.ToString());return report;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
}
