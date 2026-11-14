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
    public sealed class CaptiveRecoveryTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        [Test] public void FullHoldingLeavesAdditionalCaptivesAtTheirSourceWithoutLosingExistingResidents()
        {
            var data=BootstrapReader.Read(Json);var existing=new[]{"guard-security-01","guard-security-02","reynolds-01","mcguffin-01"}.Select(id=>data.Mission.Travel.Npcs.Single(n=>n.Id==id)).Select(n=>new CaptiveRecord(data.Mission.Id,n.Id,n.Label,n.StageId,"r3",0,1)).ToArray();var s=new CampaignSession(new CampaignState(data,new RandomState(1,1),clock:new CampaignClock(10),captives:existing),null);
            s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.Engage("incident-yard-guards");while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();
            foreach(var id in new[]{"restrain-guard-yard-01","restrain-guard-yard-02"}){var c=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,c.ActorId,c.ToolId);s.AdvanceFieldWork();}
            Assert.That(CaptiveRecovery.Capacity(s.State,"r3"),Is.EqualTo(4));Assert.That(CaptiveRecovery.Candidates(s.State).Count,Is.EqualTo(2));Assert.That(CaptiveRecovery.Plan(s.State),Is.Empty);s.MoveParty("door-gate-to-yard");s.RedialGate();s.ExtractMission();Assert.That(s.State.Captives.Count,Is.EqualTo(4));Assert.That(CaptiveRecovery.Candidates(s.State).Count,Is.EqualTo(2));s.AdvanceOneTick();s.AdmitMissionCaptives();Assert.That(s.State.Captives.Select(c=>c.SubjectId),Is.EquivalentTo(existing.Select(c=>c.SubjectId)));
            var codec=new CampaignSaveCodec(Json);var saved=codec.Serialize(new SavedSession(s.State,null));Assert.That(codec.Deserialize(saved).Campaign.Captives.Count,Is.EqualTo(4));var bad=JObject.Parse(saved);((JArray)bad["captives"]).Add(bad["captives"][0].DeepClone());Assert.Throws<InvalidOperationException>(()=>codec.Deserialize(bad.ToString()));bad=JObject.Parse(saved);bad["captives"][0]["RoomId"]="r11";Assert.Throws<InvalidOperationException>(()=>codec.Deserialize(bad.ToString()));bad=JObject.Parse(saved);bad["captives"][0]["RecoveredTick"]=1.5;Assert.Throws<FormatException>(()=>codec.Deserialize(bad.ToString()));
        }
    }
}
