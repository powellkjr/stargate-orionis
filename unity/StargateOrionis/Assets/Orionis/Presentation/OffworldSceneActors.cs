using System.Collections.Generic;
using System.Linq;
using Orionis.Domain;
using UnityEngine;
namespace Orionis.Presentation
{
    // Placement/outfits are presentation. Visibility uses recognized mission state only.
    public static class OffworldSceneActors
    {
        public static bool IsVisible(CampaignState state,string stage,string id,OffworldSceneActor placement=null)
        {
            var travel=state.Expedition.Travel;
            if(state.Captives.Any(c=>c.MissionId==state.Expedition.MissionId&&c.SubjectId==id))return false;
            var subject=travel.Field.Subjects.SingleOrDefault(s=>s.Id==id);
            bool recognizedNpc=travel.Npcs.Any(n=>n.Id==id&&n.StageId==stage);
            if(subject!=null&&(subject.Combat=="FLED"||subject.StageId!=stage||subject.Detection=="HIDDEN"&&!recognizedNpc))return false;
            if(placement?.conditional==true)
            {
                bool known=placement.requiredKnowledge!=null&&travel.Knowledge.Contains(placement.requiredKnowledge);
                known|=placement.conditionInstance=="epidemiologist-01"&&placement.conditionField=="cacheRevealed"&&RecoveredCargo.Revealed(state);
                if(!known)return false;
            }
            return !state.Cargo.Any(i=>(i.Id==id||i.SourceContainerId==id)&&i.FieldStageId==null);
        }

        public static IEnumerable<OffworldSceneActor> Visible(CampaignState state)
        {
            var catalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");
            if(catalog?.sceneActors==null||state.Expedition==null)yield break;
            foreach(var actor in catalog.sceneActors.Where(a=>a.stage==state.Expedition.StageId))
            {
                if(!IsVisible(state,actor.stage,actor.id,actor))continue;
                var cache=state.Base.Cargo?.Caches.FirstOrDefault(c=>c.ContainerId==actor.id);
                if(cache!=null&&RecoveredCargo.CacheRevealed(state,cache)&&cache.Items.Any(i=>i.Id==actor.id)){
                    yield return new OffworldSceneActor{id=actor.id,stage=actor.stage,label=cache.Items.Single(i=>i.Id==actor.id).ReceivingName,profile=actor.profile,portraitId=actor.portraitId,objectArt=actor.objectArt,workingIdle=actor.workingIdle,point=actor.point};
                }else yield return actor;
            }
        }
    }
}
