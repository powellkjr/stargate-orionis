using System;
using Orionis.Application;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Orionis.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BaseMiniMap : MaskableGraphic,IPointerDownHandler,IDragHandler
    {
        private CampaignSession session;private Action<Vector2> focus;
        public void Bind(CampaignSession value,Action<Vector2> callback){session=value;focus=callback;raycastTarget=true;SetVerticesDirty();}
        private Rect MapRect(){var r=rectTransform.rect;float w=session.State.Base.Planning?.Columns??12,h=session.State.Base.Planning?.Rows??10,scale=Mathf.Min(r.width/w,r.height/h);return new Rect(r.center-new Vector2(w,h)*scale*.5f,new Vector2(w,h)*scale);}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();void Box(Rect r,Color tint){int n=mesh.currentVertCount;foreach(var p in new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin)})mesh.AddVert(p,tint,Vector2.zero);mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);}
            Box(rectTransform.rect,new Color(.015f,.035f,.045f,.97f));if(session==null)return;var rect=MapRect();float scale=rect.width/(session.State.Base.Planning?.Columns??12);
            foreach(var room in session.State.Base.Rooms)Box(new Rect(rect.x+room.Col*scale,rect.yMax-(room.Row+room.Definition.Height)*scale,room.Definition.Width*scale-1,room.Definition.Height*scale-1),PrototypeUi.ParseColor(room.Definition.Color));
        }
        private void Pan(PointerEventData e){if(session==null)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var point);var rect=MapRect();focus?.Invoke(new Vector2(Mathf.Clamp01((point.x-rect.x)/rect.width)*(session.State.Base.Planning?.Columns??12),Mathf.Clamp01((rect.yMax-point.y)/rect.height)*(session.State.Base.Planning?.Rows??10)));e.Use();}
        public void OnPointerDown(PointerEventData e)=>Pan(e);public void OnDrag(PointerEventData e)=>Pan(e);
    }
}
