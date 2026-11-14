using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Orionis.RoomArtLab
{
    public sealed class DestinationActorVisual : IDisposable
    {
        public const string CharacterPath = "Assets/RoomArtLab/Art/ScaleCharacter/Source/Orionis/Resources/OffworldCharacters/";
        public const string PrefabPath = CharacterPath + "SOLDIER.prefab";
        public static float GameScale
        {
            get
            {
                var value = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/RoomArtLab/Art/ScaleCharacter/Source/game-character-scale.txt");
                if (value && float.TryParse(value.text, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float scale) && scale > 0) return scale;
                throw new InvalidOperationException("Stage the game character scale and controller with node unity/tools/room-art-character.mjs.");
            }
        }
        private readonly RoomArtPropLibrary materials = new RoomArtPropLibrary();
        private PlayableGraph graph;
        private AnimatorControllerPlayable controller;
        private AnimationLayerMixerPlayable layers;
        private AvatarMask standingWorkMask;
        private GameObject rig;
        private Vector2 previousPosition;
        private float strideSpeed, visualFacing, workWeight;
        public GameObject Root { get; private set; }
        public string ClipState { get; private set; }
        public string StationaryPose { get; set; } = "Idle";
        public DestinationActorVisual(Transform parent, string label)
        {
            try {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab) throw new InvalidOperationException("Stage the game character with node unity/tools/room-art-character.mjs, then refresh this lab.");
                Root = new GameObject(label) { hideFlags = HideFlags.HideAndDontSave }; Root.transform.SetParent(parent, false);
                rig = UnityEngine.Object.Instantiate(prefab, Root.transform, false);
                float scale = GameScale;
                rig.transform.localScale *= scale;
                // The planted foot travels about 1.48 world units/sec on the 0.6-scale game rig.
                strideSpeed = 2.46f * scale;
                foreach (var component in rig.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(component);
                foreach (var collider in rig.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                foreach (var item in rig.GetComponentsInChildren<Renderer>(true)) item.sharedMaterials = item.sharedMaterials.Select(materials.Material).ToArray();
                foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                    // Manual graph evaluation and PreviewRenderUtility run outside the
                    // usual game animation/render loop. Keep the rendered mesh in sync.
                    skin.updateWhenOffscreen = true;
                    skin.forceMatrixRecalculationPerRender = true;
                }
                foreach (var transform in rig.GetComponentsInChildren<Transform>(true)) transform.gameObject.hideFlags = HideFlags.HideAndDontSave;
                var animator = rig.GetComponentInChildren<Animator>();
                if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.runtimeAnimatorController)
                    throw new InvalidOperationException("The staged character needs its game Avatar and controller. Run node unity/tools/room-art-character.mjs.");
                var gameController = animator.runtimeAnimatorController;
                animator.enabled = true; animator.runtimeAnimatorController = null; animator.applyRootMotion = false;
                animator.fireEvents = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph = PlayableGraph.Create("Room Art Lab destination actor"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                controller = AnimatorControllerPlayable.Create(graph, gameController);
                var workClip = gameController.animationClips.Single(clip => clip.name == "Work");
                var work = AnimationClipPlayable.Create(graph, workClip);
                work.SetApplyFootIK(false);
                work.SetApplyPlayableIK(false);
                standingWorkMask = new AvatarMask { hideFlags = HideFlags.HideAndDontSave };
                for (int part = 0; part < (int)AvatarMaskBodyPart.LastBodyPart; part++)
                    standingWorkMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)part, false);
                standingWorkMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
                standingWorkMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
                standingWorkMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
                layers = AnimationLayerMixerPlayable.Create(graph, 2);
                graph.Connect(controller, 0, layers, 0);
                graph.Connect(work, 0, layers, 1);
                layers.SetInputWeight(0, 1);
                layers.SetLayerMaskFromAvatarMask(1, standingWorkMask);
                var output = AnimationPlayableOutput.Create(graph, "Preview actor", animator); output.SetSourcePlayable(layers);
                graph.Play(); graph.Evaluate(0);
            } catch { Dispose(); throw; }
        }
        public void Update(DestinationActorMotion motion, float seconds)
        {
            var displacement = motion.Position - previousPosition;
            bool walking = seconds > 0 && displacement.sqrMagnitude > 1e-10f && !motion.IsYielding;
            string pose = walking ? "Walk" : StationaryPose;
            if (walking)
                visualFacing = Mathf.Atan2(displacement.x, -displacement.y) * Mathf.Rad2Deg;
            else
                visualFacing = seconds > 0 ? Mathf.MoveTowardsAngle(visualFacing, motion.Facing, motion.TurnSpeed * seconds) : motion.Facing;
            controller.SetBool("Moving", walking);
            string basePose = walking ? "Walk" : "Idle";
            if (ClipState == null) controller.Play(basePose, 0, 0);
            else if (walking != (ClipState == "Walk")) controller.CrossFadeInFixedTime(basePose, .12f, 0);
            workWeight = Mathf.MoveTowards(workWeight, pose == "Work" ? 1 : 0, seconds / .12f);
            layers.SetInputWeight(1, workWeight);
            controller.SetSpeed(walking ? displacement.magnitude * RoomArtTopology.CellSize / (seconds * strideSpeed) : 1);
            graph.Evaluate(seconds); rig.transform.localPosition = Vector3.zero; rig.transform.localRotation = Quaternion.identity;
            Root.transform.localPosition = DestinationActorMotion.World(motion.Position);
            Root.transform.localRotation = Quaternion.Euler(0, visualFacing, 0);
            previousPosition = motion.Position;
            ClipState = pose;
        }
        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
            if (standingWorkMask) UnityEngine.Object.DestroyImmediate(standingWorkMask);
            if (Root) UnityEngine.Object.DestroyImmediate(Root); Root = null; materials.Dispose();
        }
    }
}
