using UnityEngine;
namespace Orionis.Presentation
{
    public static class MapOrbit
    {
        public static Vector2 Delta(Vector2 mapDelta,float pitch,float yaw)
        {var p=Quaternion.Euler(pitch,0,yaw)*new Vector3(mapDelta.x,-mapDelta.y,0);return new Vector2(p.x,-p.y);}
        public static void Apply(RectTransform content,Vector2 dimensions,Vector2 center,float tile,float pitch,float yaw)
        {content.localRotation=Quaternion.Euler(pitch,0,yaw);var offset=content.localRotation*new Vector3((dimensions.x*.5f-center.x)*tile,(center.y-dimensions.y*.5f)*tile,0);content.anchoredPosition3D=offset;}
        public static Vector2 Window(Vector2 pixels,float tile,float pitch,float yaw)
        {float w=pixels.x/tile,h=pixels.y/(tile*Mathf.Max(.2f,Mathf.Cos(pitch*Mathf.Deg2Rad))),c=Mathf.Abs(Mathf.Cos(yaw*Mathf.Deg2Rad)),s=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad));return new Vector2(c*w+s*h,s*w+c*h);}
        public static void Billboard(Transform item)=>item.rotation=Quaternion.identity;
    }
}
