using System;
using System.Collections.Generic;
using System.Linq;

namespace Orionis.Domain
{
    public sealed class GuardParticipant
    {
        public string Id { get; }
        public string Label { get; }
        public GuardParticipant(string id, string label) { Id = id; Label = label; }
    }
    public sealed class GuardEncounter
    {
        public string Id { get; }
        public string StageId { get; }
        public int HostileHealth { get; }
        public int HostileDamage { get; }
        public IReadOnlyList<GuardParticipant> Participants { get; }
        public FieldValueCondition ActivationCondition {get;}
        public GuardEncounter(string id, string stageId, int hostileHealth, int hostileDamage, IEnumerable<GuardParticipant> participants,FieldValueCondition activationCondition=null)
        { ActivationCondition=activationCondition; Id = id; StageId = stageId; HostileHealth = hostileHealth; HostileDamage = hostileDamage; Participants = participants.ToList().AsReadOnly(); }
    }
    public sealed class CombatDefinition
    {
        public int PartyHealth { get; }
        public int PartyDamage { get; }
        public IReadOnlyList<GuardEncounter> Encounters { get; }
        public CombatDefinition(int partyHealth, int partyDamage, IEnumerable<GuardEncounter> encounters)
        { PartyHealth = partyHealth; PartyDamage = partyDamage; Encounters = encounters.ToList().AsReadOnly(); }
    }
    public sealed class BattleRecord
    {
        public IReadOnlyList<CombatKit> Loadouts {get;}
        public IReadOnlyList<CombatWeaponChoice> WeaponChoices {get;}
        public string IncidentId { get; }
        public long StartedTick { get; }
        public long? EndedTick { get; }
        public int Rounds { get; }
        public string Outcome { get; }
        public uint? TargetSeed {get;}
        public BattleRecord(string incidentId, long startedTick, long? endedTick, int rounds, string outcome,uint? targetSeed=null,IEnumerable<CombatKit> loadouts=null,IEnumerable<CombatWeaponChoice> weaponChoices=null)
        { Loadouts=loadouts?.ToList().AsReadOnly();WeaponChoices=(weaponChoices??Array.Empty<CombatWeaponChoice>()).ToList().AsReadOnly(); IncidentId = incidentId; StartedTick = startedTick; EndedTick = endedTick; Rounds = rounds; Outcome = outcome;TargetSeed=targetSeed; }
    }
    public sealed class CombatState
    {
        public IReadOnlyList<BattleRecord> Battles { get; }
        public CombatState(IEnumerable<BattleRecord> battles) { Battles = battles.ToList().AsReadOnly(); }
    }
    public sealed class CombatSnapshot
    {
        public IReadOnlyDictionary<string,int> PartyArmor {get;}
        public IReadOnlyDictionary<string,int> GuardArmor {get;}
        public IReadOnlyDictionary<string,CombatKit> Kits {get;}
        public IReadOnlyDictionary<string, int> PartyHealth { get; }
        public IReadOnlyDictionary<string, int> GuardHealth { get; }
        public BattleRecord Active { get; }
        public IReadOnlyDictionary<string,string> Targets {get;}
        public bool Incapacitated => PartyHealth.Count > 0 && PartyHealth.Values.All(h => h == 0);
        public CombatSnapshot(IDictionary<string, int> party, IDictionary<string, int> guards, BattleRecord active,IDictionary<string,string> targets=null,IDictionary<string,int> partyArmor=null,IDictionary<string,int> guardArmor=null,IDictionary<string,CombatKit> kits=null)
        { PartyArmor=new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(partyArmor??new Dictionary<string,int>());GuardArmor=new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(guardArmor??new Dictionary<string,int>());Kits=new System.Collections.ObjectModel.ReadOnlyDictionary<string,CombatKit>(kits??new Dictionary<string,CombatKit>()); PartyHealth = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(party); GuardHealth = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(guards); Active = active; Targets=new System.Collections.ObjectModel.ReadOnlyDictionary<string,string>(targets??new Dictionary<string,string>()); }
    }
    public static class MissionCombat
    {
        public static BattleRecord Active(CampaignState s) => s.Expedition?.Combat?.Battles.LastOrDefault(b => b.Outcome == "ACTIVE");
        public static string TargetFor(CampaignState s,string actorId)
        {
            if(Active(s)==null)return null;return Inspect(s).Targets.TryGetValue(actorId,out var target)?target:null;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CampaignState,CombatSnapshot> snapshots=new System.Runtime.CompilerServices.ConditionalWeakTable<CampaignState,CombatSnapshot>();
        public static CombatSnapshot Inspect(CampaignState s) => snapshots.GetValue(s,state=>Replay(state,state.Expedition?.Combat?.Battles??Array.Empty<BattleRecord>(),true));
        private static CombatSnapshot Replay(CampaignState s, IEnumerable<BattleRecord> records, bool validate)
        {
            var d = s.Base.Combat; var party = s.Expedition.Party.ToDictionary(u => u.UnitId, u => u.StartingHealth ?? d?.PartyHealth ?? 100);
            var guards = d?.Encounters.SelectMany(i => i.Participants.Select(p => (p.Id, i.HostileHealth))).ToDictionary(p => p.Id, p => s.Captives.Any(c=>c.MissionId==s.Expedition.MissionId&&c.SubjectId==p.Id&&c.StartedTick!=s.Expedition.StartedTick)?0:p.HostileHealth) ?? new Dictionary<string, int>();
            var partyArmor=new Dictionary<string,int>();var guardArmor=new Dictionary<string,int>();var kits=new Dictionary<string,CombatKit>();
            var ended = s.Expedition.StartedTick; BattleRecord active = null; var resolved = new HashSet<string>();var targets=new Dictionary<string,string>();
            foreach (var b in records)
            {
                var i = d?.Encounters.SingleOrDefault(x => x.Id == b?.IncidentId);
                if (i == null || active != null || resolved.Contains(i.Id) || b.Rounds < 0 || b.Rounds > 10000 || b.StartedTick < ended ||
                    b.StartedTick > s.Clock.ElapsedTicks || !s.Expedition.Travel.Visits.ContainsKey(i.StageId) || party.Values.All(h => h == 0)) throw new InvalidOperationException("Invalid combat history.");
                var random=b.TargetSeed.HasValue?new RandomState(b.TargetSeed.Value,b.TargetSeed.Value):null;
                if(b.Loadouts!=null){
                    var expected=s.Expedition.Party.Select(p=>p.UnitId).Concat(i.Participants.Select(p=>p.Id)).ToArray();
                    if(b.Loadouts.Count!=expected.Length||!b.Loadouts.Select(k=>k.ActorId).OrderBy(x=>x).SequenceEqual(expected.OrderBy(x=>x)))throw new InvalidOperationException("Invalid battle loadout participants.");
                    foreach(var k in b.Loadouts){
                        CharacterLoadouts.Validate(k);CharacterLoadouts.ValidateDefinition(s,k);bool member=party.ContainsKey(k.ActorId);var hp=member?party:guards;var wear=member?partyArmor:guardArmor;
                        bool excluded=!member&&k.Health==0&&k.ArmorHp==0&&(s.Captives.Any(c=>c.MissionId==s.Expedition.MissionId&&c.SubjectId==k.ActorId)||Inactive(s.Expedition.Travel.Field.Subjects.SingleOrDefault(x=>x.Id==k.ActorId)?.Combat));
                        bool previouslyFought=kits.ContainsKey(k.ActorId);
                        if(!excluded&&((member||previouslyFought)&&hp[k.ActorId]!=k.Health||wear.TryGetValue(k.ActorId,out int old)&&old!=k.ArmorHp))throw new InvalidOperationException("Battle loadout resets health or armor wear.");
                        if(!excluded&&!member&&!previouslyFought&&k.Health!=CharacterLoadouts.Npc(s,k.ActorId).Health)throw new InvalidOperationException("Invalid initial NPC health.");
                        if(member&&!previouslyFought&&!s.Expedition.Returned&&k.ArmorHp!=CharacterLoadouts.Party(s,k.ActorId,0).ArmorHp)throw new InvalidOperationException("Invalid initial party armor wear.");
                        if(!member)hp[k.ActorId]=k.Health;wear[k.ActorId]=k.ArmorHp;kits[k.ActorId]=k;
                    }
                    if(b.WeaponChoices.Any(c=>c==null||!party.ContainsKey(c.ActorId)||c.Round<0||c.Round>b.Rounds||!new[]{"primary","secondary"}.Contains(c.Slot)||b.Loadouts.Single(k=>k.ActorId==c.ActorId).Weapon(c.Slot)==null)||b.WeaponChoices.GroupBy(c=>c.ActorId+":"+c.Round).Any(g=>g.Count()>1))throw new InvalidOperationException("Invalid weapon selection journal.");
                }else if(b.WeaponChoices.Count>0)throw new InvalidOperationException("Legacy battle cannot contain new weapon selections.");
                void FireRound(Dictionary<string,int> partyHp,Dictionary<string,int> guardHp,Dictionary<string,int> partyWear,Dictionary<string,int> guardWear,int round,Dictionary<string,string> planned=null)
                {
                    string Pick(IEnumerable<string> candidates){var ids=candidates.ToArray();if(ids.Length==0)return null;if(random==null)return ids[0];random=random.Advance();return ids[(int)((ulong)random.Value*(uint)ids.Length>>32)];}
                    // Historical battles without a seed retain roster-order outcomes.
                    // New battles choose a living opponent for each individual attack.
                    foreach (var actor in s.Expedition.Party.Where(u => partyHp[u.UnitId] > 0))
                    {
                        var target = Pick(i.Participants.Where(p=>guardHp[p.Id]>0).Select(p=>p.Id)); if (target == null) break;
                        if(planned!=null)planned[actor.UnitId]=target;
                        var selected=b.WeaponChoices.Where(c=>c.ActorId==actor.UnitId&&c.Round<=round).OrderBy(c=>c.Round).LastOrDefault()?.Slot??"primary";
                        var weapon=b.Loadouts?.Single(k=>k.ActorId==actor.UnitId).Weapon(selected);
                        var damage=b.Loadouts==null?actor.Equipment.SingleOrDefault(g => g.Slot == "weapon")?.Damage ?? d.PartyDamage:weapon?.Damage??0;
                        if(b.Loadouts==null)guardHp[target] = Math.Max(0, guardHp[target] - damage);else CharacterLoadouts.Hit(guardHp,guardWear,target,damage);
                    }
                    foreach (var guard in i.Participants.Where(p => guardHp[p.Id] > 0))
                    {
                        var targetId=Pick(s.Expedition.Party.Where(u=>partyHp[u.UnitId]>0).Select(u=>u.UnitId));if(targetId==null)break;
                        var target=s.Expedition.Party.Single(u=>u.UnitId==targetId);if(planned!=null)planned[guard.Id]=targetId;
                        var protection = target.Equipment.SingleOrDefault(g => g.Slot == "armor")?.Protection ?? 0;
                        if(b.Loadouts==null)partyHp[target.UnitId] = Math.Max(0, partyHp[target.UnitId] - Math.Max(1, i.HostileDamage - protection));
                        else CharacterLoadouts.Hit(partyHp,partyWear,target.UnitId,b.Loadouts.Single(k=>k.ActorId==guard.Id).Primary?.Damage??0);
                    }
                }
                for(int round=0;round<b.Rounds;round++){
                    if(party.Values.All(h=>h==0)||i.Participants.All(p=>guards[p.Id]==0))throw new InvalidOperationException("Combat rounds continue after the encounter ended.");
                    FireRound(party,guards,partyArmor,guardArmor,round);
                }
                var won = i.Participants.All(p => guards[p.Id] == 0); var defeated = party.Values.All(h => h == 0);
                var validOutcome = b.Outcome == "ACTIVE" || b.Outcome == "RETREATED" ? !won && !defeated : b.Outcome == "WON" ? won : b.Outcome == "DEFEATED" && defeated;
                var validTime = b.Outcome == "ACTIVE" ? b.EndedTick == null && b.StartedTick == s.Clock.ElapsedTicks && i.StageId == s.Expedition.StageId :
                    b.EndedTick == b.StartedTick + 1 && b.EndedTick <= s.Clock.ElapsedTicks;
                if (validate && (!validOutcome || !validTime)) throw new InvalidOperationException("Combat result or one-tick timing is invalid.");
                if (b.Outcome == "ACTIVE"){active = b;if(!won&&!defeated)FireRound(new Dictionary<string,int>(party),new Dictionary<string,int>(guards),new Dictionary<string,int>(partyArmor),new Dictionary<string,int>(guardArmor),b.Rounds,targets);}
                else { ended = b.EndedTick ?? ended; if (b.Outcome == "WON") resolved.Add(i.Id); }
            }
            return new CombatSnapshot(party, guards, active,targets,partyArmor,guardArmor,kits);
        }
        public static bool CanAct(CampaignState s, string actorId) => s.Base.Combat == null || Inspect(s).PartyHealth.TryGetValue(actorId, out var health) && health > 0;
        public static string GuardState(CampaignState s, string id, string fallback,CombatSnapshot snapshot=null,IReadOnlyList<BattleRecord> records=null)
        {
            if(s.Captives.Any(c=>c.MissionId==s.Expedition.MissionId&&c.SubjectId==id))return "CAPTURED";
            var released=s.Base.Mission.Travel.Field.Objectives.Where(o=>s.Expedition.Travel.Field.Objectives[o.Id]=="COMPLETED").SelectMany(o=>o.Effects).LastOrDefault(e=>e.Type=="SET_INSTANCE_STATE"&&e.InstanceId==id&&e.ConditionField=="combatState");
            if(released!=null)return released.Value;
            if (s.Base.Combat == null) return fallback;
            var view = snapshot??Inspect(s);records=records??s.Expedition.Combat?.Battles; if (!view.GuardHealth.ContainsKey(id)) return fallback;
            string Raw(string actor)=>view.GuardHealth.TryGetValue(actor,out var health)&&health==0?"DOWN":records?.Any(b=>s.Base.Combat.Encounters.Any(i=>i.Id==b.IncidentId&&i.Participants.Any(p=>p.Id==actor)))==true?"ACTIVE":s.Base.Mission.Travel.Field.Subjects.SingleOrDefault(x=>x.Id==actor)?.Combat;
            bool When(FieldValueCondition c)=>c==null||c.Kind=="ALL"?c==null||c.Conditions.All(When):c.Kind=="ANY"?c.Conditions.Any(When):c.Field=="combatState"&&Raw(c.InstanceId)==c.Value;
            var state=s.Expedition.Travel.Field.Completed.Select(w=>MissionField.Requirements(s,w.RecipeId)).OfType<FieldActionRecipe>().SelectMany(a=>a.Effects).LastOrDefault(e=>e.Type=="SET_ITEM_STATE"&&e.InstanceId==id&&e.Field=="combatState"&&When(e.When));
            return state?.StateValue??(view.GuardHealth[id] == 0 ? "DOWN" : records?.Any(b => s.Base.Combat.Encounters.Any(i => i.Id == b.IncidentId && i.Participants.Any(p => p.Id == id))) == true ? "ACTIVE" : fallback);
        }
        public static bool GuardsClear(CampaignState s, string stageId) => s.Base.Combat != null && s.Base.Combat.Encounters.Where(i => i.StageId == stageId).All(i => i.Participants.All(p => Inspect(s).GuardHealth[p.Id] == 0||new[]{"FLED","SURRENDERED","CAPTURED"}.Contains(GuardState(s,p.Id,"NEUTRAL"))));
        public static bool HostilesPresent(CampaignState s) => s.Expedition?.Combat?.Battles.Any(b => s.Base.Combat.Encounters.Any(i => i.Id == b.IncidentId && i.StageId == s.Expedition.StageId && i.Participants.Any(p => GuardState(s,p.Id,"NEUTRAL")=="ACTIVE"))) == true;
        public static void RequireFree(CampaignState s, bool ordinaryWork = false)
        {
            if (s.Expedition?.Returned == true) throw new InvalidOperationException("This mission has returned to SGC. Reset mission to replay it.");
            if (s.Expedition != null && s.Base.Combat != null && (Active(s) != null || Inspect(s).Incapacitated || ordinaryWork && HostilesPresent(s)))
                throw new InvalidOperationException("Resolve or disengage combat first; active hostiles block ordinary work.");
        }
        public static CampaignState Escalate(CampaignState s,TravelState attemptedTravel=null)
        {
            if(s.Expedition==null||s.Expedition.Returned||s.Expedition.Travel.SceneId!=null||Active(s)!=null)return s;
            var incident=s.Base.Combat?.Encounters.FirstOrDefault(i=>i.StageId==s.Expedition.StageId&&i.ActivationCondition!=null&&MissionField.Matches(s,i.ActivationCondition,attemptedTravel)&&!GuardsClear(s,i.StageId));
            return incident==null?s:Engage(s,incident.Id);
        }
        public static CampaignState Engage(CampaignState s, string incidentId)
        {
            RequireFree(s); var i = s.Base.Combat?.Encounters.SingleOrDefault(x => x.Id == incidentId);
            if (i == null || s.Expedition.GateChoicePending || s.Expedition.Travel.SceneId != null || s.Expedition.Travel.Field?.Work != null ||
                i.StageId != s.Expedition.StageId || GuardsClear(s, i.StageId)) throw new InvalidOperationException("Encounter is unavailable.");
            var random=s.Random.Advance();
            var seeded=new CampaignState(s.Base,random,s.Clock,s.Assignments,s.Receiving,s.Transfers,s.Expedition,s.Teams,s.Cargo,s.Personnel,s.Construction,s.Cores,s.Workforce,s.CompletedWork,captives: s.Captives);
            return Publish(seeded, Records(s).Concat(new[] { new BattleRecord(i.Id, s.Clock.ElapsedTicks, null, 0, "ACTIVE",random.Value,NewLoadouts(s,i)) }), false);
        }
        private static bool Inactive(string state)=>state=="CAPTURED"||state=="SURRENDERED"||state=="FLED";
        private static IEnumerable<CombatKit> NewLoadouts(CampaignState s,GuardEncounter encounter)
        {
            if(s.Base.CharacterLoadouts==null||Records(s).Any(b=>b.IncidentId==encounter.Id&&b.Loadouts==null))return null;
            var view=Inspect(s);var result=new List<CombatKit>();
            foreach(var member in s.Expedition.Party){var k=CharacterLoadouts.Party(s,member.UnitId);result.Add(new CombatKit(k.ActorId,k.Primary,k.Secondary,k.ArmorId,k.ArmorInstanceId,k.ArmorMax,view.PartyArmor.TryGetValue(k.ActorId,out int hp)?hp:k.ArmorHp,view.PartyHealth[k.ActorId]));}
            foreach(var actor in encounter.Participants){var k=CharacterLoadouts.Npc(s,actor.Id);if(k==null)throw new InvalidOperationException("Encounter actor lacks an authored combat loadout.");bool previous=Records(s).Any(b=>b.IncidentId==encounter.Id);bool excluded=Inactive(GuardState(s,actor.Id,"NEUTRAL",view));result.Add(new CombatKit(k.ActorId,k.Primary,k.Secondary,k.ArmorId,k.ArmorInstanceId,k.ArmorMax,excluded?0:view.GuardArmor.TryGetValue(k.ActorId,out int hp)?hp:k.ArmorHp,excluded?0:previous?view.GuardHealth[k.ActorId]:k.Health));}
            return result;
        }
        public static string WeaponSlot(BattleRecord b,string actor)=>b?.WeaponChoices.Where(c=>c.ActorId==actor&&c.Round<=b.Rounds).OrderBy(c=>c.Round).LastOrDefault()?.Slot??"primary";
        public static CampaignState SelectWeapon(CampaignState s,string actor,string slot)
        {
            var active=Active(s)??throw new InvalidOperationException("Choose a weapon during combat.");
            if(active.Loadouts==null||!s.Expedition.Party.Any(p=>p.UnitId==actor)||!CanAct(s,actor)||active.Loadouts.Single(k=>k.ActorId==actor).Weapon(slot)==null)throw new InvalidOperationException("Weapon slot is unavailable.");
            var choices=active.WeaponChoices.Where(c=>c.ActorId!=actor||c.Round!=active.Rounds).Append(new CombatWeaponChoice(actor,active.Rounds,slot));
            return Publish(s,Records(s).Take(Records(s).Count()-1).Append(new BattleRecord(active.IncidentId,active.StartedTick,active.EndedTick,active.Rounds,active.Outcome,active.TargetSeed,active.Loadouts,choices)),false);
        }
        public static CampaignState Round(CampaignState s)
        {
            var active = Active(s) ?? throw new InvalidOperationException("No active encounter.");
            var records = Records(s).ToList(); var next = new BattleRecord(active.IncidentId, active.StartedTick, null, checked(active.Rounds + 1), "ACTIVE",active.TargetSeed,active.Loadouts,active.WeaponChoices); records[records.Count - 1] = next;
            var view = Replay(s, records, false); var i = s.Base.Combat.Encounters.Single(x => x.Id == active.IncidentId);
            var outcome = view.Incapacitated ? "DEFEATED" : i.Participants.All(p => view.GuardHealth[p.Id] == 0) ? "WON" : "ACTIVE";
            if (outcome != "ACTIVE") records[records.Count - 1] = new BattleRecord(next.IncidentId, next.StartedTick, s.Clock.AdvanceOneTick().ElapsedTicks, next.Rounds, outcome,next.TargetSeed,next.Loadouts,next.WeaponChoices);
            return Publish(s, records, outcome != "ACTIVE");
        }
        public static CampaignState Disengage(CampaignState s)
        {
            var active = Active(s) ?? throw new InvalidOperationException("No active encounter."); var records = Records(s).ToList();
            records[records.Count - 1] = new BattleRecord(active.IncidentId, active.StartedTick, s.Clock.AdvanceOneTick().ElapsedTicks, active.Rounds, "RETREATED",active.TargetSeed,active.Loadouts,active.WeaponChoices);
            return Publish(s, records, true);
        }
        private static IEnumerable<BattleRecord> Records(CampaignState s) => s.Expedition.Combat?.Battles ?? Array.Empty<BattleRecord>();
        private static CampaignState Publish(CampaignState s, IEnumerable<BattleRecord> records, bool tick)
        {
            var list = records.ToList(); var view = Replay(s, list, false); var t = s.Expedition.Travel;
            string GuardState(string id) => MissionCombat.GuardState(s,id,"NEUTRAL",view,list);
            var field = t.Field;
            if (field != null) field = new MissionFieldState(field.Subjects.Select(subject => view.GuardHealth.ContainsKey(subject.Id) ?
                new FieldSubject(subject.Id, subject.StageId, subject.Label, subject.Detection, subject.Evacuation, GuardState(subject.Id)) : subject),
                field.Objectives.ToDictionary(p => p.Key, p => p.Value), field.Observed, field.Work, field.Completed);
            var npcs = t.Npcs.Select(n => view.GuardHealth.ContainsKey(n.Id) && GuardState(n.Id) != "NEUTRAL" ?
                new MissionNpc(n.Id, n.StageId, n.Label, "HOSTILE", n.Suspicion, n.Hostility) : n);
            var travel = new TravelState(t.Visits.ToDictionary(p => p.Key, p => p.Value), t.OpenDoors, t.Knowledge, npcs, t.StartedConversations, t.SceneId, t.NodeId, t.History, field);
            var e = s.Expedition;
            var replacement = new ExpeditionState(e.MissionId, e.StageId, e.StartedTick, e.GateChoicePending, e.GateOpen, e.ConnectionOpenedTick, e.Party, travel, new CombatState(list), teamId: e.TeamId);
            return tick ? ReceivingWork.AdvanceTick(s, replacement) : new CampaignState(s.Base, s.Random, s.Clock, s.Assignments, s.Receiving, s.Transfers, replacement, teams: s.Teams, cargo: s.Cargo, personnel: s.Personnel, construction: s.Construction, cores: s.Cores, workforce: s.Workforce, completedWork: s.CompletedWork,captives: s.Captives);
        }
        public static void Validate(CampaignState s)
        {
            if (s.Expedition.Combat == null) return;
            if (s.Base.Combat == null) throw new InvalidOperationException("Missing combat definitions.");
            var view = Inspect(s);
            if (view.Active != null && (s.Expedition.GateChoicePending || s.Expedition.Travel.SceneId != null || s.Expedition.Travel.Field?.Work != null)) throw new InvalidOperationException("Combat overlaps another action.");
        }
    }
}
