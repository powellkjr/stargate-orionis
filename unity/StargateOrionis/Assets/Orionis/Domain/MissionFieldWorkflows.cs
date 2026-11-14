using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class FieldValueCondition{public string Kind,InstanceId,Field,Value;public FieldValueCondition[] Conditions=Array.Empty<FieldValueCondition>();}
    public sealed class FieldAssignment{public string RecipeId,ActorId;}
    public sealed class FieldWorkGroup{public string Id,StageId,Label;public string[] RecipeIds;public ConversationEffect[] Effects;}
    public sealed class FieldRecord{public string Id,Label;}
    public sealed class FieldWorkflows
    {public DialogueEventBinding[] DialogueEvents=Array.Empty<DialogueEventBinding>();public FieldWorkGroup[] Groups=Array.Empty<FieldWorkGroup>();public Dictionary<string,Dictionary<string,string>> InitialStates=new Dictionary<string,Dictionary<string,string>>();public FieldRecord[] Records=Array.Empty<FieldRecord>();public FieldRecord[] Discoveries=Array.Empty<FieldRecord>();}
    public static partial class MissionField
    {
        public static bool ActionVisible(CampaignState s,FieldActionRecipe action)=>action.HiddenUntilKnowledge.All(s.Expedition.Travel.Knowledge.Contains)&&!AccessResolved(s,action)&&CombatContextVisible(s,action)&&Matches(s,s.Base.Cargo?.Caches.FirstOrDefault(c=>c.Recipe.Id==action.Id)?.Visibility);
        // Combat follow-ups become relevant in their authored target state.
        // Keep ordinary Knowledge/Tool preparation hints visible on other work.
        private static bool CombatContextVisible(CampaignState s,FieldActionRecipe action)
        {
            bool HasCombatState(FieldValueCondition c)=>c!=null&&(c.Field=="combatState"||c.Conditions.Any(HasCombatState));
            return !action.CombatAction||!HasCombatState(action.Condition)||Matches(s,action.Condition);
        }
        // Alternate access methods share the target's committed state, regardless
        // of which Recipe opened it. Other preparation stays visible with hints.
        private static bool AccessResolved(CampaignState s,FieldActionRecipe action)
        {
            if(action.Effects.Any(e=>e.Type=="OPEN_TRANSITION"&&s.Expedition.Travel.OpenDoors.Contains(e.InstanceId)))return true;
            if(action.SubjectId!=null&&InstanceValue(s,action.SubjectId,"locked")=="false"&&action.Effects.Any(e=>e.InstanceId==action.SubjectId&&e.Field=="condition"&&e.StateValue=="WRECKAGE"))return true;
            bool Resolved(FieldValueCondition c)
            {
                if(c==null)return false;
                if(c.Kind=="ALL")return c.Conditions.Any(Resolved);
                if(c.Kind=="ANY")return c.Conditions.Length>0&&c.Conditions.All(Resolved);
                if(c.Kind=="TRANSITION_STATE"&&c.Value=="LOCKED")return !Matches(s,c);
                return c.Field=="locked"&&c.Value=="true"&&!Matches(s,c);
            }
            return Resolved(action.Condition);
        }
        public static string InstanceValue(CampaignState s,string id,string field,TravelState travel=null)
        {
            travel=travel??s.Expedition.Travel;
            var subject=travel.Field.Subjects.SingleOrDefault(x=>x.Id==id);
            if(subject!=null&&field=="evacState")return subject.Evacuation;
            if(subject!=null&&field=="partyStatus")return subject.Evacuation;
            if(subject!=null&&field=="detectionState")return subject.Detection;
            if(field=="combatState"&&s.Base.Combat?.Encounters.Any(i=>i.Participants.Any(p=>p.Id==id))==true)return MissionCombat.GuardState(s,id,subject?.Combat??"NEUTRAL");
            var patient=s.Base.Care?.Recipes.SingleOrDefault(r=>r.SubjectId==id);
            if(patient!=null&&field=="condition")return MissionCare.Condition(s,patient);
            if(DialogueEvents.State(s).TryGetValue(id+"/"+field,out var eventValue))return eventValue;
            var effect=travel.Field.Completed.Select(w=>Requirements(s,w.RecipeId)).OfType<FieldActionRecipe>().SelectMany(r=>r.Effects).LastOrDefault(e=>e.InstanceId==id&&e.Field==field&&(e.Type=="SET_ITEM_STATE"||e.Type=="SET_INSTANCE_STATE"));
            if(effect!=null)return effect.Type=="SET_ITEM_STATE"?effect.StateValue:effect.Value?"true":"false";
            var values=s.Base.Mission.Travel.Field.Workflows.InitialStates;return values.TryGetValue(id,out var state)&&state.TryGetValue(field,out var value)?value:null;
        }
        public static bool Matches(CampaignState s,FieldValueCondition c,TravelState travel=null)
        {
            travel=travel??s.Expedition.Travel;
            if(c==null)return true;
            if(c.Kind=="ALL")return c.Conditions.All(x=>Matches(s,x,travel));
            if(c.Kind=="ANY")return c.Conditions.Any(x=>Matches(s,x,travel));
            if(c.Kind=="STAGE_STATE")return c.Field=="visitCount"&&(travel.Visits.TryGetValue(c.InstanceId,out int count)?count:0).ToString()==c.Value;
            if(c.Kind=="KNOWLEDGE_PRESENT")return travel.Knowledge.Contains(c.InstanceId);
            if(c.Kind=="TRANSITION_STATE"){var door=s.Base.Mission.Travel.Transitions.Single(d=>d.Id==c.InstanceId);return (travel.OpenDoors.Contains(door.Id)?"OPEN":door.InitialState)==c.Value;}
            if(c.Kind=="INCIDENT_STATE")return c.Value=="RESOLVED"&&s.Base.Care?.IncidentId==c.InstanceId&&MissionCare.Resolved(s);
            if(c.Kind=="ASSET_CUSTODY")return c.Value=="AT_GATE"?travel.Field.Subjects.Any(x=>x.Id==c.InstanceId&&x.Evacuation=="AT_GATE"):c.Value=="RECOVERED_TO_SGC"?s.Expedition.Returned&&s.Cargo.Any(i=>i.Id==c.InstanceId):DialogueRules.HasRecord(s,c.InstanceId)&&c.Value=="PARTY_STORAGE";
            return InstanceValue(s,c.InstanceId,c.Field,travel)==c.Value;
        }
        public static IEnumerable<string> Records(CampaignState s,bool discoveries=false)
        {
            var workflow=s.Base.Mission.Travel.Field.Workflows;var ids=s.Expedition.Travel.Field.Completed.Select(w=>Requirements(s,w.RecipeId)).OfType<FieldActionRecipe>().SelectMany(r=>r.Effects).Where(e=>e.Type==(discoveries?"CREATE_DISCOVERY":"ADD_TO_PARTY_STORAGE")).Select(e=>e.InstanceId).ToArray();
            return (discoveries?workflow.Discoveries:workflow.Records).Where(r=>discoveries?ids.Contains(r.Id):DialogueRules.HasRecord(s,r.Id)).Select(r=>r.Label);
        }
        public static bool GroupCompleted(CampaignState s,string id)=>s.Expedition.Travel.Field.Completed.Any(w=>w.GroupId==id);
        public static CampaignState StartGroup(CampaignState s,string id)
        {
            Ready(s);var group=s.Base.Mission.Travel.Field.Workflows.Groups.Single(g=>g.Id==id);
            var actors=s.Expedition.Party.Where(p=>MissionCombat.CanAct(s,p.UnitId)).ToArray();
            if(group.StageId!=s.Expedition.StageId||s.Expedition.Travel.Field.Work!=null||GroupCompleted(s,id)||actors.Length==0||actors.Length>group.RecipeIds.Length)throw new InvalidOperationException("Work group is unavailable.");
            var assignments=actors.Select((a,i)=>new FieldAssignment{RecipeId=group.RecipeIds[i],ActorId=a.UnitId}).ToArray();
            foreach(var a in assignments)if(!Candidates(s,Requirements(s,a.RecipeId)).Contains((a.ActorId,(string)null)))throw new InvalidOperationException("Every group Actor must qualify for their own bubble.");
            var f=s.Expedition.Travel.Field;
            return Replace(s,With(s.Expedition.Travel,new MissionFieldState(f.Subjects,f.Objectives.ToDictionary(p=>p.Key,p=>p.Value),f.Observed,new FieldWork(assignments[0].RecipeId,group.StageId,assignments[0].ActorId,null,s.Clock.ElapsedTicks,groupId:id,assignments:assignments),f.Completed)));
        }
        private static void ValidateGroup(CampaignState s,FieldWork w)
        {
            var group=s.Base.Mission.Travel.Field.Workflows.Groups.SingleOrDefault(g=>g.Id==w.GroupId);
            if(group==null||group.StageId!=w.StageId||!group.RecipeIds.Contains(w.RecipeId))throw new InvalidOperationException("Unknown authored work-group bubble.");
            var head=w.Assignments.Count>0?w:s.Expedition.Travel.Field.Completed.SingleOrDefault(a=>a.GroupId==w.GroupId&&a.Assignments.Count>0);
            if(head==null||head.Assignments.Count==0||head.Assignments.Count>group.RecipeIds.Length||head.Assignments.Select(a=>a.ActorId).Distinct().Count()!=head.Assignments.Count||!head.Assignments.Select(a=>a.RecipeId).SequenceEqual(group.RecipeIds.Take(head.Assignments.Count))||head.RecipeId!=head.Assignments[0].RecipeId||head.ActorId!=head.Assignments[0].ActorId||!head.Assignments.Any(a=>a.RecipeId==w.RecipeId&&a.ActorId==w.ActorId))throw new InvalidOperationException("Invalid sticky group assignments.");
            foreach(var a in head.Assignments)if(!s.Expedition.Party.Any(p=>p.UnitId==a.ActorId)||Requirements(s,a.RecipeId).Profession!="UNTRAINED"||ReferenceEquals(w,s.Expedition.Travel.Field.Work)&&!MissionCombat.CanAct(s,a.ActorId))throw new InvalidOperationException("Invalid group Actor.");
            if(!ReferenceEquals(w,s.Expedition.Travel.Field.Work)&&head.Assignments.Any(a=>!s.Expedition.Travel.Field.Completed.Any(c=>c.GroupId==head.GroupId&&c.StartedTick==head.StartedTick&&c.RecipeId==a.RecipeId&&c.ActorId==a.ActorId)))throw new InvalidOperationException("Incomplete group completion receipt.");
        }
    }
}
