using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Domain;
namespace Orionis.Infrastructure
{
    internal static class MissionPackageReader
    {
        internal static List<MissionPackage> Read(JArray source,BootstrapData data,JToken personnel,out List<CargoCache> caches)
        {
            caches=new List<CargoCache>();var packages=new List<MissionPackage>();
            foreach(var entry in source??new JArray()){
                var projection=(JObject)entry["mission"].DeepClone();projection["personnel"]=personnel.DeepClone();var mission=MissionReader.Read(projection,data);var combat=CombatReader.Read((JObject)entry["missionCombat"],mission);
                packages.Add(new MissionPackage(mission,MissionMapReader.Read((JObject)entry["missionMap"],mission),combat));
                caches.AddRange(CargoReader.ReadCaches((JArray)entry["caches"],mission));
            }
            return packages;
        }
    }
}
