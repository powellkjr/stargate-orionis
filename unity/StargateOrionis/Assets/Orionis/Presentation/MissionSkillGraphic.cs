using UnityEngine;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    // Small canvas-native skill/lock symbols remain legible inside numbered hexes.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MissionSkillGraphic : MaskableGraphic
    {
        public string Kind;public Vector2 Direction=Vector2.right;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=GetPixelAdjustedRect();float scale=Mathf.Min(rect.width,rect.height);var origin=rect.center-Vector2.one*scale*.5f;
            void Line(float x,float y,float a,float b,float width=.08f){var from=new Vector2(x,y);var to=new Vector2(a,b);var delta=(to-from).normalized;var normal=new Vector2(-delta.y,delta.x)*width*.5f;int n=mesh.currentVertCount;foreach(var p in new[]{from-normal,from+normal,to+normal,to-normal})mesh.AddVert(origin+p*scale,color,Vector2.zero);mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);}
            void Circle(float x,float y,float radius){for(int i=0;i<20;i++){float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;Line(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius,.075f);}}
            if(Kind=="LOCK"){Line(.25f,.12f,.75f,.12f,.14f);Line(.25f,.12f,.25f,.55f,.12f);Line(.75f,.12f,.75f,.55f,.12f);Line(.25f,.55f,.75f,.55f,.12f);Line(.34f,.55f,.34f,.82f);Line(.34f,.82f,.66f,.82f);Line(.66f,.82f,.66f,.55f);Line(.5f,.22f,.5f,.40f);return;}
            if(Kind=="SCIENCE"){Line(.18f,.10f,.86f,.10f);Line(.52f,.12f,.67f,.38f);Line(.67f,.38f,.67f,.56f);Line(.67f,.56f,.46f,.72f);Line(.34f,.70f,.59f,.95f,.16f);Line(.28f,.49f,.48f,.69f,.15f);Line(.18f,.33f,.64f,.33f);return;}
            if(Kind=="TOOL"){Line(.18f,.16f,.64f,.62f,.14f);Line(.63f,.61f,.48f,.78f);Line(.48f,.78f,.52f,.94f);Line(.52f,.94f,.66f,.78f);Line(.66f,.78f,.81f,.83f);Line(.81f,.83f,.86f,.98f);Line(.86f,.98f,.96f,.80f);Line(.96f,.80f,.78f,.59f);return;}
            if(Kind=="TALK"){Line(.15f,.30f,.15f,.78f);Line(.15f,.78f,.88f,.78f);Line(.88f,.78f,.88f,.30f);Line(.88f,.30f,.46f,.30f);Line(.46f,.30f,.25f,.12f);Line(.25f,.12f,.29f,.30f);foreach(float x in new[]{.33f,.51f,.69f})Line(x,.52f,x,.55f,.10f);return;}
            if(Kind=="SEARCH"){Circle(.43f,.59f,.28f);Line(.63f,.37f,.91f,.08f,.12f);return;}
            if(Kind=="MEDIC"){Line(.5f,.15f,.5f,.88f,.20f);Line(.15f,.52f,.85f,.52f,.20f);return;}
            if(Kind=="MOVE"){var v=new Vector2(Direction.x,-Direction.y).normalized;if(v.sqrMagnitude<.1f)v=Vector2.right;var n=new Vector2(-v.y,v.x);int first=mesh.currentVertCount;var center=Vector2.one*.5f;foreach(var p in new[]{-v*.38f-n*.11f,v*.02f-n*.11f,v*.02f-n*.30f,v*.40f,v*.02f+n*.30f,v*.02f+n*.11f,-v*.38f+n*.11f})mesh.AddVert(origin+(center+p)*scale,color,Vector2.zero);foreach(var tri in new[]{new[]{0,1,5},new[]{0,5,6},new[]{2,3,4}})mesh.AddTriangle(first+tri[0],first+tri[1],first+tri[2]);return;}
            if(Kind=="CRATE"){Line(.13f,.20f,.87f,.20f);Line(.87f,.20f,.87f,.72f);Line(.87f,.72f,.13f,.72f);Line(.13f,.72f,.13f,.20f);Line(.13f,.72f,.32f,.92f);Line(.32f,.92f,.72f,.92f);Line(.72f,.92f,.87f,.72f);Line(.50f,.72f,.50f,.92f);Line(.50f,.72f,.50f,.48f);return;}
            if(Kind=="ENGAGE"){Circle(.5f,.5f,.25f);Line(.5f,.04f,.5f,.35f);Line(.5f,.65f,.5f,.96f);Line(.04f,.5f,.35f,.5f);Line(.65f,.5f,.96f,.5f);return;}
            if(Kind=="CANCEL"){Line(.18f,.18f,.82f,.82f,.14f);Line(.18f,.82f,.82f,.18f,.14f);return;}
            if(Kind=="REDIAL"){Circle(.5f,.5f,.32f);Line(.5f,.32f,.5f,.68f);Line(.32f,.5f,.68f,.5f);return;}
            Line(.5f,.12f,.5f,.88f,.12f);Line(.2f,.60f,.5f,.90f,.12f);Line(.8f,.60f,.5f,.90f,.12f);
        }
    }
}
