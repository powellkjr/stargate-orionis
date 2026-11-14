using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Orionis.Presentation
{
    public sealed class SaveLoadToolbar : MonoBehaviour
    {
        private Text status;
        public void Bind(Action save, Action load, string message, Action reset = null, Action toggleDebug = null, bool debugEnabled = false,string resetLabel="Reset mission")
        {
            PrototypeUi.Button("Save prototype", transform, new Vector2(.60f, .12f), new Vector2(.655f, .88f),
                "Save", new Color(.15f, .23f, .3f), () => Run(save, "Campaign saved."));
            PrototypeUi.Button("Load prototype", transform, new Vector2(.66f, .12f), new Vector2(.715f, .88f),
                "Load", new Color(.15f, .23f, .3f), () => Run(load, "Campaign loaded."));
            if (reset != null) PrototypeUi.Button(resetLabel, transform, new Vector2(.72f, .12f), new Vector2(.815f, .88f),
                resetLabel, new Color(.32f, .2f, .16f), () => Run(reset, resetLabel+" applied. Existing save is unchanged until Save."));
            if (toggleDebug != null) PrototypeUi.Button("Toggle debug controls", transform, new Vector2(.51f, .12f), new Vector2(.595f, .88f),
                debugEnabled ? "Debug: on" : "Debug: off", new Color(.15f, .23f, .3f), () => toggleDebug());
            foreach (var button in GetComponentsInChildren<Button>()) button.GetComponentInChildren<Text>().fontSize = 14;
            status = MissionPartyDock.Label(PrototypeUi.Rect("Save status", transform, new Vector2(reset == null ? .72f : .82f, 0), new Vector2(.995f, 1)), message, 12);
            status.alignment = TextAnchor.MiddleLeft;
            status.resizeTextForBestFit=true;status.resizeTextMinSize=9;status.resizeTextMaxSize=12;
        }
        private void Run(Action action, string message)
        {
            try { action(); status.text = message; }
            catch (FileNotFoundException) { status.text = "No campaign save yet. Choose Save first."; }
            catch (DirectoryNotFoundException) { status.text = "No campaign save yet. Choose Save first."; }
            catch (Exception error) { status.text = "Save/load failed: " + error.Message; }
        }
    }
}
