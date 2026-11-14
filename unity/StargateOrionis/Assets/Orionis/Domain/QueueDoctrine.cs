using System;
using System.Linq;
namespace Orionis.Domain
{
    // Player scheduling intent; does not change Recipe admission or Actor rules.
    public static class QueueDoctrine
    {
        public const string WaitingMessage="Waiting for manual queue start.";
        public static string Key(string kind,string id,string run)=>kind+"/"+id+"/"+run;
        public static bool Waiting(CampaignState s,string kind,string id,string run,bool started)=>!s.Workforce.AutoProcessQueues&&!started&&!s.Workforce.ManualQueueStarts.Contains(Key(kind,id,run));
        private static CampaignState With(CampaignState s,WorkforceState value)=>new CampaignState(s.Base,s.Random,s.Clock,s.Assignments,s.Receiving,s.Transfers,s.Expedition,s.Teams,s.Cargo,s.Personnel,s.Construction,s.Cores,value,s.CompletedWork,captives: s.Captives);
        public static CampaignState SetAutomatic(CampaignState s,bool automatic)=>With(s,new WorkforceState(s.Workforce.BaseResponseRooms,automatic,s.Workforce.ManualQueueStarts,s.Workforce.AutoAnalyzeUnknown,s.Workforce.AutoAdmitCargo));
        public static CampaignState Start(CampaignState s,string kind,string id)
        {var job=BaseOperations.Jobs(s).SingleOrDefault(j=>j.Kind==kind&&j.Id==id&&!j.Complete);if(job==null||!new[]{"receiving","resource","handling","analysis","salvage"}.Contains(kind))throw new InvalidOperationException("Choose a queued processing job.");return With(s,new WorkforceState(s.Workforce.BaseResponseRooms,s.Workforce.AutoProcessQueues,s.Workforce.ManualQueueStarts.Append(BaseOperations.Key(job)).Distinct(),s.Workforce.AutoAnalyzeUnknown,s.Workforce.AutoAdmitCargo));}
    }
}
