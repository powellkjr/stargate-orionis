using System;
using System.Linq;
namespace Orionis.Domain
{
    // Scheduling policy only: all physical transfers still use existing admission.
    public static class CargoRouting
    {
        public static CampaignState SetAutomatic(CampaignState s,bool enabled)=>new CampaignState(s.Base,s.Random,s.Clock,s.Assignments,s.Receiving,s.Transfers,s.Expedition,s.Teams,s.Cargo,s.Personnel,s.Construction,s.Cores,new WorkforceState(s.Workforce.BaseResponseRooms,s.Workforce.AutoProcessQueues,s.Workforce.ManualQueueStarts,enabled,s.Workforce.AutoAdmitCargo),s.CompletedWork,captives: s.Captives);
        public static CampaignState SetAdmission(CampaignState s,bool enabled)=>new CampaignState(s.Base,s.Random,s.Clock,s.Assignments,s.Receiving,s.Transfers,s.Expedition,s.Teams,s.Cargo,s.Personnel,s.Construction,s.Cores,new WorkforceState(s.Workforce.BaseResponseRooms,s.Workforce.AutoProcessQueues,s.Workforce.ManualQueueStarts,s.Workforce.AutoAnalyzeUnknown,enabled),s.CompletedWork,captives: s.Captives);
        public static CampaignState SetDestination(CampaignState s,string id,string destination)
        {
            var item=s.Cargo.Single(i=>i.Id==id);
            if(!CargoExamination.EquipmentReady(s,item)||!new[]{"Warehouse","Equipment"}.Contains(destination))throw new InvalidOperationException("Choose Warehouse or Equipment for identified intact equipment.");
            return RecoveredCargo.Replace(s,s.Cargo.Select(i=>i==item?i.WithDestination(destination):i));
        }
        public static string Reference(CampaignState s,RecoveredItem item)
        {
            if(item.ManifestId!=null)return item.ManifestId;
            // No Gate address is authored yet. Use the explicit source identity;
            // never invent an address or derive a number from the surviving list.
            int number=RecoveredCargo.Catalog(s).Incoming.Select(i=>i.Id).Distinct().ToList().IndexOf(item.Id)+1;
            long tick=s.Expedition?.Returned==true&&s.Expedition.MissionId==item.SourceMissionId?s.Expedition.ExtractedTick.Value:item.RecoveredTick;
            return item.SourceMissionId+"."+tick+"-Cargo#"+number;
        }
        public static CampaignState Stamp(CampaignState s)=>s.Cargo.Any(i=>i.ManifestId==null&&i.FieldStageId==null)?RecoveredCargo.Replace(s,s.Cargo.Select(i=>i.ManifestId==null&&i.FieldStageId==null?i.WithManifest(Reference(s,i)):i)):s;
        private static bool CompleteIntake(CampaignState s,RecoveredItem i)=>s.Receiving.Any(o=>o.InstanceId==i.Id&&ReceivingWork.IsComplete(RecoveredCargo.Catalog(s),o));
        private static CampaignState Next(CampaignState s,RecoveredItem item)
        {
            if(item.Workshop!=null)return s;
            if(ResourceCargo.IsResource(s,item))
            {
                if(!s.Workforce.AutoAdmitCargo||ResourceCargo.Consumed(s,item)||item.CustodyRoomId!=null)return s;
                foreach(var room in s.Base.Rooms.Where(r=>r.Definition.Id==s.Base.ResourceProcessing.RoomDefinitionId))
                    try{return ResourceCargo.Admit(s,item.Id,room.Id);}catch(InvalidOperationException){}
                throw new InvalidOperationException("Waiting for compatible Receiving capacity for resource processing.");
            }
            if(!CompleteIntake(s,item))
            {
                if(!s.Workforce.AutoAdmitCargo||s.Receiving.Any(o=>o.InstanceId==item.Id))return s;
                foreach(var room in s.Base.Rooms.Where(r=>RecoveredCargo.Catalog(s).Rooms.Any(p=>p.DefinitionId==r.Definition.Id&&p.Capabilities.Contains(RecoveredCargo.Catalog(s).RequiredCapability))))
                    try{return ReceivingWork.Admit(s,item.Id,room.Id);}catch(InvalidOperationException){}
                throw new InvalidOperationException("Waiting for compatible Receiving admission.");
            }
            if(!s.Workforce.AutoAnalyzeUnknown||ResourceCargo.Unpackable(s,item))return s; // Existing Receiving unpacking queue owns caches.
            if(CargoExamination.Active(item)||item.Handling!=null&&!CargoHandling.Completed(item))return s;
            if(CargoExamination.Identified(s,item))
            {
                foreach(var room in s.Base.Rooms.Where(r=>item.Destination=="Equipment"?s.Base.Storage?.Find(r.Definition.Id)?.Tabs.Any(t=>t.Classes.Contains("EQ"))==true:r.Definition.Id==s.Base.Handling?.OrdinaryStorageDefinitionId))
                {
                    if(item.RoomId==room.Id)return item.CustodyRoomId==room.Id?s:RecoveredCargo.ReturnToStorage(s,item.Id);
                    try{return RecoveredCargo.AssignStorage(s,item.Id,room.Id);}catch(InvalidOperationException){}
                }
                throw new InvalidOperationException("Waiting for compatible "+item.Destination+" storage allocation; existing storage remains reserved.");
            }
            if(item.Examination!=null)return s; // Completed unresolved findings need a content decision.
            bool containment=s.Base.Rooms.Any(r=>r.Id==item.RoomId&&s.Base.Storage?.Find(r.Definition.Id)?.Tabs.Any(t=>t.Classes.Contains("CC"))==true);
            if(!containment)
            {
                foreach(var room in s.Base.Rooms.Where(r=>s.Base.Storage?.Find(r.Definition.Id)?.Tabs.Any(t=>t.Classes.Contains("CC"))==true))
                    try{return RecoveredCargo.AssignStorage(s,item.Id,room.Id);}catch(InvalidOperationException){}
                throw new InvalidOperationException("Waiting for compatible Containment capacity; source custody retained.");
            }
            foreach(var room in s.Base.Rooms.Where(r=>r.Definition.Id==s.Base.Processing?.RoomDefinitionId))
                try{return CargoExamination.Start(s,item.Id,room.Id);}catch(InvalidOperationException){}
            throw new InvalidOperationException("Queued for Analysis: waiting for a compatible lab item place.");
        }
        public static string Blocker(CampaignState s,RecoveredItem item)
        {
            if(!s.Workforce.AutoAnalyzeUnknown&&!s.Workforce.AutoAdmitCargo||item.EquippedUnitId!=null)return null;
            try{Next(s,item);return null;}catch(InvalidOperationException e){return e.Message;}
        }
        public static CampaignState Apply(CampaignState s)
        {
            s=Stamp(s);
            if(!s.Workforce.AutoAnalyzeUnknown&&!s.Workforce.AutoAdmitCargo||s.Expedition!=null&&!s.Expedition.Returned)return s;
            foreach(var id in s.Cargo.Where(i=>i.FieldStageId==null&&i.EquippedUnitId==null).OrderByDescending(i=>CargoExamination.Completed(i)).ThenBy(i=>i.RecoveredTick).Select(i=>i.Id).ToArray())
                try{s=Next(s,s.Cargo.Single(i=>i.Id==id));}catch(InvalidOperationException){}
            return s;
        }
    }
}
