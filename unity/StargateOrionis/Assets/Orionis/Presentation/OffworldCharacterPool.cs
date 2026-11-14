using System;
using System.Collections.Generic;
using System.Linq;
using Orionis.Application;
using Orionis.Domain;
using Orionis.CharacterArt;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Orionis.Presentation
{
    // Presentation-only render pool. Mission actions, time and stage state
    // remain authoritative; motion between committed locations is cosmetic.
    [DefaultExecutionOrder(1000)]
    public sealed class OffworldCharacterPool : MonoBehaviour
    {
        public sealed class Motion
        {
            public Orionis.Presentation.Navigation.DestinationActorMotion Local;
            public string Expedition,Stage;public Vector2 From,Target;public float Start,Duration,Yaw;public readonly List<Vector2> Route=new List<Vector2>();
            private float Distance=>Route.Zip(Route.Skip(1),(a,b)=>Vector2.Distance(a,b)).Sum();
            public Vector2 Position(float now)
            {
                if(Local!=null){Yaw=Local.Facing-180;return Local.Position;}
                if(Route.Count<2)return Target;float left=Mathf.Clamp01(Duration<=0?1:(now-Start)/Duration)*Distance;
                for(int i=1;i<Route.Count;i++){float length=Vector2.Distance(Route[i-1],Route[i]);if(left<=length){var delta=Route[i]-Route[i-1];if(delta.sqrMagnitude>.00001f)Yaw=Mathf.Atan2(-delta.x,delta.y)*Mathf.Rad2Deg;return Vector2.Lerp(Route[i-1],Route[i],length==0?1:left/length);}left-=length;}return Target;
            }
            public bool Walking(float now)=>Local!=null?Local.State==Orionis.Presentation.Navigation.DestinationActorMotion.MotionState.Moving&&!Local.IsYielding&&Local.MovementSpeed>.0001f:Duration>0&&now<Start+Duration;
            public bool Approaching=>Local!=null&&(Local.State==Orionis.Presentation.Navigation.DestinationActorMotion.MotionState.Moving||Local.State==Orionis.Presentation.Navigation.DestinationActorMotion.MotionState.Turning);
            private Vector2 watchedTarget,progressPosition;
            private string watchedStage;
            private float waitingSeconds,travelSeconds,travelLimit;

            public bool RecoverStalledTravel(CampaignState state,float seconds,Func<Vector2,Vector2?> findFreePosition)
            {
                if(Stage!=state.Expedition.StageId||Local?.State!=Navigation.DestinationActorMotion.MotionState.Moving)
                {
                    watchedStage=null;
                    return false;
                }
                if(watchedStage!=Stage||watchedTarget!=Target)
                {
                    watchedStage=Stage;
                    watchedTarget=Target;
                    progressPosition=Local.Position;
                    waitingSeconds=travelSeconds=0;
                    var previous=Local.Position;
                    float distance=0;
                    foreach(var point in Local.RemainingRoute)
                    {
                        distance+=Vector2.Distance(previous,point);
                        previous=point;
                    }
                    // Allow normal turns, detours and queued room crossings.
                    travelLimit=8+distance/.4f*2;
                }
                travelSeconds+=seconds;
                waitingSeconds+=seconds;
                if(Vector2.Distance(progressPosition,Local.Position)>.12f)
                {
                    progressPosition=Local.Position;
                    waitingSeconds=0;
                }
                if(waitingSeconds<2.5f&&travelSeconds<travelLimit)return false;
                var destination=findFreePosition(Target);
                if(!destination.HasValue)return false;
                // Stage travel and field work are already authoritative. A
                // failed cosmetic route cannot leave the party behind forever.
                Local=KeyedMissionLocations.Motion(state,destination.Value,Local.TargetFacing);
                watchedStage=null;
                return true;
            }
            public void EnterDestinationRoom(CampaignState state,IEnumerable<Vector2> blockers=null)
            {
                if(Local==null||Local.AllowsDetours||Stage!=state.Expedition.StageId||Local.State!=Navigation.DestinationActorMotion.MotionState.Moving)return;
                if(!KeyedMissionLocations.Navigation(state).CanStand(Local.Position))return;
                if(TryPlanInsideRoom(state,Local.Position,Target,Local.TargetFacing,blockers))return;
                TryPlanInsideRoom(state,Local.Position,Target,Local.TargetFacing);
            }
            private bool TryPlanInsideRoom(CampaignState state,Vector2 current,Vector2 target,float facing,IEnumerable<Vector2> blockers=null)
            {
                try
                {
                    var next=KeyedMissionLocations.Motion(state,current,Local?.Facing??Yaw+180,blockers);
                    next.GoTo(target,facing);
                    Local=next;
                    return true;
                }
                catch(InvalidOperationException) { return false; }
            }
            public void Move(string expedition,Vector2 point,float now,CampaignState state,float? facing=null,IEnumerable<Vector2> blockers=null)
            {
                string stage=state.Expedition.StageId;
                if(Expedition!=expedition){Local=null;Expedition=expedition;Stage=stage;From=Target=point;Duration=0;Yaw=(facing??180)-180;Route.Clear();Route.Add(point);try{Local=KeyedMissionLocations.Motion(state,KeyedMissionLocations.SafePoint(state,point),Yaw+180);}catch(InvalidOperationException){Local=null;}return;}
                if(Stage==stage&&(point-Target).sqrMagnitude<.0001f){if(Local!=null&&facing.HasValue&&Mathf.Abs(Mathf.DeltaAngle(Local.TargetFacing,facing.Value))>.01f) Local.FaceOnArrival(facing.Value);return;}
                var current=Position(now);
                if(Stage==stage && KeyedMissionLocations.Navigation(state).CanStand(current))
                {
                    if(TryPlanInsideRoom(state,current,point,facing??Yaw+180,blockers)||
                       (blockers!=null&&TryPlanInsideRoom(state,current,point,facing??Yaw+180)))
                    {
                        From=current;
                        Target=point;
                        Duration=0;
                    }
                    return;
                }
                var tail=Local!=null&&Local.State==Navigation.DestinationActorMotion.MotionState.Moving?Local.RemainingRoute.ToList():new List<Vector2>();bool legacyWalking=Local==null&&Walking(now);Local=null;
                if(legacyWalking){float consumed=Mathf.Clamp01((now-Start)/Duration)*Distance;for(int i=1;i<Route.Count;i++){float length=Vector2.Distance(Route[i-1],Route[i]);if(consumed<length)tail.Add(Route[i]);consumed-=length;}}
                // When another doorway is committed, keep the unfinished door
                // legs but discard the old room's parking excursion.
                var sourceNavigation=KeyedMissionLocations.Navigation(state,Stage);
                Vector2 routeStart=Target;
                if(sourceNavigation.CanStand(current))
                {
                    tail.Clear();
                    routeStart=current;
                }
                else
                {
                    int entry=tail.FindIndex(sourceNavigation.CanStand);
                    if(entry>=0)
                    {
                        routeStart=tail[entry];
                        tail.RemoveRange(entry+1,tail.Count-entry-1);
                    }
                }
                var next=KeyedMissionLocations.ThroughRooms(state,Stage,stage,routeStart,point);
                // Several committed moves can arrive between render frames (or
                // after a load). An unavailable cosmetic route must not strand
                // the model in an earlier room or interpolate through hidden cells.
                if(next.Count<2&&next.Last()!=point){From=Target=KeyedMissionLocations.SafePoint(state,point);Stage=stage;Start=now;Duration=0;Route.Clear();Route.Add(Target);try{Local=KeyedMissionLocations.Motion(state,Target,Yaw+180);}catch(InvalidOperationException){Local=null;}return;}
                Route.Clear();Route.Add(current);Route.AddRange(tail);Route.AddRange(next.Skip(1));From=current;Target=Route.Last();
                try { Local=KeyedMissionLocations.CorridorMotion(state,Stage,stage,current,Yaw+180,Route,facing??Yaw+180); }
                catch(InvalidOperationException)
                {
                    // Committed stage travel must not strand a render model or cross a wall.
                    Local=KeyedMissionLocations.Motion(state,Target,facing??Yaw+180);
                    Route.Clear();
                    Route.Add(Target);
                }
                Stage=stage;Start=now;Duration=Distance*.25f;
            }
        }
        private sealed class Rig
        {
            public CampaignState EquipmentState;
            public string AppearanceScope;
            public string Pose;public GameObject[] Weapons;public GameObject Root,Model;public Animator Actor;public Camera Camera;public Transform Aim;public RenderTexture Texture;public Motion Motion;public float LastVisible,Yaw;public Vector2? AimDelta;public readonly List<OffworldMapUnit> Views=new List<OffworldMapUnit>();
        }
        private OffworldCharacterCatalog catalog;private CampaignSession owner;private readonly Dictionary<string,Rig> rigs=new Dictionary<string,Rig>();private readonly Dictionary<string,Motion> motions=new Dictionary<string,Motion>();private int nextSlot;
        private readonly Dictionary<string,(string stage,Vector2 point,float facing,string scope)> goals=new Dictionary<string,(string,Vector2,float,string)>();
        private string placementScope;private Navigation.ActorRoomLayout roomLayout;
        private void EnsureRoomLayout(string expedition)
        {
            var state=owner.State;string stage=state.Expedition.StageId;
            var npcs=OffworldSceneActors.Visible(state).Where(a=>!string.IsNullOrWhiteSpace(a.profile)).ToArray();
            string signature=expedition+"/"+stage+"/"+string.Join(",",npcs.Select(a=>a.id).OrderBy(id=>id))+"/"+string.Join(",",state.Expedition.Party.Select(p=>p.UnitId));
            if(placementScope==signature&&roomLayout!=null)return;
            var cells=state.Base.MissionMap.Stages.Single(r=>r.Id==stage).Cells.Select(c=>new Vector2Int(c.X,c.Y));
            var doors=state.Base.MissionMap.Doors.Where(d=>d.From==stage||d.To==stage).Select(d=>KeyedMissionLocations.Door(state,d.Id)).Select(d=>d.From==stage?d.FromCell:d.ToCell).Select(c=>new Vector2(c.X+.5f,c.Y+.5f));
            var layout=new Navigation.ActorRoomLayout(KeyedMissionLocations.Navigation(state),cells,doors);
            // Explicitly keyed people reserve before fallback NPC placements.
            foreach(var npc in npcs.Where(a=>KeyedMissionLocations.Find(state,a.id,true)!=null).OrderBy(a=>a.id,StringComparer.Ordinal))layout.Reserve("npc/"+npc.id,KeyedMissionLocations.ActorPoint(state,npc.id,npc.point));
            foreach(var member in state.Expedition.Party)layout.Reserve(member.UnitId,Vector2.zero,true);
            foreach(var npc in npcs.Where(a=>KeyedMissionLocations.Find(state,a.id,true)==null).OrderBy(a=>a.id,StringComparer.Ordinal))layout.Reserve("npc/"+npc.id,npc.point);
            roomLayout=layout;placementScope=signature;
        }
        public bool Approaching(string actor)=>actor!=null&&motions.TryGetValue(actor,out var m)&&m.Approaching;
        public void CancelApproach(string actor)
        {
            if(actor==null||!motions.TryGetValue(actor,out var motion))return;
            var state=owner.State;
            var point=motion.Position(Time.unscaledTime);
            if(!KeyedMissionLocations.Navigation(state).CanStand(point))return;
            motion.Local?.Stop();
            goals[actor]=(state.Expedition.StageId,point,motion.Yaw+180,state.Expedition.MissionId+"/"+state.Expedition.StartedTick);
        }
        public bool Approach(string actor,string target,bool stayNearTarget=false)
        {
            var state=owner.State;
            string scope=state.Expedition.MissionId+"/"+state.Expedition.StartedTick;
            EnsureRoomLayout(scope);
            var marker=KeyedMissionLocations.Find(state,target,true);
            bool isNpc=roomLayout.Positions.TryGetValue("npc/"+target,out var point);
            if(!isNpc&&marker!=null)point=KeyedMissionLocations.Point(state,marker);
            else if(!isNpc)
            {
                var anchor=state.Base.MissionMap.Doors.FirstOrDefault(door=>door.Id==target&&(door.From==state.Expedition.StageId||door.To==state.Expedition.StageId));
                if(anchor==null)return false;
                anchor=KeyedMissionLocations.Door(state,anchor.Id);
                var cell=anchor.From==state.Expedition.StageId?anchor.FromCell:anchor.ToCell;
                point=new Vector2(cell.X+.5f,cell.Y+.5f);
            }
            float facing=(float?)marker?["facing"]??0;
            var occupied=motions.Where(p=>p.Key!=actor&&rigs.TryGetValue(p.Key,out var rig)&&rig.Views.Any(v=>v!=null&&v.isActiveAndEnabled))
                .SelectMany(p=>new[]{p.Value.Position(Time.unscaledTime),p.Value.Target})
                .Concat(roomLayout.Positions.Where(p=>p.Key!=actor).Select(p=>p.Value));
            motions.TryGetValue(actor,out var motion);
            var from=motion?.Position(Time.unscaledTime)??point;
            if(motion!=null&&!KeyedMissionLocations.Navigation(state).CanStand(from))from=motion.Target;
            if(!roomLayout.TryApproach(point,from,facing,occupied,out point,out facing,stayNearTarget))return false;
            goals[actor]=(state.Expedition.StageId,point,facing,scope);
            motion?.Move(scope,point,Time.unscaledTime,state,facing,VisibleBlockers(actor));
            return true;
        }
        public MapWorldSurface WorldSurface {get;set;}
        public int RigCount=>rigs.Count;
        public static OffworldCharacterPool For(PrototypeBootstrap root,CampaignSession session)
        {
            var pool=root.GetComponent<OffworldCharacterPool>();if(pool==null)pool=root.gameObject.AddComponent<OffworldCharacterPool>();
            if(pool.owner!=session){pool.Clear();pool.owner=session;pool.catalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");}return pool;
        }
        public bool Attach(OffworldMapUnit view,string unit,string profession,Vector2 target,string expedition)
        {
            var profile=OffworldCharacterModels.Profile(catalog,unit,profession);if(profile?.prefab==null)return false;
            string appearanceScope=unit.StartsWith("npc/")?owner.State.Expedition.MissionId+"/"+unit:unit;
            if(rigs.TryGetValue(unit,out var prior)&&prior.AppearanceScope!=appearanceScope){Dispose(prior);rigs.Remove(unit);}
            EnsureRoomLayout(expedition);if(roomLayout.Positions.TryGetValue(unit,out var parked))target=parked;
            float? goalFacing=unit.StartsWith("npc/")?KeyedMissionLocations.Facing(owner.State,unit.Substring(4)):null;
            if(goals.TryGetValue(unit,out var goal)){if(goal.stage==owner.State.Expedition.StageId&&goal.scope==expedition){target=goal.point;goalFacing=goal.facing;}else goals.Remove(unit);}
            if(!motions.TryGetValue(unit,out var motion))motions[unit]=motion=new Motion();motion.Move(expedition,target,Time.unscaledTime,owner.State,goalFacing);
            if(!rigs.TryGetValue(unit,out var rig))
            {
                rig=new Rig{Root=new GameObject("Offworld render "+unit),Motion=motion,LastVisible=Time.unscaledTime};rig.Root.transform.SetParent(transform,false);rig.Root.transform.position=new Vector3(1000+nextSlot++*10,-1000,1000);
                rig.Model=Instantiate(profile.prefab,rig.Root.transform,false);rig.Model.transform.localScale*=GameMapArt.CharacterScale;rig.Actor=rig.Model.GetComponentInChildren<Animator>();rig.Actor.keepAnimatorStateOnDisable=true;rig.Actor.applyRootMotion=false;rig.Actor.fireEvents=false;rig.Actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                rig.AppearanceScope=appearanceScope;
                var appearance=unit.StartsWith("npc/")?CharacterAppearanceSettings.Npc(owner.State.Expedition.MissionId,unit.Substring(4)):CharacterAppearanceSettings.Unit(unit);
                if(appearance!=null)CharacterAppearanceLibrary.Load()?.Apply(rig.Model,appearance);
                Orionis.PropArt.PropPaint.Apply(rig.Model);
                foreach(var t in rig.Root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=catalog.renderLayer;
                ActorPrefabOptimization.Prepare(rig.Model);rigs[unit]=rig;
            }
            if(WorldSurface==null&&rig.Camera==null)CreatePortrait(rig,unit);
            ConfigureWeapon(rig,unit);
            rig.Views.Add(view);view.Texture=rig.Texture;return true;
        }
        private void CreatePortrait(Rig rig,string unit)
        {
                var cameraObject=new GameObject("Offworld portrait camera",typeof(Camera));cameraObject.transform.SetParent(rig.Root.transform,false);rig.Camera=cameraObject.GetComponent<Camera>();rig.Camera.enabled=false;rig.Camera.orthographic=true;rig.Camera.orthographicSize=1.65f;rig.Camera.clearFlags=CameraClearFlags.SolidColor;rig.Camera.backgroundColor=Color.clear;rig.Camera.cullingMask=1<<catalog.renderLayer;rig.Camera.nearClipPlane=.1f;rig.Camera.farClipPlane=30;rig.Camera.allowHDR=false;rig.Camera.allowMSAA=false;
                var center=rig.Root.transform.position+new Vector3(0,1.15f,0);float pitch=60*Mathf.Deg2Rad;cameraObject.transform.position=center+new Vector3(0,Mathf.Sin(pitch)*8.485281f,Mathf.Cos(pitch)*8.485281f);cameraObject.transform.rotation=Quaternion.Euler(60,180,0);rig.Camera.GetUniversalAdditionalCameraData().SetRenderer(catalog.rendererIndex);
                rig.Texture=new RenderTexture(96,128,24,RenderTextureFormat.ARGB32){name="Offworld "+unit,filterMode=FilterMode.Point,antiAliasing=1};rig.Texture.Create();rig.Camera.targetTexture=rig.Texture;
        }
        public bool TryPosition(string unit,out Vector2 position)
        {
            if(unit!=null&&motions.TryGetValue(unit,out var motion)){position=motion.Position(Time.unscaledTime);return true;}
            position=default;return false;
        }
        public string CombatTarget(string unit)=>MissionCombat.TargetFor(owner.State,unit.StartsWith("npc/")?unit.Substring(4):unit);
        public bool Walking(string unit)=>motions.TryGetValue(unit,out var motion)&&motion.Walking(Time.unscaledTime);
        private void ConfigureWeapon(Rig rig,string unit)
        {
            if(rig.EquipmentState==owner.State)return;rig.EquipmentState=owner.State;
            string weapon=OffworldCharacterModels.Weapon(owner,unit);
            if(rig.Weapons!=null)foreach(var old in rig.Weapons)old.SetActive(false);
            if(!string.IsNullOrEmpty(weapon)&&!rig.Model.GetComponentsInChildren<Transform>(true).Any(t=>t.name==weapon)){
                var source=Resources.Load<GameObject>("CombatWeapons/"+weapon);
                var socket=rig.Model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="WeaponContainer");
                if(source!=null&&socket!=null){var prop=Instantiate(source,socket,false);prop.name=weapon;foreach(var t in prop.GetComponentsInChildren<Transform>(true))t.gameObject.layer=catalog.renderLayer;Orionis.PropArt.PropPaint.Apply(prop);}
            }
            rig.Weapons=rig.Model.GetComponentsInChildren<Transform>(true).Where(t=>t.name==weapon).Select(t=>t.gameObject).ToArray();
            // The selected Toon Soldiers rifle mesh runs towards local -X.
            rig.Aim=rig.Weapons.SelectMany(w=>w.GetComponentsInChildren<MeshFilter>(true)).FirstOrDefault()?.transform;
        }
        private static bool Visible(Rig rig)=>rig.Views.Any(view=>view!=null&&view.isActiveAndEnabled);
        private IEnumerable<Vector2> VisibleBlockers(string actor)=>rigs.Where(pair=>pair.Key!=actor&&Visible(pair.Value)&&!pair.Value.Motion.Approaching)
            .Select(pair=>pair.Value.Motion.Position(Time.unscaledTime));
        private void Update()
        {
            if(owner?.State.Expedition!=null)
            {
                foreach(var pair in rigs)
                    if(!pair.Key.StartsWith("npc/",StringComparison.Ordinal)&&Visible(pair.Value))
                        pair.Value.Motion.EnterDestinationRoom(owner.State,VisibleBlockers(pair.Key));
            }
            var fleet=rigs.OrderBy(p=>p.Key,StringComparer.Ordinal).Where(p=>p.Value.Views.Any(v=>v!=null&&v.isActiveAndEnabled&&v.gameObject.activeInHierarchy)).Select(p=>p.Value.Motion.Local).Where(m=>m!=null).ToArray();
            float seconds=Mathf.Min(Time.unscaledDeltaTime,.1f);
            Orionis.Presentation.Navigation.ActorAvoidance.Step(fleet,seconds);
            if(owner?.State.Expedition!=null&&roomLayout!=null)
            {
                foreach(var pair in rigs)
                {
                    if(pair.Key.StartsWith("npc/",StringComparison.Ordinal)||!Visible(pair.Value))continue;
                    string actor=pair.Key;
                    pair.Value.Motion.RecoverStalledTravel(owner.State,seconds,target=>roomLayout.FindRecoveryPosition(target,
                        rigs.Where(other=>other.Key!=actor&&Visible(other.Value)).SelectMany(other=>new[]{other.Value.Motion.Position(Time.unscaledTime),other.Value.Motion.Target})));
                }
            }
            foreach(var pair in rigs.ToArray())
            {
                var rig=pair.Value;ConfigureWeapon(rig,pair.Key);rig.Views.RemoveAll(v=>v==null);bool visible=rig.Views.Any(v=>v.isActiveAndEnabled&&v.gameObject.activeInHierarchy);
                rig.Model.SetActive(visible);if(visible){rig.LastVisible=Time.unscaledTime;rig.Motion.Position(Time.unscaledTime);var pose=Pose(pair.Key,rig.Motion.Walking(Time.unscaledTime));
                    float yaw=rig.Motion.Yaw;rig.AimDelta=null;var target=CombatTarget(pair.Key);string key=target!=null&&owner.State.Expedition.Party.Any(p=>p.UnitId==target)?target:"npc/"+target;
                    var orbit=MissionMapNavigation.State(owner);
                    if(target==null&&pose=="Talk"&&!rig.Motion.Approaching)
                    {
                        var scene=owner.State.Base.Mission.Travel.Conversations.FirstOrDefault(value=>value.Id==owner.State.Expedition.Travel.SceneId);
                        if(scene!=null)
                        {
                            key=pair.Key.StartsWith("npc/",StringComparison.Ordinal)?orbit.PendingActor:"npc/"+scene.NpcId;
                            if(key!=null&&key!=pair.Key&&motions.ContainsKey(key))target=key;
                        }
                    }var facing=MapOrbit.Delta(new Vector2(-Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad)),orbit.Pitch,orbit.Yaw);yaw=Mathf.Atan2(-facing.x,facing.y)*Mathf.Rad2Deg;
                    if(pose=="Fire"&&target!=null&&motions.TryGetValue(key,out var other)){var delta=MapOrbit.Delta(other.Position(Time.unscaledTime)-rig.Motion.Position(Time.unscaledTime),orbit.Pitch,orbit.Yaw);rig.AimDelta=delta;yaw=Mathf.Atan2(-delta.x,delta.y)*Mathf.Rad2Deg;}
                    rig.Yaw=WorldSurface==null?yaw:rig.Motion.Yaw+180;
                    if(WorldSurface!=null){rig.Root.transform.position=WorldSurface.Position(rig.Motion.Position(Time.unscaledTime));if(target!=null&&key!=null&&motions.TryGetValue(key,out var aim)){var delta=aim.Position(Time.unscaledTime)-rig.Motion.Position(Time.unscaledTime);rig.Yaw=Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg;}rig.AimDelta=null;}
                    rig.Actor.SetBool("Moving",pose=="Walk");
                    // Enter death directly so an outgoing Walk -> Idle transition cannot
                    // interrupt it. A reused/re-enabled rig must retain the final pose.
                    if(pose=="Down"){if(rig.Pose!=pose)rig.Actor.Play("Down",0,rig.Pose==null?.99f:0);else if(!rig.Actor.GetCurrentAnimatorStateInfo(0).IsName("Down"))rig.Actor.Play("Down",0,.99f);}
                    else if(rig.Pose==null)rig.Actor.Play(pose,0,IdleVariant(pair.Key)/101f);
                    else if(rig.Pose!=pose)rig.Actor.CrossFadeInFixedTime(pose,.12f);
                    rig.Pose=pose;foreach(var weapon in rig.Weapons)weapon.SetActive(pose=="Fire"||pose=="Walk"||pose=="Idle");}
                else if(Time.unscaledTime-rig.LastVisible>10){Dispose(rig);rigs.Remove(pair.Key);}
            }
        }
        private string Pose(string id,bool walking)
        {
            var state=owner?.State;if(state?.Expedition==null)return walking?"Walk":"Idle";
            bool npc=id.StartsWith("npc/");string instance=npc?id.Substring(4):id;
            var combat=MissionCombat.Inspect(state);
            if((npc&&combat.GuardHealth.TryGetValue(instance,out var guard)&&guard==0)||(!npc&&combat.PartyHealth.TryGetValue(instance,out var hp)&&hp==0))return "Down";
            if(walking)return "Walk";
            if(MissionCombat.Active(state)!=null&&MissionCombat.TargetFor(state,instance)!=null)return "Fire";
            var travel=state.Expedition.Travel;
            if(travel.SceneId!=null){var scene=state.Base.Mission.Travel.Conversations.Single(s=>s.Id==travel.SceneId);if(!npc||scene.NpcId==instance)return "Talk";}
            var work=travel.Field.Work;
            if(work!=null&&(work.ActorId==instance||work.Assignments.Any(a=>a.ActorId==instance))){var recipe=MissionField.Requirements(state,work.RecipeId);if(recipe.Profession=="DIPLOMAT")return "Talk";if(MissionCare.Recipe(state,work.RecipeId)!=null)return "LowReach";return "Work";}
            var placement=npc?catalog.sceneActors.FirstOrDefault(a=>a.id==instance):null;
            if(placement?.workingIdle==true)return new[]{"Work","LowReach","Work","Idle"}[IdleVariant(id)%4];
            return "Idle";
        }
        private int IdleVariant(string id)
        {string key=id.StartsWith("npc/")?PresentationArt.NpcPortraitId(owner,id.Substring(4))??id:id;int hash=17;foreach(char c in key)hash=unchecked(hash*31+c);return (hash&int.MaxValue)%101;}
        private void LateUpdate(){foreach(var rig in rigs.Values)if(rig.Model.activeInHierarchy){
            // Humanoid evaluation can write the model root after Update. Apply map
            // facing after animation, immediately before rendering the portrait.
            // Keep the portrait camera fixed on its render root. The 3D map
            // instead rotates the parent so the Animator cannot replace yaw.
            var heading=WorldSurface!=null?rig.Root.transform:rig.Model.transform;
            rig.Root.transform.localRotation=Quaternion.identity;
            rig.Model.transform.localPosition=Vector3.zero;
            rig.Model.transform.localRotation=Quaternion.identity;
            heading.localRotation=Quaternion.Euler(0,rig.Yaw,0);
            if(WorldSurface!=null&&rig.Pose=="Fire"&&rig.Aim!=null){string actor=rigs.First(p=>p.Value==rig).Key;var target=CombatTarget(actor);string key=target!=null&&owner.State.Expedition.Party.Any(p=>p.UnitId==target)?target:"npc/"+target;if(motions.TryGetValue(key,out var aim)){var delta=aim.Position(Time.unscaledTime)-rig.Motion.Position(Time.unscaledTime);var barrel=rig.Aim.TransformDirection(Vector3.left);float correction=Mathf.DeltaAngle(Mathf.Atan2(barrel.x,barrel.z)*Mathf.Rad2Deg,Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg);heading.Rotate(0,correction,0,Space.World);}}

            if(rig.AimDelta.HasValue&&rig.Aim!=null){
                // Match the actual animated barrel, not the model's forward axis.
                // Portraits are projected by a pitched camera then stretched into
                // square map markers; invert that projection before matching yaw.
                var delta=rig.AimDelta.Value;var right=rig.Camera.transform.right;right.y=0;var up=rig.Camera.transform.up;up.y=0;
                var desired=right*(delta.x*rig.Camera.aspect/right.sqrMagnitude)-up*(delta.y/up.sqrMagnitude);
                var barrel=rig.Aim.TransformDirection(Vector3.left);
                // Retain the clip's slight barrel pitch while solving the
                // horizontal angle that projects onto the target exactly.
                var offset=-up*(barrel.y*rig.Camera.transform.up.y/up.sqrMagnitude);
                float a=desired.sqrMagnitude,b=Vector3.Dot(desired,offset),c=offset.sqrMagnitude-(barrel.x*barrel.x+barrel.z*barrel.z);
                if(a>.000001f)desired=desired*((-b+Mathf.Sqrt(Mathf.Max(0,b*b-a*c)))/a)+offset;
                float correction=Mathf.DeltaAngle(Mathf.Atan2(barrel.x,barrel.z)*Mathf.Rad2Deg,Mathf.Atan2(desired.x,desired.z)*Mathf.Rad2Deg);
                heading.Rotate(0,correction,0,Space.World);
            }
            if(WorldSurface==null)RenderPipeline.SubmitRenderRequest(rig.Camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rig.Texture});}}
        private static void Dispose(Rig rig){if(rig.Texture!=null){rig.Texture.Release();Destroy(rig.Texture);}if(rig.Root!=null)Destroy(rig.Root);}
        private void Clear(){foreach(var rig in rigs.Values){foreach(var view in rig.Views)if(view!=null)view.Detach();Dispose(rig);}rigs.Clear();motions.Clear();goals.Clear();roomLayout=null;placementScope=null;nextSlot=0;}
        internal void DiscardReloadedRigs()
        {
            foreach(Transform child in transform)
            {
                if(!child.name.StartsWith("Offworld render ",StringComparison.Ordinal))continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
        private void OnDestroy()=>Clear();
    }
}
