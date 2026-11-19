using System.Collections.Generic;
using UnityEngine;
namespace Orionis.ImportTests
{
 // A captured static finger shape and prop placement, expressed in the character bind frame.
 // Arm motion comes from existing clips; wrist/finger grip is captured, not newly animated.
 public sealed class HeroSaverCapturedGrip : ScriptableObject
 {
  public string capture,socket;
  public Vector3[] points,deltas;
  public Quaternion[] rotations;
  public Matrix4x4 propCorrection;
  public Matrix4x4 wristDeformation=Matrix4x4.identity;
  Dictionary<Vector3Int,List<int>> grid;
  const float Cell=.04f;
  static Vector3Int Key(Vector3 p)=>new Vector3Int(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.y/Cell),Mathf.FloorToInt(p.z/Cell));
  public bool Sample(Vector3 p,out Vector3 delta,out Quaternion rotation)
  {
   if(grid==null){grid=new Dictionary<Vector3Int,List<int>>();for(int i=0;i<points.Length;i++){var k=Key(points[i]);if(!grid.TryGetValue(k,out var list))grid[k]=list=new List<int>();list.Add(i);}}
   var ids=new[]{-1,-1,-1,-1};var ds=new[]{float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity};var cell=Key(p);
   void Find(int radius)
   {
    for(int x=-radius;x<=radius;x++)for(int y=-radius;y<=radius;y++)for(int z=-radius;z<=radius;z++)
    {
     if(!grid.TryGetValue(cell+new Vector3Int(x,y,z),out var list))continue;
     foreach(int i in list){if(System.Array.IndexOf(ids,i)>=0)continue;float d=(points[i]-p).sqrMagnitude;if(d>=ds[3])continue;int at=3;while(at>0&&d<ds[at-1]){ids[at]=ids[at-1];ds[at]=ds[at-1];at--;}ids[at]=i;ds[at]=d;}
    }
   }
   Find(1);if(ds[3]>.0016f)Find(2);
   delta=Vector3.zero;rotation=Quaternion.identity;if(ids[0]<0||ds[0]>.0144f)return false;
   if(ds[0]<1e-10f){delta=deltas[ids[0]];rotation=rotations[ids[0]];return true;}
   float total=0;var q=Vector4.zero;var reference=rotations[ids[0]];
   for(int j=0;j<4;j++)if(ids[j]>=0){float w=1/(ds[j]+1e-8f);total+=w;delta+=deltas[ids[j]]*w;var r=rotations[ids[j]];float sign=Quaternion.Dot(reference,r)<0?-1:1;q+=new Vector4(r.x,r.y,r.z,r.w)*(w*sign);}
   delta/=total;q.Normalize();rotation=new Quaternion(q.x,q.y,q.z,q.w);return true;
  }
 }
}
