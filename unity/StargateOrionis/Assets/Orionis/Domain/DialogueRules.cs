using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class DialogueVariant {public string FromStage,StartNode,NpcId;public string[] Dispositions=Array.Empty<string>();public string[] Knowledge=Array.Empty<string>();}
    public sealed class DialogueBranchCase {public int? SuspicionBelow,SuspicionAtLeast,HostilityBelow,HostilityAtLeast;public string NextNode;public string[] Knowledge=Array.Empty<string>();}
    public sealed class DialogueBranch {public string InstanceId;public DialogueBranchCase[] Cases;}
    public sealed class DialogueRequirements {public string[] Knowledge=Array.Empty<string>();public string[] KnowledgeAny=Array.Empty<string>();public string AssetId;}
    public sealed class DialogueSceneRules {public int MinimumVisit;public bool Repeat;public string StartEffectsUnlessKnowledge;public string[] Knowledge=Array.Empty<string>();public string EvacInstance;public string[] EvacValues=Array.Empty<string>();public DialogueVariant[] Variants=Array.Empty<DialogueVariant>();}
    public static class DialogueRules
    {
        public static bool SpeakerPresent(CampaignState s,ConversationDefinition scene)
        {
            var t=s.Expedition.Travel;var subject=t.Field.Subjects.SingleOrDefault(x=>x.Id==scene.NpcId);var npc=t.Npcs.SingleOrDefault(x=>x.Id==scene.NpcId);
            return (subject?.StageId??npc?.StageId??scene.StageId)==s.Expedition.StageId&&
                !new[]{"AT_GATE","EXTRACTED"}.Contains(subject?.Evacuation)&&
                !new[]{"DOWN","CAPTURED","FLED"}.Contains(MissionCombat.GuardState(s,scene.NpcId,subject?.Combat));
        }
        public static bool Allows(CampaignState s,ConversationResponse response)
        {var r=response.Requirements;return r.Knowledge.All(s.Expedition.Travel.Knowledge.Contains)&&(r.KnowledgeAny.Length==0||r.KnowledgeAny.Any(s.Expedition.Travel.Knowledge.Contains))&&(r.AssetId==null||HasRecord(s,r.AssetId));}
        public static string KnowledgeHint(CampaignState s,string fact)
        {
            var travel=s.Base.Mission.Travel;
            string Stage(string id)=>travel.Stages.FirstOrDefault(x=>x.Id==id)?.Name??id;
            var action=travel.Field.Actions.FirstOrDefault(a=>a.SocialEffects.Any(e=>e.Type=="ADD_KNOWLEDGE"&&e.KnowledgeId==fact));
            if(action!=null)return action.Label+" in "+Stage(action.StageId);
            var scene=travel.Conversations.FirstOrDefault(c=>c.Nodes.Any(n=>n.Effects.Concat(n.Responses.SelectMany(r=>r.Effects)).Any(e=>e.Type=="ADD_KNOWLEDGE"&&e.KnowledgeId==fact)));
            if(scene!=null)return "talk to "+(travel.Npcs.FirstOrDefault(n=>n.Id==scene.NpcId)?.Label??scene.NpcId)+" in "+Stage(scene.StageId);
            var observation=travel.Field.Observations.FirstOrDefault(o=>o.RevealsFacts.Contains(fact));
            if(observation!=null){var qualified=s.Expedition.Party.Where(m=>MissionField.ProfessionTier(s,m.UnitId,observation.Profession)>=observation.MinimumTier).ToArray();return "investigate "+Stage(observation.StageId)+" with "+observation.Profession+" "+observation.MinimumTier+" / PER "+observation.MinimumPerception+(qualified.Length==0?" (no qualified party member)":" (best qualified party PER "+qualified.Max(m=>m.Perception)+")");}
            return fact.Replace('-',' ');
        }
        public static string RequirementBlocker(CampaignState s,ConversationResponse response)
        {
            var r=response.Requirements;var known=s.Expedition.Travel.Knowledge;
            var missing=r.Knowledge.Where(k=>!known.Contains(k)).ToList();
            if(r.KnowledgeAny.Length>0&&!r.KnowledgeAny.Any(known.Contains))missing.Add("one of: "+string.Join(" / ",r.KnowledgeAny));
            if(missing.Count>0)return "Investigate first: "+string.Join(", ",missing.Select(k=>KnowledgeHint(s,k)))+".";
            if(r.AssetId!=null&&!HasRecord(s,r.AssetId))return "Collect and retain "+(s.Base.Mission.Travel.Field.Workflows.Records.FirstOrDefault(x=>x.Id==r.AssetId)?.Label??r.AssetId)+" in party storage first.";
            return null;
        }
        public static bool SceneAllows(TravelState t,ConversationDefinition c)=>(c.Rules.MinimumVisit<=0||t.Visits.TryGetValue(c.StageId,out var visits)&&visits>=c.Rules.MinimumVisit)&&c.Rules.Knowledge.All(t.Knowledge.Contains)&&(c.Rules.EvacInstance==null||t.Field.Subjects.Any(s=>s.Id==c.Rules.EvacInstance&&c.Rules.EvacValues.Contains(s.Evacuation)));
        public static string Start(TravelState t,ConversationDefinition c,string from)=>c.Rules.Variants.FirstOrDefault(v=>v.Knowledge.All(t.Knowledge.Contains)&&(v.FromStage==null||v.FromStage==from)&&(v.NpcId==null||t.Npcs.Any(n=>n.Id==v.NpcId&&v.Dispositions.Contains(n.Disposition))))?.StartNode??c.StartNodeId;
        public static bool SocialPassage(CampaignState s,string stage)=>HistoryEffects(s).LastOrDefault(e=>e.Type=="MARK_ROUTE_SOCIAL_PASSAGE"&&e.InstanceId==stage)?.Value=="true";
        public static IEnumerable<ConversationEffect> HistoryEffects(CampaignState s)
        {foreach(var line in s.Expedition.Travel.History){var scene=s.Base.Mission.Travel.Conversations.Single(c=>c.Id==line.SceneId);var node=scene.Nodes.FirstOrDefault(n=>n.Id==line.EntryId);foreach(var effect in node?.Effects??scene.Nodes.SelectMany(n=>n.Responses).Single(r=>r.Id==line.EntryId).Effects)yield return effect;}}
        public static bool HasRecord(CampaignState s,string id)=>(s.Expedition.Travel.Field.Completed.Select(w=>MissionField.Requirements(s,w.RecipeId)).OfType<FieldActionRecipe>().SelectMany(r=>r.Effects).Any(e=>e.Type=="ADD_TO_PARTY_STORAGE"&&e.InstanceId==id)||HistoryEffects(s).Any(e=>e.Type=="ADD_TO_PARTY_STORAGE"&&e.InstanceId==id))&&!HistoryEffects(s).Any(e=>e.Type=="HAND_OVER_PARTY_ITEM"&&e.InstanceId==id);
        public static CampaignState Finish(CampaignState s)
        {
            if(s.Expedition.Travel.SceneId!=null)return s;
            // A dialogue's authored hostile Incident is the existing COMBAT graph,
            // not a fabricated conversion from a confrontation incident.
            var receipt=s.Expedition.Travel.History.LastOrDefault();
            if(receipt==null)return s;
            var scene=s.Base.Mission.Travel.Conversations.Single(c=>c.Id==receipt.SceneId);
            var effects=scene.Nodes.FirstOrDefault(n=>n.Id==receipt.EntryId)?.Effects??scene.Nodes.SelectMany(n=>n.Responses).Single(r=>r.Id==receipt.EntryId).Effects;
            var effect=effects.LastOrDefault(e=>e.Type=="START_HOSTILE_INCIDENT"&&s.Base.Combat.Encounters.Any(i=>i.Id==e.Value&&i.StageId==s.Expedition.StageId));
            if(effect!=null&&MissionCombat.Active(s)==null&&s.Base.Combat.Encounters.Single(i=>i.Id==effect.Value).Participants.Any(p=>MissionCombat.Inspect(s).GuardHealth[p.Id]>0))return MissionCombat.Engage(s,effect.Value);
            return s;
        }
        public static string Branch(TravelState travel,DialogueBranch branch)
        {var n=travel.Npcs.Single(n=>n.Id==branch.InstanceId);return branch.Cases.First(c=>c.Knowledge.All(travel.Knowledge.Contains)&&(!c.SuspicionBelow.HasValue||n.Suspicion<c.SuspicionBelow)&&(!c.SuspicionAtLeast.HasValue||n.Suspicion>=c.SuspicionAtLeast)&&(!c.HostilityBelow.HasValue||n.Hostility<c.HostilityBelow)&&(!c.HostilityAtLeast.HasValue||n.Hostility>=c.HostilityAtLeast)).NextNode;}
    }
}
