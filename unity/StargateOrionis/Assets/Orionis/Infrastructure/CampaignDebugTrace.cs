using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.Application;
namespace Orionis.Infrastructure
{
    public sealed class CampaignDebugRecord
    {
        public string Code {get;}public string Path {get;}
        public CampaignDebugRecord(string code,string path){Code=code;Path=path;}
    }
    // Optional diagnostics: immutable state snapshots, separate from campaign saves.
    // The visible code resolves to this exact state and its preceding diagnostic.
    public sealed class CampaignDebugTrace
    {
        private readonly CampaignSaveCodec codec;private readonly string directory;
        private readonly string trace=Guid.NewGuid().ToString("N").Substring(0,8).ToUpperInvariant();
        private string signature;private int sequence;private CampaignDebugRecord current;
        private Orionis.Domain.CampaignState lastCampaign;private string lastPresentation;
        public CampaignDebugTrace(string snapshot,string directory){codec=new CampaignSaveCodec(snapshot);this.directory=System.IO.Path.GetFullPath(directory);}
        public CampaignDebugRecord Capture(SavedSession session,JObject presentation)
        {
            // CampaignState is immutable. Check small mutable session/UI projections
            // before paying for a full save serialization, parse and hash.
            string presentationKey=JsonConvert.SerializeObject(new{session.Selection,session.MissionReferences,session.BaseDoors,session.MissionResults,session.NpcPortraits,presentation});
            if(current!=null&&ReferenceEquals(lastCampaign,session.Campaign)&&lastPresentation==presentationKey)return current;
            var payload=new JObject{["format"]="orionis-debug-state-1",["campaign"]=JObject.Parse(codec.Serialize(session)),["presentation"]=presentation.DeepClone()};
            string next;using(var hash=SHA256.Create())next=Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload.ToString(Formatting.None))));
            if(current!=null&&signature==next){lastCampaign=session.Campaign;lastPresentation=presentationKey;return current;}
            int revision=checked(sequence+1);string code=trace+"."+revision.ToString("D4");
            payload["code"]=code;payload["previousCode"]=current?.Code;payload["capturedUtc"]=DateTime.UtcNow.ToString("O");
            Directory.CreateDirectory(directory);string path=System.IO.Path.Combine(directory,code+".json"),temporary=path+".tmp";
            try{File.WriteAllText(temporary,payload.ToString(Formatting.Indented));File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}
            lastCampaign=session.Campaign;lastPresentation=presentationKey;
            signature=next;sequence=revision;return current=new CampaignDebugRecord(code,path);
        }
    }
}
