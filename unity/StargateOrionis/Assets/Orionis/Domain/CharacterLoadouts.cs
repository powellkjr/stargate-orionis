using System;
using System.Collections.Generic;
using System.Linq;

namespace Orionis.Domain
{
    public sealed class CombatWeapon
    {
        public string Id {get;} public string Label {get;} public string Model {get;} public int Damage {get;}
        public CombatWeapon(string id,string label,string model,int damage){Id=id;Label=label;Model=model;Damage=damage;}
    }
    // Explicit mission-kit snapshots; appearance and Profession Tools are independent.
    public sealed class CombatKit
    {
        public string ActorId {get;} public CombatWeapon Primary {get;} public CombatWeapon Secondary {get;}
        public string ArmorId {get;} public string ArmorInstanceId {get;} public int ArmorMax {get;} public int ArmorHp {get;} public int Health {get;}
        public CombatKit(string actorId,CombatWeapon primary,CombatWeapon secondary,string armorId,string armorInstanceId,int armorMax,int armorHp,int health)
        {ActorId=actorId;Primary=primary;Secondary=secondary;ArmorId=armorId;ArmorInstanceId=armorInstanceId;ArmorMax=armorMax;ArmorHp=armorHp;Health=health;}
        public CombatWeapon Weapon(string slot)=>slot=="primary"?Primary:slot=="secondary"?Secondary:throw new InvalidOperationException("Choose primary or secondary.");
    }
    public sealed class CharacterLoadoutCatalog
    {
        public IReadOnlyDictionary<string,int> ArmorHp {get;}
        public IReadOnlyDictionary<string,CombatWeapon> Weapons {get;}
        public IReadOnlyDictionary<string,CombatKit> Roles {get;} public IReadOnlyDictionary<string,CombatKit> Npcs {get;}
        public CharacterLoadoutCatalog(IDictionary<string,CombatKit> roles,IDictionary<string,CombatKit> npcs,IDictionary<string,int> armorHp,IDictionary<string,CombatWeapon> weapons){Weapons=new System.Collections.ObjectModel.ReadOnlyDictionary<string,CombatWeapon>(weapons);Roles=new System.Collections.ObjectModel.ReadOnlyDictionary<string,CombatKit>(roles);Npcs=new System.Collections.ObjectModel.ReadOnlyDictionary<string,CombatKit>(npcs);ArmorHp=new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(armorHp);}
    }
    public sealed class CombatWeaponChoice
    {
        public string ActorId {get;} public int Round {get;} public string Slot {get;}
        public CombatWeaponChoice(string actorId,int round,string slot){ActorId=actorId;Round=round;Slot=slot;}
    }
    public static class CharacterLoadouts
    {
        public static CombatKit Party(CampaignState s,string id,int? health=null)
        {
            var profile=s.Base.CharacterLoadouts?.Roles[s.Base.Units.Single(u=>u.Id==id).Profession];if(profile==null)return null;
            var member=s.Expedition?.Party.SingleOrDefault(p=>p.UnitId==id);
            var gear=member?.Equipment??UnitEquipment.Loadout(s,id);
            var primary=profile.Primary;var issued=gear.SingleOrDefault(g=>g.Slot=="weapon");
            if(issued!=null){var definition=s.Base.Cargo.Items.Single(c=>c.Id==issued.InstanceId).DefinitionId;var model=s.Base.CharacterLoadouts.Weapons.TryGetValue(definition,out var known)?known.Model:profile.Primary?.Model;primary=new CombatWeapon(issued.InstanceId,issued.Name,model,issued.Damage);}
            var armor=gear.SingleOrDefault(g=>g.Slot=="armor");
            string instance=armor?.InstanceId??"mission-kit/"+id+"/armor";
            int maximum=armor==null?profile.ArmorMax:s.Base.CharacterLoadouts.ArmorHp["STANDARD"];
            var wear=PersonnelCondition.ArmorWear(s,id);int remaining=armor==null&&wear.TryGetValue(instance,out int saved)?saved:maximum;
            // Deployed physical armor cannot be returned/issued while offworld.
            var physical=armor==null?null:s.Cargo.SingleOrDefault(c=>c.Id==instance);
            if(physical?.ArmorHp!=null)remaining=physical.ArmorHp.Value;
            return new CombatKit(id,primary,profile.Secondary,armor==null?profile.ArmorId:"STANDARD",instance,maximum,remaining,health??PersonnelCondition.Health(s,id));
        }
        public static CombatKit Npc(CampaignState s,string id)=>s.Base.CharacterLoadouts?.Npcs.TryGetValue(s.Expedition.MissionId+"/"+id,out var kit)==true?
            new CombatKit(id,kit.Primary,kit.Secondary,kit.ArmorId,"npc/"+s.Expedition.MissionId+"/"+id+"/armor",kit.ArmorMax,kit.ArmorHp,kit.Health):null;
        public static void Hit(IDictionary<string,int> health,IDictionary<string,int> armor,string id,int damage)
        {
            if(damage<0)throw new InvalidOperationException("Negative attack damage.");
            int remaining=armor.TryGetValue(id,out int hp)?hp:0;int absorbed=Math.Min(remaining,damage);armor[id]=remaining-absorbed;
            health[id]=Math.Max(0,health[id]-(damage-absorbed));
        }
        public static void ValidateDefinition(CampaignState s,CombatKit k){
            var expected=s.Expedition.Party.Any(p=>p.UnitId==k.ActorId)?Party(s,k.ActorId,0):Npc(s,k.ActorId);
            string W(CombatWeapon w)=>w==null?"":w.Id+":"+w.Label+":"+w.Model+":"+w.Damage;
            if(expected==null||W(expected.Primary)!=W(k.Primary)||W(expected.Secondary)!=W(k.Secondary)||expected.ArmorId!=k.ArmorId||expected.ArmorInstanceId!=k.ArmorInstanceId||expected.ArmorMax!=k.ArmorMax)throw new InvalidOperationException("Combat snapshot differs from authored loadout.");
        }
        public static void Validate(CombatKit k)
        {
            if(k==null||string.IsNullOrEmpty(k.ActorId)||string.IsNullOrEmpty(k.ArmorInstanceId)||k.Health<0||k.Health>100||k.ArmorMax<0||k.ArmorMax>1000||k.ArmorHp<0||k.ArmorHp>k.ArmorMax)
                throw new InvalidOperationException("Invalid combat loadout snapshot.");
            foreach(var w in new[]{k.Primary,k.Secondary}.Where(w=>w!=null))if(string.IsNullOrEmpty(w.Id)||string.IsNullOrEmpty(w.Label)||w.Damage<1||w.Damage>1000)throw new InvalidOperationException("Invalid combat weapon snapshot.");
        }
    }
}
