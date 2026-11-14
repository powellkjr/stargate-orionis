using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Domain;

namespace Orionis.Infrastructure
{
    public sealed class CampaignSaveCodec
    {
        private sealed class Record
        {
            [JsonRequired] public string format;
            [JsonRequired] public int schemaVersion;
            [JsonRequired] public string fixtureFingerprint;
            [JsonRequired] public string baseName;
            [JsonRequired] public List<RoomRecord> rooms;
            [JsonRequired] public List<UnitRecord> units;
            [JsonRequired] public string randomAlgorithm;
            [JsonRequired] public uint randomSeed;
            [JsonRequired] public uint randomState;
            public long? elapsedTicks;
            public List<AssignmentRecord> assignments;
            public string receivingFingerprint;
            public List<ReceivingRecord> receiving;
            public List<TransferRecord> transfers;
            public string missionFingerprint;
            public CaptiveRecord[] captives;
            public string resourceProcessingFingerprint;
            public string personnelRecoveryFingerprint;
            public JObject roomCores;
            public string roomCoreFingerprint;
            public JObject workforce;
            public string baseExecutionFingerprint;
            public Dictionary<string,Dictionary<string,int>> missionReferences;public Dictionary<string,int> baseDoors;
            public Dictionary<string,string> npcPortraits;
            public JArray completedWork;
            public string combatFingerprint;
            public string careFingerprint;
            public string rescueFingerprint;
            public ExpeditionRecord expedition;
            public List<TeamRecord> teams;
            public string cargoFingerprint;
            public string handlingFingerprint;
            public string processingFingerprint;public string workshopFingerprint;
            public string equipmentFingerprint;
            public string characterLoadoutFingerprint;
            public List<CargoRecord> cargo;
            public List<PersonnelConditionRecord> personnel;
            public string constructionFingerprint;
            public Dictionary<string, double> supplyStock;
            [JsonProperty(NullValueHandling=NullValueHandling.Ignore)] public Dictionary<string,double> archivedCargoSupply;
            public List<ConstructionRecord> constructionSites;
            public List<string> excavatedCells;
            public List<ClearingRecord> clearings;
            public List<GroupRecord> roomGroups;
            [JsonProperty(Required = Required.AllowNull)] public SelectionRecord selection;
        }
        private sealed class ClearingRecord
        {
            [JsonRequired] public string recipeId;
            [JsonRequired] public int col, row;
            [JsonRequired] public long startedTick;
            public double? creditedSupply;
            [JsonRequired] public List<ClearingBubbleRecord> bubbles;
            [JsonProperty(Required = Required.AllowNull)] public long? completedTick;
        }
        private sealed class ClearingBubbleRecord
        {
            [JsonProperty(Required = Required.AllowNull)] public string actorId;
            [JsonRequired] public int ticks;
            [JsonProperty(Required = Required.AllowNull)] public long? completedTick;
        }
        private sealed class GroupRecord
        {
            [JsonRequired] public string id, primaryChild, secondaryChild;
            [JsonRequired] public List<string> children;
            [JsonRequired] public bool active;
        }
        private sealed class ConstructionRecord
        {
            public List<ClearingBubbleRecord> bubbles;
            [JsonRequired] public string roomId, definitionId, actorId, supplyClass, maintenanceRoomId, securityActorId;
            public int? fromTier;
            [JsonRequired] public int tier;[JsonRequired,JsonConverter(typeof(GridNumberConverter))] public float col,row;
            [JsonRequired] public long startedTick, durationTicks, workedTicks;
            [JsonRequired] public double supplyCost;
            [JsonRequired] public bool paused;
            [JsonProperty(Required = Required.AllowNull)] public long? completedTick;
        }
        private sealed class CargoRecord
        {
            [JsonRequired] public string id, sourceContainerId, sourceMissionId, payload;
            public bool? retained;
            public HandlingRecord handling;
            public HandlingRecord examination;public HandlingRecord workshop;
            public string equippedUnitId;
            public int? armorHp;
            public string storageLocationId, custodyRoomId;
            public JObject resourceProcess;
            public string fieldStageId;
            public string manifestId,destination;
            [JsonRequired] public long recoveredTick;
            [JsonProperty(Required = Required.AllowNull)] public string roomId;
        }
        private sealed class PersonnelConditionRecord
        {
            public string bedRoomId;
            public Dictionary<string,int> armorWear;
            [JsonRequired] public string unitId;
            [JsonRequired] public int health, stamina, endurance;
            [JsonRequired] public List<ToolRecord> tools;
        }
        private sealed class HandlingRecord
        {
            public bool legacyStorageFinding;
            [JsonRequired] public string roomId, primaryRoomId;
            [JsonProperty(Required = Required.AllowNull)] public string actorId;
            [JsonRequired] public long startedTick;
            [JsonRequired] public int ticks;
            [JsonRequired] public bool paused;
            [JsonProperty(Required = Required.AllowNull)] public long? completedTick;
        }
        private sealed class TeamRecord
        {
            [JsonRequired] public string id, designation, roomId;
            [JsonRequired] public List<string> members;
        }
        private sealed class ExpeditionRecord
        {
            [JsonRequired] public string missionId, stageId;
            [JsonRequired] public long startedTick, connectionOpenedTick;
            [JsonRequired] public bool gateChoicePending, gateOpen;
            [JsonRequired] public List<MemberRecord> party;
            public JObject travel;
            public List<Battle> combat;
            public long? extractedTick;
            public string teamId;
        }
        private sealed class Battle
        {
            [JsonRequired] public string incidentId, outcome;
            [JsonRequired] public long startedTick;
            [JsonProperty(Required = Required.AllowNull)] public long? endedTick;
            [JsonRequired] public int rounds;
            public uint? targetSeed;
            public CombatKit[] loadouts;
            public CombatWeaponChoice[] weaponChoices;
        }
        private sealed class MemberRecord
        {
            [JsonRequired] public string unitId;
            [JsonRequired] public int perception, stamina, endurance;
            [JsonRequired] public List<ToolRecord> tools;
            public List<EquipmentRecord> equipment;
            public int? startingHealth;
        }
        private sealed class EquipmentRecord
        {
            [JsonRequired] public string instanceId, slotId, name;
            [JsonRequired] public int damage, protection;
        }
        private sealed class ToolRecord
        {
            [JsonRequired] public string instanceId, kitId;
            [JsonRequired] public int slot, charges;
            [JsonRequired] public bool damaged;
        }
        private sealed class TransferRecord
        {
            [JsonRequired] public string unitId;
            [JsonRequired] public string sourceRoomId;
            [JsonRequired] public string destinationRoomId;
            [JsonRequired] public string timing;
            [JsonRequired] public long requestedTick;
            [JsonProperty(Required = Required.AllowNull)] public string workInstanceId;
            [JsonProperty(Required = Required.AllowNull)] public string workStepId;
        }
        private sealed class ReceivingRecord
        {
            [JsonRequired] public string instanceId;
            [JsonRequired] public string roomId;
            [JsonRequired] public bool paused;
            [JsonProperty(NullValueHandling=NullValueHandling.Ignore)] public long? startedTick;
            [JsonProperty(NullValueHandling=NullValueHandling.Ignore)] public long? completedTick;
            [JsonRequired] public List<ProgressRecord> progress;
        }
        private sealed class ProgressRecord
        {
            [JsonRequired] public string stepId;
            [JsonProperty(Required = Required.AllowNull)] public string actorId;
            [JsonRequired] public int ticks;
        }
        private sealed class AssignmentRecord
        {
            [JsonRequired] public string unitId;
            [JsonRequired] public string roomInstanceId;
        }
        private sealed class RoomRecord
        {
            [JsonRequired] public string id;
            [JsonRequired] public string definitionId;
            [JsonRequired,JsonConverter(typeof(GridNumberConverter))] public float col;
            [JsonRequired,JsonConverter(typeof(GridNumberConverter))] public float row;
            [JsonRequired,JsonConverter(typeof(GridNumberConverter))] public float width;
            [JsonRequired,JsonConverter(typeof(GridNumberConverter))] public float height;
            [JsonRequired] public int constructionTier;
        }
        private sealed class UnitRecord
        {
            [JsonRequired] public string id;
            [JsonRequired] public string name;
            [JsonRequired] public string profession;
            [JsonRequired] public int tier;
            [JsonProperty(Required = Required.AllowNull)] public string branch;
            [JsonRequired] public int perception;
            [JsonRequired] public int stamina;
            [JsonRequired] public int endurance;
        }
        private sealed class SelectionRecord
        {
            [JsonRequired] public string kind;
            [JsonRequired] public string id;
        }
        private readonly BootstrapSnapshot fixture;
        private readonly string bootstrapJson,selectedMissionId;private readonly JObject selectedPackage;
        private readonly string fingerprint;
        private readonly string previousDefinitionFingerprint;private readonly string previousHallwayFingerprint;
        private readonly string receivingFingerprint;
        private readonly string missionFingerprint;
        private readonly string combatFingerprint;
        private readonly string careFingerprint;
        private readonly string rescueFingerprint;
        private readonly string cargoFingerprint;
        private readonly string previousCargoNamingFingerprint;
        private readonly string handlingFingerprint;
        private readonly string processingFingerprint;
        private readonly string equipmentFingerprint;
        private readonly CampaignSaveCodec previousProgression;
        private readonly CampaignSaveCodec previousCapacity;
        private readonly CampaignSaveCodec previousExpansion;
        private readonly string legacyMissionFingerprint;
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            TypeNameHandling = TypeNameHandling.None,
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            MaxDepth = 32
        };
        public CampaignSaveCodec(string bootstrapJson,string missionId=null)
        {
            BootstrapReader.Read(bootstrapJson);
            fixture = BootstrapReader.Parse(bootstrapJson);this.bootstrapJson=bootstrapJson;selectedMissionId=missionId==(string)fixture.mission?["id"]?null:missionId;
            selectedPackage=selectedMissionId==null?null:(fixture.missionPackages?.OfType<JObject>().SingleOrDefault(p=>(string)p["mission"]?["id"]==selectedMissionId)??throw new FormatException("Unknown authored mission package."));
            previousExpansion = fixture.previousExpansionSnapshot == null ? null : new CampaignSaveCodec(fixture.previousExpansionSnapshot.ToString());
            previousCapacity = fixture.previousCapacitySnapshot == null ? null : new CampaignSaveCodec(fixture.previousCapacitySnapshot.ToString());
            if(fixture.previousRoomDefinitions!=null){var previous=JsonConvert.SerializeObject(new{fixture.baseName,roomDefinitions=fixture.previousRoomDefinitions.ToObject<List<BootstrapSnapshot.Definition>>(),fixture.rooms,fixture.units});using var previousHash=SHA256.Create();previousDefinitionFingerprint=BitConverter.ToString(previousHash.ComputeHash(Encoding.UTF8.GetBytes(previous))).Replace("-", "").ToLowerInvariant();}
            if(fixture.previousHallwayDefinitions!=null){var prior=JsonConvert.SerializeObject(new{fixture.baseName,roomDefinitions=fixture.previousHallwayDefinitions.ToObject<List<BootstrapSnapshot.Definition>>(),fixture.rooms,fixture.units});using var h=SHA256.Create();previousHallwayFingerprint=BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(prior))).Replace("-", "").ToLowerInvariant();}
            var content = JsonConvert.SerializeObject(new { fixture.baseName, fixture.roomDefinitions, fixture.rooms, fixture.units });
            using var hash = SHA256.Create();
            fingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(content))).Replace("-", "").ToLowerInvariant();
            receivingFingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(fixture.receiving?.ToString(Formatting.None) ?? "null"))).Replace("-", "").ToLowerInvariant();
            missionFingerprint=HashProjection(selectedPackage?["mission"]??fixture.mission);
            combatFingerprint=selectedPackage==null?(fixture.missionCombat==null?null:HashProjection(fixture.missionCombat)):(selectedPackage["missionCombat"]==null?null:HashProjection(selectedPackage["missionCombat"]));
            careFingerprint=selectedPackage==null?(fixture.missionCare==null?null:HashProjection(fixture.missionCare)):(selectedPackage["missionCare"]==null?null:HashProjection(selectedPackage["missionCare"]));
            rescueFingerprint=selectedPackage==null?(fixture.missionRescue==null?null:HashProjection(fixture.missionRescue)):(selectedPackage["missionRescue"]==null?null:HashProjection(selectedPackage["missionRescue"]));
            cargoFingerprint = fixture.missionCargo == null ? null : BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(fixture.missionCargo.ToString(Formatting.None)))).Replace("-", "").ToLowerInvariant();
            // Older crate definitions had no authored nameResolution. This compatibility
            // variant changes presentation only; physical payload/provenance still validate.
            var beforeNaming = fixture.missionCargo?.DeepClone() as JObject;
            beforeNaming?.Property("additionalCaches")?.Remove();
            foreach (var pair in beforeNaming?["items"] ?? new JArray())
                if (pair["item"]?["nameResolution"]?["previousName"] != null)
                {
                    pair["item"]["name"] = (string)pair["item"]["nameResolution"]["previousName"];
                    ((JObject)pair["item"]).Property("nameResolution").Remove();
                }
            previousCargoNamingFingerprint = beforeNaming == null ? null : BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(beforeNaming.ToString(Formatting.None)))).Replace("-", "").ToLowerInvariant();
            handlingFingerprint = fixture.cargoHandling == null ? null : BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(fixture.cargoHandling.ToString(Formatting.None)))).Replace("-", "").ToLowerInvariant();
            processingFingerprint = fixture.cargoProcessing == null ? null : BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(fixture.cargoProcessing.ToString(Formatting.None)))).Replace("-", "").ToLowerInvariant();
            equipmentFingerprint = fixture.unitEquipment == null ? null : BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(fixture.unitEquipment.ToString(Formatting.None)))).Replace("-", "").ToLowerInvariant();
            previousProgression = fixture.previousProgressionSnapshot == null ? null : new CampaignSaveCodec(fixture.previousProgressionSnapshot.ToString());
            var legacyMission = fixture.mission?.DeepClone() as JObject;
            legacyMission?.Property("travel")?.Remove();
            legacyMission?.Property("previousTravelFingerprint")?.Remove(); legacyMission?.Property("previousTravelNpcIds")?.Remove();
            legacyMission?.Property("previousTravelDefinition")?.Remove();
            legacyMissionFingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(legacyMission?.ToString(Formatting.None) ?? "null"))).Replace("-", "").ToLowerInvariant();
        }
        public string Serialize(SavedSession session)
        {
            var data = session.Campaign.Base;
            if(data.Mission!=null&&data.Mission.Id!=(selectedMissionId??(string)fixture.mission["id"]))return new CampaignSaveCodec(bootstrapJson,data.Mission.Id).Serialize(session);
            // Current content/save shape retains a recognized historical roster through
            // PersonnelScope during validation; do not serialize new construction under an old scope.
            var record = new Record
            {
                completedWork=data.Execution==null?null:JArray.FromObject(session.Campaign.CompletedWork),
                workforce=data.Execution==null?null:JObject.FromObject(session.Campaign.Workforce),
                baseExecutionFingerprint=data.Execution==null?null:HashProjection(fixture.baseExecution),
                roomCores=session.Campaign.Cores==null?null:JObject.FromObject(session.Campaign.Cores),
                roomCoreFingerprint=session.Campaign.Cores==null?null:HashProjection(fixture.roomCoreSetup),
                personnelRecoveryFingerprint = data.Construction==null ? null : HashProjection(fixture.personnelRecovery),
                resourceProcessingFingerprint = data.Construction==null ? null : HashProjection(ResourceProjection(data.ResourceProcessing)),
                npcPortraits=session.NpcPortraits,baseDoors=session.BaseDoors,missionReferences=session.MissionReferences, format = "orionis-prototype-save", schemaVersion = data.Execution!=null ? data.CharacterLoadouts!=null?37:36 : session.Campaign.Cores!=null ? 29 : session.Campaign.Base.Construction == null ? 20 : fixture.roomConstruction?["execution"]?["generalWorkShare"]==null ? 27 : 28, fixtureFingerprint = fingerprint,
                archivedCargoSupply=data.Execution==null?null:session.Campaign.Construction.ArchivedCargoSupply.ToDictionary(p=>p.Key,p=>p.Value),
                constructionFingerprint = fixture.roomConstruction == null ? null : ConstructionFingerprint(),
                supplyStock = session.Campaign.Construction?.Supply.ToDictionary(p => p.Key, p => p.Value),
                roomGroups = session.Campaign.Construction?.Groups.Select(g => new GroupRecord { id = g.Id, primaryChild = g.Primary, secondaryChild = g.Secondary, children = new List<string> { g.Primary, g.Secondary }, active = g.Active }).ToList(),
                excavatedCells = session.Campaign.Construction?.Excavated.ToList(),
                clearings = session.Campaign.Construction?.Clearings.Select(o => new ClearingRecord { recipeId=o.RecipeId, col=o.Col, row=o.Row, startedTick=o.StartedTick, completedTick=o.CompletedTick, creditedSupply=o.CreditedSupply, bubbles=o.Bubbles.Select(b=>new ClearingBubbleRecord { actorId=b.ActorId,ticks=b.Ticks,completedTick=b.CompletedTick }).ToList() }).ToList(),
                constructionSites = session.Campaign.Construction?.Sites.Select(site => new ConstructionRecord { roomId = site.RoomId, definitionId = site.DefinitionId, tier = site.Tier, fromTier = site.FromTier, col = site.Col, row = site.Row, actorId = site.ActorId, maintenanceRoomId = site.MaintenanceRoomId, securityActorId = site.SecurityActorId, startedTick = site.StartedTick, durationTicks = site.DurationTicks, workedTicks = site.WorkedTicks, supplyCost = site.SupplyCost, supplyClass = site.SupplyClass, paused = site.Paused, completedTick = site.CompletedTick, bubbles=site.Bubbles.Select(b=>new ClearingBubbleRecord {actorId=b.ActorId,ticks=b.Ticks,completedTick=b.CompletedTick}).ToList() }).ToList(),
                characterLoadoutFingerprint=fixture.characterLoadouts==null?null:HashProjection(fixture.characterLoadouts),
                personnel = session.Campaign.Personnel.Select(p => new PersonnelConditionRecord { armorWear=p.ArmorWear.ToDictionary(w=>w.Key,w=>w.Value), unitId = p.UnitId, bedRoomId=p.BedRoomId, health = p.Health, stamina = p.Stamina, endurance = p.Endurance,
                    tools = p.Tools.Select(t => new ToolRecord { instanceId = t.InstanceId, kitId = t.KitId, slot = t.Slot, charges = t.Charges, damaged = t.Damaged }).ToList() }).ToList(),
                workshopFingerprint=fixture.workshopSalvage==null?null:HashProjection(fixture.workshopSalvage),cargoFingerprint = cargoFingerprint, handlingFingerprint = handlingFingerprint, processingFingerprint = processingFingerprint, equipmentFingerprint = equipmentFingerprint,
                cargo = session.Campaign.Cargo.Select(i => new CargoRecord { id = i.Id, sourceContainerId = i.SourceContainerId, sourceMissionId = i.SourceMissionId, manifestId=i.FieldStageId==null?CargoRouting.Reference(session.Campaign,i):null,destination=i.Destination, recoveredTick = i.RecoveredTick, payload = i.Payload, roomId = i.RoomId, resourceProcess = RecipeProcessSave.Write(i.ResourceWork,ResourceCargo.Catalog(session.Campaign,i)), fieldStageId=i.FieldStageId, storageLocationId = i.StorageLocationId, custodyRoomId = i.CustodyRoomId, retained = i.Retained, equippedUnitId = i.EquippedUnitId, armorHp=i.ArmorHp, workshop=i.Workshop==null?null:new HandlingRecord{roomId=i.Workshop.RoomId,primaryRoomId=i.Workshop.PrimaryRoomId,actorId=i.Workshop.ActorId,startedTick=i.Workshop.StartedTick,ticks=i.Workshop.Ticks,paused=i.Workshop.Paused,completedTick=i.Workshop.CompletedTick}, examination = i.Examination == null ? null : new HandlingRecord { legacyStorageFinding = i.Examination.LegacyStorageFinding, roomId = i.Examination.RoomId, primaryRoomId = i.Examination.PrimaryRoomId, actorId = i.Examination.ActorId, startedTick = i.Examination.StartedTick, ticks = i.Examination.Ticks, paused = i.Examination.Paused, completedTick = i.Examination.CompletedTick }, handling = i.Handling == null ? null : new HandlingRecord { roomId = i.Handling.RoomId, primaryRoomId = i.Handling.PrimaryRoomId, actorId = i.Handling.ActorId, startedTick = i.Handling.StartedTick, ticks = i.Handling.Ticks, paused = i.Handling.Paused, completedTick = i.Handling.CompletedTick } }).ToList(),
                teams = session.Campaign.Teams.Select(t => new TeamRecord { id = t.Id, designation = t.Designation, roomId = t.RoomId, members = t.Members.ToList() }).ToList(),
                baseName = data.BaseName, randomAlgorithm = RandomState.Algorithm,
                randomSeed = session.Campaign.Random.Seed, randomState = session.Campaign.Random.Value,
                elapsedTicks = session.Campaign.Clock.ElapsedTicks,
                assignments = session.Campaign.Assignments.Select(a => new AssignmentRecord { unitId = a.UnitId, roomInstanceId = a.RoomInstanceId }).ToList(),
                receivingFingerprint = receivingFingerprint,
                receiving = session.Campaign.Receiving.Select(o => new ReceivingRecord { instanceId = o.InstanceId, roomId = o.RoomId,
                    paused = o.Paused, startedTick=o.StartedTick,completedTick=o.CompletedTick,progress = o.Progress.Select(p => new ProgressRecord { stepId = p.StepId, actorId = p.ActorId, ticks = p.Ticks }).ToList() }).ToList(),
                transfers = session.Campaign.Transfers.Select(t => new TransferRecord { unitId = t.UnitId, sourceRoomId = t.SourceRoomId,
                    destinationRoomId = t.DestinationRoomId, timing = t.Timing.ToString(), requestedTick = t.RequestedTick,
                    workInstanceId = t.WorkInstanceId, workStepId = t.WorkStepId }).ToList(),
                missionFingerprint = missionFingerprint,captives=session.Campaign.Captives.ToArray(),
                combatFingerprint = combatFingerprint, careFingerprint = careFingerprint, rescueFingerprint = rescueFingerprint,
                expedition = session.Campaign.Expedition == null ? null : new ExpeditionRecord
                {
                    teamId = session.Campaign.Expedition.TeamId, extractedTick = session.Campaign.Expedition.ExtractedTick, missionId = session.Campaign.Expedition.MissionId, stageId = session.Campaign.Expedition.StageId,
                    startedTick = session.Campaign.Expedition.StartedTick, connectionOpenedTick = session.Campaign.Expedition.ConnectionOpenedTick,
                    gateChoicePending = session.Campaign.Expedition.GateChoicePending, gateOpen = session.Campaign.Expedition.GateOpen,
                    travel = TravelSave.Write(MissionTravel.Current(session.Campaign)),
                    combat = data.Combat == null ? null : (session.Campaign.Expedition.Combat?.Battles ?? Array.Empty<BattleRecord>()).Select(b => new Battle
                    { incidentId = b.IncidentId, outcome = b.Outcome, startedTick = b.StartedTick, endedTick = b.EndedTick, rounds = b.Rounds, targetSeed=b.TargetSeed, loadouts=b.Loadouts?.ToArray(),weaponChoices=b.WeaponChoices.ToArray() }).ToList(),
                    party = session.Campaign.Expedition.Party.Select(p => new MemberRecord { unitId = p.UnitId, startingHealth = p.StartingHealth ?? PersonnelCondition.MaximumHealth(session.Campaign), perception = p.Perception, stamina = p.Stamina,
                        endurance = p.Endurance, equipment = p.Equipment.Select(g => new EquipmentRecord { instanceId = g.InstanceId, slotId = g.Slot, name = g.Name, damage = g.Damage, protection = g.Protection }).ToList(), tools = p.Tools.Select(t => new ToolRecord { instanceId = t.InstanceId, kitId = t.KitId, slot = t.Slot, charges = t.Charges, damaged = t.Damaged }).ToList() }).ToList()
                },
                rooms = data.Rooms.Select(r => new RoomRecord { id = r.Id, definitionId = r.Definition.Id,
                    col = r.Col, row = r.Row, width = r.Definition.Width, height = r.Definition.Height,
                    constructionTier = r.ConstructionTier }).ToList(),
                units = data.Units.Select(u => new UnitRecord { id = u.Id, name = u.Name, profession = u.Profession,
                    tier = u.Tier, branch = u.Branch, perception = u.Perception, stamina = u.Stamina, endurance = u.Endurance }).ToList(),
                selection = session.Selection == null ? null : new SelectionRecord
                { kind = session.Selection.Kind.ToString(), id = session.Selection.Id }
            };
            var json = JsonConvert.SerializeObject(record, Formatting.Indented, Settings);
            Deserialize(json); // Validate the complete candidate before any filesystem write.
            if(selectedMissionId==null&&session.MissionResults.Count==0)return json;
            return new JObject{["format"]="orionis-mission-campaign-1",["selectedMissionId"]=data.Mission.Id,["packageFingerprint"]=selectedPackage==null?null:HashProjection(selectedPackage),["missionResults"]=JArray.FromObject(session.MissionResults),["campaign"]=JObject.Parse(json)}.ToString();
        }
        // Recognized historical graphs are immutable: started work keeps its bubble IDs,
        // Actor assignments and committed/pending outputs across subsequent saves.
        private JObject ResourceProjection(ResourceProcessingCatalog catalog)
        {
            if(catalog==null)return fixture.resourceProcessing;
            foreach(var projection in new[]{fixture.resourceProcessing,fixture.previousResourceProcessing})
            {
                if(projection==null)continue;
                var candidate=ResourceProcessingReader.Read(projection);
                if(candidate.RecipeId==catalog.RecipeId && candidate.Bubbles.Select(b=>b.Id).SequenceEqual(catalog.Bubbles.Select(b=>b.Id)))return projection;
            }
            throw new FormatException("Unrecognized resource processing graph.");
        }
        private static string HashProjection(JToken token){using var hash=SHA256.Create();return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(token?.ToString(Formatting.None)??"null"))).Replace("-", "").ToLowerInvariant();}
        private string ConstructionFingerprint(bool legacyClearing = false,bool legacyGeneral=false,bool legacyVariation=false)
        {
            var policy=fixture.roomConstruction?.DeepClone();
            if((legacyVariation||legacyClearing||legacyGeneral)&&policy?["terrain"] is JObject variation)variation.Remove("variation");
            if(legacyGeneral && policy?["execution"] is JObject execution)execution.Remove("generalWorkShare");
            if(legacyClearing && policy?["terrain"] is JObject terrain)terrain.Remove("clearingRecipe");
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(policy?.ToString(Formatting.None) ?? "null"))).Replace("-", "").ToLowerInvariant();
        }
        private BootstrapSnapshot PersonnelScope(IReadOnlyList<BootstrapSnapshot.Unit> units)
        {
            var pending = new Stack<BootstrapSnapshot>(); pending.Push(fixture);
            while (pending.Count > 0)
            {
                var candidate = pending.Pop();
                if (candidate.units.Count == units.Count && candidate.units.All(u => units.Any(p => p.id == u.id && p.tier == u.tier && p.profession == u.profession && (p.branch ?? "") == (u.branch ?? "")))) return candidate;
                if (candidate.previousExpansionSnapshot != null) pending.Push(BootstrapReader.Parse(candidate.previousExpansionSnapshot.ToString()));
                if (candidate.previousCapacitySnapshot != null) pending.Push(BootstrapReader.Parse(candidate.previousCapacitySnapshot.ToString()));
                if (candidate.previousProgressionSnapshot != null) pending.Push(BootstrapReader.Parse(candidate.previousProgressionSnapshot.ToString()));
            }
            throw new FormatException("No authored personnel progression scope matches this save.");
        }
        private JObject PreviousOffworldMission(string fingerprint)=>new[]{fixture.previousRestraintMission,fixture.previousClearanceMission,fixture.previousStatusMission,fixture.previousHudContactsMission,fixture.previousUiPolishMission,fixture.previousMedicalMission,fixture.previousCheckpointMission,fixture.previousOfficeMission,fixture.previousOffworldMission,fixture.previousOffworldInteractionMission,fixture.previousLabMission}.FirstOrDefault(p=>p!=null&&HashProjection(p)==fingerprint);
        public SavedSession Deserialize(string json)
        {
            var token = JToken.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (!(token is JObject root)) throw new FormatException("Save must be a JSON object.");
            if((string)root["format"]=="orionis-mission-campaign-1"){
                if(root.Properties().Any(p=>!new[]{"format","selectedMissionId","packageFingerprint","missionResults","campaign"}.Contains(p.Name))||root["selectedMissionId"]?.Type!=JTokenType.String||!(root["campaign"] is JObject)||!(root["missionResults"] is JArray))throw new FormatException("Invalid mission campaign envelope.");
                string id=(string)root["selectedMissionId"];var codec=new CampaignSaveCodec(bootstrapJson,id);
                if((string)root["packageFingerprint"]!=(codec.selectedPackage==null?null:HashProjection(codec.selectedPackage)))throw new FormatException("Mission package authoring changed.");
                var loaded=codec.Deserialize(root["campaign"].ToString());var results=root["missionResults"].ToObject<List<MissionResult>>(JsonSerializer.Create(Settings));
                if(results.Any(r=>r==null)||results.Select(r=>r.MissionId+"/"+r.StartedTick).Distinct().Count()!=results.Count)throw new FormatException("Duplicate mission results.");
                foreach(var result in results){var definition=loaded.Campaign.Base.Missions.SingleOrDefault(m=>m.Mission.Id==result.MissionId)?.Mission;if(definition==null||result.StartedTick<0||result.ReturnedTick<result.StartedTick||result.ReturnedTick>loaded.Campaign.Clock.ElapsedTicks||result.Objectives==null||!result.Objectives.Keys.OrderBy(k=>k).SequenceEqual(definition.Travel.Field.Objectives.Select(o=>o.Id).OrderBy(k=>k))&&!(new[]{fixture.previousClearanceMission,fixture.previousStatusMission}.Any(prior=>prior!=null&&result.MissionId==(string)prior["id"]&&result.Objectives.Keys.OrderBy(k=>k).SequenceEqual(prior["travel"]["field"]["objectives"].Select(o=>(string)o["id"]).OrderBy(k=>k))))||result.Objectives.Values.Any(v=>!new[]{"ACTIVE","HIDDEN","COMPLETED"}.Contains(v))||result.Evacuees==null||result.Evacuees.Any(p=>!definition.Travel.Field.Subjects.Any(s=>s.Id==p.Key)||!new[]{"READY_TO_EVACUATE","AT_GATE","EXTRACTED"}.Contains(p.Value))||result.RecoveredItems==null||result.RecoveredItems.Distinct().Count()!=result.RecoveredItems.Length||result.RecoveredItems.Any(i=>!loaded.Campaign.Base.Cargo.Items.Any(c=>c.Id==i)&&loaded.Campaign.Base.ResourceProcessing?.InstanceId!=i))throw new FormatException("Invalid independent mission result.");}
                return new SavedSession(loaded.Campaign,loaded.Selection,loaded.MissionReferences,loaded.BaseDoors,results,loaded.NpcPortraits);
            }
            // JSON floats must not be rounded into otherwise valid integer state.
            foreach (var value in root.DescendantsAndSelf().OfType<JProperty>())
                if (new[] { "durationTicks", "workedTicks", "schemaVersion", "randomSeed", "randomState", "elapsedTicks",
                    "constructionTier", "tier", "perception", "stamina", "endurance", "health", "startingHealth", "ticks", "requestedTick", "recoveredTick", "startedTick", "connectionOpenedTick", "slot", "charges", "count", "suspicion", "hostility", "rounds", "damage", "protection", "Health", "ArmorMax", "ArmorHp", "Damage", "Round" }.Contains(value.Name)
                    && value.Value.Type != JTokenType.Integer) throw new FormatException("Save requires an integer: " + value.Name);
            if (root.Descendants().OfType<JProperty>().Any(p => (p.Name == "armorHp" || p.Name == "endedTick" || p.Name == "extractedTick" || p.Name == "completedTick") && p.Value.Type != JTokenType.Null && p.Value.Type != JTokenType.Integer)) throw new FormatException("Combat end tick requires an integer or null.");
            foreach (var value in root.DescendantsAndSelf().OfType<JProperty>())
                if (new[] { "gateChoicePending", "gateOpen", "damaged", "paused", "active", "toolChargesRestored" }.Contains(value.Name) && value.Value.Type != JTokenType.Boolean)
                    throw new FormatException("Save requires a boolean: " + value.Name);
            if (root.Descendants().OfType<JProperty>().Any(p => p.Name == "fromTier" && p.Value.Type != JTokenType.Null && p.Value.Type != JTokenType.Integer)) throw new FormatException("Upgrade tier requires an integer or null.");
            if(root.Descendants().OfType<JProperty>().Any(p=>p.Name=="targetSeed"&&p.Value.Type!=JTokenType.Null&&p.Value.Type!=JTokenType.Integer))throw new FormatException("Combat seed must be an integer or null.");
            if(root["captives"] is JArray captiveTokens)foreach(var value in captiveTokens){if(!(value is JObject captive)||captive.Properties().Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=captive.Count||new[]{"StartedTick","RecoveredTick"}.Any(field=>captive.GetValue(field,StringComparison.OrdinalIgnoreCase)?.Type!=JTokenType.Integer))throw new FormatException("Captive receipt ticks must be whole integers.");}
            var record = token.ToObject<Record>(JsonSerializer.Create(Settings));
            if(record.schemaVersion<=36&&fixture.previousClearanceMission!=null&&record.missionFingerprint==HashProjection(fixture.previousClearanceMission)){var prior=(JObject)JObject.FromObject(fixture);prior["mission"]=fixture.previousClearanceMission.DeepClone();prior["previousClearanceMission"]=null;new CampaignSaveCodec(prior.ToString()).Deserialize(json);}
            bool statusUpgrade=record.schemaVersion<=36&&fixture.previousStatusMission!=null&&record.missionFingerprint==HashProjection(fixture.previousStatusMission);
            if(statusUpgrade){var prior=(JObject)JObject.FromObject(fixture);prior["mission"]=fixture.previousStatusMission.DeepClone();prior["missionCombat"]=fixture.previousStatusCombat.DeepClone();prior["previousStatusMission"]=null;prior["previousStatusCombat"]=null;new CampaignSaveCodec(prior.ToString()).Deserialize(json);}

            foreach(var v in root.Descendants().OfType<JProperty>().Where(p=>new[]{"col","row","width","height"}.Contains(p.Name)))if(v.Value.Type!=JTokenType.Integer&&v.Value.Type!=JTokenType.Float||!BaseGrid.Aligned(v.Value.Value<float>()))throw new FormatException("Invalid half-cell grid coordinate.");
            var compatibility=fixture.saveCompatibility?.FirstOrDefault(c=>record.schemaVersion<=c.maxSaveVersion&&c.fromFingerprint==record.fixtureFingerprint&&c.toFingerprint==fingerprint);
            bool compatibleLegacy=compatibility!=null;
            bool hallwayExtension=record.schemaVersion<=35&&previousHallwayFingerprint!=null&&(record.fixtureFingerprint==previousHallwayFingerprint||compatibility?.definitionScope=="HALLWAY");
            bool catalogExtension=hallwayExtension||previousDefinitionFingerprint!=null&&record.schemaVersion<=31&&(record.fixtureFingerprint==previousDefinitionFingerprint||compatibility?.definitionScope=="ROOM_CATALOG");
            if (record.rooms.Any(r => r == null) || record.units.Any(u => u == null))
                throw new FormatException("Save contains a null room or Unit.");
            if (record.format != "orionis-prototype-save" || record.schemaVersion < 1 || record.schemaVersion > 37)
                throw new FormatException("Unsupported save format/version. This prototype reads versions 1 through 37.");
            if(record.schemaVersion>=37&&record.characterLoadoutFingerprint!=HashProjection(fixture.characterLoadouts))throw new FormatException("Character loadout definitions differ from the saved combat rules.");
            if(record.schemaVersion<37&&(record.expedition?.combat?.Any(b=>b.loadouts!=null||b.weaponChoices?.Length>0)==true||record.personnel?.Any(p=>p.armorWear?.Count>0)==true||record.cargo?.Any(i=>i.armorHp!=null)==true))throw new FormatException("Legacy save contains unsupported armor/loadout state.");
            foreach(var wear in root["personnel"]?.OfType<JObject>().Select(p=>p["armorWear"]).OfType<JObject>()??Enumerable.Empty<JObject>())if(wear.Properties().Any(w=>w.Value.Type!=JTokenType.Integer||(long)w.Value<0||(long)w.Value>1000))throw new FormatException("Armor wear requires bounded integer HP.");
            if(record.cargo?.Any(i=>i.armorHp<0||i.armorHp>1000)==true)throw new FormatException("Invalid saved physical armor HP.");
            if(record.schemaVersion>=32 ? record.archivedCargoSupply==null : record.archivedCargoSupply!=null)throw new FormatException("Invalid archived cargo Supply ledger for save version.");
            if(record.schemaVersion>=31 ? record.completedWork==null : record.completedWork!=null)throw new FormatException("Invalid completed-work journal for save version.");
            if(record.schemaVersion>=30 ? record.workforce==null||record.baseExecutionFingerprint!=HashProjection(fixture.baseExecution) : record.workforce!=null||record.baseExecutionFingerprint!=null)throw new FormatException("Invalid base execution authoring or Response posture.");
            if(record.schemaVersion>=29 ? record.roomCores==null||record.roomCoreFingerprint!=HashProjection(fixture.roomCoreSetup)&&!(record.schemaVersion<=35&&fixture.previousHallwayCoreSetup!=null&&record.roomCoreFingerprint==HashProjection(fixture.previousHallwayCoreSetup))&&!(record.schemaVersion<=31&&fixture.previousRoomCoreSetup!=null&&record.roomCoreFingerprint==HashProjection(fixture.previousRoomCoreSetup)) : record.roomCores!=null||record.roomCoreFingerprint!=null)throw new FormatException("Invalid Core state or authoring fingerprint.");
            bool historicalResource = fixture.previousResourceProcessing!=null && record.resourceProcessingFingerprint==HashProjection(fixture.previousResourceProcessing);
            if(record.schemaVersion>=24 ? record.resourceProcessingFingerprint!=HashProjection(fixture.resourceProcessing)&&!historicalResource : record.resourceProcessingFingerprint!=null||record.cargo?.Any(i=>i.resourceProcess!=null||i.fieldStageId!=null)==true)throw new FormatException("Resource cargo authoring does not match this save version.");
            // Unstarted caches adopt Medium; any persistent process retains its original graph.
            var resourceProjection=historicalResource && record.cargo?.Any(i=>i.resourceProcess!=null)==true ? fixture.previousResourceProcessing : fixture.resourceProcessing;
            if(record.schemaVersion>=26 ? record.personnelRecoveryFingerprint!=HashProjection(fixture.personnelRecovery) : record.personnelRecoveryFingerprint!=null||record.personnel?.Any(p=>p.bedRoomId!=null)==true)throw new FormatException("Invalid personnel recovery authoring or bed records for save version.");
            if(record.schemaVersion>=25 ? record.clearings==null||record.clearings.Any(o=>o?.creditedSupply==null) : record.clearings?.Any(o=>o?.creditedSupply!=null)==true)throw new FormatException("Invalid clearing Supply credits for save version.");
            if(record.schemaVersion>=23 ? record.clearings==null || record.clearings.Any(o=>o==null||o.bubbles==null||o.bubbles.Any(b=>b==null)) : record.clearings?.Count>0)throw new FormatException("Invalid clearing Recipe records for save version.");
            if (record.schemaVersion >= 22 ? record.roomGroups == null || record.roomGroups.Any(g => g == null || g.children == null || !g.children.SequenceEqual(new[] { g.primaryChild, g.secondaryChild })) || ((JArray)root["constructionSites"]).Any(site => ((JObject)site).Property("fromTier") == null) : record.roomGroups?.Count > 0 || record.constructionSites?.Any(site => site?.fromTier != null) == true)
                throw new FormatException("Invalid Room Group or upgrade records for the save version.");
            if (record.schemaVersion >= 21 ? record.excavatedCells == null || record.excavatedCells.Any(c => c == null) || record.supplyStock == null || record.constructionSites == null || record.constructionSites.Any(site => site == null) || fixture.roomConstruction == null || record.constructionFingerprint != ConstructionFingerprint() && !(record.schemaVersion<=31&&record.constructionFingerprint==ConstructionFingerprint(false,false,true)) && !(record.schemaVersion<=27 && record.constructionFingerprint==ConstructionFingerprint(false,true)) && (record.schemaVersion >= 23 || record.constructionFingerprint != ConstructionFingerprint(true,true)) : record.constructionSites?.Count > 0)
                throw new FormatException("Invalid or unsupported construction save state.");
            if (record.schemaVersion >= 20 ? record.personnel == null || record.personnel.Any(p => p == null || p.tools == null || p.tools.Any(t => t == null)) ||
                record.expedition?.party.Any(p => p.startingHealth == null) == true : record.personnel?.Count > 0)
                throw new FormatException("Invalid personnel condition records for the save version.");
            if (previousExpansion != null && record.fixtureFingerprint != fingerprint && !catalogExtension && !compatibleLegacy)
            {
                var prior = previousExpansion.Deserialize(json);
                var source = BootstrapReader.Parse(JsonConvert.SerializeObject(fixture));
                source.rooms = prior.Campaign.Base.Rooms.Select(r => new BootstrapSnapshot.Room { id = r.Id, definitionId = r.Definition.Id, col = r.Col, row = r.Row, width = r.Definition.Width, height = r.Definition.Height, constructionTier = r.ConstructionTier }).Concat(fixture.rooms.Where(r => !prior.Campaign.Base.Rooms.Any(old => old.Id == r.id))).ToList();
                source.units = prior.Campaign.Base.Units.Select(u => new BootstrapSnapshot.Unit { id = u.Id, name = u.Name, profession = u.Profession, tier = u.Tier, branch = u.Branch, color = u.Color, perception = u.Perception, stamina = u.Stamina, endurance = u.Endurance }).ToList();
                var progression = PersonnelScope(source.units);
                source.mission["personnel"] = progression.mission["personnel"].DeepClone(); source.receiving["units"] = progression.receiving["units"].DeepClone();
                var campaign = prior.Campaign;
                var expandedData = BootstrapReader.Read(JsonConvert.SerializeObject(source));
                var expandedExpedition=campaign.Expedition;
                if(expandedExpedition?.Travel!=null){var travel=TravelSave.Read(TravelSave.Write(expandedExpedition.Travel),expandedData.Mission,expandedNpcIds:campaign.Base.Mission.Travel.Npcs.Select(n=>n.Id).ToArray(),priorSubjects:campaign.Base.Mission.Travel.Field.Subjects.Select(s=>s.Id).ToArray(),priorObjectives:campaign.Base.Mission.Travel.Field.Objectives.Select(o=>o.Id).ToArray());expandedExpedition=new ExpeditionState(expandedExpedition.MissionId,expandedExpedition.StageId,expandedExpedition.StartedTick,expandedExpedition.GateChoicePending,expandedExpedition.GateOpen,expandedExpedition.ConnectionOpenedTick,expandedExpedition.Party,travel,expandedExpedition.Combat,expandedExpedition.ExtractedTick,expandedExpedition.TeamId);}
                return new SavedSession(RoomConstruction.SeedStaff(new CampaignState(expandedData, campaign.Random, campaign.Clock, campaign.Assignments, campaign.Receiving, campaign.Transfers, expandedExpedition, campaign.Teams, campaign.Cargo, campaign.Personnel, cores: campaign.Cores, workforce: campaign.Workforce, completedWork: campaign.CompletedWork,captives: campaign.Captives)), prior.Selection);
            }
            if (previousCapacity != null && record.fixtureFingerprint != fingerprint && !catalogExtension && !compatibleLegacy)
            {
                var prior = previousCapacity.Deserialize(json);
                var source = BootstrapReader.Parse(JsonConvert.SerializeObject(fixture));
                source.rooms = prior.Campaign.Base.Rooms.Select(r => new BootstrapSnapshot.Room { id = r.Id, definitionId = r.Definition.Id, col = r.Col, row = r.Row, width = r.Definition.Width, height = r.Definition.Height, constructionTier = r.ConstructionTier }).ToList();
                source.units = prior.Campaign.Base.Units.Select(u => new BootstrapSnapshot.Unit { id = u.Id, name = u.Name, profession = u.Profession, tier = u.Tier, branch = u.Branch, color = u.Color, perception = u.Perception, stamina = u.Stamina, endurance = u.Endurance }).ToList();
                // Preserve the exact prior roster/Tool progression while replacing room capacities.
                var progression = PersonnelScope(source.units);
                source.mission["personnel"] = progression.mission["personnel"].DeepClone();
                source.receiving["units"] = progression.receiving["units"].DeepClone();
                var dataWithCapacities = BootstrapReader.Read(JsonConvert.SerializeObject(source));
                var campaign = prior.Campaign;
                return new SavedSession(new CampaignState(dataWithCapacities, campaign.Random, campaign.Clock, campaign.Assignments, campaign.Receiving, campaign.Transfers, campaign.Expedition, campaign.Teams, campaign.Cargo, campaign.Personnel, campaign.Construction, cores: campaign.Cores, workforce: campaign.Workforce, completedWork: campaign.CompletedWork,captives: campaign.Captives), prior.Selection);
            }
            if (previousProgression != null && record.fixtureFingerprint != fingerprint && !catalogExtension && !compatibleLegacy)
                return previousProgression.Deserialize(json); // Exact old scope validates all state/fingerprints before publication.
            if (record.schemaVersion <= (fixture.previousBaseMaxVersion ?? 11) && fixture.previousBaseSnapshot != null && record.fixtureFingerprint != fingerprint && !compatibleLegacy)
            {
                // Validate the whole old save against its exact pinned scope first.
                var prior = new CampaignSaveCodec(fixture.previousBaseSnapshot.ToString()).Deserialize(json);
                var migrated = BootstrapReader.Parse(JsonConvert.SerializeObject(fixture));
                var additions = migrated.rooms.Where(r => !prior.Campaign.Base.Rooms.Any(old => old.Id == r.id)).ToList();
                migrated.baseName = prior.Campaign.Base.BaseName;
                migrated.rooms = prior.Campaign.Base.Rooms.Select(r => new BootstrapSnapshot.Room { id = r.Id, definitionId = r.Definition.Id, col = r.Col, row = r.Row,
                    width = r.Definition.Width, height = r.Definition.Height, constructionTier = r.ConstructionTier }).Concat(additions).ToList();
                migrated.units = prior.Campaign.Base.Units.Select(u => new BootstrapSnapshot.Unit { id = u.Id, name = u.Name, profession = u.Profession, tier = u.Tier,
                    branch = u.Branch, color = u.Color, perception = u.Perception, stamina = u.Stamina, endurance = u.Endurance }).ToList();
                var dataWithRoom = BootstrapReader.Read(JsonConvert.SerializeObject(migrated));
                return new SavedSession(new CampaignState(dataWithRoom, prior.Campaign.Random, prior.Campaign.Clock, prior.Campaign.Assignments,
                    prior.Campaign.Receiving, prior.Campaign.Transfers, prior.Campaign.Expedition, prior.Campaign.Teams, cores: prior.Campaign.Cores, workforce: prior.Campaign.Workforce, completedWork: prior.Campaign.CompletedWork,captives: prior.Campaign.Captives), prior.Selection);
            }
            if (record.schemaVersion >= 18 ? record.equipmentFingerprint != equipmentFingerprint || record.cargo == null ||
                ((JArray)root["cargo"]).Any(i => ((JObject)i).Property("equippedUnitId") == null || i["equippedUnitId"].Type != JTokenType.Null && i["equippedUnitId"].Type != JTokenType.String) ||
                record.expedition?.party.Any(p => p.equipment == null) == true : record.cargo?.Any(i => i?.equippedUnitId != null) == true || record.expedition?.party.Any(p => p.equipment?.Count > 0) == true)
                throw new FormatException("Personal equipment records/definitions do not match the save schema.");
            if (record.schemaVersion >= 19 && (record.cargo == null || ((JArray)root["cargo"]).Any(i =>
                i["storageLocationId"]?.Type != JTokenType.String || (string)i["storageLocationId"] != (i["workshop"] is JObject workshop&&workshop["completedTick"]?.Type==JTokenType.Integer?"consumed":((string)i["roomId"] ?? "incoming-inventory")) ||
                ((JObject)i).Property("custodyRoomId") == null || i["custodyRoomId"].Type != JTokenType.Null && i["custodyRoomId"].Type != JTokenType.String ||
                i["equippedUnitId"]?.Type == JTokenType.String && i["custodyRoomId"].Type != JTokenType.Null ||
                i["equippedUnitId"]?.Type == JTokenType.Null && i["roomId"]?.Type == JTokenType.String && i["custodyRoomId"].Type != JTokenType.String)))
                throw new FormatException("Invalid storage assignment or current custody record.");
            foreach(var cargoRow in (root["cargo"] as JArray)??new JArray())if(cargoRow["workshop"] is JObject workshopRow){if(new[]{"startedTick","ticks"}.Any(k=>workshopRow[k]?.Type!=JTokenType.Integer)||workshopRow["completedTick"]?.Type!=JTokenType.Null&&workshopRow["completedTick"]?.Type!=JTokenType.Integer||workshopRow["paused"]?.Type!=JTokenType.Boolean)throw new FormatException("Workshop work requires exact integer ticks and boolean pause state.");}
            if(record.workshopFingerprint!=null&&record.workshopFingerprint!=HashProjection(fixture.workshopSalvage)||record.cargo?.Any(i=>i.workshop!=null)==true&&record.workshopFingerprint==null)throw new FormatException("Workshop salvage authoring does not match the persisted work.");
            bool previousProcessing = record.schemaVersion < 19 && record.processingFingerprint == (string)fixture.cargoProcessing?["previousProcessingFingerprint"];
            if (record.schemaVersion >= 17 ? !previousProcessing && record.processingFingerprint != processingFingerprint && !(record.schemaVersion<=36&&fixture.previousUnpackingProcessing!=null&&record.processingFingerprint==HashProjection(fixture.previousUnpackingProcessing)) && !(record.schemaVersion<=36&&fixture.previousMaterialOutputProcessing!=null&&record.processingFingerprint==HashProjection(fixture.previousMaterialOutputProcessing)) || record.cargo == null ||
                ((JArray)root["cargo"]).Any(i => ((JObject)i).Property("examination") == null) : record.cargo?.Any(i => i?.examination != null) == true)
                throw new FormatException("Analysis examination records/definitions do not match the save schema.");
            if (record.schemaVersion >= 16 ? record.handlingFingerprint != handlingFingerprint || record.cargo == null ||
                ((JArray)root["cargo"]).Any(i => i?["retained"]?.Type != JTokenType.Boolean || ((JObject)i).Property("handling") == null) :
                record.cargo?.Any(i => i != null && (i.handling != null || i.retained == true)) == true)
                throw new FormatException("Handling/retention records do not match the save schema.");
            if (record.schemaVersion >= 15 ? record.cargoFingerprint != cargoFingerprint && !(record.schemaVersion<=36&&fixture.previousSalvageCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousSalvageCargo)) && !(record.schemaVersion<=36&&fixture.previousFollowthroughCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousFollowthroughCargo)) && !(record.schemaVersion<=31&&fixture.previousMaterialLegacyCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousMaterialLegacyCargo)) && !(record.schemaVersion<=35&&fixture.previousMaterialCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousMaterialCargo)) && record.cargoFingerprint != previousCargoNamingFingerprint && !(record.schemaVersion<=33&&fixture.previousLabCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousLabCargo)) && !(record.schemaVersion<=32&&fixture.previousSafeCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousSafeCargo)) && !(record.schemaVersion<=31&&fixture.previousMissionCargo!=null&&record.cargoFingerprint==HashProjection(fixture.previousMissionCargo)) || record.cargo == null || record.cargo.Any(i => i == null) : record.cargo?.Count > 0)
                throw new FormatException("Cargo state/definitions do not match the save schema.");
            if (record.schemaVersion >= 12 ? record.teams == null || record.teams.Any(t => t == null || t.members == null) ||
                record.expedition != null && ((JObject)root["expedition"]).Property("teamId") == null : record.teams != null || record.expedition?.teamId != null)
                throw new FormatException("SG team records do not match the save schema.");
            if (record.schemaVersion >= 9 ? root.Property("combatFingerprint") == null || record.combatFingerprint != combatFingerprint && !(record.schemaVersion<=36&&fixture.previousStatusCombat!=null&&record.combatFingerprint==HashProjection(fixture.previousStatusCombat)) && !(record.schemaVersion<=31&&fixture.previousOffworldCombat!=null&&record.combatFingerprint==HashProjection(fixture.previousOffworldCombat)) : record.combatFingerprint != null || record.expedition?.combat != null)
                throw new FormatException("Combat state/definitions do not match the save schema.");
            if (record.schemaVersion >= 10 ? root.Property("careFingerprint") == null || record.careFingerprint != careFingerprint : record.careFingerprint != null ||
                record.expedition?.travel?["field"]?["completed"]?.Any(w => fixture.missionCare?["recipes"]?.Any(r => (string)r["id"] == (string)w["recipeId"]) == true) == true ||
                record.expedition?.travel?["field"]?["work"] is JObject oldWork && fixture.missionCare?["recipes"]?.Any(r => (string)r["id"] == (string)oldWork["recipeId"]) == true)
                throw new FormatException("Care state/definitions do not match the save schema.");
            if (record.schemaVersion >= 11 ? root.Property("rescueFingerprint") == null || record.rescueFingerprint != rescueFingerprint ||
                record.expedition != null && ((JObject)root["expedition"]).Property("extractedTick") == null : record.rescueFingerprint != null || record.expedition?.extractedTick != null ||
                record.expedition?.travel?["field"]?["completed"]?.Any(w => (string)w["recipeId"] == (string)fixture.missionRescue?["requirements"]?["id"]) == true ||
                record.expedition?.travel?["field"]?["work"] is JObject rescueWork && (string)rescueWork["recipeId"] == (string)fixture.missionRescue?["requirements"]?["id"])
                throw new FormatException("Rescue state/definitions do not match the save schema.");
            if (record.schemaVersion >= 2 && !record.elapsedTicks.HasValue || record.schemaVersion == 1 && record.elapsedTicks.HasValue)
                throw new FormatException("Save clock does not match its schema version.");
            if (record.schemaVersion >= 3 && record.assignments == null || record.schemaVersion < 3 && record.assignments != null)
                throw new FormatException("Save staffing does not match its schema version.");
            if (record.schemaVersion >= 4 && (record.receiving == null || record.receivingFingerprint != receivingFingerprint && !(hallwayExtension&&record.receivingFingerprint==HashProjection(fixture.previousHallwayReceiving)) && !(record.schemaVersion<=31&&fixture.previousRoomReceiving!=null&&record.receivingFingerprint==HashProjection(fixture.previousRoomReceiving)) && !(record.schemaVersion<=26&&fixture.previousToolTierReceiving!=null&&record.receivingFingerprint==HashProjection(fixture.previousToolTierReceiving))) ||
                record.schemaVersion < 4 && (record.receiving != null || record.receivingFingerprint != null))
                throw new FormatException("Save Receiving definitions/state do not match the schema or current authored content.");
            if (record.schemaVersion >= 5 && record.transfers == null || record.schemaVersion < 5 && record.transfers != null)
                throw new FormatException("Save transfers do not match the schema version.");
            if (record.schemaVersion >= 6 && (root.Property("expedition") == null || record.missionFingerprint != ((record.schemaVersion<=36&&PreviousOffworldMission(record.missionFingerprint)!=null || record.schemaVersion <= 26 && fixture.previousToolTierMission!=null&&record.missionFingerprint==HashProjection(fixture.previousToolTierMission) || record.schemaVersion <= 23 && fixture.previousProcessingMission != null && record.missionFingerprint == HashProjection(fixture.previousProcessingMission) || record.schemaVersion <= 24 && fixture.previousToolChargeMission != null && record.missionFingerprint == HashProjection(fixture.previousToolChargeMission)) ? record.missionFingerprint : record.schemaVersion == 6 ? legacyMissionFingerprint :
                    record.schemaVersion == 7 ? (fixture.mission?["previousTravelFingerprint"]?.Value<string>() ?? missionFingerprint) : missionFingerprint)) ||
                record.schemaVersion < 6 && (root.Property("expedition") != null || record.missionFingerprint != null))
                throw new FormatException("Save mission state/definitions do not match its schema version.");
            if (record.schemaVersion == 7 && fixture.mission?["previousTravelDefinition"] is JObject previousTravel)
            {
                // Validate the old state against its exact previous scope first.
                // Additive migration cannot legitimize future Stage IDs or findings.
                var previousBootstrap = JObject.FromObject(fixture);
                var previousMission = (JObject)fixture.mission.DeepClone();
                previousMission["travel"] = previousTravel.DeepClone();
                foreach (var key in new[] { "previousTravelFingerprint", "previousTravelNpcIds", "previousTravelDefinition" }) previousMission.Property(key)?.Remove();
                previousBootstrap["mission"] = previousMission;
                previousBootstrap.Property("missionMap")?.Remove(); // Visual metadata is outside the old simulation scope.
                previousBootstrap.Property("missionCombat")?.Remove(); previousBootstrap.Property("missionCare")?.Remove(); previousBootstrap.Property("missionRescue")?.Remove();
                new CampaignSaveCodec(previousBootstrap.ToString()).Deserialize(json);
            }
            // Version 1 predates the clock. Its explicit migration begins at tick zero.
            var clock = new CampaignClock(record.elapsedTicks ?? 0);
            if (record.fixtureFingerprint != fingerprint && !compatibleLegacy && !hallwayExtension && !(record.schemaVersion<=31&&record.fixtureFingerprint==previousDefinitionFingerprint))
                throw new FormatException("Save belongs to a different fixture snapshot; no migration is available yet.");
            if (record.randomAlgorithm != RandomState.Algorithm) throw new FormatException("Unsupported random stream algorithm.");
            var completedIds = (record.constructionSites ?? new List<ConstructionRecord>()).Where(site => site.completedTick.HasValue && !site.fromTier.HasValue).Select(site => site.roomId);
            var expectedRooms = fixture.rooms.Select(r => r.id).Concat(completedIds).OrderBy(id => id);
            if (!record.rooms.Select(r => r.id).OrderBy(id => id).SequenceEqual(expectedRooms) ||
                !record.units.Select(u => u.id).OrderBy(id => id).SequenceEqual(fixture.units.Select(u => u.id).OrderBy(id => id)))
                throw new FormatException("Save has missing, duplicate or unknown persistent identities.");
            var definitions = fixture.rooms.ToDictionary(r => r.id, r => r.definitionId);
            foreach (var room in record.rooms)
            {
                var definition = definitions.TryGetValue(room.id, out var initial) ? initial : record.constructionSites.Single(site => site.roomId == room.id && site.completedTick.HasValue && !site.fromTier.HasValue).definitionId;
                if (room.definitionId != definition) throw new FormatException("Room identity changed definition.");
            }
            var sourceUnits = fixture.units.ToDictionary(u => u.id);
            foreach (var unit in record.units)
            {
                var migration = fixture.nameMigrations?.FirstOrDefault(m => m.unitId == unit.id && m.fromName == unit.name);
                if (migration != null) unit.name = migration.toName;
            }
            var restored = new BootstrapSnapshot
            {
                missionPackages=fixture.missionPackages,workshopSalvage=fixture.workshopSalvage,previousSalvageCargo=fixture.previousSalvageCargo,previousRestraintMission=fixture.previousRestraintMission,previousClearanceMission=fixture.previousClearanceMission,previousStatusMission=fixture.previousStatusMission,previousStatusCombat=fixture.previousStatusCombat,previousHudContactsMission=fixture.previousHudContactsMission,previousUiPolishMission=fixture.previousUiPolishMission,previousMedicalMission=fixture.previousMedicalMission,previousMaterialOutputProcessing=fixture.previousMaterialOutputProcessing,previousFollowthroughCargo=fixture.previousFollowthroughCargo,previousCheckpointMission=fixture.previousCheckpointMission,previousUnpackingProcessing=fixture.previousUnpackingProcessing,previousMaterialLegacyCargo=fixture.previousMaterialLegacyCargo,previousMaterialCargo=fixture.previousMaterialCargo,previousOfficeMission=fixture.previousOfficeMission,previousLabMission=fixture.previousLabMission,previousLabCargo=fixture.previousLabCargo,previousSafeCargo=fixture.previousSafeCargo,previousRoomReceiving=fixture.previousRoomReceiving,previousMissionCargo=fixture.previousMissionCargo,previousRoomCoreSetup=fixture.previousRoomCoreSetup,previousRoomDefinitions=fixture.previousRoomDefinitions,roomPlanning = fixture.roomPlanning, roomConstruction = fixture.roomConstruction, resourceCargoEconomy = fixture.resourceCargoEconomy, resourceProcessing=resourceProjection, previousResourceProcessing=fixture.previousResourceProcessing, roomCoreSetup=fixture.roomCoreSetup, baseExecution=fixture.baseExecution,previousOffworldInteractionMission=fixture.previousOffworldInteractionMission,previousOffworldMission=fixture.previousOffworldMission,previousOffworldCombat=fixture.previousOffworldCombat, previousProcessingMission=fixture.previousProcessingMission, previousToolChargeMission=fixture.previousToolChargeMission, previousToolTierMission=fixture.previousToolTierMission,previousToolTierReceiving=fixture.previousToolTierReceiving, personnelRecovery=fixture.personnelRecovery,
                format = fixture.format, sources = fixture.sources, roomDefinitions = fixture.roomDefinitions, baseName = record.baseName, receiving = fixture.receiving, mission = fixture.mission, missionMap = fixture.missionMap, missionCombat = fixture.missionCombat, missionCare = fixture.missionCare, missionRescue = fixture.missionRescue, roomStorage = fixture.roomStorage, missionCargo = fixture.missionCargo, cargoHandling = fixture.cargoHandling, cargoProcessing = fixture.cargoProcessing, unitEquipment = fixture.unitEquipment, characterLoadouts=fixture.characterLoadouts,
                rooms = record.rooms.Select(r => new BootstrapSnapshot.Room { id = r.id, definitionId = r.definitionId,
                    col = r.col, row = r.row, width = r.width, height = r.height, constructionTier = r.constructionTier }).ToList(),
                units = record.units.Select(u => new BootstrapSnapshot.Unit { id = u.id, name = u.name, profession = u.profession,
                    tier = u.tier, branch = u.branch, perception = u.perception, stamina = u.stamina, endurance = u.endurance,
                    color = sourceUnits[u.id].color }).ToList()
            };
            var personnelScope = PersonnelScope(restored.units);
            restored.mission = (JObject)restored.mission?.DeepClone();
            restored.receiving = (JObject)restored.receiving?.DeepClone();
            if (restored.mission != null) restored.mission["personnel"] = personnelScope.mission["personnel"].DeepClone();
            if (restored.receiving != null) restored.receiving["units"] = personnelScope.receiving["units"].DeepClone();
            var data = BootstrapReader.Read(JsonConvert.SerializeObject(restored));if(selectedMissionId!=null)data=data.WithMission(selectedMissionId);
            SelectionReference selection = null;
            if (record.selection != null)
            {
                SelectionKind kind;
                if (record.selection.kind == "Room") kind = SelectionKind.Room;
                else if (record.selection.kind == "Unit") kind = SelectionKind.Unit;
                else throw new FormatException("Unsupported selection kind.");
                var check = new SelectionService(data);
                if (kind == SelectionKind.Room) check.SelectRoom(record.selection.id); else check.SelectUnit(record.selection.id);
                selection = new SelectionReference(kind, record.selection.id);
            }
            if (record.assignments != null && record.assignments.Any(a => a == null)) throw new FormatException("Save has a null assignment.");
            var assignments = record.assignments?.Select(a => new StaffAssignment(a.unitId, a.roomInstanceId));
            if (record.receiving != null && record.receiving.Any(o => o == null || o.progress == null || o.progress.Any(p => p == null)))
                throw new FormatException("Save has missing/null Receiving work.");
            // Older saves have no admitted items; never infer completed work or replay rewards.
            var receiving = record.receiving?.Select(o => new ReceivingOrder(o.instanceId, o.roomId, o.paused,
                o.progress.Select(p => new InspectionProgress(p.stepId, p.actorId, p.ticks)),o.startedTick,o.completedTick));
            if (record.transfers != null && record.transfers.Any(t => t == null)) throw new FormatException("Save has a null transfer.");
            if (record.schemaVersion < 19)
            {
                foreach (var item in record.cargo ?? new List<CargoRecord>())
                {
                    var oldRoom = item.roomId;
                    var intake = record.receiving?.SingleOrDefault(o => o.instanceId == item.id);
                    if (item.handling != null && item.handling.completedTick == null) item.roomId = item.handling.primaryRoomId;
                    else if (oldRoom != null && oldRoom == intake?.roomId && data.Storage?.Find(data.Rooms.Single(r => r.Id == oldRoom).Definition.Id) == null) item.roomId = null;
                    item.custodyRoomId = item.equippedUnitId == null ? oldRoom : null;
                    if (item.examination != null && data.Rooms.Single(r => r.Id == item.examination.roomId).Definition.Id != data.Processing.RoomDefinitionId)
                    {
                        if (item.examination.completedTick != null) item.examination.legacyStorageFinding = true;
                        else
                        {
                            // Old storage work cannot continue in an unstaffed storage room.
                            record.transfers?.RemoveAll(t => t.workInstanceId == item.id && t.workStepId == "CONTAINMENT_EXAMINATION_PROTOTYPE");
                            item.examination = null;
                        }
                    }
                }
            }
            var transfers = record.transfers?.Select(t => new StaffTransfer(t.unitId, t.sourceRoomId, t.destinationRoomId,
                t.timing == "NextTick" ? StaffTransferTiming.NextTick : t.timing == "FinishStep" ? StaffTransferTiming.FinishStep :
                    throw new FormatException("Unsupported pending transfer timing."), t.requestedTick, t.workInstanceId, t.workStepId));
            bool upgradeToolTiers=record.schemaVersion<=26&&fixture.previousToolTierMission!=null&&record.missionFingerprint!=missionFingerprint;
            ExpeditionState expedition = null;
            if (record.expedition != null)
            {
                var e = record.expedition;
                if (data.Mission == null || e.party.Any(p => p == null || p.tools == null || p.tools.Any(t => t == null)))
                    throw new FormatException("Missing mission definition or expedition records.");
                var party = e.party.Select(p =>
                {
                    var loadout = data.Mission.Personnel.SingleOrDefault(u => u.UnitId == p.unitId) ?? throw new FormatException("Unknown expedition Unit.");
                    var tools = p.tools.Select(t =>
                    {
                        var definition = loadout.Tools.SingleOrDefault(d => d.InstanceId == t.instanceId) ?? throw new FormatException("Unknown equipped Tool.");
                        if(upgradeToolTiers){t.kitId=definition.KitId;t.charges=definition.Charges;}
                        return new ExpeditionTool(t.instanceId, t.kitId, t.slot, t.charges, t.damaged, definition.Label, definition.Tier, definition.Services);
                    });
                    return new ExpeditionMember(p.unitId, p.perception, p.stamina, p.endurance, tools, p.equipment?.Select(g => new MissionEquipment(g.instanceId, g.slotId, g.name, g.damage, g.protection)), record.schemaVersion >= 20 ? p.startingHealth : data.Combat?.PartyHealth);
                });
                if (record.schemaVersion == 6 && (e.travel != null || e.stageId != data.Mission.GateStageId)) throw new FormatException("Legacy deployment contains unsupported travel.");
                if (record.schemaVersion >= 7 && ((JObject)root["expedition"]).Property("travel") == null) throw new FormatException("Missing travel record.");
                if(upgradeToolTiers&&e.travel?["field"]?["completed"] is JArray paidWork)
                {
                    var rules=new CampaignState(data,new RandomState(1,1));
                    foreach(var work in paidWork)if(work["toolId"]?.Type==JTokenType.String&&MissionField.Requirements(rules,(string)work["recipeId"]).ChargeCost>0)work["toolChargesRestored"]=true;
                }
                var travel = record.schemaVersion == 6 ? MissionTravel.Initial(data.Mission) : TravelSave.Read(e.travel, data.Mission,
                    record.schemaVersion == 7 ? fixture.mission?["previousTravelNpcIds"]?.ToObject<string[]>() ?? data.Mission.Travel.Npcs.Select(n => n.Id).ToArray() : null, PreviousOffworldMission(record.missionFingerprint)!=null?PreviousOffworldMission(record.missionFingerprint)["travel"]["npcs"].Select(n=>(string)n["id"]).ToArray():null,PreviousOffworldMission(record.missionFingerprint)?["travel"]?["field"]?["subjects"]?.Select(n=>(string)n["id"]).ToArray(),PreviousOffworldMission(record.missionFingerprint)?["travel"]?["field"]?["objectives"]?.Select(n=>(string)n["id"]).ToArray());
                if (record.schemaVersion >= 9 && (data.Combat == null ? e.combat != null : e.combat == null || e.combat.Any(b => b == null))) throw new FormatException("Missing/invalid combat records.");
                var combat = data.Combat == null ? null : new CombatState(e.combat?.Select(b => new BattleRecord(b.incidentId, b.startedTick, b.endedTick, b.rounds, b.outcome,b.targetSeed,b.loadouts,b.weaponChoices)) ?? Array.Empty<BattleRecord>());
                expedition = new ExpeditionState(e.missionId, e.stageId, e.startedTick, e.gateChoicePending, e.gateOpen, e.connectionOpenedTick, party, travel, combat, e.extractedTick, e.teamId);
            }
            var personnel = record.personnel?.Select(p => new PersonnelRecord(p.unitId, p.health, p.stamina, p.endurance, p.tools.Select(t =>
            {
                var expected = data.Mission?.Personnel.SingleOrDefault(u => u.UnitId == p.unitId)?.Tools.SingleOrDefault(d => d.InstanceId == t.instanceId)
                    ?? throw new FormatException("Unknown personnel Tool or Unit.");
                if(upgradeToolTiers){t.kitId=expected.KitId;t.charges=expected.Charges;}
                return new ExpeditionTool(t.instanceId, t.kitId, t.slot, t.charges, t.damaged, expected.Label, expected.Tier, expected.Services);
            }),p.bedRoomId,p.armorWear));
            var restoredCampaign = new CampaignState(data, new RandomState(record.randomSeed, record.randomState), clock, assignments, receiving, transfers, expedition, record.teams?.Select(t => new SGTeam(t.id, t.designation, t.roomId, t.members)), record.cargo?.Select(i => new RecoveredItem(i.id, i.sourceContainerId, i.sourceMissionId, i.recoveredTick, i.payload, i.roomId, i.handling == null ? null : new HandlingOrder(i.handling.roomId, i.handling.primaryRoomId, i.handling.actorId, i.handling.startedTick, i.handling.ticks, i.handling.paused, i.handling.completedTick), i.retained ?? false, i.examination == null ? null : new ExaminationOrder(i.examination.roomId, i.examination.primaryRoomId, i.examination.actorId, i.examination.startedTick, i.examination.ticks, i.examination.paused, i.examination.completedTick, i.examination.legacyStorageFinding), i.equippedUnitId, i.custodyRoomId,RecipeProcessSave.Read(i.resourceProcess,ResourceCargo.Catalog(ResourceProcessingReader.Read(resourceProjection),i.id,i.payload)),i.fieldStageId,i.manifestId,i.destination??(data.Rooms.Any(r=>r.Id==i.roomId&&data.Storage?.Find(r.Definition.Id)?.Tabs.Any(t=>t.Classes.Contains("EQ"))==true)?"Equipment":"Warehouse"),i.workshop==null?null:new ExaminationOrder(i.workshop.roomId,i.workshop.primaryRoomId,i.workshop.actorId,i.workshop.startedTick,i.workshop.ticks,i.workshop.paused,i.workshop.completedTick),i.armorHp)), personnel, record.schemaVersion < 21 ? null : new ConstructionState(record.supplyStock, record.constructionSites.Select(site => new RoomConstructionSite(site.roomId, site.definitionId, site.tier, site.col, site.row, site.actorId, site.startedTick, site.durationTicks, site.workedTicks, site.supplyCost, site.supplyClass, site.paused, site.completedTick, site.maintenanceRoomId, site.securityActorId, site.fromTier).WithBubbles(site.bubbles?.Select(b=>new ClearingBubbleWork(b.actorId,b.ticks,b.completedTick))??Enumerable.Empty<ClearingBubbleWork>())), record.excavatedCells, record.roomGroups?.Select(g => new RoomGroup(g.id, g.primaryChild, g.secondaryChild, g.active)), record.clearings?.Select(o => new TerrainClearingOrder(o.recipeId, o.col, o.row, o.startedTick, o.bubbles.Select(b => new ClearingBubbleWork(b.actorId,b.ticks,b.completedTick)), o.completedTick,record.schemaVersion>=25 ? o.creditedSupply.Value : o.completedTick.HasValue ? data.Construction.RockSupply : 0)),record.archivedCargoSupply), cores: RoomCoreReader.State(record.roomCores), workforce: BaseExecutionReader.State(record.workforce), completedWork: record.completedWork?.ToObject<CompletedOperation[]>(),captives:record.captives);
            if(record.schemaVersion<26&&restoredCampaign.Expedition?.Returned==true)restoredCampaign=PersonnelRecovery.OnReturn(restoredCampaign);
            if(record.missionReferences!=null&&(record.missionReferences.Count>1024||record.missionReferences.Any(p=>string.IsNullOrWhiteSpace(p.Key)||p.Value==null||p.Value.Count>1024||p.Value.Any(t=>string.IsNullOrWhiteSpace(t.Key)||t.Value<0||t.Value>1024||t.Key=="room"&&t.Value!=0||t.Key!="room"&&t.Value==0)||p.Value.Values.Distinct().Count()!=p.Value.Count)))throw new FormatException("Invalid mission reference ledger.");
            if(record.baseDoors?.Any(p=>p.Value<0||p.Value>3||!restoredCampaign.Base.Rooms.Any(r=>r.Id==p.Key)&&!restoredCampaign.Construction.Sites.Any(site=>site.RoomId==p.Key))==true)throw new FormatException("Invalid base door selection.");
            if(record.npcPortraits!=null&&(record.npcPortraits.Count>4096||record.npcPortraits.Any(p=>string.IsNullOrWhiteSpace(p.Key)||p.Key.Length>256||string.IsNullOrWhiteSpace(p.Value)||p.Value.Length>128)))throw new FormatException("Invalid NPC portrait assignments.");
            var priorMission=PreviousOffworldMission(record.missionFingerprint);
            if(priorMission!=null&&restoredCampaign.Expedition!=null){
                // Retimed assignment effects must not retain an early activation
                // from the pinned predecessor before their reveal condition holds.
                var removedStarts=priorMission["travel"]["conversations"].SelectMany(c=>c["onStartEffects"]??new JArray()).Where(e=>(string)e["type"]=="ACTIVATE_OBJECTIVE").Select(e=>(string)e["value"]).Except(data.Mission.Travel.Conversations.SelectMany(c=>c.OnStartEffects).Where(e=>e.Type=="ACTIVATE_OBJECTIVE").Select(e=>e.Value)).ToArray();
                var t=restoredCampaign.Expedition.Travel;var f=t.Field;var objectives=f.Objectives.ToDictionary(p=>p.Key,p=>p.Value);
                foreach(var objective in data.Mission.Travel.Field.Objectives.Where(o=>removedStarts.Contains(o.Id)&&o.InitialState=="HIDDEN"&&o.RevealCondition!=null))if(!MissionField.Matches(restoredCampaign,objective.RevealCondition))objectives[objective.Id]="HIDDEN";
                restoredCampaign=MissionField.Replace(restoredCampaign,MissionField.With(t,new MissionFieldState(f.Subjects,objectives,f.Observed,f.Work,f.Completed)));
                restoredCampaign=MissionField.Replace(restoredCampaign,MissionField.Refresh(restoredCampaign,restoredCampaign.Expedition.StageId,restoredCampaign.Expedition.Travel));
            }
            if(record.captives==null&&restoredCampaign.Expedition?.Returned==true)restoredCampaign=CaptiveRecovery.Recover(restoredCampaign);
            return new SavedSession(CargoRouting.Stamp(restoredCampaign),selection,record.missionReferences,record.baseDoors,npcPortraits:record.npcPortraits);
        }
    }
}
