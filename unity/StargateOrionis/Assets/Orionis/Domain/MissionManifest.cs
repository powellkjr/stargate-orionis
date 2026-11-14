using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class MissionManifestEntry {public string Id,Name,Kind,Location,Status,Details;}
    // Read-only projection of witnessed/identified mission state. Never reads hidden Reality.
    public static class MissionManifest
    {
        public static IReadOnlyList<MissionManifestEntry> Entries(CampaignState s)
        {
            var rows=new List<MissionManifestEntry>();if(s.Expedition?.Travel==null)return rows;var t=s.Expedition.Travel;var d=s.Base.Mission.Travel;
            string Stage(string id)=>d.Stages.SingleOrDefault(x=>x.Id==id)?.Name??id;
            foreach(var captive in s.Captives.Where(c=>c.MissionId==s.Expedition.MissionId))rows.Add(new MissionManifestEntry{Id="person/"+captive.SubjectId,Name=captive.Label,Kind="People",Location="Holding "+captive.RoomId,Status="IN HOLDING",Details="Holding: "+captive.RoomId+"\nSource: "+Stage(captive.SourceStageId)+"\nReturned at tick "+captive.RecoveredTick+"\nIdentity: "+captive.MissionId+" / "+captive.SubjectId});
            foreach(var subject in t.Field.Subjects.Where(x=>!rows.Any(r=>r.Id=="person/"+x.Id)&&x.Detection=="LOCATED"&&(x.Evacuation!=null||MissionCombat.GuardState(s,x.Id,x.Combat)=="CAPTURED")))rows.Add(new MissionManifestEntry{Id="person/"+subject.Id,Name=subject.Label,Kind="People",Location=Stage(subject.StageId),Status=(subject.Evacuation??"CAPTURED").Replace('_',' '),Details="Location: "+Stage(subject.StageId)+"\nStatus: "+(subject.Evacuation??"CAPTURED").Replace('_',' ')});
            foreach(var npc in t.Npcs.Where(n=>t.Visits.ContainsKey(n.StageId)&&MissionCombat.GuardState(s,n.Id,"NEUTRAL")=="CAPTURED"&&!rows.Any(r=>r.Id=="person/"+n.Id)))rows.Add(new MissionManifestEntry{Id="person/"+npc.Id,Name=npc.Label,Kind="People",Location=Stage(npc.StageId),Status="CAPTURED",Details="Captured in "+Stage(npc.StageId)+". Secured here. "+(MissionEvacuation.SecureRoute(s,npc.StageId)==null?"A secure route to the Gate is required.":CaptiveRecovery.Plan(s).Any(c=>c.SubjectId==npc.Id)?"Will transfer into Holding on extraction.":"Waiting for free Holding capacity; remains at the source.")});
            foreach(var cache in s.Base.Cargo?.Caches.Where(c=>(c.MissionId??s.Base.Mission.Id)==s.Expedition.MissionId)??Enumerable.Empty<CargoCache>()){
                var recovered=s.Cargo.Where(i=>i.SourceContainerId==cache.ContainerId&&i.SourceMissionId==s.Expedition.MissionId).ToArray();bool marked=RecoveredCargo.CacheRevealed(s,cache);
                var action=cache.Recipe as FieldActionRecipe;bool known=RecoveredCargo.CacheKnown(s,cache);
                if(!known)continue;
                foreach(var item in cache.Items){var physical=recovered.SingleOrDefault(i=>i.Id==item.Id);string name=physical==null?item.InitialName:RecoveredCargo.Name(s,physical);string location=physical==null?Stage(cache.StageId):WorkshopSalvage.Consumed(physical)?"Consumed by salvage":physical.CustodyRoomId==null?"Incoming inventory":s.Base.Rooms.Single(r=>r.Id==physical.CustodyRoomId).Definition.Name+" "+physical.CustodyRoomId;string status=physical==null?(action?.Condition!=null&&!MissionField.Matches(s,action.Condition)?marked?"Marked / recovery blocked: source state changed":"Located / recovery preparation needed":marked?"Marked for extraction":"Located / not marked"):physical.Workshop!=null?WorkshopSalvage.Status(s,physical):CargoExamination.Identified(s,physical)?"Recovered / identified":"Recovered / identification pending";
                    rows.Add(new MissionManifestEntry{Id="loot/"+item.Id,Name=name,Kind="Loot",Location=location,Status=status,Details="Source: "+cache.Label+" / "+Stage(cache.StageId)+"\nLocation: "+location+"\nStatus: "+status+"\n"+(physical==null?"Contents retain their current field identification. Deep Analysis findings are unavailable until examined at base.":"Reference: "+CargoRouting.Reference(s,physical)+"\nReserved storage: "+(physical.RoomId??(WorkshopSalvage.Consumed(physical)?"Consumed":"Incoming inventory")))});
                }
            }
            var resource=s.Cargo.FirstOrDefault(i=>ResourceCargo.IsPrimary(s,i)&&i.SourceMissionId==s.Expedition.MissionId);
            if(resource!=null){string location=resource.FieldStageId!=null?Stage(resource.FieldStageId):ResourceCargo.Consumed(s,resource)?"Consumed / recovered resources":resource.CustodyRoomId==null?"Incoming inventory":s.Base.Rooms.Single(r=>r.Id==resource.CustodyRoomId).Definition.Name+" "+resource.CustodyRoomId;rows.Add(new MissionManifestEntry{Id="resource/"+resource.Id,Name=ResourceCargo.Name(s,resource),Kind="Loot",Location=location,Status=resource.FieldStageId==null?"Recovered":ResourceCargo.Collected(s)?"Marked for extraction":"Field inspection",Details="Location: "+location+"\n"+ResourceCargo.BlockedReason(s,resource)});}
            foreach(var record in d.Field.Workflows.Records){bool held=DialogueRules.HasRecord(s,record.Id);var handed=DialogueRules.HistoryEffects(s).LastOrDefault(e=>e.Type=="HAND_OVER_PARTY_ITEM"&&e.InstanceId==record.Id);if(!held&&handed==null)continue;string location=held?"Party storage":t.Npcs.FirstOrDefault(n=>n.Id==handed.Value)?.Label??d.Field.Subjects.FirstOrDefault(x=>x.Id==handed.Value)?.Label??"Recipient";rows.Add(new MissionManifestEntry{Id="record/"+record.Id,Name=record.Label,Kind="Records",Location=location,Status=held?"Carried":"Handed over",Details="Custody: "+location+"\n"+(held?"Available to qualifying conversation replies.":"The handover is recorded. This record is no longer carried by the party.")});}
            foreach(var finding in MissionField.Records(s,true))rows.Add(new MissionManifestEntry{Id="finding/"+finding,Name=finding,Kind="Records",Location="Mission findings",Status="Recorded",Details="Field finding recorded. This does not establish institutional Theory or manufacturing Patterns."});
            return rows;
        }
    }
}
