using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Orionis.ImportTests
{
    // Plays the supplied diagnostic clip directly on its own Generic skeleton.
    public sealed class HeroSaverDiagnostic : MonoBehaviour
    {
        public Animator actor;
        public AnimationClip clip;
        public Camera previewCamera;
        public Transform pivot;
        public string[] joints;
        public Animator motionActor;
        public AnimationClip[] motions;
        public HeroSaverParts[] partRigs;
        public int selectedMotion = -1;
        public bool footIK = true;
        PlayableGraph graph;
        AnimationClipPlayable playable;
        float time;
        bool playing = true;
        float yaw = 20;
        Vector2 scroll;
        Vector2 partsScroll;
        public AnimationClip CurrentClip => selectedMotion < 0 ? clip : motions[selectedMotion];
        public Animator ActiveActor => selectedMotion < 0 ? actor : motionActor;

        public void Sample(float normalized)
        {
            playing = false;
            time = Mathf.Clamp01(normalized) * CurrentClip.length;
            playable.SetTime(time);
            graph.Evaluate(0);
        }

        public void Play() => playing = true;

        public void AlignGrip(int hand)
        {
            var rig = partRigs[selectedMotion < 0 ? 0 : 1];
            int variant = rig.slots[4 + hand].selected;
            var grip = rig.GetGrip(hand, variant);
            if (grip == null) return;
            var filter = grip.pivot.GetComponentInChildren<MeshFilter>();
            var points = System.Array.ConvertAll(filter.sharedMesh.vertices, p => filter.transform.TransformPoint(p));
            Vector3 center = Vector3.zero;
            foreach (var point in points) center += point;
            center /= points.Length;
            Vector3 axis = Vector3.one.normalized;
            for (int iteration = 0; iteration < 20; iteration++)
            {
                Vector3 next = Vector3.zero;
                foreach (var point in points)
                {
                    var delta = point - center;
                    next += delta * Vector3.Dot(delta, axis);
                }
                axis = next.normalized;
            }
            if (Vector3.Dot(axis, center - grip.pivot.position) < 0) axis = -axis;
            grip.pivot.rotation = Quaternion.FromToRotation(axis, ActiveActor.transform.forward) * grip.pivot.rotation;
            SetGripRotation(hand, grip.pivot.localRotation.eulerAngles);
        }

        public void SetGripRotation(int hand, Vector3 rotation)
        {
            foreach (var rig in partRigs)
            {
                int variant = rig.slots[hand + 4].selected;
                var grip = rig.GetGrip(hand, variant);
                if (grip == null) continue;
                grip.rotation = rotation;
                grip.Apply();
            }
        }

        void OnEnable()
        {
            SelectMotion(selectedMotion);
        }

        public void SelectMotion(int index)
        {
            if (graph.IsValid()) graph.Destroy();
            selectedMotion = index;
            time = 0;
            if (motionActor)
            {
                actor.gameObject.SetActive(index < 0);
                motionActor.gameObject.SetActive(index >= 0);
            }
            var target = index < 0 ? actor : motionActor;
            if (!target || !CurrentClip) return;
            target.runtimeAnimatorController = null;
            target.applyRootMotion = false;
            target.Rebind();
            graph = PlayableGraph.Create("HeroSaver joint diagnostic");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, CurrentClip);
            playable.SetApplyFootIK(index >= 0 && footIK);
            playable.SetApplyPlayableIK(false);
            AnimationPlayableOutput.Create(graph, "HeroSaver animation", target).SetSourcePlayable(playable);
            graph.Play();
        }

        void LateUpdate()
        {
            if (!graph.IsValid()) return;
            if (playing) time = (time + Time.unscaledDeltaTime) % CurrentClip.length;
            playable.SetTime(time);
            graph.Evaluate(0);
            pivot.localRotation = Quaternion.Euler(0, yaw, 0);
            if (partRigs != null) foreach (var rig in partRigs) if (rig) rig.Apply();
        }

        void OnGUI()
        {
            if (!clip) return;
            GUILayout.BeginArea(new Rect(12, 12, 345, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("HeroSaver · Animation and modular review");
            GUILayout.Label("22 bones · Modular parts · URP/Lit");
            GUILayout.Label(CurrentClip.name + " · " + CurrentClip.length.ToString("F2") + " seconds");
            if (selectedMotion >= 0)
            {
                bool nextIK = GUILayout.Toggle(footIK, "Retarget foot IK");
                if (nextIK != footIK) { footIK = nextIK; playable.SetApplyFootIK(footIK); }
            }
            if (GUILayout.Button("Source joint diagnostic") && selectedMotion != -1) SelectMotion(-1);
            if (motions != null)
                for (int i = 0; i < motions.Length; i++)
                    if (GUILayout.Toggle(selectedMotion == i, motions[i].name, GUI.skin.button) && selectedMotion != i) SelectMotion(i);
            if (GUILayout.Button(playing ? "Pause" : "Play")) playing = !playing;
            time = GUILayout.HorizontalSlider(time, 0, CurrentClip.length);
            GUILayout.Label("Time " + time.ToString("F2") + "s");
            GUILayout.Label("Rotate");
            yaw = GUILayout.HorizontalSlider(yaw, -180, 180);
            GUILayout.Label("Camera size");
            previewCamera.orthographicSize = GUILayout.HorizontalSlider(previewCamera.orthographicSize, .35f, 3.5f);
            if (GUILayout.Button("Front")) yaw = 0;
            if (GUILayout.Button("Back")) yaw = 180;
            GUILayout.Label("Jump to diagnostic pose");
            scroll = GUILayout.BeginScrollView(scroll);
            for (int i = 0; i < joints.Length; i++)
            {
                int index = i;
                if (GUILayout.Button(joints[i]))
                {
                    if (selectedMotion != -1) SelectMotion(-1);
                    time = Mathf.Min((index + 1) * 10f / clip.frameRate, clip.length);
                    playing = false;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (partRigs == null || partRigs.Length == 0) return;
            GUILayout.BeginArea(new Rect(Screen.width - 310, 12, 298, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("Modular candidates");
            GUILayout.Label("Female references are partial. Clothing fit is under review.");
            partsScroll = GUILayout.BeginScrollView(partsScroll);
            int appearance = partRigs[0].slots[0].selected - 2;
            if (partRigs[0].exportWarnings != null && appearance >= 0 && appearance < partRigs[0].exportWarnings.Length)
                GUILayout.Label(partRigs[0].exportWarnings[appearance]);
            if (partRigs[0].exportSets != null)
            {
                GUILayout.Label("Export sets · body, chest and items");
                for (int i = 0; i < partRigs[0].exportSets.Length; i++)
                    if (GUILayout.Button(partRigs[0].exportSets[i]))
                        foreach (var rig in partRigs) rig.SelectExport(i);
            }
            for (int slot = 0; slot < partRigs[0].slots.Length; slot++)
            {
                var definition = partRigs[0].slots[slot];
                GUILayout.Label(definition.label);
                for (int variant = 0; variant < definition.variants.Length; variant++)
                    if (GUILayout.Toggle(definition.selected == variant, definition.variants[variant].label, GUI.skin.button) && definition.selected != variant)
                        foreach (var rig in partRigs) rig.Select(slot, variant);
                if ((slot == 4 || slot == 5) && partRigs[0].GetGrip(slot - 4, definition.selected) != null)
                {
                    int hand = slot - 4;
                    if (GUILayout.Button("Align item forward")) AlignGrip(hand);
                    if (GUILayout.Button("Captured grip")) SetGripRotation(hand, Vector3.zero);
                    var grip = partRigs[0].GetGrip(hand, definition.selected);
                    var rotation = grip.rotation;
                    GUILayout.Label("Grip pitch / yaw / roll");
                    rotation.x = GUILayout.HorizontalSlider(Mathf.DeltaAngle(0, rotation.x), -180, 180);
                    rotation.y = GUILayout.HorizontalSlider(Mathf.DeltaAngle(0, rotation.y), -180, 180);
                    rotation.z = GUILayout.HorizontalSlider(Mathf.DeltaAngle(0, rotation.z), -180, 180);
                    if (rotation != grip.rotation) SetGripRotation(hand, rotation);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
