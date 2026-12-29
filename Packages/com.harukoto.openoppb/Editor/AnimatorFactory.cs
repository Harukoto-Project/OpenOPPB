using Harukoto.OpenOPPB;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class AnimatorBuildResult
    {
        public AnimatorController Controller;
        public string Folder;
    }

    public static class AnimatorFactory
    {
        public static readonly string[] VariantNames =
        {
            "Off",
            "Weak",
            "Strong",
            "WeakGravity",
            "StrongGravity",
        };

        public static AnimatorBuildResult Build(
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath
        )
        {
            var result = new AnimatorBuildResult();
            result.Folder = folder;
            var controllerPath = folder + "/OpenOPPB_FX.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("OpenOPPB_Mode", AnimatorControllerParameterType.Int);
            controller.AddParameter("OpenOPPB_Squish", AnimatorControllerParameterType.Bool);
            controller.AddParameter("OpenOPPB_Gravity", AnimatorControllerParameterType.Bool);
            AddPhysBoneParameters(controller, "OP_PB_L");
            AddPhysBoneParameters(controller, "OP_PB_R");
            BuildModeLayer(controller, folder, leftBonePath, rightBonePath);
            BuildSquishLayer(controller, folder, settings, leftBonePath, rightBonePath);
            BuildGravityLayer(controller, folder, settings, leftBonePath, rightBonePath);
            result.Controller = controller;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return result;
        }

        static void AddPhysBoneParameters(AnimatorController controller, string prefix)
        {
            controller.AddParameter(prefix + "_IsGrabbed", AnimatorControllerParameterType.Bool);
            controller.AddParameter(prefix + "_IsPosed", AnimatorControllerParameterType.Bool);
            controller.AddParameter(prefix + "_Angle", AnimatorControllerParameterType.Float);
            controller.AddParameter(prefix + "_Stretch", AnimatorControllerParameterType.Float);
            controller.AddParameter(prefix + "_Squish", AnimatorControllerParameterType.Float);
        }

        static void BuildModeLayer(
            AnimatorController controller,
            string folder,
            string leftBonePath,
            string rightBonePath
        )
        {
            var layer = controller.layers[0];
            layer.name = "OpenOPPB Mode";
            layer.defaultWeight = 1f;
            controller.layers = new[] { layer };
            var machine = layer.stateMachine;
            machine.name = "OpenOPPB Mode";
            var states = new AnimatorState[VariantNames.Length];
            for (var i = 0; i < VariantNames.Length; i++)
            {
                var clip = CreateModeClip(folder, i, leftBonePath, rightBonePath);
                var state = machine.AddState(VariantNames[i]);
                state.motion = clip;
                state.writeDefaultValues = true;
                states[i] = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0f;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, i, "OpenOPPB_Mode");
            }

            machine.defaultState = states[1];
        }

        static AnimationClip CreateModeClip(
            string folder,
            int mode,
            string leftBonePath,
            string rightBonePath
        )
        {
            var clip = new AnimationClip();
            clip.name = "OpenOPPB_Mode_" + VariantNames[mode];
            clip.frameRate = 60f;
            for (var i = 0; i < VariantNames.Length; i++)
            {
                var active = i == mode ? 1f : 0f;
                SetConstant(
                    clip,
                    "OpenOPPB/Variants/" + VariantNames[i],
                    typeof(GameObject),
                    "m_IsActive",
                    active
                );
            }

            WriteConstraintWeights(clip, leftBonePath, mode);
            WriteConstraintWeights(clip, rightBonePath, mode);
            var path = folder + "/" + clip.name + ".anim";
            return GeneratedAssetWriter.SaveAsset(clip, path);
        }

        static void WriteConstraintWeights(AnimationClip clip, string bonePath, int mode)
        {
            if (string.IsNullOrEmpty(bonePath))
            {
                return;
            }

            var type = typeof(VRC.SDK3.Dynamics.Constraint.Components.VRCParentConstraint);
            SetConstant(clip, bonePath, type, "GlobalWeight", mode == 0 ? 0f : 1f);
            SetConstant(clip, bonePath, type, "IsActive", mode == 0 ? 0f : 1f);
            var sourceIndex = SourceIndexForMode(mode);
            for (var i = 0; i < 5; i++)
            {
                var weight = i == sourceIndex ? 1f : 0f;
                SetConstant(clip, bonePath, type, "Sources.source" + i + ".Weight", weight);
            }
        }

        static int SourceIndexForMode(int mode)
        {
            if (mode == 1)
            {
                return 0;
            }

            if (mode == 2)
            {
                return 1;
            }

            if (mode == 3)
            {
                return 2;
            }

            if (mode == 4)
            {
                return 3;
            }

            return 4;
        }

        static void BuildSquishLayer(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath
        )
        {
            controller.AddLayer("OpenOPPB Squish");
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            layers[layers.Length - 1] = layer;
            controller.layers = layers;
            var machine = layer.stateMachine;
            var idle = machine.AddState("Idle");
            idle.motion = CreateScaleClip(
                folder,
                "OpenOPPB_Squish_Idle",
                leftBonePath,
                rightBonePath,
                Vector3.one,
                Vector3.one
            );
            idle.writeDefaultValues = true;
            var active = machine.AddState("Squish");
            active.motion = CreateSquishTree(
                controller,
                folder,
                settings,
                leftBonePath,
                rightBonePath
            );
            active.writeDefaultValues = true;
            machine.defaultState = active;
            var toIdle = active.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "OpenOPPB_Squish");
            var toActive = idle.AddTransition(active);
            toActive.hasExitTime = false;
            toActive.duration = 0.05f;
            toActive.AddCondition(AnimatorConditionMode.If, 0f, "OpenOPPB_Squish");
        }

        static Motion CreateSquishTree(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath
        )
        {
            var tree = new BlendTree();
            tree.name = "OpenOPPB_SquishTree";
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = "OP_PB_L_Squish";
            tree.blendParameterY = "OP_PB_R_Squish";
            tree.useAutomaticThresholds = false;
            var rest = CreateScaleClip(
                folder,
                "OpenOPPB_Squish_Rest",
                leftBonePath,
                rightBonePath,
                Vector3.one,
                Vector3.one
            );
            var leftScale = SquishMapping.ScaleFromPhysBone(
                1f,
                0f,
                true,
                0f,
                settings.SquishAmount,
                settings.StretchAmount,
                settings.SideFlowAmount
            );
            var rightScale = leftScale;
            var leftClip = CreateScaleClip(
                folder,
                "OpenOPPB_Squish_Left",
                leftBonePath,
                rightBonePath,
                ToUnity(leftScale),
                Vector3.one
            );
            var rightClip = CreateScaleClip(
                folder,
                "OpenOPPB_Squish_Right",
                leftBonePath,
                rightBonePath,
                Vector3.one,
                ToUnity(rightScale)
            );
            var bothClip = CreateScaleClip(
                folder,
                "OpenOPPB_Squish_Both",
                leftBonePath,
                rightBonePath,
                ToUnity(leftScale),
                ToUnity(rightScale)
            );
            tree.AddChild(rest, new Vector2(0f, 0f));
            tree.AddChild(leftClip, new Vector2(1f, 0f));
            tree.AddChild(rightClip, new Vector2(0f, 1f));
            tree.AddChild(bothClip, new Vector2(1f, 1f));
            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        static void BuildGravityLayer(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath
        )
        {
            controller.AddLayer("OpenOPPB GravityPose");
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            layers[layers.Length - 1] = layer;
            controller.layers = layers;
            var machine = layer.stateMachine;
            var state = machine.AddState("Pose");
            state.writeDefaultValues = true;
            var tree = new BlendTree();
            tree.name = "OpenOPPB_GravityTree";
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "OP_PB_L_Angle";
            tree.useAutomaticThresholds = false;
            var rest = CreateScaleClip(
                folder,
                "OpenOPPB_Gravity_Rest",
                leftBonePath,
                rightBonePath,
                Vector3.one,
                Vector3.one
            );
            var flatten = GravityPoseMapping.FlattenFromAngle(1f);
            var side = GravityPoseMapping.SideFlowFromAngle(1f, settings.SideFlowAmount);
            var droop = GravityPoseMapping.DroopFromAngle(1f);
            var posed = new Vector3(1f + side, 1f - flatten + droop * 0.25f, 1f - flatten * 0.65f);
            var posedClip = CreateScaleClip(
                folder,
                "OpenOPPB_Gravity_Posed",
                leftBonePath,
                rightBonePath,
                posed,
                posed
            );
            tree.AddChild(rest, 0f);
            tree.AddChild(posedClip, 1f);
            AssetDatabase.AddObjectToAsset(tree, controller);
            state.motion = tree;
            machine.defaultState = state;
        }

        static AnimationClip CreateScaleClip(
            string folder,
            string name,
            string leftBonePath,
            string rightBonePath,
            Vector3 leftScale,
            Vector3 rightScale
        )
        {
            var clip = new AnimationClip();
            clip.name = name;
            clip.frameRate = 60f;
            WriteScale(clip, leftBonePath, leftScale);
            WriteScale(clip, rightBonePath, rightScale);
            var path = folder + "/" + name + ".anim";
            return GeneratedAssetWriter.SaveAsset(clip, path);
        }

        static void WriteScale(AnimationClip clip, string path, Vector3 scale)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            SetConstant(clip, path, typeof(Transform), "m_LocalScale.x", scale.x);
            SetConstant(clip, path, typeof(Transform), "m_LocalScale.y", scale.y);
            SetConstant(clip, path, typeof(Transform), "m_LocalScale.z", scale.z);
        }

        static void SetConstant(
            AnimationClip clip,
            string path,
            System.Type type,
            string property,
            float value
        )
        {
            var curve = AnimationCurve.Constant(0f, 0f, value);
            clip.SetCurve(path, type, property, curve);
        }

        static Vector3 ToUnity(Vec3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }
    }
}
