using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
namespace Orionis.Tests
{
    public sealed class MissingOperativeAuditTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        private void Work(CampaignSession s,string id){var r=MissionField.Requirements(s.State,id);Assert.That(r,Is.Not.Null,id);if(r is FieldActionRecipe a)Assert.That(MissionField.ActionBlocker(s.State,a),Is.Null,id);var c=MissionField.Candidates(s.State,r).First();s.StartFieldWork(id,c.ActorId,c.ToolId);s.AdvanceFieldWork();}
        private void Reply(CampaignSession s,string id){var t=s.State.Expedition.Travel;var node=s.State.Base.Mission.Travel.Conversations.Single(c=>c.Id==t.SceneId).Nodes.Single(n=>n.Id==t.NodeId);var r=node.Responses.SingleOrDefault(r=>r.Id==id);Assert.That(r,Is.Not.Null,"Expected reply "+id+" at "+t.NodeId);var actors=MissionTravel.EligibleActors(s.State,r).ToArray();Assert.That(actors,Is.Not.Empty,id+" / "+DialogueRules.RequirementBlocker(s.State,r));s.Respond(id,actors[0]);}
        private void Fight(CampaignSession s,string id=null){if(id!=null)s.Engage(id);for(int n=0;n<100&&MissionCombat.Active(s.State)!=null;n++)s.AdvanceCombatRound();Assert.That(MissionCombat.Active(s.State),Is.Null);}
        private CampaignSession Reload(CampaignSession s){var codec=new CampaignSaveCodec(Json);return new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);}
        [Test] public void DownedYardGuardsCanBeSecuredIndependentlyAfterAnOlderSaveLoads()
        {
            var prior=Newtonsoft.Json.Linq.JObject.Parse(Json);prior["mission"]=prior["previousRestraintMission"].DeepClone();var oldJson=prior.ToString();
            var s=new CampaignSession(new CampaignState(BootstrapReader.Read(oldJson),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");Reply(s,"yard-ignore");Fight(s,"incident-yard-guards");
            var codec=new CampaignSaveCodec(Json);s=new CampaignSession(codec.Deserialize(new CampaignSaveCodec(oldJson).Serialize(new SavedSession(s.State,null))).Campaign,null);
            Assert.That(MissionManifest.Entries(s.State).Count(e=>e.Kind=="People"),Is.Zero);
            foreach(var id in new[]{"guard-yard-01","guard-yard-02"}){
                Assert.That(MissionCombat.GuardState(s.State,id,"NEUTRAL"),Is.EqualTo("DOWN"));var recipe=(FieldActionRecipe)MissionField.Requirements(s.State,"restrain-"+id);Assert.That(MissionField.ActionVisible(s.State,recipe),Is.True);var before=s.State.Clock.ElapsedTicks;Work(s,recipe.Id);Assert.That(s.State.Clock.ElapsedTicks,Is.EqualTo(before+1));s=Reload(s);
                Assert.That(MissionCombat.GuardState(s.State,id,"NEUTRAL"),Is.EqualTo("CAPTURED"));Assert.That(MissionField.ActionVisible(s.State,recipe),Is.False);Assert.That(MissionManifest.Entries(s.State).Single(e=>e.Id=="person/"+id).Status,Is.EqualTo("CAPTURED"));Assert.Throws<InvalidOperationException>(()=>s.StartFieldWork(recipe.Id,"unit-6",null));
            }
            Assert.That(MissionManifest.Entries(s.State).Count(e=>e.Kind=="People"),Is.EqualTo(2));Assert.That(s.State.Expedition.StageId,Is.EqualTo("stage-outer-yard"));
            s.MoveParty("door-gate-to-yard");s.RedialGate();s.ExtractMission();Assert.That(s.State.Captives.Count,Is.EqualTo(2));Assert.That(s.State.Captives.All(c=>c.RoomId=="r3"),Is.True);s=Reload(s);s.AdvanceOneTick();Assert.That(s.State.Captives.Count,Is.EqualTo(2));Assert.That(MissionManifest.Entries(s.State).Count(e=>e.Status=="IN HOLDING"),Is.EqualTo(2));
            var migrated=Newtonsoft.Json.Linq.JObject.Parse(new CampaignSaveCodec(Json).Serialize(new SavedSession(s.State,null)));migrated.Property("captives").Remove();s=new CampaignSession(new CampaignSaveCodec(Json).Deserialize(migrated.ToString()).Campaign,null);Assert.That(s.State.Captives.Count,Is.EqualTo(2));s.AdmitMissionCaptives();Assert.That(s.State.Captives.Count,Is.EqualTo(2));s.ResetMission();Assert.That(s.State.Captives.Count,Is.EqualTo(2));s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");Assert.That(MissionCombat.GuardsClear(s.State,"stage-outer-yard"),Is.True);Assert.That(s.State.Captives.Count,Is.EqualTo(2));
        }
        [Test] public void EveryAuthoredCombatantHasOneStateGatedRestraintRecipe()
        {
            var s=new CampaignSession(new CampaignState(BootstrapReader.Read(Json),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);
            foreach(var npc in s.State.Base.Combat.Encounters.SelectMany(e=>e.Participants).Select(p=>p.Id).Distinct()){
                var recipe=s.State.Base.Mission.Travel.Field.Actions.Single(a=>a.Effects.Any(e=>e.InstanceId==npc&&e.Field=="combatState"&&e.StateValue=="CAPTURED"));Assert.That(recipe.Profession,Is.EqualTo("SOLDIER"));Assert.That(recipe.Service,Is.EqualTo("SOT1"));Assert.That(recipe.ChargeCost,Is.EqualTo(1));Assert.That(MissionField.ActionVisible(s.State,recipe),Is.False,"Neutral target "+npc);
            }
        }
        [TestCase(false)][TestCase(true)] public void EveryRecoverableContainerReturnsThroughQuietOrDestructiveTerminalBranches(bool destructive)
        {
            var s=new CampaignSession(new CampaignState(BootstrapReader.Read(Json),new RandomState(1,1)),null);s.SetAutomaticAdmission(false);s.SetAutomaticUnknownAnalysis(false);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);Assert.That(MissionManifest.Entries(s.State),Is.Empty,"Unexplored sources must not leak into the manifest.");
            s.MoveParty("door-gate-to-yard");Reply(s,"yard-ignore");Fight(s,"incident-yard-guards");s.MoveParty("door-yard-to-mainhall");s.MoveParty("door-mainhall-to-security");Reply(s,"reynolds-routine");s.MoveParty("door-security-to-office");Reply(s,"mcguffin-mercenary-yes");s.ContinueConversation();
            s.MoveParty("door-processing-to-office");Assert.That(MissionManifest.Entries(s.State).Single(e=>e.Id=="loot/advanced-component-01").Status,Does.Contain("preparation"));Assert.That(MissionField.ActionBlocker(s.State,(FieldActionRecipe)MissionField.Requirements(s.State,"recover-advanced-component")),Is.EqualTo("PREPARATION_REQUIRED"));Work(s,"isolate-mining-power");Work(s,"record-mining-readings");Work(s,"inquire-worker-processing");Work(s,"recover-advanced-component");Work(s,"enter-code-door-processing-to-lab");s.MoveParty("door-processing-to-lab");Assert.That(MissionManifest.Entries(s.State).Any(e=>e.Id=="loot/lab-mounted-rifle-01"),Is.False,"Lab cache remains hidden before its search.");s.StartFieldGroup("search-analysis-lab");s.AdvanceFieldWork();Work(s,"characterize-lab-device");Work(s,"create-lab-report");Work(s,"detach-lab-device");Work(s,"secure-lab-device");s=Reload(s);
            s.MoveParty("door-processing-to-lab");Work(s,"enter-code-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");Work(s,"enter-code-door-mainhall-to-holding");s.MoveParty("door-mainhall-to-holding");Fight(s,"incident-holding-guards");Work(s,"restrain-guard-holding-01");foreach(var care in s.State.Base.Care.Recipes)Work(s,care.Id);Work(s,"collect-medical-sample");Work(s,"verify-holding-containment");Work(s,s.State.Base.Cargo.Reveal.Id);Work(s,"small-talk-worker-holding");s.MoveParty("door-stage-hidden-store");Work(s,"inspect-hidden-store-weapon");Work(s,"collect-equipment-crate-02");s.MoveParty("door-stage-hidden-store");s.MoveParty("door-mainhall-to-holding");
            s.MoveParty("door-mainhall-to-security");Reply(s,"reynolds-task-reporting");s.MoveParty("door-security-to-office");Reply(s,"mcguffin-task-report");Reply(s,"mcguffin-containment-routine");Reply(s,"mcguffin-processing-correct");Reply(s,"mcguffin-lab-correct");Reply(s,"mcguffin-neutral-no");s.ContinueConversation();Work(s,"collect-evidence-archive");
            if(destructive){Work(s,"destroy-security-terminal-tech");Fight(s);Work(s,"recover-terminal-wreckage");}
            else {Work(s,"question-mcguffin");Work(s,"enter-security-code");Assert.That(MissionField.ActionVisible(s.State,(FieldActionRecipe)MissionField.Requirements(s.State,"destroy-security-terminal-tech")),Is.False);}
            if(destructive){s.MoveParty("door-stage-hidden-safe");if(s.State.Expedition.StageId=="stage-overseer-office"){Fight(s);s.MoveParty("door-stage-hidden-safe");}Work(s,"collect-safe-intel-01");Work(s,"collect-safe-loot-01");s.MoveParty("door-stage-hidden-safe");Work(s,"restrain-mcguffin");Assert.That(MissionManifest.Entries(s.State).Any(e=>e.Kind=="People"&&e.Status=="CAPTURED"),Is.True);Assert.That(MissionField.InstanceValue(s.State,"evidence-archive-01","evidenceState"),Is.EqualTo("DESTROYED"));}else Assert.That(MissionField.InstanceValue(s.State,"evidence-archive-01","evidenceState"),Is.EqualTo("INTACT"));s=Reload(s);
            s.MoveParty("door-processing-to-office");s.MoveParty("door-mainhall-to-processing");s.MoveParty("door-mainhall-to-holding");s.Talk("dialogue-operative");Reply(s,"operative-give-gate-pass");s.ContinueConversation();Work(s,"extract-operative");Assert.That(MissionManifest.Entries(s.State).Any(e=>e.Status=="AT GATE"),Is.True);s.MoveParty("door-mainhall-to-holding");s.MoveParty("door-yard-to-mainhall");s.MoveParty("door-gate-to-yard");s.RedialGate();s.ExtractMission();s=Reload(s);
            var expected=s.State.Base.Cargo.Caches.Where(c=>(c.MissionId??s.State.Base.Mission.Id)==s.State.Expedition.MissionId).Where(c=>destructive?c.ContainerId!="evidence-archive-01":!new[]{"security-terminal-01","safe-intel-01","safe-loot-01"}.Contains(c.ContainerId)).SelectMany(c=>c.Items).Select(i=>i.Id).OrderBy(i=>i).ToArray();Assert.That(s.State.Cargo.Select(i=>i.Id).OrderBy(i=>i),Is.EqualTo(expected));Assert.That(s.State.Cargo.Select(i=>i.Id).Distinct().Count(),Is.EqualTo(s.State.Cargo.Count));foreach(var i in s.State.Cargo)Assert.That(i.Payload,Is.EqualTo(s.State.Base.Cargo.Payloads[i.Id]));Assert.That(MissionManifest.Entries(s.State).Where(e=>e.Kind=="Loot").All(e=>!e.Name.Contains("Asgard")),Is.True,"Recovery alone cannot expose Analysis identity.");Assert.Throws<InvalidOperationException>(s.RecoverMissionCargo);
        }
    }
}
