using System;
using System.Collections.Generic;
namespace Orionis.Domain
{
    // Coordinates retain the original full-room unit. Two placement steps fit
    // inside one old grid square; terrain excavation still clears whole squares.
    public static class BaseGrid
    {
        public const float Step=.5f;
        public static bool Aligned(float value)=>float.IsFinite(value)&&value*2==MathF.Floor(value*2);
        public static IEnumerable<int> Covered(float origin,float size)
        {for(int cell=(int)MathF.Floor(origin);cell<MathF.Ceiling(origin+size);cell++)yield return cell;}
    }
}
