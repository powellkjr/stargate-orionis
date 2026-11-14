using System;
using Newtonsoft.Json;
namespace Orionis.Infrastructure
{
    // Preserve the byte-stable whole-number projection used by historical saves.
    public sealed class GridNumberConverter:JsonConverter<float>
    {
        public override void WriteJson(JsonWriter writer,float value,JsonSerializer serializer)
        {if(value==MathF.Floor(value))writer.WriteValue((int)value);else writer.WriteValue(value);}
        public override float ReadJson(JsonReader reader,Type type,float existing,bool hasExisting,JsonSerializer serializer)=>Convert.ToSingle(reader.Value,System.Globalization.CultureInfo.InvariantCulture);
    }
}
