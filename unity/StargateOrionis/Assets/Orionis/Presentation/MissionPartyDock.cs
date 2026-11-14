using System;
using System.Collections.Generic;
using System.Linq;
using Orionis.Application;
using Orionis.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Orionis.Presentation
{
    public sealed class MissionPartyActionButton : MonoBehaviour
    {public string ActionId,ActorId,TargetId;public int ReferenceNumber;public bool Confirmation;}
    public sealed class MissionTargetReference : MonoBehaviour
    {public string TargetId;public int ReferenceNumber;}

    public sealed class MissionPartyDock : MonoBehaviour
    {
        public static Text Label(RectTransform parent,string text,int size=13)
        {var label=PrototypeUi.Label(parent,text,size);label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;return label;}
        public static RectTransform Pixel(string name,Transform parent,float x,float y,float width,float height)
        {var rect=PrototypeUi.Rect(name,parent,new Vector2(0,1),new Vector2(0,1));rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);return rect;}
        public static string Skill(MissionRoomAction action)
        {
            if(action.Kind=="SECURE")return "Secure";
            if(action.Operation==MissionRoomOperation.Response)return action.Response?.Profession==null?action.Title:(action.Response.Profession=="SCOUT"?"ST":action.Response.Profession.Substring(0,2))+action.Response.MinimumTier+" / "+action.Title;
            if(action.Recipe is FieldActionRecipe recipe){if(recipe.Effects.Any(e=>e.Type=="SET_ITEM_STATE"&&e.StateValue=="DETACHED"))return "Detach";if(recipe.Effects.Any(e=>e.Type=="ADD_TO_PARTY_STORAGE"))return "Collect record";}
            if(action.Title.StartsWith("Mark"))return action.Title.Contains("wreckage only")?"Mark wreckage":"Mark";
            if(action.Kind=="INSPECT")return action.Recipe?.Profession=="SCIENTIST"?"Analyze":"Inspect";
            if(action.Kind=="INTERACT")return action.Title;
            return action.Title.Length>20?action.Kind.Replace('_',' '):action.Title;
        }
        public static string Symbol(MissionRoomAction action)=>action.Kind=="HACK"?"#":action.Kind=="MOVE"?">":action.Kind=="TALK"||action.Kind=="INQUIRE"||action.Kind=="SMALL_TALK"||action.Kind=="PERSUADE"?"?":action.Kind=="STABILIZE"?"+":action.Kind=="SEARCH"?"S":action.Kind=="ENGAGE"?"!":action.Kind=="CANCEL"||action.Kind=="CLOSE_GATE"?"X":action.Kind=="REDIAL"?"O":action.Kind=="KEEP_OPEN"?"<>":"^";
        private static string IconKind(MissionRoomAction action)
        {
            if(action.Operation==MissionRoomOperation.Response&&action.Response?.Profession!=null)return action.Response.Profession=="SCIENTIST"?"SCIENCE":action.Response.Profession=="TECHNICIAN"?"TOOL":action.Response.Profession=="MEDIC"?"MEDIC":action.Response.Profession=="SOLDIER"?"ENGAGE":action.Response.Profession=="SCOUT"?"SEARCH":"TALK";
            if(action.Title.StartsWith("Mark"))return "CRATE";
            if(action.Kind=="MOVE"||action.Kind=="SEARCH"||action.Kind=="ENGAGE"||action.Kind=="REDIAL")return action.Kind;
            if(action.Kind=="TALK"||action.Kind=="INQUIRE"||action.Kind=="SMALL_TALK"||action.Kind=="PERSUADE")return "TALK";
            if(action.Kind=="HACK"||Skill(action)=="Detach")return "TOOL";
            if(action.Kind=="STABILIZE")return "MEDIC";
            if(action.Kind=="CANCEL"||action.Kind=="CLOSE_GATE")return "CANCEL";
            if(action.Kind=="INSPECT")return action.Recipe?.Profession=="SCIENTIST"?"SCIENCE":"SEARCH";
            return "EXTRACT";
        }
        public static Button Hex(string name,Transform parent,float x,float y,int reference,MissionRoomAction action,string actor,Color border,Text details,string description,Action click,bool enabled=true,string control=null)
        {
            var rect=Pixel(name,parent,x,y,48,48);var graphic=rect.gameObject.AddComponent<MapActionHex>();graphic.BorderColor=border;graphic.color=enabled?new Color(.055f,.16f,.19f):new Color(.10f,.12f,.14f);graphic.Details=details;graphic.Description=description;
            bool specialist=control==null&&action.Operation==MissionRoomOperation.Response&&action.Response?.Profession!=null;
            if(specialist){if(enabled)graphic.color=new Color(.38f,.28f,.07f);var badge=Label(Pixel("Specialist reply badge",rect,34,1,12,15),"*",18);badge.color=new Color(1,.85f,.35f);badge.alignment=TextAnchor.MiddleCenter;badge.raycastTarget=false;graphic.Description="Specialist reply: "+action.Response.Profession+" "+action.Response.MinimumTier+"\n"+description;}
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=graphic;button.transition=Selectable.Transition.None;button.interactable=enabled;button.onClick.AddListener(()=>click());
            var data=rect.gameObject.AddComponent<MissionPartyActionButton>();data.ActionId=action.Id;data.ActorId=actor;data.TargetId=action.Target;data.ReferenceNumber=reference;data.Confirmation=control!=null;
            if(control!=null){var text=Label(PrototypeUi.Rect("Confirmation symbol",rect,Vector2.zero,Vector2.one),control,26);text.alignment=TextAnchor.MiddleCenter;if(!text.font.HasCharacter(control[0]))text.text=control=="✓"?"+":"X";}
            else
            {
                var number=Label(PrototypeUi.Rect("Target number",rect,new Vector2(.1f,.51f),new Vector2(.9f,.95f)),reference.ToString(),16);number.alignment=TextAnchor.MiddleCenter;number.color=enabled?Color.white:Color.gray;
                var icon=PrototypeUi.Rect("Action skill",rect,new Vector2(.26f,.10f),new Vector2(.74f,.51f)).gameObject.AddComponent<MissionSkillGraphic>();icon.Kind=IconKind(action);icon.Direction=action.Direction;icon.color=enabled?Color.white:Color.gray;icon.raycastTarget=false;
                if(!enabled){var locked=PrototypeUi.Rect("Action unavailable",rect,new Vector2(.69f,.02f),new Vector2(.97f,.32f)).gameObject.AddComponent<MissionSkillGraphic>();locked.Kind="LOCK";locked.color=new Color(.95f,.7f,.25f);locked.raycastTarget=false;}
            }
            return button;
        }
        public void Show(CampaignSession session,IReadOnlyList<MissionRoomAction> actions,IReadOnlyList<MissionRoomTarget> targets,Text details,MissionMapNavigation.ViewState navigation,Action<MissionRoomAction,string> select,Action confirm,Action abort)
        {
            var s=session.State;var party=s.Expedition.Party;var work=s.Expedition.Travel.Field.Work;
            var pending=actions.FirstOrDefault(a=>a.Id==navigation.PendingAction);bool selecting=pending!=null;
            for(int index=0;index<party.Count;index++)
            {
                var member=party[index];string actor=member.UnitId;var unit=s.Base.Units.Single(u=>u.Id==actor);var color=PrototypeUi.ParseColor(unit.Color);
                var card=PrototypeUi.Rect("Mission party card "+actor,transform,new Vector2(index/(float)party.Count,0),new Vector2((index+1)/(float)party.Count,1));card.offsetMin=new Vector2(3,2);card.offsetMax=new Vector2(-3,-2);card.gameObject.AddComponent<Image>().color=new Color(.055f,.10f,.13f);var edge=card.gameObject.AddComponent<Outline>();edge.effectColor=color;edge.effectDistance=new Vector2(2,-2);
                Header(card,session,actor,color);
                var viewport=PrototypeUi.Rect("Party action viewport "+actor,card,new Vector2(.02f,.01f),new Vector2(.98f,.59f));viewport.anchorMin=new Vector2(.02f,0);viewport.anchorMax=new Vector2(.98f,0);viewport.pivot=Vector2.zero;viewport.sizeDelta=new Vector2(0,68);viewport.anchoredPosition=new Vector2(0,2);viewport.gameObject.AddComponent<Image>().color=new Color(.04f,.075f,.095f);viewport.gameObject.AddComponent<RectMask2D>();
                var content=PrototypeUi.Rect("Party actions "+actor,viewport,new Vector2(0,1),new Vector2(0,1));content.pivot=new Vector2(0,1);var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.vertical=false;scroll.horizontal=true;scroll.scrollSensitivity=35;scroll.movementType=ScrollRect.MovementType.Clamped;
                var eligible=actions.Where(a=>a.Operation!=MissionRoomOperation.Move&&a.Actors(s).Contains(actor)&&targets.Any(t=>t.Id==a.Target)).ToList();float x=4;
                foreach(var action in eligible)
                {
                    var target=targets.Single(t=>t.Id==action.Target);string description=action.Description(s,actor,target.Number,target.Label);
                    if(action.Operation==MissionRoomOperation.Continue)
                    {
                        Hex("party-continue-"+actor,content,x,0,target.Number,action,actor,color,details,action.Title=="Close conversation"?"The speaker has left. Close this conversation without changing their state.":"Continue the conversation. No time or charges.",()=>select(action,actor),MissionCombat.CanAct(s,actor));Caption(content,x,action.Title,Color.white);x+=60;continue;
                    }
                    if(selecting&&navigation.PendingActor==actor&&pending.Id==action.Id)
                    {
                        Hex("party-confirm-"+actor,content,x,0,target.Number,action,actor,new Color(.25f,.88f,.45f),details,description+"\nConfirm to begin.",confirm,true,"✓");
                        Hex("party-abort-"+actor,content,x+54,0,target.Number,action,actor,new Color(.95f,.28f,.32f),details,"Abort this selection. No time or charges are spent.",abort,true,"X");
                        Caption(content,x,"Confirm",new Color(.5f,1,.6f));Caption(content,x+54,"Abort",new Color(1,.55f,.55f));x+=114;
                    }
                    else
                    {
                        bool enabled=!selecting&&work==null&&action.ActorBlocker(s,actor)==null;
                        if(selecting||work!=null)description+="\nConfirm or abort the current selection first.";
                        Hex("party-action-"+action.Id+"-actor-"+actor,content,x,0,target.Number,action,actor,color,details,description,()=>{navigation.ActionScroll[actor]=-content.anchoredPosition.x;select(action,actor);},enabled);
                        Caption(content,x,Skill(action),enabled?Color.white:Color.gray);x+=60;
                    }
                }
                if(eligible.Count==0){var label=Label(PrototypeUi.Rect("No room actions",viewport,Vector2.zero,Vector2.one),"No room actions",12);label.alignment=TextAnchor.MiddleCenter;label.color=Color.gray;}
                // Reserve the Abort slot before selection, preserving the Confirm
                // position even when the row is scrolled to its far right edge.
                content.sizeDelta=new Vector2(Mathf.Max(1,x+(eligible.Count>0&&!(selecting&&navigation.PendingActor==actor)?54:0)),68);
                navigation.ActionScroll.TryGetValue(actor,out float position);Canvas.ForceUpdateCanvases();content.anchoredPosition=new Vector2(-Mathf.Clamp(position,0,Mathf.Max(0,content.rect.width-viewport.rect.width)),0);
                scroll.onValueChanged.AddListener(point=>navigation.ActionScroll[actor]=-content.anchoredPosition.x);
                if(content.rect.width>viewport.rect.width)
                {
                    var track=PrototypeUi.Rect("Party action scrollbar "+actor,viewport,Vector2.zero,new Vector2(1,0));track.pivot=Vector2.zero;track.sizeDelta=new Vector2(0,5);track.gameObject.AddComponent<Image>().color=new Color(.07f,.13f,.17f);var bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.LeftToRight;var handle=PrototypeUi.Rect("Action scroll handle",track,Vector2.zero,Vector2.one);var image=handle.gameObject.AddComponent<Image>();image.color=color;bar.handleRect=handle;bar.targetGraphic=image;scroll.horizontalScrollbar=bar;
                }
            }
        }
        private static void Caption(Transform parent,float x,string text,Color tint){var label=Label(Pixel("Action caption",parent,x-5,49,58,18),text,10);label.alignment=TextAnchor.UpperCenter;label.color=tint;label.resizeTextForBestFit=true;label.resizeTextMinSize=8;label.resizeTextMaxSize=10;}
        private static void Header(Transform card,CampaignSession session,string actor,Color color)
        {
            var s=session.State;var unit=s.Base.Units.Single(u=>u.Id==actor);var header=PrototypeUi.Rect("Party identity "+actor,card,new Vector2(.02f,.61f),new Vector2(.98f,.98f));
            header.anchorMin=new Vector2(.02f,0);header.offsetMin=new Vector2(0,72);header.offsetMax=new Vector2(0,-2);
            PresentationArt.Unit(header,actor,unit.Profession);
            var name=Label(PrototypeUi.Rect("Party name",header,new Vector2(.31f,.70f),new Vector2(.99f,.99f)),unit.Name,15);name.resizeTextForBestFit=true;name.resizeTextMinSize=10;name.resizeTextMaxSize=15;
            var loadout=s.Base.Mission.Personnel.Single(p=>p.UnitId==actor);var profession=Label(PrototypeUi.Rect("Party profession",header,new Vector2(.31f,.43f),new Vector2(.99f,.70f)),unit.Profession+" "+unit.Tier+(loadout.BranchId!=null?" / "+loadout.BranchId+" "+loadout.BranchTier:""),10);profession.color=color;profession.resizeTextForBestFit=true;profession.resizeTextMinSize=8;profession.resizeTextMaxSize=10;
            var track=PrototypeUi.Rect("Party health",header,new Vector2(.31f,.26f),new Vector2(.98f,.39f));track.gameObject.AddComponent<Image>().color=new Color(.12f,.2f,.23f);var hp=PrototypeUi.Rect("Party health fill",track,Vector2.zero,Vector2.one).gameObject.AddComponent<PersonnelHealthGraphic>();hp.SetHealth(PersonnelCondition.Health(s,actor),PersonnelCondition.MaximumHealth(s),new Color(.3f,.82f,.5f));hp.raycastTarget=false;
            int slot=0;foreach(var tool in PersonnelCondition.Tools(s,actor)){float left=.31f+slot++*.34f;var icon=PrototypeUi.Rect("Party Tool "+tool.InstanceId,header,new Vector2(left,.01f),new Vector2(left+.09f,.20f)).gameObject.AddComponent<Image>();icon.sprite=PresentationArt.ToolIcon(tool.KitId);icon.preserveAspect=true;icon.raycastTarget=false;var charge=Label(PrototypeUi.Rect("Party Tool charges",header,new Vector2(left+.10f,.01f),new Vector2(left+.30f,.20f)),"T"+tool.Tier+" "+tool.Charges+"/9",10);charge.color=tool.Damaged?new Color(1,.6f,.3f):Color.white;}
        }
    }
}
