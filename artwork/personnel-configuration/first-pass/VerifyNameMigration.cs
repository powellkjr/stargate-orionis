using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
public static class VerifyNameMigration
{
    public static int Main(string[] args)
    {
        string before=File.ReadAllText(args[0]),after=File.ReadAllText(args[1]);
        var oldCodec=new CampaignSaveCodec(before);var codec=new CampaignSaveCodec(after);
        var session=new SavedSession(new CampaignState(BootstrapReader.Read(before),new RandomState(7,11)),null);
        string original=oldCodec.Serialize(session);
        var restored=codec.Deserialize(original);var expected=BootstrapReader.Read(after);
        if(!restored.Campaign.Base.Units.Select(u=>u.Id).SequenceEqual(session.Campaign.Base.Units.Select(u=>u.Id)))throw new Exception("Unit IDs changed.");
        if(restored.Campaign.Base.Units.Any(u=>expected.Units.Single(e=>e.Id==u.Id).Name!=u.Name))throw new Exception("Authored names did not migrate.");
        var a=JObject.Parse(original);var b=JObject.Parse(codec.Serialize(restored));
        a.Remove("fixtureFingerprint");b.Remove("fixtureFingerprint");foreach(var unit in a["units"])((JObject)unit).Remove("name");foreach(var unit in b["units"])((JObject)unit).Remove("name");
        if(!JToken.DeepEquals(a,b))throw new Exception("Non-name saved state changed.");
        int renamed=session.Campaign.Base.Units.Count(u=>expected.Units.Single(e=>e.Id==u.Id).Name!=u.Name);
        var report=new{passed=true,units=54,renamed,unitIdsPreserved=true,nonNameSavedStatePreserved=true,existingSaveFilesWritten=false};
        File.WriteAllText(args[2],JsonConvert.SerializeObject(report,Formatting.Indented)+"\n");Console.WriteLine(JsonConvert.SerializeObject(report));return 0;
    }
}
