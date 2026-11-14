using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
namespace Orionis.Tests
{
    public sealed class MissionPackageTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        private CampaignSession Start(){var s=new CampaignSession(new CampaignState(BootstrapReader.Read(Json),new RandomState(1,1)),null);s.SelectMission("last-transmission-001");s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);return s;}
        private void Work(CampaignSession s,string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
        private CampaignSession Reload(CampaignSession s){var codec=new CampaignSaveCodec(Json);var loaded=codec.Deserialize(codec.Serialize(new SavedSession(s.State,null,missionResults:s.MissionResults)));var next=new CampaignSession(loaded.Campaign,null);next.MissionResults.AddRange(loaded.MissionResults);return next;}
        [TestCase("diplomacy",false)][TestCase("evidence",true)][TestCase("combat",true)]
        public void LastTransmissionRescuesBothPeopleRecoversLogAndRetainsIndependentResults(string path,bool hack)
        {
            var s=Start();s.MoveParty("relay-door-gate-trail");s.MoveParty("relay-door-trail-courtyard");s.Respond("arrival-acknowledge","unit-6");
            if(path!="evidence"){s.Talk("relay-dialogue-rhel");s.Respond(path=="combat"?"rhel-force":"rhel-negotiate",path=="combat"?"unit-6":"unit-46");s.ContinueConversation();while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();}
            s.MoveParty("relay-door-courtyard-shelter");s.Talk("relay-dialogue-taren");s.Respond("taren-plan","unit-6");s.ContinueConversation();Assert.That(MissionField.ActionBlocker(s.State,(FieldActionRecipe)MissionField.Requirements(s.State,"relay-evacuate-taren")),Is.EqualTo("PREPARATION_REQUIRED"));Work(s,"relay-stabilize-taren");
            s.MoveParty("relay-door-courtyard-shelter");s.MoveParty("relay-door-courtyard-control");Work(s,"relay-verify-log");Work(s,"relay-secure-log");
            if(path=="evidence"){s.MoveParty("relay-door-courtyard-control");s.Talk("relay-dialogue-rhel");s.Respond("rhel-evidence","unit-6");s.ContinueConversation();s.MoveParty("relay-door-courtyard-control");}
            Work(s,hack?"relay-hack-service-door":"relay-enter-service-code");s=Reload(s);s.MoveParty("relay-door-control-generator");s.Talk("relay-dialogue-vessa");s.Respond("vessa-plan","unit-6");s.ContinueConversation();Work(s,"relay-evacuate-vessa");
            s.MoveParty("relay-door-control-generator");s.MoveParty("relay-door-courtyard-control");s.MoveParty("relay-door-courtyard-shelter");Work(s,"relay-evacuate-taren");s.MoveParty("relay-door-courtyard-shelter");s.MoveParty("relay-door-trail-courtyard");s.MoveParty("relay-door-gate-trail");s.RedialGate();s.ExtractMission();s=Reload(s);
            Assert.That(s.State.Expedition.Travel.Field.Subjects.Count(x=>x.Evacuation=="EXTRACTED"),Is.EqualTo(2));Assert.That(s.State.Expedition.Travel.Field.Objectives.Count(p=>p.Value=="COMPLETED"),Is.EqualTo(path=="combat"?5:6));Assert.That(s.State.Cargo.Single().Id,Is.EqualTo("relay-transmission-log-01"));Assert.That(s.MissionResults.Count,Is.EqualTo(1));
            var payload=s.State.Cargo.Single().Payload;Assert.That(payload,Does.Contain("relay-distress-code-and-service-lock-sequence"));s.SelectMission("missing-operative-001");s.ResetMission();s=Reload(s);Assert.That(s.State.Base.Mission.Id,Is.EqualTo("missing-operative-001"));Assert.That(s.State.Cargo.Single().Payload,Is.EqualTo(payload));Assert.That(s.MissionResults.Single().MissionId,Is.EqualTo("last-transmission-001"));
            s.Deploy(new[]{"unit-6"});s.ChooseGate(false);s.RedialGate();s.ExtractMission();s=Reload(s);Assert.That(s.MissionResults.Select(r=>r.MissionId),Is.EquivalentTo(new[]{"missing-operative-001","last-transmission-001"}));Assert.That(s.MissionResults.Single(r=>r.MissionId=="last-transmission-001").Evacuees.Count(e=>e.Value=="EXTRACTED"),Is.EqualTo(2));
        }
    }
}
