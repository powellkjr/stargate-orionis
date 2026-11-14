using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Infrastructure;
using UnityEngine;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    public sealed class DebugStatePanel : MonoBehaviour
    {
        private CampaignSession session;private CampaignDebugTrace trace;private Func<JObject> context;private Text label;private float nextRefresh;private string path;
        public void Bind(CampaignSession value,CampaignDebugTrace recorder,Func<JObject> presentation)
        {
            session=value;trace=recorder;context=presentation;
            var image=gameObject.AddComponent<Image>();image.color=new Color(.035f,.065f,.085f);
            var copy=gameObject.AddComponent<Button>();copy.targetGraphic=image;copy.transition=Selectable.Transition.None;copy.onClick.AddListener(()=>GUIUtility.systemCopyBuffer=path??label.text);
            label=MissionPartyDock.Label((RectTransform)transform,"Debug state",12);label.rectTransform.offsetMin=new Vector2(6,1);label.rectTransform.offsetMax=new Vector2(-4,-1);label.alignment=TextAnchor.MiddleLeft;Refresh();
        }
        private void Update(){if(session!=null&&Time.unscaledTime>=nextRefresh){nextRefresh=Time.unscaledTime+.35f;Refresh();}}
        private void Refresh()
        {
            try{
                var s=session.State;var selected=session.Selection.Current;var ui=context();
                var record=trace.Capture(new SavedSession(s,selected==null?null:new SelectionReference(selected.Kind,selected.Id),session.MissionReferences,session.BaseDoors,session.MissionResults,session.NpcPortraits),ui);path=record.Path;
                var e=s.Expedition;var t=e?.Travel;var last=t?.History.LastOrDefault(h=>h.ActorId!=null);
                string detail=e==null?"selection="+(selected?.Id??"none"):e.StageId+" / "+(t?.NodeId??t?.Field?.Work?.RecipeId??"free")+(last==null?"":" / last="+last.EntryId);
                label.text="DBG "+record.Code+"  "+(string)ui["screen"]+"  t"+s.Clock.ElapsedTicks+"  "+(e?.MissionId??"base")+"\n"+detail;
            }catch(Exception error){label.text="Debug state unavailable: "+error.Message;}
        }
    }
}
