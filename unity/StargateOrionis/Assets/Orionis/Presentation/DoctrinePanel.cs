using System;
using Orionis.Application;
using UnityEngine;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    public sealed class DoctrinePanel : MonoBehaviour
    {
        public static void Open(Transform parent,CampaignSession session)
        {
            var old=parent.Find("Doctrine panel");if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            var rect=PrototypeUi.Rect("Doctrine panel",parent,new Vector2(.15f,.20f),new Vector2(.85f,.85f));rect.gameObject.AddComponent<Image>().color=new Color(.045f,.09f,.12f);var canvas=rect.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=10;rect.gameObject.AddComponent<GraphicRaycaster>();
            var status=PrototypeUi.Label(PrototypeUi.Rect("Doctrine description",rect,new Vector2(.03f,.57f),new Vector2(.97f,.94f)),"Doctrine / processing queues\n\nCurrent: "+(session.State.Workforce.AutoProcessQueues?"Automatic":"Manual start")+"\nReceiving, handling reviews, Analysis and recovered-resource processing. Active work retains its progress and assigned Actors. Manual mode waits for Start on queued jobs in Operations; it does not change routing or admission.",18);
            void Choose(bool automatic){try{session.SetAutomaticQueues(automatic);Open(parent,session);}catch(Exception error){status.text=error.Message;}}
            PrototypeUi.Button("Doctrine automatic queues",rect,new Vector2(.04f,.41f),new Vector2(.49f,.55f),"Auto process queues",new Color(.12f,.34f,.34f),()=>Choose(true));
            PrototypeUi.Button("Doctrine manual queues",rect,new Vector2(.51f,.41f),new Vector2(.96f,.55f),"Manually start queues",new Color(.22f,.27f,.30f),()=>Choose(false));
            PrototypeUi.Button("Doctrine auto admission",rect,new Vector2(.04f,.29f),new Vector2(.96f,.40f),(session.State.Workforce.AutoAdmitCargo?"On: ":"Off: ")+"Auto admit recovered cargo to Receiving",new Color(.12f,.34f,.34f),()=>{try{session.SetAutomaticAdmission(!session.State.Workforce.AutoAdmitCargo);Open(parent,session);}catch(Exception error){status.text=error.Message;}});
            PrototypeUi.Button("Doctrine unknown Analysis",rect,new Vector2(.04f,.16f),new Vector2(.96f,.27f),(session.State.Workforce.AutoAnalyzeUnknown?"On: ":"Off: ")+"Auto send unknown objects to Analysis",new Color(.12f,.34f,.34f),()=>{try{session.SetAutomaticUnknownAnalysis(!session.State.Workforce.AutoAnalyzeUnknown);Open(parent,session);}catch(Exception error){status.text=error.Message;}});
            PrototypeUi.Label(PrototypeUi.Rect("Unknown routing description",rect,new Vector2(.04f,.01f),new Vector2(.61f,.14f)),"Receiving → compatible Containment → Analysis queue → Warehouse or chosen Equipment Storage. Full destinations keep existing storage reserved.",14);
            PrototypeUi.Button("Close Doctrine",rect,new Vector2(.64f,.04f),new Vector2(.96f,.20f),"Close",new Color(.12f,.25f,.3f),()=>{rect.gameObject.SetActive(false);Destroy(rect.gameObject);});
        }
    }
}
