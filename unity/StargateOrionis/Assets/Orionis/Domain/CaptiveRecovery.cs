using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class CaptiveRecord
    {
        public string MissionId {get;}public string SubjectId {get;}public string Label {get;}public string SourceStageId {get;}public string RoomId {get;}
        public long StartedTick {get;}public long RecoveredTick {get;}
        public CaptiveRecord(string missionId,string subjectId,string label,string sourceStageId,string roomId,long startedTick,long recoveredTick){MissionId=missionId;SubjectId=subjectId;Label=label;SourceStageId=sourceStageId;RoomId=roomId;StartedTick=startedTick;RecoveredTick=recoveredTick;}
    }
    public static class CaptiveRecovery
    {
        // This is the same authored occupant-place projection used by Holding's UI.
        public static int Capacity(CampaignState s,string room)=>s.Base.Rooms.SingleOrDefault(r=>r.Id==room) is RoomInstance r&&r.Definition.Id=="holding"?s.Base.Planning.Rooms.Single(p=>p.Room.Id==r.Definition.Id).Construction[r.ConstructionTier].Components.Where(c=>c.Kind=="occupantPlaces").Sum(c=>c.Places):0;
        public static IReadOnlyList<MissionNpc> Secured(CampaignState s)=>s.Expedition?.Travel==null?Array.Empty<MissionNpc>():s.Expedition.Travel.Npcs.Where(n=>s.Expedition.Travel.Visits.ContainsKey(n.StageId)&&MissionCombat.GuardState(s,n.Id,"NEUTRAL")=="CAPTURED"&&!s.Captives.Any(c=>c.MissionId==s.Expedition.MissionId&&c.SubjectId==n.Id)).OrderBy(n=>n.Id,StringComparer.Ordinal).ToArray();
        public static IReadOnlyList<MissionNpc> Candidates(CampaignState s)=>Secured(s).Where(n=>MissionEvacuation.SecureRoute(s,n.StageId)!=null).ToArray();
        public static IReadOnlyList<CaptiveRecord> Plan(CampaignState s)
        {
            var result=new List<CaptiveRecord>();var rooms=s.Base.Rooms.Where(r=>r.Definition.Id=="holding").OrderBy(r=>r.Id,StringComparer.Ordinal).ToArray();
            foreach(var npc in Candidates(s)){var room=rooms.FirstOrDefault(r=>s.Captives.Count(c=>c.RoomId==r.Id)+result.Count(c=>c.RoomId==r.Id)<Capacity(s,r.Id));if(room==null)break;result.Add(new CaptiveRecord(s.Expedition.MissionId,npc.Id,npc.Label,npc.StageId,room.Id,s.Expedition.StartedTick,s.Clock.ElapsedTicks));}return result;
        }
        public static CampaignState Recover(CampaignState s)
        {
            if(s.Expedition?.Returned!=true)throw new InvalidOperationException("Return through the Gate before admitting captives to Holding.");
            var next=Plan(s);return next.Count==0?s:new CampaignState(s.Base,s.Random,s.Clock,s.Assignments,s.Receiving,s.Transfers,s.Expedition,s.Teams,s.Cargo,s.Personnel,s.Construction,s.Cores,s.Workforce,s.CompletedWork,s.Captives.Concat(next));
        }
        public static void Validate(CampaignState s)
        {
            if(s.Captives.Any(c=>c==null)||s.Captives.Select(c=>c.MissionId+"/"+c.SubjectId).Distinct().Count()!=s.Captives.Count)throw new InvalidOperationException("Duplicate captive identity.");
            foreach(var c in s.Captives){var mission=s.Base.Mission.Id==c.MissionId?s.Base.Mission:s.Base.Missions.FirstOrDefault(p=>p.Mission.Id==c.MissionId)?.Mission;var npc=mission?.Travel.Npcs.SingleOrDefault(n=>n.Id==c.SubjectId);
                if(npc==null||npc.Label!=c.Label||npc.StageId!=c.SourceStageId||Capacity(s,c.RoomId)==0||c.StartedTick<0||c.RecoveredTick<c.StartedTick||c.RecoveredTick>s.Clock.ElapsedTicks)throw new InvalidOperationException("Invalid captive provenance or Holding custody.");
                if(s.Expedition?.MissionId==c.MissionId&&s.Expedition.StartedTick==c.StartedTick&&(!s.Expedition.Returned||MissionCombat.GuardState(s,c.SubjectId,"NEUTRAL")!="CAPTURED"))throw new InvalidOperationException("Captive lacks a returned secured-source receipt.");}
            if(s.Captives.GroupBy(c=>c.RoomId).Any(g=>g.Count()>Capacity(s,g.Key)))throw new InvalidOperationException("Holding captive capacity exceeded.");
        }
    }
}
