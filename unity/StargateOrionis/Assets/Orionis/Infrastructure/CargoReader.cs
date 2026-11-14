using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.Domain;

namespace Orionis.Infrastructure
{
    internal static class CargoReader
    {
        internal static CargoCache[] ReadCaches(JArray source,MissionDefinition mission)=>(source??new JArray()).Select(c=>{
            var entries=(JArray)c["items"];var recipe=c["collection"].ToObject<FieldActionRecipe>();
            if(recipe==null||!mission.Travel.Stages.Any(s=>s.Id==recipe.StageId)||recipe.Ticks<1||entries==null||entries.Count==0)throw new FormatException("Invalid authored physical recovery cache.");
            var items=ReceivingReader.Items(entries);var payloads=entries.ToDictionary(p=>(string)p["instance"]["instanceId"],p=>p["physicalPayload"].ToString(Formatting.None));
            foreach(var entry in entries){var p=entry["physicalPayload"];var i=entry["instance"];if((string)p["instanceId"]!=(string)i["instanceId"]||(string)p["itemId"]!=(string)i["itemId"]||!JToken.DeepEquals(p["state"],i["state"])||!JToken.DeepEquals(p["knowledge"],i["knowledge"])||!JToken.DeepEquals(p["reality"],i["reality"]))throw new FormatException("Physical recovery projection changed authored state.");}
            return new CargoCache{Visibility=c["visibility"]?.ToObject<FieldValueCondition>(),ContainerId=(string)c["containerId"],Label=(string)c["label"],StageId=recipe.StageId,MissionId=mission.Id,Recipe=recipe,Items=items,Payloads=payloads};
        }).ToArray();
        internal static CargoDefinition Read(JObject j, MissionDefinition mission)
        {
            if (j == null) return null;
            string Text(JToken t, string k) => t?[k]?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)t[k]) ? (string)t[k] : throw new FormatException("Missing cargo identifier.");
            int Int(JToken t, string k) => t?[k]?.Type == JTokenType.Integer && (long)t[k] >= 0 && (long)t[k] <= int.MaxValue ? (int)t[k] : throw new FormatException("Invalid cargo number.");
            var r = j["reveal"];
            var req = new FieldRequirements(Text(r, "id"), Text(r, "profession"), Int(r, "minimumTier"), 0, null, 0, Int(r, "ticks"));
            if (req.Ticks != 1 || req.MinimumTier != 1 || req.Profession != "DIPLOMAT" || !(j["items"] is JArray pairs) || pairs.Count == 0 ||
                mission?.Travel?.Stages.Any(s => s.Id == Text(j, "stageId")) != true || !mission.Travel.Npcs.Any(n => n.Id == Text(j, "guardId")))
                throw new FormatException("Unsupported cargo reveal/recovery contract.");
            var items = ReceivingReader.Items(pairs);
            if (items.Select(i => i.Id).Distinct().Count() != items.Count || !items.Any(i => i.Id == Text(j, "containerId"))) throw new FormatException("Missing or duplicate physical crate/content identity.");
            var payloads = pairs.ToDictionary(p => Text(p["instance"], "instanceId"), p => p["physicalPayload"]?.Type == JTokenType.Object ? p["physicalPayload"].ToString(Formatting.None) : throw new FormatException("Missing original physical payload."));
            foreach (var pair in pairs)
            {
                var p = pair["physicalPayload"]; var i = pair["instance"];
                if ((string)p["instanceId"] != (string)i["instanceId"] || (string)p["itemId"] != (string)i["itemId"] ||
                    !JToken.DeepEquals(p["state"], i["state"]) || !JToken.DeepEquals(p["reality"], i["reality"]) || !JToken.DeepEquals(p["knowledge"], i["knowledge"]))
                    throw new FormatException("Cargo projection changed physical state or Knowledge.");
            }
            var extras=(j["additionalCaches"]??new JArray()).Select(c=>{var entries=(JArray)c["items"];var collection=c["collection"].ToObject<FieldActionRecipe>();if(collection==null||!mission.Travel.Stages.Any(s=>s.Id==collection.StageId)||collection.Ticks<1||collection.Ticks>20||collection.Effects.Count!=0)throw new FormatException("Invalid extra cargo collection.");return new CargoCache{Visibility=c["visibility"]?.ToObject<FieldValueCondition>(),ContainerId=Text(c,"containerId"),Label=Text(c,"label"),StageId=collection.StageId,Recipe=collection,Items=ReceivingReader.Items(entries),Payloads=entries.ToDictionary(p=>Text(p["instance"],"instanceId"),p=>p["physicalPayload"].ToString(Formatting.None))};}).ToArray();
            return new CargoDefinition(Text(j, "containerId"), Text(j, "label"), Text(j, "stageId"), Text(j, "guardId"), Int(j, "suspicionDelta"), req, items, payloads,extras);
        }
    }
}
