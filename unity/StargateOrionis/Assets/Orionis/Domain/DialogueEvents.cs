using System;
using System.Collections.Generic;
using System.Linq;
namespace Orionis.Domain
{
    public sealed class DialogueEventCondition {public string Type,InstanceId,Field,Value;public string[] StageIds;}
    public sealed class DialogueEventEffect {public string Type,InstanceId,Field,Value,Event;public int DelayTicks;}
    public sealed class DialogueEventBinding {public string Id,Event;public bool Once;public DialogueEventCondition[] Conditions;public DialogueEventEffect[] Effects;}
    public static class DialogueEvents
    {
        // Replayable event receipts come from persisted dialogue history. Pending
        // authored delays are derived from their original tick, never from Load.
        public static Dictionary<string,string> State(CampaignState s)
        {
            var values=new Dictionary<string,string>();var queue=new List<(string id,string stage,long tick)>();
            foreach(var line in s.Expedition.Travel.History){var scene=s.Base.Mission.Travel.Conversations.Single(c=>c.Id==line.SceneId);var node=scene.Nodes.FirstOrDefault(n=>n.Id==line.EntryId);var effects=node?.Effects??scene.Nodes.SelectMany(n=>n.Responses).Single(r=>r.Id==line.EntryId).Effects;foreach(var e in effects.Where(e=>e.Type=="EMIT_EVENT"))queue.Add((e.Value,scene.StageId,line.Tick??s.Expedition.StartedTick));}
            foreach(var battle in s.Expedition.Combat?.Battles??Array.Empty<BattleRecord>())if(battle.Rounds>0)queue.Add(("event_gunfire_occurred",s.Base.Combat.Encounters.Single(i=>i.Id==battle.IncidentId).StageId,battle.StartedTick));
            var applied=new HashSet<string>();int steps=0;
            while(queue.Count>0){if(++steps>2048)throw new InvalidOperationException("Authored dialogue event cycle");var item=queue.OrderBy(e=>e.tick).First();queue.Remove(item);if(item.tick>s.Clock.ElapsedTicks)continue;
                foreach(var rule in s.Base.Mission.Travel.Field.Workflows.DialogueEvents.Where(r=>r.Event==item.id)){
                    string Value(DialogueEventCondition c)=>values.TryGetValue(c.InstanceId+"/"+c.Field,out var value)?value:s.Base.Mission.Travel.Field.Workflows.InitialStates.TryGetValue(c.InstanceId,out var initial)&&initial.TryGetValue(c.Field,out value)?value:null;
                    bool Match(DialogueEventCondition c)=>c.Type=="EVENT_STAGE_IN"?c.StageIds.Contains(item.stage):c.Type=="INSTANCE_STATE"?Value(c)==c.Value:c.Type=="ASSET_CUSTODY"?(DialogueRules.HasRecord(s,c.InstanceId)?"PARTY_STORAGE":"LOCAL")==c.Value:throw new InvalidOperationException("Unknown dialogue event condition");
                    if(rule.Once&&applied.Contains(rule.Id)||!rule.Conditions.All(Match))continue;applied.Add(rule.Id);
                    foreach(var effect in rule.Effects){if(effect.Type=="SET_INSTANCE_STATE")values[effect.InstanceId+"/"+effect.Field]=effect.Value;else if(effect.Type=="SCHEDULE_EVENT"||effect.Type=="EMIT_EVENT")queue.Add((effect.Event,item.stage,item.tick+effect.DelayTicks));else throw new InvalidOperationException("Unsupported dialogue event effect");}
                }
            }
            return values;
        }
    }
}
