using System;
using Orionis.Application;
using Orionis.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Orionis.Presentation
{
    public sealed class CampaignClockPanel : MonoBehaviour
    {
        private CampaignSession session;
        private CampaignClockController controller;
        private Text label, playLabel, speedLabel;
        private Button step, play, speed;
        public void Bind(CampaignSession value, CampaignClockController playback = null, bool debugControls = true,Action<bool> switchView=null,bool missionView=false)
        {
            session = value;
            controller = playback ?? new CampaignClockController(session);
            if(switchView!=null)
            {
                var rect=PrototypeUi.Rect("Base Mission toggle",transform,new Vector2(0,.14f),new Vector2(.22f,.86f));var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.12f,.28f,.34f);
                var toggle=rect.gameObject.AddComponent<Toggle>();toggle.targetGraphic=image;toggle.transition=Selectable.Transition.None;toggle.interactable=session.State.Base.Mission!=null;toggle.SetIsOnWithoutNotify(missionView);
                var caption=MissionPartyDock.Label(rect,missionView?"Base / <b>Mission</b>":"<b>Base</b> / Mission",11);caption.alignment=TextAnchor.MiddleCenter;toggle.onValueChanged.AddListener(on=>switchView(on));
            }
            play = PrototypeUi.Button("Pause clock", transform, new Vector2(.23f, .14f), new Vector2(.33f, .86f),
                "Run", new Color(.15f, .23f, .3f), () => { controller.SetPaused(!controller.Paused); Refresh(); });
            playLabel = play.GetComponentInChildren<Text>();
            if (debugControls) step = PrototypeUi.Button("Advance tick", transform, new Vector2(.34f, .14f), new Vector2(.46f, .86f),
                "+1 tick", new Color(.15f, .23f, .3f), () => { controller.Step(); Refresh(); });
            speed = PrototypeUi.Button("Clock speed", transform, new Vector2(debugControls ? .47f : .34f, .14f), new Vector2(debugControls ? .55f : .42f, .86f),
                "1x", new Color(.15f, .23f, .3f), () => { controller.CycleSpeed(); Refresh(); });
            speedLabel = speed.GetComponentInChildren<Text>();
            foreach (var button in new[] { play, step, speed }) if (button != null) button.GetComponentInChildren<Text>().fontSize = 14;
            label = MissionPartyDock.Label(PrototypeUi.Rect("Campaign time", transform, new Vector2(debugControls?.56f:.43f, 0), Vector2.one), "", 11);
            label.alignment = TextAnchor.MiddleLeft;
            Refresh();
        }
        private void Update()
        {
            if (controller == null) return;
            try { controller.Update(Time.unscaledDeltaTime); Refresh(); }
            catch (Exception error) { controller.SetPaused(true); label.text = error.Message; enabled = false; Debug.LogException(error, this); }
        }
        private void Refresh()
        {
            var clock = session.State.Clock;
            label.text = $"{clock.ElapsedMinutes / 60:00}:{clock.ElapsedMinutes % 60:00} / T{clock.ElapsedTicks} / {(controller.Paused ? "Paused" : "Running")}";
            playLabel.text = controller.Paused ? "Run" : "Pause";
            speedLabel.text = controller.Speed + "x";
            bool offworld = session.State.Expedition != null && !session.State.Expedition.Returned;
            if (step != null) step.interactable = controller.Paused && !offworld;
            play.interactable = speed.interactable = !offworld;
            if (offworld)
            {
                playLabel.text = "Mission";
                var e=session.State.Expedition;string gate=e.GateChoicePending?"Gate choice":e.GateOpen?"Gate OPEN "+Math.Max(0,CampaignTiming.GateConnectionTicks-(clock.ElapsedTicks-e.ConnectionOpenedTick))*CampaignTiming.MinutesPerTick+"m":"Gate closed";
                label.text = gate+$" | {clock.ElapsedMinutes / 60:00}:{clock.ElapsedMinutes % 60:00} / T{clock.ElapsedTicks}";
                label.color = new Color(1, .8f, .48f);
            }
            else label.color = Color.white;
        }
    }
}
