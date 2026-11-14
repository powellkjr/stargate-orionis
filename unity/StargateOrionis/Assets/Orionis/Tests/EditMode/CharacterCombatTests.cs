using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Orionis.Domain;
using Orionis.Application;
using Orionis.Infrastructure;

namespace Orionis.Tests
{
    public sealed class CharacterCombatTests
    {
        private static string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        private const string Yard="incident-yard-guards";
        private CampaignSession Create(uint seed=1,bool legacy=false,string isolatedEncounter=null)
        {
            var j=JObject.Parse(Json);if(legacy)j.Property("characterLoadouts").Remove();
            if(isolatedEncounter!=null){var encounter=j["missionCombat"]["encounters"].Single(i=>(string)i["id"]==isolatedEncounter);encounter["stageId"]="stage-outer-yard";encounter["activationCondition"]=null;j["missionCare"]=null;j["missionRescue"]=null;}
            var session=new CampaignSession(new CampaignState(BootstrapReader.Read(j.ToString()),new RandomState(seed,seed)),null);
            session.Deploy(new[]{"unit-6","unit-10","unit-37","unit-46"});session.ChooseGate(true);session.MoveParty("door-gate-to-yard");session.Respond("yard-ignore","unit-6");return session;
        }
        private void Finish(CampaignSession s){for(int n=0;n<100&&MissionCombat.Active(s.State)!=null;n++)s.AdvanceCombatRound();Assert.That(MissionCombat.Active(s.State),Is.Null);}
        [Test] public void ApprovedRolesAndCivilianLoadoutsNeverReadAppearanceForStats()
        {
            var data=BootstrapReader.Read(Json);Assert.That(data.CharacterLoadouts.Roles["DIPLOMAT"].Primary.Id,Is.EqualTo("weapon_handgun"));
            Assert.That(data.CharacterLoadouts.Npcs.Count,Is.EqualTo(21));
            foreach(var id in new[]{"worker-yard-01","operative-01","patient-02","epidemiologist-01"}){
                var kit=data.CharacterLoadouts.Npcs["missing-operative-001/"+id];Assert.That(kit.Primary,Is.Null);Assert.That(kit.Secondary,Is.Null);Assert.That(kit.ArmorMax,Is.Zero);
            }
            Assert.That(data.CharacterLoadouts.Npcs["missing-operative-001/guard-yard-01"].Primary.Damage,Is.EqualTo(8));
        }
        [Test] public void ArmorSpilloverClampsAtZeroAndPhysicalCopiesRetainWear()
        {
            var health=new System.Collections.Generic.Dictionary<string,int>{{"a",100}};var armor=new System.Collections.Generic.Dictionary<string,int>{{"a",25}};
            CharacterLoadouts.Hit(health,armor,"a",24);Assert.That(health["a"],Is.EqualTo(100));Assert.That(armor["a"],Is.EqualTo(1));
            CharacterLoadouts.Hit(health,armor,"a",24);Assert.That(health["a"],Is.EqualTo(77));Assert.That(armor["a"],Is.Zero);
            CharacterLoadouts.Hit(health,armor,"a",1000);Assert.That(health["a"],Is.Zero);
            var item=new RecoveredItem("test-armor","cache","test",0,"{}","r1",armorHp:3);
            foreach(var copy in new[]{item.At("r2"),item.InCustody("r2"),item.Equip("unit-1"),item.Keep(true),item.WithManifest("1"),item.WithDestination("Equipment"),item.WithHandling(null),item.WithExamination(null),item.WithWorkshop(null)}){Assert.That(copy.Id,Is.EqualTo(item.Id));Assert.That(copy.ArmorHp,Is.EqualTo(3));}
        }
        [Test] public void SecondarySelectionIsJournaledWithoutAddingBothWeaponDamages()
        {
            var s=Create();s.Engage(Yard);var before=MissionCombat.Inspect(s.State);var actor=s.State.Expedition.Party[0].UnitId;var kit=before.Kits[actor];
            s.SelectCombatWeapon(actor,"secondary");var choices=MissionCombat.Active(s.State).WeaponChoices;Assert.That(choices.Single().Slot,Is.EqualTo("secondary"));
            int expected=s.State.Expedition.Party.Sum(p=>p.UnitId==actor?before.Kits[p.UnitId].Secondary.Damage:before.Kits[p.UnitId].Primary.Damage);
            s.AdvanceCombatRound();var after=MissionCombat.Inspect(s.State);
            int loss=before.GuardHealth.Values.Sum()+before.GuardArmor.Values.Sum()-after.GuardHealth.Values.Sum()-after.GuardArmor.Values.Sum();Assert.That(loss,Is.EqualTo(expected));
            Assert.That(after.PartyArmor.Values.Sum(),Is.LessThan(before.PartyArmor.Values.Sum()));
        }
        [Test] public void SaveRoundtripPreservesChoiceArmorWoundsAndMissionTravelAndRejectsForgedDamage()
        {
            var s=Create();s.Engage(Yard);s.SelectCombatWeapon("unit-6","secondary");s.AdvanceCombatRound();var before=MissionCombat.Inspect(s.State);
            var codec=new CampaignSaveCodec(Json);string save=codec.Serialize(new SavedSession(s.State,null));var loaded=codec.Deserialize(save).Campaign;
            Assert.That(MissionCombat.Inspect(loaded).PartyHealth,Is.EquivalentTo(before.PartyHealth));Assert.That(MissionCombat.Inspect(loaded).PartyArmor,Is.EquivalentTo(before.PartyArmor));
            Assert.That(MissionCombat.Inspect(loaded).GuardArmor,Is.EquivalentTo(before.GuardArmor));Assert.That(loaded.Expedition.StageId,Is.EqualTo(s.State.Expedition.StageId));
            Assert.That(loaded.Expedition.Travel.Knowledge,Is.EquivalentTo(s.State.Expedition.Travel.Knowledge));Assert.That(MissionCombat.WeaponSlot(MissionCombat.Active(loaded),"unit-6"),Is.EqualTo("secondary"));
            var changed=JObject.Parse(save);changed["expedition"]["combat"][0]["loadouts"][0]["Primary"]["Damage"]=999;Assert.Catch(()=>codec.Deserialize(changed.ToString()));
        }
        [Test] public void DisengageAndReengageDoNotRefillPartyOrNpcArmor()
        {
            var s=Create();s.Engage(Yard);s.AdvanceCombatRound();var before=MissionCombat.Inspect(s.State);s.DisengageCombat();s.Engage(Yard);var after=MissionCombat.Inspect(s.State);
            Assert.That(after.PartyHealth,Is.EquivalentTo(before.PartyHealth));Assert.That(after.PartyArmor,Is.EquivalentTo(before.PartyArmor));Assert.That(after.GuardHealth,Is.EquivalentTo(before.GuardHealth));Assert.That(after.GuardArmor,Is.EquivalentTo(before.GuardArmor));
        }
        [Test] public void ReturningAndRedeployingPreserveArmorWearWithoutChangingAppearanceFiles()
        {
            string path=Path.GetFullPath("../../demos/shared/data/character-appearances.json");string appearances=File.ReadAllText(path);
            var s=Create();s.Engage(Yard);Finish(s);var before=MissionCombat.Inspect(s.State);s.MoveParty("door-gate-to-yard");s.ExtractMission();
            foreach(var id in s.State.Expedition.Party.Select(p=>p.UnitId))Assert.That(PersonnelCondition.ArmorWear(s.State,id)[before.Kits[id].ArmorInstanceId],Is.EqualTo(before.PartyArmor[id]));
            var ids=s.State.Expedition.Party.Select(p=>p.UnitId).ToArray();s.PrepareRedeployment();s.Deploy(ids);
            foreach(var id in ids)Assert.That(CharacterLoadouts.Party(s.State,id).ArmorHp,Is.EqualTo(before.PartyArmor[id]));
            Assert.That(File.ReadAllText(path),Is.EqualTo(appearances));
        }
        [Test] public void Schema36ActiveBattleLoadsAndFinishesWithItsOriginalDamageAndOutcomes()
        {
            var s=Create(legacy:true);s.Engage(Yard);s.AdvanceCombatRound();var old=MissionCombat.Inspect(s.State);
            var prior=JObject.Parse(Json);prior.Property("characterLoadouts").Remove();var save=new CampaignSaveCodec(prior.ToString()).Serialize(new SavedSession(s.State,null));
            var codec=new CampaignSaveCodec(Json);var loaded=new CampaignSession(codec.Deserialize(save).Campaign,null);Assert.That(MissionCombat.Active(loaded.State).Loadouts,Is.Null);
            Assert.That(MissionCombat.Inspect(loaded.State).PartyHealth,Is.EquivalentTo(old.PartyHealth));Assert.That(MissionCombat.Inspect(loaded.State).GuardHealth,Is.EquivalentTo(old.GuardHealth));
            Finish(s);Finish(loaded);Assert.That(loaded.State.Expedition.Combat.Battles.Last().Rounds,Is.EqualTo(s.State.Expedition.Combat.Battles.Last().Rounds));Assert.That(MissionCombat.Inspect(loaded.State).PartyHealth,Is.EquivalentTo(MissionCombat.Inspect(s.State).PartyHealth));
            codec.Deserialize(codec.Serialize(new SavedSession(loaded.State,null)));
        }
        [Test] public void FourPersonYardFightIsBoundedAcrossTargetSeedsAndStillSpendsArmor()
        {
            foreach(uint seed in new uint[]{1,2,17,99}){var s=Create(seed);s.Engage(Yard);int armor=MissionCombat.Inspect(s.State).PartyArmor.Values.Sum();Finish(s);var view=MissionCombat.Inspect(s.State);
                Assert.That(s.State.Expedition.Combat.Battles.Last().Outcome,Is.EqualTo("WON"));Assert.That(s.State.Expedition.Combat.Battles.Last().Rounds,Is.InRange(3,6));Assert.That(view.PartyArmor.Values.Sum(),Is.LessThan(armor));Assert.That(view.PartyHealth.Values.Sum(),Is.GreaterThan(250));}
        }
        [TestCase("incident-holding-guards")][TestCase("incident-security-guards")][TestCase("incident-office-guards")]
        public void AuthoredEncountersHaveBoundedDurabilityAndThreat(string incident)
        {
            // Isolate each authored group in the same test arena to compare pacing.
            var s=Create(17,isolatedEncounter:incident);s.Engage(incident);int armor=MissionCombat.Inspect(s.State).PartyArmor.Values.Sum();Finish(s);
            var battle=s.State.Expedition.Combat.Battles.Last();var view=MissionCombat.Inspect(s.State);
            Assert.That(battle.Outcome,Is.EqualTo("WON"));Assert.That(battle.Rounds,Is.InRange(2,8));Assert.That(view.PartyHealth.Values.Count(h=>h>0),Is.GreaterThanOrEqualTo(3));
            Assert.That(view.PartyArmor.Values.Sum(),Is.LessThan(armor));
        }
    }
}
