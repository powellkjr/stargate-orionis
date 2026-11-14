using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
namespace Orionis.Tests
{
    public sealed class WorkshopSalvageTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");private const string Id="advanced-component-01";
        private CampaignSession Stored(string json=null)
        {
            var data=BootstrapReader.Read(json??Json);var cache=data.Cargo.Caches.Single(c=>c.ContainerId==Id);var s=new CampaignSession(new CampaignState(data,new RandomState(1,1),cargo:new[]{new RecoveredItem(Id,Id,data.Mission.Id,0,cache.Payloads[Id],null)}),null);s.SetAutomaticAdmission(false);s.SetAutomaticUnknownAnalysis(false);s.AdmitIncoming(Id,"r2");
            foreach(var profession in new[]{"TECHNICIAN","SCIENTIST"})s.AssignUnit(data.Receiving.Workers.First(w=>w.Qualifications.ContainsKey(profession)&&w.ToolServices.Contains(profession=="TECHNICIAN"?"TET1":"SCT1")).UnitId,"r2");
            for(int n=0;n<4;n++)s.AdvanceOneTick();s.MoveCargo(Id,"r10");s.StartCargoExamination(Id,"r4");var scientist=data.Receiving.Workers.First(w=>w.Qualifications.ContainsKey("SCIENTIST")&&w.ToolServices.Contains("SCT1"));s.AssignUnit(scientist.UnitId,"r4");for(int n=0;n<2;n++)s.AdvanceOneTick();s.ReturnCargoToStorage(Id);s.MoveCargo(Id,"r11");
            return s;
        }
        private string Staff(CampaignSession s){var worker=s.State.Base.Receiving.Workers.First(w=>w.Qualifications.ContainsKey("TECHNICIAN")&&w.ToolServices.Contains("TET1"));s.AssignUnit(worker.UnitId,"r5");return worker.UnitId;}
        private CampaignSession Reload(CampaignSession s,string json=null){var codec=new CampaignSaveCodec(json??Json);return new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);}
        [Test] public void WarehouseWorkshopSalvageKeepsIdentityStorageAndStickyWorkThenCreditsExactlyOnce()
        {
            var s=Stored();string actor=Staff(s);var item=s.State.Cargo.Single();string manifest=item.ManifestId,payload=item.Payload;s.State.Construction.Supply.TryGetValue("M1",out double initial);Assert.That(s.State.Base.Rooms.Single(r=>r.Id==item.RoomId).Definition.Id,Is.EqualTo("warehouse"));s.StartWorkshopSalvage(Id,"r5");
            Assert.That(s.State.Cargo.Single().RoomId,Is.EqualTo("r11"));Assert.That(s.State.Cargo.Single().CustodyRoomId,Is.EqualTo("r5"));Assert.Throws<InvalidOperationException>(()=>s.ReturnCargoToStorage(Id));s.AdvanceOneTick();s=Reload(s);Assert.That(s.State.Cargo.Single().Workshop.ActorId,Is.EqualTo(actor));var codec=new CampaignSaveCodec(Json);var saved=codec.Serialize(new SavedSession(s.State,null));var changed=JObject.Parse(Json);changed["workshopSalvage"]["recipes"][0]["outputs"]["M1"]=99;Assert.Throws<FormatException>(()=>new CampaignSaveCodec(changed.ToString()).Deserialize(saved));var malformed=JObject.Parse(saved);malformed["cargo"][0]["workshop"]["ticks"]=1.5;Assert.Throws<FormatException>(()=>codec.Deserialize(malformed.ToString()));s.PauseWorkshopSalvage(Id,true);s.AdvanceOneTick();Assert.That(s.State.Cargo.Single().Workshop.Ticks,Is.EqualTo(1));s.PauseWorkshopSalvage(Id,false);s.PlanTransfer(actor,"r2",StaffTransferTiming.FinishStep);s=Reload(s);Assert.That(s.State.Assignments.Single(a=>a.UnitId==actor).RoomInstanceId,Is.EqualTo("r5"));s.AdvanceOneTick();s=Reload(s);Assert.That(s.State.Assignments.Single(a=>a.UnitId==actor).RoomInstanceId,Is.EqualTo("r2"));
            item=s.State.Cargo.Single();Assert.That(WorkshopSalvage.Consumed(item),Is.True);Assert.That(item.Id,Is.EqualTo(Id));Assert.That(item.Payload,Is.EqualTo(payload));Assert.That(item.ManifestId,Is.EqualTo(manifest));Assert.That(item.RoomId,Is.Null);Assert.That(item.CustodyRoomId,Is.Null);Assert.That(item.StorageLocationId,Is.EqualTo("consumed"));Assert.That(s.State.Construction.Supply["M1"],Is.EqualTo(initial+10));Assert.That(s.State.CompletedWork.Count(o=>o.Kind=="salvage"),Is.EqualTo(1));
            for(int n=0;n<3;n++)s.AdvanceOneTick();s=Reload(s);Assert.That(s.State.Construction.Supply["M1"],Is.EqualTo(initial+10));Assert.Throws<InvalidOperationException>(()=>s.StartWorkshopSalvage(Id,"r5"));Assert.Throws<InvalidOperationException>(()=>s.ResetCargoObject(Id));
        }
        [Test] public void FullMaterialStoreRetainsFinishedWorkWithoutConsumptionOrDuplicateDeposits()
        {
            var source=JObject.Parse(Json);source["roomStorage"]["profiles"].Single(p=>(string)p["definitionId"]=="material_storage")["capacityByTier"]["1"]=0;string json=source.ToString();var s=Stored(json);Staff(s);s.StartWorkshopSalvage(Id,"r5");for(int n=0;n<4;n++)s.AdvanceOneTick();s=Reload(s,json);var item=s.State.Cargo.Single();Assert.That(item.Workshop.Ticks,Is.EqualTo(2));Assert.That(WorkshopSalvage.Consumed(item),Is.False);Assert.That(item.RoomId,Is.EqualTo("r11"));Assert.That(item.CustodyRoomId,Is.EqualTo("r5"));Assert.That(WorkshopSalvage.Status(s.State,item),Does.Contain("storage full"));var blocked=BaseOperations.Jobs(s.State).Single(j=>j.Kind=="salvage");Assert.That(blocked.Status,Does.StartWith("Waiting"));Assert.That(blocked.Complete,Is.False);Assert.That(blocked.Progress,Is.EqualTo(blocked.Total));Assert.That(WorkshopSalvage.Committed(s.State,"M1"),Is.EqualTo(0));
            s=new CampaignSession(RoomConstruction.SeedStaff(s.State),null);var storage=s.State.Base.Rooms.Single(r=>r.Definition.Id=="material_storage");s.UpgradeRoom(storage.Id);for(int n=0;n<600&&!WorkshopSalvage.Consumed(s.State.Cargo.Single());n++)s.AdvanceOneTick();s=Reload(s,json);Assert.That(WorkshopSalvage.Consumed(s.State.Cargo.Single()),Is.True);Assert.That(s.State.Cargo.Single().Workshop.Ticks,Is.EqualTo(2));Assert.That(s.State.Construction.Supply["M1"],Is.EqualTo(10));s.AdvanceOneTick();Assert.That(s.State.Construction.Supply["M1"],Is.EqualTo(10));
        }
        [Test] public void ManualQueueAndOriginalActorCannotBeBypassedAndOlderSavesKeepTheirObjects()
        {
            var s=Stored();var source=JObject.Parse(Json);source["missionCargo"]=source["previousSalvageCargo"].DeepClone();source.Property("workshopSalvage")?.Remove();var oldCodec=new CampaignSaveCodec(source.ToString());var current=new CampaignSaveCodec(Json);var loaded=current.Deserialize(oldCodec.Serialize(new SavedSession(s.State,null)));Assert.That(loaded.Campaign.Cargo.Single().Workshop,Is.Null);s=new CampaignSession(loaded.Campaign,null);
            string actor=Staff(s);s.SetAutomaticQueues(false);s.StartWorkshopSalvage(Id,"r5");s.AdvanceOneTick();Assert.That(s.State.Cargo.Single().Workshop.Ticks,Is.EqualTo(0));s.StartQueuedWork("salvage",Id);s.AdvanceOneTick();s.UnassignUnit(actor);s.AdvanceOneTick();Assert.That(s.State.Cargo.Single().Workshop.Ticks,Is.EqualTo(1));s.AssignUnit(actor,"r5");s.AdvanceOneTick();Assert.That(WorkshopSalvage.Consumed(s.State.Cargo.Single()),Is.True);
        }
    }
}
