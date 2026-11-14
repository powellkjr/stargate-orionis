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
    public sealed class CampaignDebugTraceTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        private string folder;
        [SetUp] public void SetUp(){folder=Path.Combine(Path.GetTempPath(),"orionis-debug-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);}
        [TearDown] public void TearDown(){foreach(var file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
        private CampaignSession Session()=>new CampaignSession(new CampaignState(BootstrapReader.Read(Json),new RandomState(1,1)),null);
        [Test] public void IdenticalStateReusesCodeAndUiChangesCreateLinkedImmutableRecords()
        {
            var s=Session();var saved=new SavedSession(s.State,null);var codec=new CampaignSaveCodec(Json);string before=codec.Serialize(saved);
            var trace=new CampaignDebugTrace(Json,folder);var ui=new JObject{["screen"]="BASE"};var first=trace.Capture(saved,ui);string original=File.ReadAllText(first.Path);
            Assert.That(trace.Capture(saved,ui),Is.SameAs(first));Assert.That(Directory.GetFiles(folder).Length,Is.EqualTo(1));
            ui["screen"]="MISSION";var second=trace.Capture(saved,ui);var payload=JObject.Parse(File.ReadAllText(second.Path));
            Assert.That(second.Code,Is.Not.EqualTo(first.Code));Assert.That((string)payload["previousCode"],Is.EqualTo(first.Code));Assert.That(File.ReadAllText(first.Path),Is.EqualTo(original));
            Assert.That(JToken.DeepEquals(payload["campaign"],JObject.Parse(before)),Is.True);Assert.That(codec.Serialize(saved),Is.EqualTo(before));
        }
        [Test] public void MutableSessionChangesStillProduceFreshDiagnosticsWithAnUnchangedCampaign()
        {
            var s=Session();var saved=new SavedSession(s.State,null);var trace=new CampaignDebugTrace(Json,folder);var ui=new JObject{["screen"]="BASE"};
            var first=trace.Capture(saved,ui);saved.NpcPortraits["guard-yard-01"]="portrait-01";var next=trace.Capture(saved,ui);
            Assert.That(next.Code,Is.Not.EqualTo(first.Code));Assert.That(trace.Capture(saved,ui),Is.SameAs(next));
            Assert.That((string)JObject.Parse(File.ReadAllText(next.Path))["previousCode"],Is.EqualTo(first.Code));
        }
        [Test] public void ScreenshotCodeRecoversDialogueRouteStickyWorkAndPendingActor()
        {
            var s=Session();s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(true);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");
            string id="hack-door-mainhall-to-processing";var candidate=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,candidate.ActorId,candidate.ToolId);
            var ui=new JObject{["screen"]="MISSION",["pendingAction"]=id,["pendingActor"]=candidate.ActorId};
            var record=new CampaignDebugTrace(Json,folder).Capture(new SavedSession(s.State,null),ui);var payload=JObject.Parse(File.ReadAllText(record.Path));var loaded=new CampaignSaveCodec(Json).Deserialize(payload["campaign"].ToString());
            Assert.That((string)payload["code"],Is.EqualTo(record.Code));Assert.That(Path.GetFileNameWithoutExtension(record.Path),Is.EqualTo(record.Code));Assert.That((string)payload["presentation"]["pendingActor"],Is.EqualTo(candidate.ActorId));
            Assert.That(loaded.Campaign.Expedition.Travel.History.Any(h=>h.EntryId=="yard-ignore"&&h.ActorId=="unit-6"),Is.True);Assert.That(loaded.Campaign.Expedition.Travel.Visits.Keys,Does.Contain("stage-outer-yard"));Assert.That(loaded.Campaign.Expedition.Travel.Field.Work.RecipeId,Is.EqualTo(id));
        }
        [Test] public void RecordingDiagnosticsDoesNotOverwriteTheCampaignSave()
        {
            var s=Session();var saved=new SavedSession(s.State,null);var codec=new CampaignSaveCodec(Json);string file=Path.Combine(folder,"campaign-save.json"),before=codec.Serialize(saved);File.WriteAllText(file,before);
            var record=new CampaignDebugTrace(Json,folder).Capture(saved,new JObject{["screen"]="BASE"});
            Assert.That(record.Path,Is.Not.EqualTo(file));Assert.That(File.ReadAllText(file),Is.EqualTo(before));Assert.That(codec.Deserialize(File.ReadAllText(file)).Campaign.Clock.ElapsedTicks,Is.EqualTo(s.State.Clock.ElapsedTicks));
        }
    }
}
