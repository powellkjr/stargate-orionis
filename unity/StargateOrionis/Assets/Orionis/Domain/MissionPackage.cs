using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class MissionPackage
    {
        public MissionDefinition Mission {get;}
        public MissionMapDefinition Map {get;}
        public CombatDefinition Combat {get;}
        public CareDefinition Care {get;}
        public RescueDefinition Rescue {get;}
        public MissionPackage(MissionDefinition mission,MissionMapDefinition map,CombatDefinition combat,CareDefinition care=null,RescueDefinition rescue=null)
        {Mission=mission;Map=map;Combat=combat;Care=care;Rescue=rescue;}
    }
    public sealed class MissionResult
    {
        public string MissionId;public long StartedTick,ReturnedTick;
        public Dictionary<string,string> Objectives=new Dictionary<string,string>();
        public Dictionary<string,string> Evacuees=new Dictionary<string,string>();
        public string[] RecoveredItems=Array.Empty<string>();
        public static MissionResult Capture(CampaignState s)
        {
            var e=s.Expedition;if(e?.Returned!=true)throw new InvalidOperationException("Return to SGC before recording mission results.");
            return new MissionResult{MissionId=e.MissionId,StartedTick=e.StartedTick,ReturnedTick=e.ExtractedTick.Value,Objectives=e.Travel.Field.Objectives.ToDictionary(p=>p.Key,p=>p.Value),Evacuees=e.Travel.Field.Subjects.Where(x=>x.Evacuation!=null).ToDictionary(x=>x.Id,x=>x.Evacuation),RecoveredItems=s.Cargo.Where(i=>i.SourceMissionId==e.MissionId).Select(i=>i.Id).ToArray()};
        }
    }
}
