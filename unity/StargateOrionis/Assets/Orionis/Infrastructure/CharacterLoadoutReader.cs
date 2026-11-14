using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Domain;
namespace Orionis.Infrastructure
{
    internal static class CharacterLoadoutReader
    {
        public static CharacterLoadoutCatalog Read(JObject source)
        {
            if(source==null)return null;
            if((string)source["format"]!="orionis-playable-character-loadouts-1")throw new FormatException("Invalid character loadout format.");
            var roles=((JObject)source["roles"]).Properties().ToDictionary(p=>p.Name,p=>p.Value.ToObject<CombatKit>());
            var npcs=((JObject)source["npcs"]).Properties().ToDictionary(p=>p.Name,p=>p.Value.ToObject<CombatKit>());
            foreach(var k in roles.Values.Concat(npcs.Values))CharacterLoadouts.Validate(k);
            if(!new[]{"SOLDIER","SCOUT","TECHNICIAN","SCIENTIST","MEDIC","DIPLOMAT"}.All(roles.ContainsKey))throw new FormatException("Missing profession loadout.");
            return new CharacterLoadoutCatalog(roles,npcs,((JObject)source["armorHp"]).Properties().ToDictionary(p=>p.Name,p=>(int)p.Value),((JObject)source["weapons"]).Properties().ToDictionary(p=>p.Name,p=>p.Value.ToObject<CombatWeapon>()));
        }
    }
}
