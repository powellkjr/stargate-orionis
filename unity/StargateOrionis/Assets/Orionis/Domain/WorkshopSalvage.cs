using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class SalvageRecipe
    {
        public string Id,ItemId,RoomDefinitionId,Profession,ToolService,RoomService;
        public int MinimumTier,DurationTicks,ItemCapacity,ConcurrentProjects;
        public IReadOnlyDictionary<string,long> Outputs;
    }
    public static class WorkshopSalvage
    {
        public static SalvageRecipe Recipe(CampaignState s,RecoveredItem item)=>s.Base.Salvage.FirstOrDefault(r=>r.ItemId==RecoveredCargo.Catalog(s).Incoming.Single(i=>i.Id==item.Id).DefinitionId);
        public static bool Consumed(RecoveredItem item)=>item.Workshop?.CompletedTick!=null;
        public static bool Active(RecoveredItem item)=>item.Workshop!=null&&!Consumed(item);
        private static IEnumerable<InspectionWorker> Actors(CampaignState s,ExaminationOrder o,SalvageRecipe r)=>BaseWork.Workers(s,o.RoomId,r.Profession,r.MinimumTier,o.ActorId).Where(w=>!RoomConstruction.ReservesActor(s,w.UnitId)&&BaseWork.HasTool(s,o.RoomId,w.UnitId,r.ToolService));
        public static string OutputLabel(SalvageRecipe r)=>string.Join(", ",r.Outputs.Select(p=>p.Value+" "+p.Key));
        public static string StartBlocker(CampaignState s,RecoveredItem item,string room)
        {
            var r=Recipe(s,item);
            if(s.Expedition!=null&&!s.Expedition.Returned)return "Return to base before starting Workshop salvage.";
            if(r==null)return "No authored salvage Recipe for this object.";
            if(!CargoExamination.Identified(s,item))return "Identify the object in Analysis first.";
            if(item.Workshop!=null||item.RoomId==null||item.CustodyRoomId!=item.RoomId||item.EquippedUnitId!=null||CargoExamination.Active(item)||item.Handling!=null&&!CargoHandling.Completed(item))return "Choose an identified object in its reserved storage, outside other work.";
            if(s.Base.Rooms.SingleOrDefault(x=>x.Id==room)?.Definition.Id!=r.RoomDefinitionId)return "Choose a compatible Workshop.";
            if(s.Cargo.Count(i=>i.CustodyRoomId==room)>=r.ItemCapacity)return "Workshop item places are full.";
            if(r.RoomService!=null&&!RoomGroups.HasService(s,room,r.RoomService))return "Missing Room Service: "+r.RoomService;
            if(!s.Base.Receiving.Workers.Any(w=>BaseWork.Eligible(s,room,w.UnitId)&&w.Qualifications.TryGetValue(r.Profession,out int tier)&&tier>=r.MinimumTier&&BaseWork.HasTool(s,room,w.UnitId,r.ToolService)))return "Assign a qualifying "+r.Profession+" "+r.MinimumTier+" with "+r.ToolService+" to the Workshop or its Group/Local Response.";
            return null;
        }
        public static CampaignState Start(CampaignState s,string id,string room)
        {
            var item=s.Cargo.Single(i=>i.Id==id);var blocker=StartBlocker(s,item,room);if(blocker!=null)throw new InvalidOperationException(blocker);
            return RecoveredCargo.Replace(s,s.Cargo.Select(i=>i==item?i.InCustody(room).WithWorkshop(new ExaminationOrder(room,item.RoomId,null,s.Clock.ElapsedTicks,0,false,null)):i));
        }
        public static CampaignState Pause(CampaignState s,string id,bool paused)
        {
            var i=s.Cargo.Single(x=>x.Id==id);var o=i.Workshop;if(!Active(i))throw new InvalidOperationException("No active Workshop salvage.");
            return RecoveredCargo.Replace(s,s.Cargo.Select(x=>x==i?i.WithWorkshop(new ExaminationOrder(o.RoomId,o.PrimaryRoomId,o.ActorId,o.StartedTick,o.Ticks,paused,null)):x));
        }
        private static bool Fits(CampaignState s,SalvageRecipe r,IReadOnlyDictionary<string,double> stock)
        {
            return r.Outputs.GroupBy(p=>s.Base.CargoEconomy.FamilyFor(p.Key)).All(g=>stock.Where(p=>s.Base.CargoEconomy.ResourceClasses(g.Key).Contains(p.Key)).Sum(p=>p.Value)+g.Sum(p=>p.Value)+(g.Key==s.Base.CargoEconomy.FamilyFor(s.Base.Construction.RockSupplyClass)?s.Construction.Clearings.Where(o=>!o.Completed).Sum(o=>s.Base.Construction.RockSupply-o.CreditedSupply):0)<=ResourceCargo.StockCapacity(s,g.Key));
        }
        public static string Status(CampaignState s,RecoveredItem i)
        {
            var o=i.Workshop;var r=Recipe(s,i);if(o==null)return "Not queued for Workshop salvage.";
            if(Consumed(i))return "Salvaged / whole object consumed; deposited "+OutputLabel(r)+".";
            if(o.Paused)return "Salvage paused; work and original Actor retained.";
            if(QueueDoctrine.Waiting(s,"salvage",i.Id,o.StartedTick.ToString(),o.Ticks>0))return QueueDoctrine.WaitingMessage;
            if(o.Ticks==r.DurationTicks&&!Fits(s,r,s.Construction.Supply))return "Waiting: output storage full; finished work and object retained until deposit fits.";
            return Actors(s,o,r).Any()?"Workshop salvage / "+o.Ticks+"/"+r.DurationTicks+" ticks / output "+OutputLabel(r):"Waiting for original/qualifying local "+r.Profession+" with "+r.ToolService+".";
        }
        internal static IReadOnlyList<RecoveredItem> Advance(CampaignState s,CampaignClock clock,ISet<string> busy,IReadOnlyList<RecoveredItem> cargo,ref ConstructionState construction)
        {
            var stock=construction.Supply.ToDictionary(p=>p.Key,p=>p.Value);var result=new List<RecoveredItem>();var activeRooms=new Dictionary<string,int>();
            foreach(var i in cargo.OrderBy(i=>i.Workshop?.StartedTick??long.MaxValue).ThenBy(i=>i.Id,StringComparer.Ordinal)){
                if(!Active(i)||i.Workshop.Paused){result.Add(i);continue;}
                var o=i.Workshop;var r=Recipe(s,i);int ticks=o.Ticks;string actor=o.ActorId;activeRooms.TryGetValue(RoomGroups.Reference(s,o.RoomId),out int projects);if(projects>=r.ConcurrentProjects){result.Add(i);continue;}
                if(QueueDoctrine.Waiting(s,"salvage",i.Id,o.StartedTick.ToString(),ticks>0)||r.RoomService!=null&&!RoomGroups.HasService(s,o.RoomId,r.RoomService)){result.Add(i);continue;}
                if(ticks<r.DurationTicks){var worker=Actors(s,o,r).FirstOrDefault(w=>!busy.Contains(w.UnitId));if(worker==null){result.Add(i);continue;}actor=worker.UnitId;busy.Add(actor);ticks++;}
                activeRooms[RoomGroups.Reference(s,o.RoomId)]=projects+1;
                bool commit=ticks==r.DurationTicks&&Fits(s,r,stock);
                var next=i.WithWorkshop(new ExaminationOrder(o.RoomId,o.PrimaryRoomId,actor,o.StartedTick,ticks,false,commit?clock.ElapsedTicks:(long?)null));
                if(commit){foreach(var output in r.Outputs){stock.TryGetValue(output.Key,out double value);stock[output.Key]=value+output.Value;}next=next.At(null);}
                result.Add(next);
            }
            construction=new ConstructionState(stock,construction.Sites,construction.Excavated,construction.Groups,construction.Clearings,construction.ArchivedCargoSupply.ToDictionary(p=>p.Key,p=>p.Value));return result;
        }
        public static long Committed(CampaignState s,string resource)=>s.Cargo.Where(Consumed).Sum(i=>Recipe(s,i).Outputs.TryGetValue(resource,out long value)?value:0);
        public static void Validate(CampaignState s,RecoveredItem i)
        {
            var o=i.Workshop;if(o==null)return;var r=Recipe(s,i);
            if(r==null||!CargoExamination.Identified(s,i)||s.Base.Rooms.SingleOrDefault(x=>x.Id==o.RoomId)?.Definition.Id!=r.RoomDefinitionId||s.Base.Storage.Find(s.Base.Rooms.Single(x=>x.Id==o.PrimaryRoomId).Definition.Id)==null||o.LegacyStorageFinding||o.StartedTick<i.RecoveredTick||o.StartedTick<i.Examination.CompletedTick||o.StartedTick>s.Clock.ElapsedTicks||o.Ticks<0||o.Ticks>r.DurationTicks||o.Ticks>s.Clock.ElapsedTicks-o.StartedTick||(o.ActorId==null)!=(o.Ticks==0)||o.CompletedTick>s.Clock.ElapsedTicks||o.CompletedTick<o.StartedTick+r.DurationTicks||Consumed(i)&&(o.Ticks!=r.DurationTicks||o.Paused||i.RoomId!=null||i.CustodyRoomId!=null)||!Consumed(i)&&(i.RoomId!=o.PrimaryRoomId||i.CustodyRoomId!=o.RoomId)||o.ActorId!=null&&!s.Base.Receiving.Workers.Any(w=>w.UnitId==o.ActorId&&w.Qualifications.TryGetValue(r.Profession,out int tier)&&tier>=r.MinimumTier)||i.EquippedUnitId!=null)throw new InvalidOperationException("Invalid persistent Workshop salvage, Actor, timing or custody.");
            if(s.Cargo.Count(x=>x.CustodyRoomId==o.RoomId)>r.ItemCapacity)throw new InvalidOperationException("Workshop item capacity exceeded.");
        }
    }
}
