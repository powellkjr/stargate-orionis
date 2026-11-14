using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using UnityEngine;
namespace Orionis.Presentation
{
    // Authored appearance is separate from physical gear and profession admission.
    public static class OffworldCharacterModels
    {
        private static JObject bindings;
        public static JObject Bindings=>bindings??=JObject.Parse(Resources.Load<TextAsset>("OffworldCharacters/model-bindings")?.text??"{}");
        public static JToken Spec(string actor)=>actor.StartsWith("npc/")?Bindings["npcs"]?[actor.Substring(4)]:Bindings["units"]?[actor];
        public static OffworldCharacterProfile Profile(OffworldCharacterCatalog catalog,string actor,string profession)=>catalog?.profiles.FirstOrDefault(p=>p.id==actor)??catalog?.profiles.FirstOrDefault(p=>p.profession==profession&&string.IsNullOrEmpty(p.id));
        public static string Weapon(CampaignSession session,string actor)
        {
            var state=session.State;
            if(state.Base.CharacterLoadouts!=null){
                string id=actor.StartsWith("npc/")?actor.Substring(4):actor;
                if(actor.StartsWith("npc/")&&new[]{"CAPTURED","SURRENDERED"}.Contains(Orionis.Domain.MissionCombat.GuardState(state,id,"NEUTRAL")))return null;
                var active=Orionis.Domain.MissionCombat.Active(state);
                var kit=active?.Loadouts?.FirstOrDefault(k=>k.ActorId==id)??(actor.StartsWith("npc/")?Orionis.Domain.CharacterLoadouts.Npc(state,id):Orionis.Domain.CharacterLoadouts.Party(state,id));
                return kit?.Weapon(Orionis.Domain.MissionCombat.WeaponSlot(active,id))?.Model;
            }
            if(actor.StartsWith("npc/"))return (string)Spec(actor)?["weaponModel"];
            var gear=session.State.Expedition?.Party.SingleOrDefault(p=>p.UnitId==actor)?.Equipment.SingleOrDefault(e=>e.Slot=="weapon");
            if(gear==null)return null;
            string definition=session.State.Base.Cargo?.Items.SingleOrDefault(i=>i.Id==gear.InstanceId)?.DefinitionId;
            return definition==null?null:(string)Bindings["itemModels"]?[definition];
        }
    }
}
