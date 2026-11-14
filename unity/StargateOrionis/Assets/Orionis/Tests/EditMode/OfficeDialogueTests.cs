using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
namespace Orionis.Tests
{
    public sealed class OfficeDialogueTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        private CampaignSession Office(string json=null){var s=Hall(json??Json);s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-mercenary-yes","unit-6");s.ContinueConversation();return s;}
        private static void FieldWork(CampaignSession s,string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
        [TestCase("hack-security-terminal")][TestCase("destroy-security-terminal-tech")][TestCase("destroy-security-terminal-soldier")]
        public void TerminalTamperingStartsExistingOfficeCombat(string recipe)
        {var s=Office();FieldWork(s,recipe);Assert.That(MissionCombat.Active(s.State)?.IncidentId,Is.EqualTo("incident-office-guards"));var codec=new CampaignSaveCodec(Json);Assert.That(MissionCombat.Active(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign)?.IncidentId,Is.EqualTo("incident-office-guards"));}
        [Test] public void SecurityFollowupsAppearOnlyInTheirAuthoredCombatContext()
        {
            var s=Hall(Json);s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");
            FieldActionRecipe Recipe(string id)=>(FieldActionRecipe)MissionField.Requirements(s.State,id);
            foreach(var id in new[]{"question-reynolds","negotiate-reynolds","intimidate-reynolds"})Assert.That(MissionField.ActionVisible(s.State,Recipe(id)),Is.False,id);
            s.Engage("incident-security-guards");s.DisengageCombat();foreach(var id in new[]{"negotiate-reynolds","intimidate-reynolds"})Assert.That(MissionField.ActionVisible(s.State,Recipe(id)),Is.True,id);Assert.That(MissionField.ActionVisible(s.State,Recipe("question-reynolds")),Is.False);
            s.Engage("incident-security-guards");while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();Assert.That(MissionField.ActionVisible(s.State,Recipe("question-reynolds")),Is.True);foreach(var id in new[]{"negotiate-reynolds","intimidate-reynolds"})Assert.That(MissionField.ActionVisible(s.State,Recipe(id)),Is.False,id);
        }
        [Test] public void QuestionGivesAVisibleCodeOutcomeAndQuietCodeEntryResolvesAlternateAccess()
        {
            var s=Office();FieldWork(s,"question-mcguffin");Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("security-terminal-code-known"));Assert.That(((FieldActionRecipe)MissionField.Requirements(s.State,"question-mcguffin")).OutcomeText,Does.Contain("terminal access code"));
            var code=s.State.Base.Mission.Travel.Field.Actions.Single(a=>a.Label.StartsWith("enter code",StringComparison.OrdinalIgnoreCase)&&a.SubjectId=="security-terminal-01");FieldWork(s,code.Id);Assert.That(MissionCombat.Active(s.State),Is.Null);
            foreach(var id in new[]{"hack-security-terminal","destroy-security-terminal-tech","destroy-security-terminal-soldier"})Assert.That(MissionField.ActionVisible(s.State,(FieldActionRecipe)MissionField.Requirements(s.State,id)),Is.False);
        }
        [Test] public void HiddenOfficeIntrusionStartsCombatBeforeMovingAndDefeatedOverseerCannotRetrigger()
        {
            var s=Office();s.MoveParty("door-processing-to-office");FieldWork(s,"isolate-mining-power");FieldWork(s,"inquire-worker-processing");s.MoveParty("door-processing-to-office");if(s.State.Expedition.Travel.SceneId!=null)s.Respond("mcguffin-task-working","unit-6");
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("office-hidden-safe-known"));s.MoveParty("door-stage-hidden-safe");Assert.That(s.State.Expedition.StageId,Is.EqualTo("stage-overseer-office"));Assert.That(MissionCombat.Active(s.State)?.IncidentId,Is.EqualTo("incident-office-guards"));
            while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();s.MoveParty("door-stage-hidden-safe");Assert.That(s.State.Expedition.StageId,Is.EqualTo("stage-hidden-safe"));Assert.That(MissionCombat.Active(s.State),Is.Null);
        }
        [Test] public void AssignedStatusTasksCompleteThroughLabAndHandsOnMedicalWorkWithPerceptionFive()
        {
            var source=JObject.Parse(Json);source["units"].Single(u=>(string)u["id"]=="unit-37")["perception"]=5;string json=source.ToString();var s=Office(json);
            foreach(var id in new[]{"status-processing","status-containment","status-lab"})Assert.That(s.State.Expedition.Travel.Field.Objectives[id],Is.EqualTo("ACTIVE"));
            s.MoveParty("door-processing-to-office");FieldWork(s,"isolate-mining-power");Assert.That(s.State.Expedition.Travel.Field.Objectives["status-processing"],Is.EqualTo("COMPLETED"));
            FieldWork(s,"enter-code-door-processing-to-lab");s.MoveParty("door-processing-to-lab");s.StartFieldGroup("search-analysis-lab");s.AdvanceFieldWork();FieldWork(s,"characterize-lab-device");Assert.That(s.State.Expedition.Travel.Field.Objectives["status-lab"],Is.EqualTo("COMPLETED"));
            s.MoveParty("door-processing-to-lab");FieldWork(s,"enter-code-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");FieldWork(s,"enter-code-door-mainhall-to-holding");s.MoveParty("door-mainhall-to-holding");s.Engage("incident-holding-guards");while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();foreach(var care in s.State.Base.Care.Recipes)FieldWork(s,care.Id);FieldWork(s,"collect-medical-sample");
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Not.Contain("shared-symptom-pattern"));FieldWork(s,"verify-holding-containment");Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("shared-symptom-pattern"));Assert.That(s.State.Expedition.Travel.Field.Objectives["status-containment"],Is.EqualTo("COMPLETED"));
            var codec=new CampaignSaveCodec(json);Assert.That(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign.Expedition.Travel.Field.Objectives["status-containment"],Is.EqualTo("COMPLETED"));
            Assert.That(s.State.Expedition.Travel.Field.Objectives["stabilize-medical-crisis"],Is.EqualTo("COMPLETED"));
            s.Talk("dialogue-holding-worker");s.Respond("holding-worker-doctor","unit-6");s.ContinueConversation();
            s.Talk("dialogue-operative");s.Respond("operative-ready","unit-6");
            s.MoveParty("door-mainhall-to-holding");s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-task-reporting","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-task-report","unit-6");
            void Reply(string id){var response=s.State.Base.Mission.Travel.Conversations.SelectMany(c=>c.Nodes).SelectMany(n=>n.Responses).Single(r=>r.Id==id);s.Respond(id,MissionTravel.EligibleActors(s.State,response).First());}
            Reply("mcguffin-doctor-missing");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-doctor-reaction"));s.ContinueConversation();Reply("mcguffin-processing-correct");Reply("mcguffin-lab-correct");Reply("mcguffin-neutral-no");
            Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-checks-complete"));Assert.That(DialogueRules.HasRecord(s.State,"gate-pass-01"),Is.True);Assert.That(MissionField.Records(s.State),Does.Contain("Party Gate pass"));s.ContinueConversation();
            s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);
            s.MoveParty("door-processing-to-office");s.MoveParty("door-mainhall-to-processing");s.MoveParty("door-mainhall-to-holding");var suspicion=s.State.Expedition.Travel.Npcs.Single(n=>n.Id=="guard-holding-01").Suspicion;
            s.Talk("dialogue-operative");Assert.That(s.State.Expedition.Travel.Npcs.Single(n=>n.Id=="guard-holding-01").Suspicion,Is.EqualTo(suspicion));Reply("operative-give-gate-pass");Assert.That(DialogueRules.HasRecord(s.State,"gate-pass-01"),Is.False);s.ContinueConversation();
            Assert.That(DialogueRules.SocialPassage(s.State,"stage-outer-yard"),Is.True);Assert.That(MissionRescue.CanDepart(s.State),Is.True);FieldWork(s,"extract-operative");Assert.That(s.State.Expedition.Travel.Field.Objectives["extract-operative"],Is.EqualTo("COMPLETED"));
            Assert.That(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign.Expedition.Travel.Field.Objectives["extract-operative"],Is.EqualTo("COMPLETED"));

        }
        [Test] public void StatusTaskSaveMigrationPreservesHistoryAndAddsOnlyAuthoredObjectives()
        {
            var source=JObject.Parse(Json);source["mission"]=source["previousStatusMission"].DeepClone();source["missionCombat"]=source["previousStatusCombat"].DeepClone();string oldJson=source.ToString();var s=Office(oldJson);var codec=new CampaignSaveCodec(oldJson);string saved=codec.Serialize(new SavedSession(s.State,null));var current=new CampaignSaveCodec(Json);var loaded=current.Deserialize(saved);
            Assert.That(loaded.Campaign.Expedition.Travel.History.Select(h=>h.EntryId),Is.EqualTo(s.State.Expedition.Travel.History.Select(h=>h.EntryId)));foreach(var id in new[]{"status-processing","status-containment","status-lab"})Assert.That(loaded.Campaign.Expedition.Travel.Field.Objectives[id],Is.EqualTo("ACTIVE"));Assert.That(current.Deserialize(current.Serialize(loaded)).Campaign.Clock.ElapsedTicks,Is.EqualTo(s.State.Clock.ElapsedTicks));
        }
        [Test] public void ClearanceSaveMigrationKeepsHistoryAndAddsAuthoredMedicalTaskAndGatePass()
        {
            var source=JObject.Parse(Json);source["mission"]=source["previousClearanceMission"].DeepClone();string oldJson=source.ToString();var old=Office(oldJson);var previous=new CampaignSaveCodec(oldJson);var current=new CampaignSaveCodec(Json);var loaded=current.Deserialize(previous.Serialize(new SavedSession(old.State,null)));
            Assert.That(loaded.Campaign.Expedition.Travel.History.Select(h=>h.EntryId),Is.EqualTo(old.State.Expedition.Travel.History.Select(h=>h.EntryId)));Assert.That(loaded.Campaign.Expedition.Travel.Field.Subjects.Count,Is.EqualTo(old.State.Expedition.Travel.Field.Subjects.Count+1));Assert.That(DialogueRules.HasRecord(loaded.Campaign,"gate-pass-01"),Is.False);current.Deserialize(current.Serialize(loaded));
            var early=Hall(oldJson);early.MoveParty("door-mainhall-to-security");early.Respond("reynolds-routine","unit-6");early.MoveParty("door-security-to-office");Assert.That(early.State.Expedition.Travel.Field.Objectives["status-lab"],Is.EqualTo("ACTIVE"));var migrated=current.Deserialize(previous.Serialize(new SavedSession(early.State,null)));foreach(var id in new[]{"status-processing","status-containment","status-lab"})Assert.That(migrated.Campaign.Expedition.Travel.Field.Objectives[id],Is.EqualTo("HIDDEN"));current.Deserialize(current.Serialize(migrated));
        }
        [Test] public void MedicalHintNamesTheAuthoredPerceptionGateAndCurrentQualifiedMember()
        {
            var source=JObject.Parse(Json);source["units"].Single(p=>(string)p["id"]=="unit-37")["perception"]=5;
            var s=Hall(source.ToString());var hint=DialogueRules.KnowledgeHint(s.State,"shared-symptom-pattern");
            Assert.That(hint,Does.Contain("Verify patient isolation and sample containment"));Assert.That(s.State.Expedition.Travel.Knowledge,Does.Not.Contain("shared-symptom-pattern"));
        }
        [Test] public void RoomCodeOpensAdjacentDoorFromProcessingSideAndReceiptSurvivesReload()
        {
            var s=Hall(Json);s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-mercenary-yes","unit-6");s.ContinueConversation();
            s.MoveParty("door-processing-to-office");
            void Work(string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
            Work("isolate-mining-power");
            var code=(FieldActionRecipe)MissionField.Requirements(s.State,"enter-code-door-mainhall-to-processing");
            Assert.That(MissionField.ActionLocal(s.State,code,s.State.Expedition.StageId),Is.True);Assert.That(MissionField.ActionLocal(s.State,code,"stage-gate-yard"),Is.False);
            Assert.That(s.State.Expedition.Travel.OpenDoors,Does.Not.Contain("door-mainhall-to-processing"));Work(code.Id);
            var codec=new CampaignSaveCodec(Json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);
            Assert.That(s.State.Expedition.Travel.OpenDoors,Does.Contain("door-mainhall-to-processing"));Assert.That(MissionField.ActionVisible(s.State,code),Is.False);s.MoveParty("door-mainhall-to-processing");Assert.That(s.State.Expedition.StageId,Is.EqualTo("stage-main-hall"));
        }
        private CampaignSession Hall(string json){var s=new CampaignSession(new CampaignState(BootstrapReader.Read(json),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");return s;}
        [Test] public void NormalRouteReturnsRecognizeTheOverseersAssignedChecksAfterReload()
        {
            var s=Hall(Json);s.MoveParty("door-mainhall-to-security");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("reynolds-start"));s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-security-entry"));foreach(var id in new[]{"status-processing","status-containment","status-lab"})Assert.That(s.State.Expedition.Travel.Field.Objectives[id],Is.EqualTo("HIDDEN"));s.Respond("mcguffin-mercenary-yes","unit-6");s.ContinueConversation();
            var codec=new CampaignSaveCodec(Json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);
            s.MoveParty("door-security-to-office");s.Respond("reynolds-return-leave","unit-6");s.MoveParty("door-mainhall-to-security");s.MoveParty("door-mainhall-to-security");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("reynolds-task-return"));s.Respond("reynolds-task-reporting","unit-6");s.MoveParty("door-security-to-office");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-task-return"));s.Respond("mcguffin-task-working","unit-6");Assert.That(s.State.Expedition.Travel.SceneId,Is.Null);
        }
        [TestCase("mcguffin-doctor-missing","unit-6")]
        [TestCase("mcguffin-processing-correct","unit-46")]
        [TestCase("mcguffin-lab-correct","unit-46")]
        public void HistoricalSpeakersKeepTheirReceiptsButCannotGiveNewSpecialistReplies(string responseId,string actor)
        {
            var source=JObject.Parse(Json);source["mission"]=source["previousUiPolishMission"].DeepClone();string oldJson=source.ToString();var oldCodec=new CampaignSaveCodec(oldJson);var codec=new CampaignSaveCodec(Json);
            var s=Hall(oldJson);
            void Work(string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
            if(responseId=="mcguffin-doctor-missing")
            {
                Work("hack-door-mainhall-to-holding");s.MoveParty("door-mainhall-to-holding");s.Engage("incident-holding-guards");while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();
                s.Talk("dialogue-holding-worker");s.Respond("holding-worker-doctor","unit-6");s.ContinueConversation();foreach(var r in s.State.Base.Care.Recipes)Work(r.Id);Work("collect-medical-sample");Work("verify-holding-containment");s.MoveParty("door-mainhall-to-holding");
            }
            else
            {
                Work("hack-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");
                if(responseId=="mcguffin-lab-correct"){Work("isolate-mining-power");Work("hack-door-processing-to-lab");s.MoveParty("door-processing-to-lab");s.StartFieldGroup("search-analysis-lab");s.AdvanceFieldWork();Work("characterize-lab-device");s.MoveParty("door-processing-to-lab");}
                s.MoveParty("door-mainhall-to-processing");
            }
            s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-mercenary-report","unit-6");
            if(responseId!="mcguffin-doctor-missing")s.Respond("mcguffin-containment-deflect","unit-46");
            if(responseId=="mcguffin-lab-correct")s.Respond("mcguffin-processing-vague","unit-46");
            string before=oldCodec.Serialize(new SavedSession(s.State,null));var strict=new CampaignSession(codec.Deserialize(before).Campaign,null);
            Assert.Throws<InvalidOperationException>(()=>strict.Respond(responseId,actor),"Historical admission must not grant a new reply.");
            s.Respond(responseId,actor);string oldSave=oldCodec.Serialize(new SavedSession(s.State,null));
            var loaded=codec.Deserialize(oldSave);string migrated=codec.Serialize(loaded);var again=codec.Deserialize(migrated);
            Assert.That(JToken.DeepEquals(JObject.Parse(oldSave)["expedition"]["travel"]["history"],JObject.Parse(migrated)["expedition"]["travel"]["history"]),Is.True,"Keep the real speaker, tick and response receipts unchanged.");
            Assert.That(again.Campaign.Expedition.Travel.Knowledge,Is.EquivalentTo(s.State.Expedition.Travel.Knowledge));
            Assert.That(again.Campaign.Expedition.Travel.Npcs.Single(n=>n.Id=="mcguffin-01").Suspicion,Is.EqualTo(s.State.Expedition.Travel.Npcs.Single(n=>n.Id=="mcguffin-01").Suspicion));
            var changed=JObject.Parse(Json);changed["mission"]["travel"]["conversations"].SelectMany(c=>c["nodes"]).SelectMany(n=>n["responses"]).Single(r=>(string)r["id"]==responseId)["text"]="Changed response content";
            Assert.Throws<InvalidOperationException>(()=>new CampaignSaveCodec(changed.ToString()).Deserialize(oldSave),"Changed content cannot inherit the old speaker exception.");
            var invalid=JObject.Parse(migrated);invalid["expedition"]["travel"]["history"].Last()["actorId"]="unknown-unit";
            Assert.Throws<InvalidOperationException>(()=>codec.Deserialize(invalid.ToString()),"Historical speakers must still belong to the party.");
        }
        [TestCase(false)][TestCase(true)] public void MedicalInvestigationProducesBothLockedOverseerFactsThroughRealWorkAndReload(bool workerAlreadyVisited)
        {
            var s=Hall(Json);
            void Work(string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
            Work("hack-door-mainhall-to-holding");s.MoveParty("door-mainhall-to-holding");
            s.Engage("incident-holding-guards");while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("shared-symptom-pattern"));
            var containment=(FieldActionRecipe)MissionField.Requirements(s.State,"verify-holding-containment");
            Assert.That(MissionField.ActionBlocker(s.State,containment),Is.EqualTo("PREPARATION_REQUIRED"));
            s.Talk("dialogue-holding-worker");
            if(workerAlreadyVisited){s.Respond("holding-worker-leave","unit-6");Work("inquire-holding-doctor");}
            else{s.Respond("holding-worker-doctor","unit-6");s.ContinueConversation();}
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("doctor-missing"));
            foreach(var recipe in s.State.Base.Care.Recipes)Work(recipe.Id);
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Not.Contain("contamination-contained"),"Stabilization alone is not containment.");
            Work("collect-medical-sample");Work("verify-holding-containment");
            var codec=new CampaignSaveCodec(Json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);
            Assert.That(MissionField.InstanceValue(s.State,"medical-sample-source-01","containmentEstablished"),Is.EqualTo("true"));
            var replies=s.State.Base.Mission.Travel.Conversations.Where(c=>c.Id=="dialogue-mcguffin-cover").SelectMany(c=>c.Nodes).SelectMany(n=>n.Responses).Where(r=>r.Requirements.Knowledge.Contains("contamination-contained")||r.Requirements.Knowledge.Contains("doctor-missing")).ToArray();
            Assert.That(replies,Is.Not.Empty);foreach(var reply in replies)Assert.That(MissionTravel.EligibleActors(s.State,reply),Is.Not.Empty,reply.Id);
            Work("small-talk-worker-holding");s.MoveParty("door-stage-hidden-store");Work("inspect-hidden-store-weapon");
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("hidden-store-item-identified"));
            s.MoveParty("door-stage-hidden-store");s.MoveParty("door-mainhall-to-holding");Work("hack-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");
            Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("processing-fault-known"));
        }
        [TestCase(0,0)][TestCase(100,90)]
        public void EveryOverseerResponseAndForwardNodeSurvivesReloadAndReachesAuthoredOutcome(int suspicion,int hostility)
        {
            var source=JObject.Parse(Json);var scene=source["mission"]["travel"]["conversations"].Single(c=>(string)c["id"]=="dialogue-mcguffin-cover");
            var knowledge=scene["nodes"].SelectMany(n=>n["responses"]).SelectMany(r=>r["requirements"]["Knowledge"]).Select(k=>(string)k).Append("lab-device-characterized");
            source["mission"]["travel"]["startingKnowledge"]=new JArray(source["mission"]["travel"]["startingKnowledge"].Values<string>().Concat(knowledge).Distinct());
            var npc=source["mission"]["travel"]["npcs"].Single(n=>(string)n["id"]=="mcguffin-01");npc["suspicion"]=suspicion;npc["hostility"]=hostility;
            string json=source.ToString();var codec=new CampaignSaveCodec(json);var s=Hall(json);
            void Work(string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
            Work("hack-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");Work("hack-door-processing-to-lab");s.MoveParty("door-processing-to-lab");Work("create-lab-report");s.MoveParty("door-processing-to-lab");s.MoveParty("door-mainhall-to-processing");s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");
            var pending=new Queue<CampaignState>();pending.Enqueue(s.State);var seen=new HashSet<string>();var responses=new HashSet<string>();var nodes=new HashSet<string>();var savedNodes=new HashSet<string>();int endings=0;
            while(pending.Count>0){var state=pending.Dequeue();var t=state.Expedition.Travel;var n=state.Base.Mission.Travel.Conversations.Single(c=>c.Id==t.SceneId).Nodes.Single(n=>n.Id==t.NodeId);var actor=t.Npcs.Single(n=>n.Id=="mcguffin-01");string key=n.Id+"/"+actor.Suspicion+"/"+actor.Hostility+"/"+DialogueRules.HasRecord(state,"lab-report-01");if(!seen.Add(key))continue;Assert.That(seen.Count,Is.LessThan(600));nodes.Add(n.Id);
                void Queue(CampaignSession next){var restored=next.State;var boundary=restored.Expedition.Travel.NodeId??"finished";if((boundary=="mcguffin-report-suspicious"||boundary=="mcguffin-confrontation"||boundary=="finished")&&savedNodes.Add(boundary))restored=codec.Deserialize(codec.Serialize(new SavedSession(next.State,null))).Campaign;if(restored.Expedition.Travel.SceneId==null){endings++;return;}pending.Enqueue(restored);}
                if(n.End||n.NextNodeId!=null){var next=new CampaignSession(state,null);next.ContinueConversation();Queue(next);continue;}
                Assert.That(n.Branch,Is.Null,"Branches must resolve before presentation.");Assert.That(n.Responses.Any(r=>MissionTravel.EligibleActors(state,r).Any()),Is.True,n.Id+" has no usable response");
                foreach(var r in n.Responses){var id=MissionTravel.EligibleActors(state,r).FirstOrDefault();if(id==null)continue;responses.Add(r.Id);var next=new CampaignSession(state,null);next.Respond(r.Id,id);Queue(next);}
            }
            var expected=scene["nodes"].Where(n=>!new[]{"mcguffin-processing-entry","mcguffin-task-return"}.Contains((string)n["id"])).SelectMany(n=>n["responses"]).Select(r=>(string)r["id"]);Assert.That(responses,Is.SupersetOf(expected));Assert.That(nodes,Does.Contain("mcguffin-report-suspicious"));Assert.That(endings,Is.GreaterThan(0));
        }
        [Test] public void HistoricalSingleCacheLabelMigrationDoesNotAdmitOtherCargoChanges()
        {
            var source=JObject.Parse(Json);source["missionCargo"]=source["previousMaterialLegacyCargo"].DeepClone();source["cargoProcessing"]=source["previousUnpackingProcessing"].DeepClone();
            string Save(JObject data){string json=data.ToString();var state=new CampaignState(BootstrapReader.Read(json),new RandomState(1,1));var record=JObject.Parse(new CampaignSaveCodec(json).Serialize(new SavedSession(state,null)));record["schemaVersion"]=30;foreach(var key in new[]{"archivedCargoSupply","completedWork","missionReferences","baseDoors"})record.Property(key)?.Remove();return record.ToString();}
            var codec=new CampaignSaveCodec(Json);var loaded=codec.Deserialize(Save(source));Assert.That(loaded.Campaign.Cargo,Is.Empty);Assert.That(loaded.Campaign.Base.Cargo.Items.Single(i=>i.Id=="equipment-crate-01").ReceivingName,Is.EqualTo("Material cache"));source["missionCargo"]["items"][0]["item"]["storage"]["handlingCost"]=2;Assert.Throws<FormatException>(()=>codec.Deserialize(Save(source)),"Only exact historical label metadata may migrate.");
        }
        [TestCase(false)][TestCase(true)]
        public void ReturningCheckpointOffersAuthoredCoverVariantAndClearsPeacefulEvacuation(bool coverBlown)
        {
            var source=JObject.Parse(Json);if(coverBlown)source["mission"]["travel"]["npcs"].Single(n=>(string)n["id"]=="mcguffin-01")["disposition"]="HOSTILE";
            string json=source.ToString();var s=Hall(json);
            void Work(string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
            Work("hack-door-mainhall-to-holding");s.MoveParty("door-mainhall-to-holding");s.Talk("dialogue-operative");s.Respond("operative-ready","unit-6");
            foreach(var recipe in s.State.Base.Care.Recipes){Work(recipe.Id);if(MissionCombat.Active(s.State)!=null)while(MissionCombat.Active(s.State)!=null)s.AdvanceCombatRound();}
            s.MoveParty("door-mainhall-to-holding");s.MoveParty("door-yard-to-mainhall");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo(coverBlown?"yard-return-challenge":"yard-return-routine"));
            s.Respond(coverBlown?"yard-clear-diplomat-1":"yard-clear-diplomat-0","unit-46");Assert.That(DialogueRules.SocialPassage(s.State,"stage-outer-yard"),Is.True);Assert.That(MissionCombat.GuardsClear(s.State,"stage-outer-yard"),Is.False,"Social clearance must not kill neutral guards.");
            var codec=new CampaignSaveCodec(json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);s.MoveParty("door-yard-to-mainhall");s.MoveParty("door-mainhall-to-holding");Assert.That(MissionRescue.CanDepart(s.State),Is.True);Work("extract-operative");s.MoveParty("door-mainhall-to-holding");s.MoveParty("door-yard-to-mainhall");s.MoveParty("door-gate-to-yard");s.RedialGate();s.ExtractMission();Assert.That(s.State.Expedition.Travel.Field.Subjects.Single(x=>x.Id=="operative-01").Evacuation,Is.EqualTo("EXTRACTED"));
        }
        [TestCase("previousHudContactsMission",36)][TestCase("previousUiPolishMission",36)][TestCase("previousOfficeMission",35)][TestCase("previousMedicalMission",36)] public void ExactHistoricalMissionAndCargoLabelsMigrateWithoutInventingDialogueReceipts(string priorMission,int schema)
        {
            var source=JObject.Parse(Json);source["mission"]=source[priorMission].DeepClone();if(schema<36)source["missionCargo"]=source["previousMaterialCargo"].DeepClone();string oldJson=source.ToString();var s=Hall(oldJson);var oldCodec=new CampaignSaveCodec(oldJson);var record=JObject.Parse(oldCodec.Serialize(new SavedSession(s.State,null)));record["schemaVersion"]=schema;var loaded=new CampaignSaveCodec(Json).Deserialize(record.ToString());Assert.That(loaded.Campaign.Expedition.Travel.History.Select(l=>l.EntryId),Is.EqualTo(s.State.Expedition.Travel.History.Select(l=>l.EntryId)));Assert.That(loaded.Campaign.Clock.ElapsedTicks,Is.EqualTo(s.State.Clock.ElapsedTicks));Assert.That(loaded.Campaign.Expedition.Travel.StartedConversations,Does.Not.Contain("dialogue-mcguffin-cover"));s=new CampaignSession(loaded.Campaign,null);s.MoveParty("door-mainhall-to-security");Assert.That(s.State.Expedition.Travel.SceneId,Is.EqualTo("dialogue-reynolds"));
        }
        [Test] public void SecurityOfficeAndReturnUseAuthoredVariantsAndSaveKnowledgeWithoutTimeCost()
        {
            var s=Hall(Json);s.MoveParty("door-mainhall-to-security");Assert.That(s.State.Expedition.Travel.SceneId,Is.EqualTo("dialogue-reynolds"));long tick=s.State.Clock.ElapsedTicks;s.Respond("reynolds-routine","unit-6");Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("security-office-door-code-known"));Assert.That(s.State.Clock.ElapsedTicks,Is.EqualTo(tick));
            s.MoveParty("door-security-to-office");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-security-entry"));foreach(var id in new[]{"status-processing","status-containment","status-lab"})Assert.That(s.State.Expedition.Travel.Field.Objectives[id],Is.EqualTo("HIDDEN"));s.Respond("mcguffin-mercenary-yes","unit-6");s.ContinueConversation();Assert.That(s.State.Expedition.Travel.Knowledge,Does.Contain("facility-room-codes-known"));
            var codec=new CampaignSaveCodec(Json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);s.MoveParty("door-security-to-office");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("reynolds-return"));s.Respond("reynolds-return-leave","unit-6");Assert.That(s.State.Expedition.Travel.SceneId,Is.Null);
        }
        [Test] public void AuthoredHostilityStartsCombatAndPurgeDelaySurvivesSaveLoad()
        {
            var source=JObject.Parse(Json);var scene=source["mission"]["travel"]["conversations"].Single(c=>(string)c["id"]=="dialogue-mcguffin-cover");scene["startNodeId"]="mcguffin-confrontation";scene["rules"]["Variants"]=new JArray();var npc=source["mission"]["travel"]["npcs"].Single(n=>(string)n["id"]=="mcguffin-01");npc["suspicion"]=100;npc["hostility"]=90;string json=source.ToString();var s=Hall(json);s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-confront-soldier","unit-6");Assert.That(s.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-hostile"));Assert.That(MissionField.InstanceValue(s.State,"evidence-archive-01","evidenceState"),Is.EqualTo("PURGING"));
            var codec=new CampaignSaveCodec(json);s=new CampaignSession(codec.Deserialize(codec.Serialize(new SavedSession(s.State,null))).Campaign,null);Assert.That(MissionField.InstanceValue(s.State,"evidence-archive-01","evidenceState"),Is.EqualTo("PURGING"));s.ContinueConversation();Assert.That(MissionCombat.Active(s.State)?.IncidentId,Is.EqualTo("incident-office-guards"));for(int i=0;i<100&&MissionCombat.Active(s.State)!=null;i++)s.AdvanceCombatRound();Assert.That(MissionField.InstanceValue(s.State,"evidence-archive-01","evidenceState"),Is.EqualTo("DESTROYED"));
        }
    }
}
