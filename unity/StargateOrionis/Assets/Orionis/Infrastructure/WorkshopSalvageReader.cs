using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Domain;
namespace Orionis.Infrastructure
{
    internal static class WorkshopSalvageReader
    {
        public static SalvageRecipe[] Read(JObject source,BootstrapData data)
        {
            if(source==null)return Array.Empty<SalvageRecipe>();
            if((string)source["format"]!="orionis-workshop-salvage-1"||!(source["recipes"] is JArray rows))throw new FormatException("Invalid Workshop salvage format.");
            if(rows.Any(j=>new[]{"minimumTier","durationTicks","itemCapacity","concurrentProjects"}.Any(k=>j[k]?.Type!=JTokenType.Integer)||!(j["outputs"] is JObject output)||output.Properties().Any(p=>p.Value.Type!=JTokenType.Integer)||j["roomService"]?.Type!=JTokenType.Null))throw new FormatException("Salvage requirements and outputs must retain their authored integer/null types.");
            var result=rows.Select(j=>new SalvageRecipe{Id=(string)j["id"],ItemId=(string)j["itemId"],RoomDefinitionId=(string)j["roomDefinitionId"],Profession=(string)j["profession"],MinimumTier=(int)j["minimumTier"],DurationTicks=(int)j["durationTicks"],ItemCapacity=(int)j["itemCapacity"],ConcurrentProjects=(int)j["concurrentProjects"],ToolService=(string)j["toolService"],RoomService=(string)j["roomService"],Outputs=((JObject)j["outputs"]).Properties().ToDictionary(p=>p.Name,p=>(long)p.Value)}).ToArray();
            if(result.Select(r=>r.Id).Distinct().Count()!=result.Length||result.Select(r=>r.ItemId).Distinct().Count()!=result.Length||rows.Any(j=>j["consumesWhole"]?.Type!=JTokenType.Boolean||(bool)j["consumesWhole"]!=true)||result.Any(r=>string.IsNullOrWhiteSpace(r.Id)||string.IsNullOrWhiteSpace(r.ItemId)||!data.Rooms.Any(x=>x.Definition.Id==r.RoomDefinitionId)||r.MinimumTier<1||r.MinimumTier>3||r.DurationTicks<1||r.ItemCapacity<1||r.ConcurrentProjects<1||r.Outputs.Count==0||r.Outputs.Any(p=>p.Value<=0||!data.Planning.ResourceClasses.Values.Any(classes=>classes.Contains(p.Key)))||!data.Receiving.Workers.Any(w=>w.Qualifications.ContainsKey(r.Profession))))throw new FormatException("Invalid authored salvage Recipe.");
            return result;
        }
    }
}
