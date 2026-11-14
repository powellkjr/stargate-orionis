using System;
using System.Collections.Generic;
using System.Linq;
using Orionis.Application;
using Orionis.Domain;
using UnityEngine;

namespace Orionis.Presentation
{
    public enum MissionRoomOperation { Field, Group, Move, Talk, Response, Continue, Engage, Disengage, Maintain, Close, Redial, Extract, InspectCache }
    public sealed class MissionRoomAction
    {
        public string Id,Target,Title,Kind,Argument,Blocker;public Vector2 Direction;
        public MissionRoomOperation Operation;
        public FieldRequirements Recipe;
        public ConversationResponse Response;
        public bool IsWork=>Operation==MissionRoomOperation.Field||Operation==MissionRoomOperation.Group;
        public IEnumerable<string> Actors(CampaignState s)
        {
            foreach(var unit in s.Expedition.Party)
                if(Recipe==null||MissionField.ProfessionTier(s,unit.UnitId,Recipe.Profession)>=Recipe.MinimumTier&&unit.Perception>=Recipe.MinimumPerception)
                    if(Response?.Profession==null||MissionField.ProfessionTier(s,unit.UnitId,Response.Profession)>=Response.MinimumTier)yield return unit.UnitId;
        }
        public string ActorBlocker(CampaignState s,string actor)
        {
            if(!MissionCombat.CanAct(s,actor))return "Unit is incapacitated.";
            if(Recipe is FieldActionRecipe action)
            {
                var code=MissionField.ActionBlocker(s,action);
                if(code=="KNOWLEDGE_REQUIRED")return "Investigate first: "+string.Join(", ",action.RequiresKnowledge.Where(k=>!s.Expedition.Travel.Knowledge.Contains(k)).Select(k=>DialogueRules.KnowledgeHint(s,k)))+".";
                if(code=="PREPARATION_REQUIRED")return Preparation(s,action.Condition);
            }
            if(Response!=null&&DialogueRules.RequirementBlocker(s,Response) is string missing)return missing;
            if(Blocker!=null)return Blocker;
            if(Recipe!=null&&!MissionField.Candidates(s,Recipe).Any(c=>c.ActorId==actor))
            {
                var member=s.Expedition.Party.Single(m=>m.UnitId==actor);
                if(MissionField.ProfessionTier(s,actor,Recipe.Profession)<Recipe.MinimumTier||member.Perception<Recipe.MinimumPerception)return "Requires "+Recipe.Profession+" "+Recipe.MinimumTier+" / PER "+Recipe.MinimumPerception+"; this Unit has PER "+member.Perception+".";
                return "Needs an equipped, undamaged "+Recipe.Service+" with "+Recipe.ChargeCost+" charge(s).";
            }
            if(Response!=null&&!MissionTravel.EligibleActors(s,Response).Contains(actor))return "This Unit does not meet this response's requirements.";
            return null;
        }
        private static string Preparation(CampaignState s,FieldValueCondition c)
        {
            if(c.Kind=="ALL"||c.Kind=="ANY")return string.Join(c.Kind=="ALL"?" ":" Or: ",c.Conditions.Where(x=>!MissionField.Matches(s,x)).Select(x=>Preparation(s,x)));
            if(c.Kind=="KNOWLEDGE_PRESENT")return "Investigate "+c.InstanceId.Replace('-',' ')+" first.";
            var producer=s.Base.Mission.Travel.Field.Actions.FirstOrDefault(a=>a.Effects.Any(e=>e.InstanceId==c.InstanceId&&e.Field==c.Field&&(e.Type=="SET_ITEM_STATE"?e.StateValue:e.Value?"true":"false")==c.Value));
            if(producer!=null)return "First: "+producer.Label+" ("+producer.Profession+" "+producer.MinimumTier+")."+(c.Value=="WRECKAGE"?" Hacking preserves the intact hardware; this recovery collects wreckage. Archive evidence is collected separately.":"");
            var label=s.Base.Mission.Travel.Field.Subjects.FirstOrDefault(x=>x.Id==c.InstanceId)?.Label??c.InstanceId.Replace('-',' ');
            return "Requires "+label+" / "+(c.Field??c.Kind).Replace('_',' ').ToLowerInvariant()+" = "+c.Value+".";
        }
        public string Description(CampaignState s,string actor,int reference,string targetName)
        {
            string explanation=Operation==MissionRoomOperation.Response?Response.Text:Operation==MissionRoomOperation.Group?"Search the room in parallel, one available Unit per authored station.":Operation==MissionRoomOperation.Move?"Move the party through this doorway.":Operation==MissionRoomOperation.Talk?"Start a conversation with this person.":Operation==MissionRoomOperation.Engage?"Begin this encounter. Combat plays automatically after confirmation.":Operation==MissionRoomOperation.Disengage?"End the current encounter and preserve damage.":Operation==MissionRoomOperation.Extract?"Open the extraction review for the party and marked items.":Operation==MissionRoomOperation.Redial?"Reconnect the Gate to SGC before extraction.":Operation==MissionRoomOperation.Maintain?"Keep the connection to SGC open.":Operation==MissionRoomOperation.Close?"Release the Gate connection.":Kind=="SECURE"?"Restrain this downed or surrendered person. They remain secured at this location.":Kind=="STABILIZE"?"Treat and stabilize this patient using the equipped medical Tool.":Kind=="SEND_TO_GATE"?"Send the operative along the secure route to the Gate.":Title.StartsWith("Mark")?"Mark this object for extraction. It remains at its source until extraction.":Kind=="HACK"?"Use the equipped Tool to unlock "+targetName+".":Kind=="INSPECT"||Operation==MissionRoomOperation.InspectCache?"Inspect this target and record the available findings.":"Perform this local action on the referenced target.";
            var unit=s.Base.Units.Single(u=>u.Id==actor);string requirements=Recipe==null?"Party action":Recipe.Profession+" "+Recipe.MinimumTier+" / "+(Recipe.Service??"no Tool")+" / "+Recipe.ChargeCost+" charge(s) / "+Recipe.Ticks*3+" min";
            if(Operation==MissionRoomOperation.Group){var group=s.Base.Mission.Travel.Field.Workflows.Groups.Single(g=>g.Id==Argument);requirements="Parallel party search / "+group.RecipeIds.Max(id=>MissionField.Requirements(s,id).Ticks)*3+" min / no Tool";}
            else if(Operation==MissionRoomOperation.Move)requirements="Party movement / 3 min";
            else if(Operation==MissionRoomOperation.Redial)requirements="Redial SGC / "+s.Base.Mission.RedialTicks*3+" min";
            else if(Operation==MissionRoomOperation.Talk||Operation==MissionRoomOperation.Response)requirements="Conversation / no time or charges";
            else if(Operation==MissionRoomOperation.Engage||Operation==MissionRoomOperation.Disengage)requirements="Encounter / 3 min when the encounter ends";
            return reference+": "+MissionPartyDock.Skill(this)+" — "+targetName+"\n"+explanation+"\n"+unit.Name+" / "+requirements+(ActorBlocker(s,actor) is string reason?" / "+reason:"");
        }
    }
    public sealed class MissionRoomTarget
    {public string Id,Label;public int Number;public Vector2 Point;}

    // Projection only. Admission/execution remains in the existing domain APIs.
    public static class MissionRoomActions
    {
        public static List<MissionRoomAction> Build(CampaignState s,string selectedResponse=null)
        {
            var e=s.Expedition;var t=e.Travel;var d=s.Base.Mission.Travel;var list=new List<MissionRoomAction>();
            var catalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");
            void Add(MissionRoomAction a)
            {
                var placement=catalog?.actions?.FirstOrDefault(p=>p.id==a.Recipe?.Id);a.Target=a.Target??Empty(placement?.transition)??Empty(placement?.target)??"room";a.Kind=a.Kind??(a.Recipe is FieldActionRecipe r&&r.Effects.Any(e=>e.Field=="combatState"&&e.StateValue=="CAPTURED")?"SECURE":Empty(placement?.kind)??"INTERACT");
                list.Add(a);
            }
            string unsafeRoom=MissionCombat.HostilesPresent(s)?"Clear hostile guards first.":null;
            if(MissionCombat.Active(s)!=null){Add(new MissionRoomAction{Id="Disengage combat",Title="Disengage",Operation=MissionRoomOperation.Disengage,Kind="CANCEL"});return list;}
            if(t.SceneId!=null)
            {
                var scene=d.Conversations.Single(c=>c.Id==t.SceneId);var node=scene.Nodes.Single(n=>n.Id==t.NodeId);
                if(!DialogueRules.SpeakerPresent(s,scene)){Add(new MissionRoomAction{Id="close-unavailable-conversation",Title="Close conversation",Kind="CANCEL",Target="room",Operation=MissionRoomOperation.Continue});return list;}
                if(node.End||node.NextNodeId!=null){Add(new MissionRoomAction{Id="continue-conversation",Title="Continue",Kind="TALK",Target=scene.NpcId,Operation=MissionRoomOperation.Continue});return list;}
                int number=0;foreach(var r in node.Responses)Add(new MissionRoomAction{Id="response-"+r.Id,Title="Reply "+(++number),Kind="TALK",Target=scene.NpcId,Response=r,Operation=MissionRoomOperation.Response,Argument=r.Id});return list;
            }
            if(e.GateChoicePending){Add(new MissionRoomAction{Id="Maintain Gate",Title="Keep open",Kind="KEEP_OPEN",Target="gate-01",Operation=MissionRoomOperation.Maintain});Add(new MissionRoomAction{Id="Close Gate",Title="Close",Kind="CLOSE_GATE",Target="gate-01",Operation=MissionRoomOperation.Close});return list;}
            foreach(var door in d.Transitions.Where(x=>x.Destination(e.StageId)!=null&&MissionTravel.DoorVisible(s,x)))
            {
                bool locked=door.InitialState=="LOCKED"&&!t.OpenDoors.Contains(door.Id);
                if(locked){var r=d.Field.DoorRecipes.SingleOrDefault(x=>x.DoorId==door.Id);if(r!=null)Add(new MissionRoomAction{Id="hack-"+r.Id,Argument=r.Id,Target=door.Id,Title="Hack",Kind="HACK",Recipe=r,Operation=MissionRoomOperation.Field,Blocker=unsafeRoom});}
                else {var anchor=KeyedMissionLocations.Door(s,door.Id);string side=anchor.From==e.StageId?anchor.FromDirection:anchor.ToDirection;var direction=side=="NORTH"?Vector2.down:side=="SOUTH"?Vector2.up:side=="WEST"?Vector2.left:Vector2.right;Add(new MissionRoomAction{Id="move-"+door.Id,Argument=door.Id,Target=door.Id,Title="Move",Kind="MOVE",Operation=MissionRoomOperation.Move,Direction=direction});}
            }
            foreach(var scene in d.Conversations.Where(c=>c.StageId==e.StageId&&c.FirstVisit==0&&DialogueRules.SpeakerPresent(s,c)&&(c.Rules.Repeat||!t.StartedConversations.Contains(c.Id))&&DialogueRules.SceneAllows(t,c)&&(d.Npcs.Any(n=>n.Id==c.NpcId)||t.Field.Subjects.Any(x=>x.Id==c.NpcId&&x.Detection=="LOCATED"))).GroupBy(c=>c.NpcId).Select(g=>g.OrderByDescending(c=>c.Rules.EvacInstance!=null).ThenByDescending(c=>c.Rules.Knowledge.Length).First()))Add(new MissionRoomAction{Id="talk-"+scene.Id,Argument=scene.Id,Title="Talk",Kind="TALK",Target=scene.NpcId,Operation=MissionRoomOperation.Talk,Blocker=unsafeRoom});
            foreach(var fight in s.Base.Combat?.Encounters.Where(f=>f.StageId==e.StageId)??Enumerable.Empty<GuardEncounter>())if(!MissionCombat.GuardsClear(s,e.StageId))Add(new MissionRoomAction{Id="engage-"+fight.Id,Argument=fight.Id,Title="Engage",Kind="ENGAGE",Target=fight.Participants.FirstOrDefault()?.Id,Operation=MissionRoomOperation.Engage});
            foreach(var r in s.Base.Care?.Recipes.Where(r=>r.StageId==e.StageId&&!MissionCare.Completed(s,r.Id))??Enumerable.Empty<CareRecipe>())Add(new MissionRoomAction{Id="care-"+r.Id,Argument=r.Id,Title="Stabilize",Kind="STABILIZE",Target=r.SubjectId,Recipe=r.Requirements,Operation=MissionRoomOperation.Field,Blocker=unsafeRoom});
            if(s.Base.Rescue?.StageId==e.StageId&&!t.Field.Completed.Any(w=>w.RecipeId==s.Base.Rescue.Requirements.Id))Add(new MissionRoomAction{Id="Send operative to Gate",Argument=s.Base.Rescue.Requirements.Id,Title="Send to Gate",Kind="SEND_TO_GATE",Target=s.Base.Rescue.SubjectId,Recipe=s.Base.Rescue.Requirements,Operation=MissionRoomOperation.Field,Blocker=unsafeRoom??(MissionRescue.CanDepart(s)?null:"Needs contact, medical care and a secure route.")});
            if(s.Base.Cargo?.StageId==e.StageId&&!RecoveredCargo.Revealed(s))Add(new MissionRoomAction{Id="Reveal equipment cache",Argument=s.Base.Cargo.Reveal.Id,Title="Ask about equipment",Kind="INQUIRE",Recipe=s.Base.Cargo.Reveal,Operation=MissionRoomOperation.Field,Blocker=unsafeRoom});
            foreach(var group in d.Field.Workflows.Groups.Where(g=>g.StageId==e.StageId&&!MissionField.GroupCompleted(s,g.Id)))Add(new MissionRoomAction{Id="group-"+group.Id,Argument=group.Id,Title="Search room",Kind="SEARCH",Target="room",Operation=MissionRoomOperation.Group,Blocker=unsafeRoom});
            foreach(var action in d.Field.Actions.Concat(s.Base.Cargo?.Caches.Select(c=>c.Recipe).OfType<FieldActionRecipe>()??Enumerable.Empty<FieldActionRecipe>()).GroupBy(a=>a.Id).Select(g=>g.First()).Where(a=>MissionField.ActionLocal(s,a,e.StageId)&&a.WorkGroupId==null&&MissionField.ActionVisible(s,a)&&!t.Field.Completed.Any(w=>w.RecipeId==a.Id)))Add(new MissionRoomAction{Id="action-"+action.Id,Argument=action.Id,Title=MissionTravelPanel.ActionLabel(s,action),Target=action.SubjectId??action.Effects.FirstOrDefault(e=>e.Type=="OPEN_TRANSITION")?.InstanceId,Recipe=action,Operation=MissionRoomOperation.Field,Blocker=(action.CombatAction?null:unsafeRoom)??Reason(MissionField.ActionBlocker(s,action))});
            if(s.Base.ResourceProcessing?.StageId==e.StageId)
            {
                var item=s.Cargo.SingleOrDefault(i=>ResourceCargo.IsPrimary(s,i));
                if(item==null||item.FieldStageId!=null&&!ResourceCargo.Known(s,item,"CONVERSION"))
                {
                    var next=s.Base.ResourceProcessing.Bubbles.FirstOrDefault(b=>item==null||!item.ResourceWork.Committed.Contains(s.Base.ResourceProcessing.Bubbles.ToList().IndexOf(b)));
                    if(next!=null&&next.OutputWeight==0)Add(new MissionRoomAction{Id="inspect-resource-cache",Title="Inspect cache",Kind="INSPECT",Target=s.Base.ResourceProcessing.InstanceId,Recipe=new FieldRequirements(next.Id,next.Profession,next.MinimumTier,0,next.ToolService,0,next.DurationTicks),Operation=MissionRoomOperation.InspectCache,Blocker=unsafeRoom});
                }
            }
            if(e.StageId==s.Base.Mission.GateStageId)Add(new MissionRoomAction{Id=e.GateOpen?"Extract to SGC":"Redial Gate",Title=e.GateOpen?"Extract":"Redial",Kind=e.GateOpen?"EXTRACT":"REDIAL",Target="gate-01",Operation=e.GateOpen?MissionRoomOperation.Extract:MissionRoomOperation.Redial,Blocker=e.GateOpen?MissionRescue.ExtractionBlocker(s):null});
            return list;
        }
        private static string Empty(string value)=>string.IsNullOrWhiteSpace(value)?null:value;
        private static string Reason(string value)=>value==null?null:value=="KNOWLEDGE_REQUIRED"?"Required subject Knowledge is missing.":value=="PREPARATION_REQUIRED"?"Complete the required preparation first.":"Action unavailable: "+value;
        public static string WorkTarget(CampaignState state,string recipeId)
        {
            var recipe=MissionField.Requirements(state,recipeId) as FieldActionRecipe;
            if(!string.IsNullOrEmpty(recipe?.SubjectId))return recipe.SubjectId;
            var catalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");
            var placement=catalog?.actions?.FirstOrDefault(action=>action.id==recipeId);
            return Empty(placement?.transition)??Empty(placement?.target);
        }
        public static List<MissionRoomTarget> Targets(CampaignState s,IEnumerable<MissionRoomAction> actions)
        {
            var e=s.Expedition;var d=s.Base.Mission.Travel;var footprint=s.Base.MissionMap.Stages.Single(f=>f.Id==e.StageId);var center=new Vector2((float)footprint.Cells.Average(c=>c.X)+.5f,(float)footprint.Cells.Average(c=>c.Y)+.5f);
            var targets=new Dictionary<string,MissionRoomTarget>();targets["room"]=new MissionRoomTarget{Id="room",Label="Room",Number=0,Point=new Vector2(footprint.Cells.Min(c=>c.X)+.5f,footprint.Cells.Min(c=>c.Y)+.15f)};
            var supported=new HashSet<string>(actions.Select(a=>a.Target));
            foreach(var actor in OffworldSceneActors.Visible(s).Where(a=>supported.Contains(a.id)))targets[actor.id]=new MissionRoomTarget{Id=actor.id,Label=actor.label,Point=string.IsNullOrWhiteSpace(actor.profile)?KeyedMissionLocations.ObjectPoint(s,actor.id,actor.point):KeyedMissionLocations.ActorPoint(s,actor.id,actor.point)};
            foreach(var door in d.Transitions.Where(t=>t.Destination(e.StageId)!=null&&MissionTravel.DoorVisible(s,t)&&supported.Contains(t.Id)))
            {
                var other=s.Base.MissionMap.Stages.Single(f=>f.Id==door.Destination(e.StageId));var name=d.Stages.Single(f=>f.Id==other.Id);var anchor=KeyedMissionLocations.Door(s,door.Id);var point=new Vector2((anchor.FromCell.X+anchor.ToCell.X+1)*.5f,(anchor.FromCell.Y+anchor.ToCell.Y+1)*.5f);targets[door.Id]=new MissionRoomTarget{Id=door.Id,Label="Door: "+(name.Known||e.Travel.Visits.ContainsKey(name.Id)?name.Name:"Unexplored area"),Point=point};
            }
            foreach(var action in actions.Where(a=>!targets.ContainsKey(a.Target)))
            {
                var subject=e.Travel.Field.Subjects.SingleOrDefault(x=>x.Id==action.Target);var npc=e.Travel.Npcs.SingleOrDefault(n=>n.Id==action.Target);
                if(subject?.Detection=="HIDDEN"&&npc==null)continue;
                var furniture=KeyedMissionLocations.Find(s,action.Target);
                if(furniture!=null)
                {
                    var placement=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog")?.sceneActors.FirstOrDefault(actor=>actor.id==action.Target&&actor.stage==e.StageId);
                    if(!OffworldSceneActors.IsVisible(s,e.StageId,action.Target,placement))continue;
                }
                targets[action.Target]=new MissionRoomTarget{Id=action.Target,Label=npc?.Label??subject?.Label??action.Title,Point=KeyedMissionLocations.ObjectPoint(s,action.Target,center)};
            }
            foreach(var target in targets.Values.Where(t=>!t.Id.StartsWith("door-")))
                if(d.Field.Workflows.InitialStates.TryGetValue(target.Id,out var initial)&&initial.ContainsKey("locked"))target.Label+=" / "+(MissionField.InstanceValue(s,target.Id,"locked")=="true"?"locked":"unlocked");
            int number=1;foreach(var target in targets.Values.Where(t=>t.Id!="room").OrderBy(t=>t.Id.StartsWith("door-")?1:0).ThenBy(t=>t.Id,StringComparer.Ordinal))target.Number=number++;
            if(!supported.Contains("room"))targets.Remove("room");
            return targets.Values.OrderBy(t=>t.Number).ToList();
        }
        public static void Number(CampaignSession session,IEnumerable<MissionRoomTarget> targets)
        {
            string key=session.State.Expedition.MissionId+"/"+session.State.Expedition.StartedTick+"/"+session.State.Expedition.StageId;
            if(!session.MissionReferences.TryGetValue(key,out var ledger))session.MissionReferences[key]=ledger=new Dictionary<string,int>{{"room",0}};
            foreach(var target in targets.OrderBy(t=>t.Number)){if(!ledger.TryGetValue(target.Id,out int value)){value=ledger.Values.Max()+1;ledger[target.Id]=value;}target.Number=value;}
        }
        public static void Begin(CampaignSession s,MissionRoomAction action,string actor)
        {
            if(action.ActorBlocker(s.State,actor)!=null)throw new InvalidOperationException(action.ActorBlocker(s.State,actor));
            if(action.Operation==MissionRoomOperation.Field){var candidate=MissionField.Candidates(s.State,action.Recipe).First(c=>c.ActorId==actor);s.StartFieldWork(action.Argument,actor,candidate.ToolId);}
            else if(action.Operation==MissionRoomOperation.Group)s.StartFieldGroup(action.Argument);
        }
        public static void Commit(CampaignSession s,MissionRoomAction action,string actor,Transform modalParent)
        {
            if(action.ActorBlocker(s.State,actor)!=null)throw new InvalidOperationException(action.ActorBlocker(s.State,actor));
            switch(action.Operation)
            {
                case MissionRoomOperation.Field:case MissionRoomOperation.Group:s.AdvanceFieldWork();break;
                case MissionRoomOperation.Move:s.MoveParty(action.Argument);break;
                case MissionRoomOperation.Talk:s.Talk(action.Argument);break;
                case MissionRoomOperation.Response:s.Respond(action.Argument,actor);break;
                case MissionRoomOperation.Continue:s.ContinueConversation();break;
                case MissionRoomOperation.Engage:s.Engage(action.Argument);break;
                case MissionRoomOperation.Disengage:s.DisengageCombat();break;
                case MissionRoomOperation.Maintain:s.ChooseGate(true);break;
                case MissionRoomOperation.Close:s.ChooseGate(false);break;
                case MissionRoomOperation.Redial:s.RedialGate();break;
                case MissionRoomOperation.Extract:MissionExtractionPanel.Open(modalParent,s);break;
                case MissionRoomOperation.InspectCache:s.InspectResourceCache(actor);break;
            }
        }
    }
}
