using System;
using System.Collections.Generic;
using System.Linq;

namespace Orionis.Domain
{
    public sealed class CargoCache
    {
        public string ContainerId,Label,StageId,MissionId;public FieldValueCondition Visibility;public FieldRequirements Recipe;public IReadOnlyList<IncomingItem> Items;public IReadOnlyDictionary<string,string> Payloads;
    }
    public sealed class CargoDefinition
    {
        public CargoDefinition Merge(IEnumerable<CargoCache> extras){var merged=new CargoDefinition(ContainerId,Label,StageId,GuardId,SuspicionDelta,Reveal,Caches[0].Items,Caches[0].Payloads.ToDictionary(p=>p.Key,p=>p.Value),Caches.Skip(1).Concat(extras));merged.Caches[0].MissionId=Caches[0].MissionId;return merged;}
        public IReadOnlyList<CargoCache> Caches {get;}
        public string ContainerId { get; }
        public string Label { get; }
        public string StageId { get; }
        public string GuardId { get; }
        public int SuspicionDelta { get; }
        public FieldRequirements Reveal { get; }
        public IReadOnlyList<IncomingItem> Items { get; }
        // The original physical payload preserves bindings, findings, history and provenance.
        // It is opaque to simulation and never a player-facing display string.
        public IReadOnlyDictionary<string, string> Payloads { get; }
        public CargoDefinition(string containerId, string label, string stageId, string guardId, int suspicionDelta,
            FieldRequirements reveal, IEnumerable<IncomingItem> items, IDictionary<string, string> payloads,IEnumerable<CargoCache> additionalCaches=null)
        { ContainerId = containerId; Label = label; StageId = stageId; GuardId = guardId; SuspicionDelta = suspicionDelta; Reveal = reveal;
          Caches=new[]{new CargoCache{ContainerId=containerId,Label=label,StageId=stageId,Recipe=reveal,Items=items.ToArray(),Payloads=new System.Collections.ObjectModel.ReadOnlyDictionary<string,string>(payloads)}}.Concat(additionalCaches??Array.Empty<CargoCache>()).ToArray();Items=Caches.SelectMany(c=>c.Items).ToArray();Payloads=Caches.SelectMany(c=>c.Payloads).ToDictionary(p=>p.Key,p=>p.Value); }
    }
    public sealed class RecoveredItem
    {
        public int? ArmorHp {get;}
        public RecoveredItem WithArmorHp(int hp)=>new RecoveredItem(Id,SourceContainerId,SourceMissionId,RecoveredTick,Payload,RoomId,Handling,Retained,Examination,EquippedUnitId,CustodyRoomId,ResourceWork,FieldStageId,ManifestId,Destination,Workshop,hp);
        public ExaminationOrder Workshop { get; }
        public string ManifestId { get; }
        public string Destination { get; }
        public string Id { get; }
        public string SourceContainerId { get; }
        public string SourceMissionId { get; }
        public long RecoveredTick { get; }
        public string Payload { get; }
        public RecipeWorkState ResourceWork { get; }
        public string FieldStageId { get; }
        public string RoomId { get; }
        // RoomId is the reserved storage room, never a temporary work destination.
        // Incoming inventory is a valid logical fallback before room storage admission.
        public string StorageLocationId => WorkshopSalvage.Consumed(this)?"consumed":RoomId ?? "incoming-inventory";
        public string StorageRoomId => RoomId;
        public string CustodyRoomId { get; }
        public HandlingOrder Handling { get; }
        public bool Retained { get; }
        public ExaminationOrder Examination { get; }
        public string EquippedUnitId { get; }
        public RecoveredItem(string id, string sourceContainerId, string sourceMissionId, long recoveredTick, string payload, string roomId, HandlingOrder handling = null, bool retained = false, ExaminationOrder examination = null, string equippedUnitId = null, string custodyRoomId = null, RecipeWorkState resourceWork = null, string fieldStageId = null,string manifestId=null,string destination="Warehouse",ExaminationOrder workshop=null,int? armorHp=null)
        { ArmorHp=armorHp; Workshop=workshop; ManifestId=manifestId; Destination=destination??"Warehouse"; ResourceWork=resourceWork; FieldStageId=fieldStageId; Id = id; SourceContainerId = sourceContainerId; SourceMissionId = sourceMissionId; RecoveredTick = recoveredTick; Payload = payload; RoomId = roomId; Handling = handling; Retained = retained; Examination = examination; EquippedUnitId = equippedUnitId; CustodyRoomId = equippedUnitId == null ? custodyRoomId ?? roomId : custodyRoomId; }
        public RecoveredItem WithWorkshop(ExaminationOrder value)=>new RecoveredItem(Id,SourceContainerId,SourceMissionId,RecoveredTick,Payload,RoomId,Handling,Retained,Examination,EquippedUnitId,CustodyRoomId,ResourceWork,FieldStageId,ManifestId,Destination,value,ArmorHp);
        public RecoveredItem WithManifest(string value)=>new RecoveredItem(Id,SourceContainerId,SourceMissionId,RecoveredTick,Payload,RoomId,Handling,Retained,Examination,EquippedUnitId,CustodyRoomId,ResourceWork,FieldStageId,value,Destination,Workshop,ArmorHp);
        public RecoveredItem WithDestination(string value)=>new RecoveredItem(Id,SourceContainerId,SourceMissionId,RecoveredTick,Payload,RoomId,Handling,Retained,Examination,EquippedUnitId,CustodyRoomId,ResourceWork,FieldStageId,ManifestId,value,Workshop,ArmorHp);
        public RecoveredItem WithResource(RecipeWorkState work,string stage)=>new RecoveredItem(Id,SourceContainerId,SourceMissionId,RecoveredTick,Payload,RoomId,Handling,Retained,Examination,EquippedUnitId,CustodyRoomId,work,stage,ManifestId,Destination,Workshop,ArmorHp);
        public RecoveredItem At(string roomId) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, roomId, Handling, Retained, Examination, EquippedUnitId, resourceWork: ResourceWork, fieldStageId: FieldStageId,manifestId:ManifestId,destination:Destination,workshop:Workshop,armorHp:ArmorHp);
        public RecoveredItem InCustody(string roomId) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, RoomId, Handling, Retained, Examination, null, roomId, ResourceWork, FieldStageId,ManifestId,Destination,Workshop,ArmorHp);
        public RecoveredItem WithHandling(HandlingOrder order) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, RoomId, order, Retained, Examination, EquippedUnitId, CustodyRoomId, ResourceWork, FieldStageId,ManifestId,Destination,Workshop,ArmorHp);
        public RecoveredItem Keep(bool retained) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, RoomId, Handling, retained, Examination, EquippedUnitId, CustodyRoomId, ResourceWork, FieldStageId,ManifestId,Destination,Workshop,ArmorHp);
        public RecoveredItem WithExamination(ExaminationOrder order) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, RoomId, Handling, Retained, order, EquippedUnitId, CustodyRoomId, ResourceWork, FieldStageId,ManifestId,Destination,Workshop,ArmorHp);
        public RecoveredItem Equip(string unitId) => new RecoveredItem(Id, SourceContainerId, SourceMissionId, RecoveredTick, Payload, RoomId, Handling, Retained, Examination, unitId, resourceWork: ResourceWork, fieldStageId: FieldStageId,manifestId:ManifestId,destination:Destination,workshop:Workshop,armorHp:ArmorHp);
    }
    public static class RecoveredCargo
    {
        public static bool Revealed(CampaignState s) => s.Base.Cargo != null && s.Expedition?.Travel?.Field?.Completed.Any(w => w.RecipeId == s.Base.Cargo.Reveal.Id) == true;
        public static bool CacheRevealed(CampaignState s,CargoCache cache)=>(cache.MissionId==null||cache.MissionId==s.Expedition?.MissionId)&&s.Expedition?.Travel?.Field?.Completed.Any(w=>w.RecipeId==cache.Recipe.Id||MissionField.Requirements(s,w.RecipeId) is FieldActionRecipe a&&a.Effects.Any(e=>e.Type=="CARRY_TARGET"&&e.InstanceId==cache.ContainerId))==true;
        public static bool CacheKnown(CampaignState s,CargoCache cache)=>CacheRevealed(s,cache)||s.Cargo.Any(i=>i.SourceContainerId==cache.ContainerId&&i.SourceMissionId==s.Expedition.MissionId)||s.Expedition.Travel.Visits.ContainsKey(cache.StageId)&&MissionField.Matches(s,cache.Visibility)&&(cache.ContainerId==s.Base.Cargo.ContainerId?Revealed(s):cache.Recipe is FieldActionRecipe action&&action.HiddenUntilKnowledge.All(s.Expedition.Travel.Knowledge.Contains));
        // Current extraction policy: every marked cache returns. Selection and
        // per-cache extraction constraints belong to the later extraction wave.
        public static bool CacheRecoverable(CampaignState s,CargoCache cache)=>s.Expedition?.Returned==true&&CacheRevealed(s,cache)&&!s.Cargo.Any(i=>i.SourceContainerId==cache.ContainerId)&&(!(cache.Recipe is FieldActionRecipe a)||MissionField.Matches(s,a.Condition));
        public static bool CanRecover(CampaignState s)=>s.Base.Cargo?.Caches.Any(c=>CacheRecoverable(s,c))==true;
        public static CampaignState Recover(CampaignState s)
        {
            if(!CanRecover(s))throw new InvalidOperationException("Recovery requires cargo marked for extraction and a return to SGC.");
            return Replace(s,s.Cargo.Concat(s.Base.Cargo.Caches.Where(c=>CacheRecoverable(s,c)).SelectMany(c=>c.Items.Select(i=>new RecoveredItem(i.Id,c.ContainerId,s.Expedition.MissionId,s.Clock.ElapsedTicks,c.Payloads[i.Id],null)))));
        }
        public static ReceivingCatalog Catalog(CampaignState s)
        {
            var c = s.Base.Receiving; if (s.Base.Cargo == null) return c;
            return new ReceivingCatalog(c.RecipeId, c.RequiredCapability, c.StorageClass, c.Steps, c.Incoming.Concat(s.Base.Cargo.Items).Concat(s.Base.ResourceProcessing==null?Array.Empty<IncomingItem>():new[]{s.Base.ResourceProcessing.Incoming}), c.Rooms, c.Workers, c.RequiredTags, c.Authorize, c.Complete);
        }
        public static string Name(CampaignState s, RecoveredItem i)
        {
            if(WorkshopSalvage.Consumed(i))return CargoExamination.Finding(s,i).Name+" / salvaged";
            if(ResourceCargo.IsResource(s,i))return ResourceCargo.Name(s,i);
            var finding = CargoExamination.Finding(s, i); if (CargoExamination.Identified(s, i)) return finding.Name;
            var d = Catalog(s).Incoming.Single(x => x.Id == i.Id); var work = s.Receiving.SingleOrDefault(w => w.InstanceId == i.Id);
            return work != null && ReceivingWork.IsComplete(Catalog(s), work) ? d.ReceivingName : d.InitialName;
        }
        public static bool IsStored(CampaignState s, string id) => s.Cargo.Any(i => i.Id == id && i.RoomId != null &&
            s.Base.Storage?.Find(s.Base.Rooms.Single(r => r.Id == i.RoomId).Definition.Id) != null);
        public static CampaignState Move(CampaignState s, string id, string destination)
        {
            // Validate admission before spending time; publish the whole transfer/tick atomically.
            var candidate = StorageDestination(s, id, destination);
            return ReceivingWork.AdvanceTick(candidate);
        }
        public static void CheckStorageTransfer(CampaignState s, string id, string destination) => StorageDestination(s, id, destination);
        internal static CampaignState AssignStorage(CampaignState s,string id,string destination)=>StorageDestination(s,id,destination);
        private static CampaignState StorageDestination(CampaignState s, string id, string destination)
        {
            if (s.Expedition != null && !s.Expedition.Returned) throw new InvalidOperationException("Reassign item storage from the base after the team returns.");
            var i = s.Cargo.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Recover the physical instance first.");
            if(i.Workshop!=null)throw new InvalidOperationException("Workshop salvage owns this object; finish its work before changing storage.");
            if (i.EquippedUnitId != null) throw new InvalidOperationException("Return equipped custody to storage before routing this item elsewhere.");
            var order = s.Receiving.SingleOrDefault(o => o.InstanceId == id);
            if (order == null || !ReceivingWork.IsComplete(Catalog(s), order)) throw new InvalidOperationException("Complete Receiving before routing this item.");
            if(ResourceCargo.Unpackable(s,i))throw new InvalidOperationException("Material caches unpack in Receiving. Send this cache to Receiving for unpacking.");
            if (i.Handling != null && !CargoHandling.Completed(i)) throw new InvalidOperationException("Finish the handling review before moving custody; Containment remains reserved.");
            if (CargoExamination.Active(i)) throw new InvalidOperationException("Finish the Analysis examination before moving this item.");
            if (i.RoomId == destination) throw new InvalidOperationException("The item is already there.");
            var target = s.Base.Rooms.Single(r => r.Id == destination);
            var source = s.Base.Rooms.SingleOrDefault(r => r.Id == i.RoomId);
            bool containment = s.Base.Storage?.Find(target.Definition.Id)?.Tabs.Any(t => t.Classes.Contains("CC")) == true;
            bool equipment = s.Base.Storage?.Find(target.Definition.Id)?.Tabs.Any(t => t.Classes.Contains("EQ")) == true;
            if (source?.Definition.Id == s.Base.Handling?.OrdinaryStorageDefinitionId && !containment && !(equipment && CargoExamination.EquipmentReady(s,i)))
                throw new InvalidOperationException("Warehouse storage may be reassigned only to Containment. Use Analysis for temporary work custody.");
            // Routing is not a resource-producing Recipe. Handling footprint is
            // never a conversion stat, and the physical object is not consumed here.
            if (target.Definition.Id == s.Base.Construction?.SupplyStorageDefinitionId)
                throw new InvalidOperationException("Supply Storage accepts committed resource outputs from an authored recovery Recipe; storage routing does not convert physical cargo.");
            var next = i.At(destination);
            if(target.Definition.Id==s.Base.Handling?.OrdinaryStorageDefinitionId)next=next.WithDestination("Warehouse");
            if (equipment) next = next.Keep(true).WithDestination("Equipment"); // Explicit acceptance into SGC Equipment Storage.
            return Replace(s, s.Cargo.Select(x => x == i ? next : x));
        }
        public static CampaignState ReturnToStorage(CampaignState s, string id)
        {
            var item = s.Cargo.Single(i => i.Id == id);
            if (item.Workshop!=null || item.EquippedUnitId != null || CargoExamination.Active(item) || item.Handling != null && !CargoHandling.Completed(item))
                throw new InvalidOperationException("Finish active work or return the Unit's equipment before returning room custody.");
            if (item.CustodyRoomId == item.RoomId) throw new InvalidOperationException("Custody is already at assigned storage.");
            return Replace(s, s.Cargo.Select(i => i == item ? i.At(item.RoomId) : i));
        }
        public static CampaignState Retain(CampaignState s, string id, bool retained)
        {
            var item = s.Cargo.Single(i => i.Id == id);
            return Replace(s, s.Cargo.Select(i => i == item ? i.Keep(retained) : i));
        }
        // Debug replay only: rewind this instance's processing, never its authored Reality.
        public static CampaignState ResetObject(CampaignState s, string id)
        {
            if (s.Expedition != null && !s.Expedition.Returned) throw new InvalidOperationException("Reset cargo from the base after the team returns.");
            var item = s.Cargo.Single(i => i.Id == id);
            if(item.Workshop!=null)throw new InvalidOperationException("Salvage progress cannot be rewound or refunded. Use a fresh mission instance for another salvage run.");
            var construction=s.Construction;
            if(ResourceCargo.IsResource(s,item)&&construction!=null)
            {
                var archived=construction.ArchivedCargoSupply.ToDictionary(p=>p.Key,p=>p.Value);
                foreach(var resource in construction.Supply.Keys){archived.TryGetValue(resource,out var old);archived[resource]=old+ResourceCargo.CommittedSupply(s,resource,new System.Collections.Generic.HashSet<string>{id});}
                construction=new ConstructionState(construction.Supply.ToDictionary(p=>p.Key,p=>p.Value),construction.Sites,construction.Excavated,construction.Groups,construction.Clearings,archived);
            }
            var reset = new RecoveredItem(item.Id, item.SourceContainerId, item.SourceMissionId, item.RecoveredTick, item.Payload, null,resourceWork:ResourceCargo.IsPrimary(s,item)?new RecipeWorkState(s.Base.ResourceProcessing.Bubbles.Select(_=>new ClearingBubbleWork())):null,manifestId:item.ManifestId,destination:item.Destination);
            return new CampaignState(s.Base, s.Random, s.Clock, s.Assignments, s.Receiving.Where(o => o.InstanceId != id),
                s.Transfers.Where(t => t.WorkInstanceId != id), s.Expedition, s.Teams, s.Cargo.Select(i => i == item ? reset : i), s.Personnel, construction: construction, cores: s.Cores, workforce: s.Workforce, completedWork: s.CompletedWork,captives: s.Captives);
        }
        private static StorageTab EquipmentTab(CampaignState s, RecoveredItem item, RoomStorageProfile profile)
        {
            var known = CargoExamination.Known(s, item);
            return profile.Tabs.FirstOrDefault(t => t.Classes.Contains("EQ") && s.Base.Processing.EquipmentTabTags.TryGetValue(t.Id, out var tag) && known.Contains(tag));
        }
        internal static CampaignState Replace(CampaignState s, IEnumerable<RecoveredItem> cargo, IEnumerable<ReceivingOrder> receiving = null) =>
            new CampaignState(s.Base, s.Random, s.Clock, s.Assignments, receiving ?? s.Receiving, s.Transfers, s.Expedition, s.Teams, cargo, s.Personnel, construction: s.Construction, cores: s.Cores, workforce: s.Workforce, completedWork: s.CompletedWork,captives: s.Captives);
        public static void Validate(CampaignState s)
        {
            if (s.Cargo.Count == 0) return;
            var d = s.Base.Cargo ?? throw new InvalidOperationException("Cargo definitions are missing.");
            if (s.Cargo.Any(i => i == null) || s.Cargo.Select(i => i.Id).Distinct().Count() != s.Cargo.Count ||
                s.Cargo.Any(i=>!ResourceCargo.IsPrimary(s,i)) && !s.Cargo.Where(i=>!ResourceCargo.IsPrimary(s,i)).Select(i => i.Id).OrderBy(x => x).SequenceEqual(d.Caches.Where(c=>s.Cargo.Any(i=>i.SourceContainerId==c.ContainerId)).SelectMany(c=>c.Items).Select(i=>i.Id).OrderBy(x=>x)))
                throw new InvalidOperationException("Recovery must preserve every physical crate/content instance exactly once.");
            foreach (var i in s.Cargo)
            {
                if(!new[]{"Warehouse","Equipment"}.Contains(i.Destination)||i.ManifestId!=null&&string.IsNullOrWhiteSpace(i.ManifestId))throw new InvalidOperationException("Invalid cargo destination or manifest reference.");
                if(ResourceCargo.IsResource(s,i)){ResourceCargo.Validate(s,i);continue;}
                if(i.ResourceWork!=null||i.FieldStageId!=null)throw new InvalidOperationException("Legacy physical cargo cannot carry a resource process.");
                if (!d.Caches.Any(c=>c.ContainerId==i.SourceContainerId&&c.Items.Any(p=>p.Id==i.Id)&&(c.MissionId??s.Base.Mission.Id)==i.SourceMissionId) || i.RecoveredTick < 0 || i.RecoveredTick > s.Clock.ElapsedTicks || i.Payload != d.Payloads[i.Id])
                    throw new InvalidOperationException("Recovered physical state or provenance changed without an implemented transition.");
                WorkshopSalvage.Validate(s,i);if(WorkshopSalvage.Consumed(i))continue;
                CargoHandling.Validate(s, i);
                CargoExamination.Validate(s, i);
                UnitEquipment.Validate(s, i);
                var order = s.Receiving.SingleOrDefault(o => o.InstanceId == i.Id);
                if (i.EquippedUnitId != null && i.CustodyRoomId != null) throw new InvalidOperationException("An item cannot have room and Unit custody simultaneously.");
                if (i.RoomId == null)
                {
                    if (i.EquippedUnitId != null || i.Examination != null || i.Handling != null ||
                        (order == null ? i.CustodyRoomId != null : i.CustodyRoomId != order.RoomId))
                        throw new InvalidOperationException("Incoming inventory retains fallback storage during Receiving custody.");
                    continue;
                }
                var room = s.Base.Rooms.SingleOrDefault(r => r.Id == i.RoomId) ?? throw new InvalidOperationException("Unknown cargo custody room.");
                if (order == null) throw new InvalidOperationException("Cargo room custody requires Receiving admission.");
                if (i.EquippedUnitId == null && i.CustodyRoomId != i.RoomId &&
                    !(WorkshopSalvage.Active(i)) &&
                    !(CargoExamination.Active(i) || CargoExamination.Completed(i) && i.Examination.RoomId == i.CustodyRoomId) &&
                    !(i.Handling != null && !CargoHandling.Completed(i) && i.Handling.RoomId == i.CustodyRoomId))
                    throw new InvalidOperationException("Temporary room custody requires a valid local work order.");
                var p = s.Base.Storage?.Find(room.Definition.Id);
                if (p == null || !ReceivingWork.IsComplete(Catalog(s), order)) throw new InvalidOperationException("Storage transfer requires completed Receiving.");
                var item = d.Items.Single(x => x.Id == i.Id);
                if (room.Definition.Id == s.Base.Handling?.OrdinaryStorageDefinitionId)
                {
                    // Warehouse is ordinary holding; unresolved properties remain unknown until Containment examination.
                    long occupied = s.Cargo.Where(x => x.RoomId == room.Id || CargoExamination.Active(x) && x.Examination.PrimaryRoomId == room.Id).Sum(x => (long)d.Items.Single(a => a.Id == x.Id).Quantity);
                    if (occupied + RoomCores.WarehouseReserved(s,room.Id) > p.CapacityByTier[room.ConstructionTier]) throw new InvalidOperationException("Warehouse item places are full.");
                }
                else
                {
                    var tab = p.Tabs.SingleOrDefault(t => t.Classes.Contains("CC"));
                    if (tab == null)
                    {
                        var equipment = EquipmentTab(s, i, p);
                        if (equipment == null || !CargoExamination.EquipmentReady(s, i) || !i.Retained)
                            throw new InvalidOperationException("Equipment Storage requires all properties revealed, established identity, intact equipment and SGC acceptance.");
                        long used = s.Cargo.Where(x => x.RoomId == room.Id && (p.SharedItemCapacity || EquipmentTab(s, x, p)?.Id == equipment.Id)).Sum(x => (long)d.Items.Single(a => a.Id == x.Id).HandlingCost * d.Items.Single(a => a.Id == x.Id).Quantity);
                        if (used > (p.SharedItemCapacity ? p.CapacityByTier[room.ConstructionTier] : equipment.CapacityByTier[room.ConstructionTier])) throw new InvalidOperationException("Equipment Storage is full; source custody retained.");
                    }
                }
            }
            foreach (var room in s.Base.Rooms)
            {
                var policy = s.Base.Storage?.Find(room.Definition.Id);
                if (room.Definition.Id == s.Base.Handling?.OrdinaryStorageDefinitionId && policy != null && s.Cargo.Where(i => i.RoomId == room.Id || CargoExamination.Active(i) && i.Examination.PrimaryRoomId == room.Id).Sum(i => (long)d.Items.Single(x => x.Id == i.Id).Quantity) > policy.CapacityByTier[room.ConstructionTier])
                    throw new InvalidOperationException("Warehouse capacity is full, including reserved process custody.");
                var tab = policy?.Tabs.SingleOrDefault(t => t.Classes.Contains("CC"));
                if (tab == null) continue;
                long occupancy = s.Cargo.Where(i => i.RoomId == room.Id || i.Handling?.PrimaryRoomId == room.Id && !CargoHandling.Completed(i) || CargoExamination.Active(i) && i.Examination.PrimaryRoomId == room.Id).Sum(i =>
                    { var definition = d.Items.Single(x => x.Id == i.Id); return (long)definition.HandlingCost * definition.Quantity; });
                if (occupancy > tab.CapacityByTier[room.ConstructionTier]) throw new InvalidOperationException("Containment capacity is full, including reserved process custody.");
            }
        }
    }
}
