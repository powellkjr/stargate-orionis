using System;
using System.Linq;
using Orionis.Application;
using Orionis.Domain;
using UnityEngine;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    public sealed class MissionManifestPanel:MonoBehaviour
    {
        private CampaignSession session;private Action back;private string selected;private bool people;private float listPosition=1,detailPosition=1;private string renderedSelection;private bool renderedPeople;
        public void Bind(CampaignSession value,Action close){session=value;back=close;session.MissionChanged+=Render;session.ReceivingChanged+=Render;session.TickCommitted+=Tick;Render();}
        private void OnDestroy(){if(session!=null){session.MissionChanged-=Render;session.ReceivingChanged-=Render;session.TickCommitted-=Tick;}}
        private void Tick(long _) =>Render();
        private void Render()
        {
            var oldList=GetComponentsInChildren<ScrollRect>().FirstOrDefault(x=>x.name=="Manifest list");if(oldList!=null)listPosition=oldList.verticalNormalizedPosition;var oldDetails=GetComponentsInChildren<ScrollRect>().FirstOrDefault(x=>x.name=="Manifest selected details");if(oldDetails!=null&&renderedSelection==selected&&renderedPeople==people)detailPosition=oldDetails.verticalNormalizedPosition;else detailPosition=1;if(renderedPeople!=people)listPosition=1;
            foreach(Transform c in transform){c.gameObject.SetActive(false);Destroy(c.gameObject);}var entries=MissionManifest.Entries(session.State);var visible=entries.Where(e=>people?e.Kind=="People":e.Kind!="People").ToArray();if(!visible.Any(e=>e.Id==selected))selected=visible.FirstOrDefault()?.Id;
            PrototypeUi.Label(PrototypeUi.Rect("Manifest title",transform,new Vector2(.025f,.88f),new Vector2(.75f,.99f)),"Captives & Loot / "+session.State.Base.Mission.Title,24);
            PrototypeUi.Button("Close mission manifest",transform,new Vector2(.80f,.89f),new Vector2(.98f,.97f),"Back to mission",new Color(.12f,.3f,.36f),()=>back());
            PrototypeUi.Button("Manifest people",transform,new Vector2(.025f,.79f),new Vector2(.24f,.86f),"People ("+entries.Count(e=>e.Kind=="People")+")",new Color(.12f,.3f,.36f),()=>{people=true;selected=null;Render();});
            PrototypeUi.Button("Manifest loot",transform,new Vector2(.25f,.79f),new Vector2(.48f,.86f),"Loot & records ("+entries.Count(e=>e.Kind!="People")+")",new Color(.12f,.3f,.36f),()=>{people=false;selected=null;Render();});
            var viewport=PrototypeUi.Rect("Manifest list",transform,new Vector2(.025f,.1f),new Vector2(.40f,.76f));viewport.gameObject.AddComponent<Image>().color=new Color(.04f,.07f,.09f);viewport.gameObject.AddComponent<RectMask2D>();var content=PrototypeUi.Rect("Manifest entries",viewport,new Vector2(0,1),Vector2.one);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,Math.Max(110,visible.Length*110));var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
            for(int n=0;n<visible.Length;n++){var entry=visible[n];var button=PrototypeUi.Button("manifest-"+entry.Id,content,new Vector2(0,1),Vector2.one,entry.Name+"\n"+entry.Location+" / "+entry.Status,entry.Id==selected?new Color(.23f,.4f,.42f):new Color(.12f,.25f,.3f),()=>{selected=entry.Id;Render();});var rect=button.GetComponent<RectTransform>();rect.offsetMin=new Vector2(2,-(n+1)*110+3);rect.offsetMax=new Vector2(-2,-n*110-3);button.GetComponentInChildren<Text>().fontSize=15;}
            var chosen=visible.SingleOrDefault(e=>e.Id==selected);PrototypeUi.ScrollLabel("Manifest selected details",transform,new Vector2(.43f,.12f),new Vector2(.98f,.76f),chosen==null?(people?"No located evacuees or captured people recorded yet.":"No discovered loot or carried records yet. Explore, inspect and mark recoverable objects."):chosen.Name+"\n"+chosen.Kind+"\n\n"+chosen.Details,18);
            Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=listPosition;var detail=GetComponentsInChildren<ScrollRect>().First(x=>x.name=="Manifest selected details");detail.verticalNormalizedPosition=detailPosition;renderedSelection=selected;renderedPeople=people;
            PrototypeUi.Label(PrototypeUi.Rect("Manifest knowledge boundary",transform,new Vector2(.025f,.01f),new Vector2(.98f,.08f)),"Shows discovered mission information and recorded custody. Hidden contents and unrevealed properties remain unknown.",14);
        }
    }
}
