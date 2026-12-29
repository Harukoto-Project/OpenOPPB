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
            string rightBonePath,
            Vector3 leftRestScale,
            Vector3 rightRestScale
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
            BuildDeformLayer(
                controller,
                folder,
                settings,
                leftBonePath,
                rightBonePath,
                leftRestScale,
                rightRestScale
            );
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
            }

            AddModeTransition(machine, states[0], 0, false, false);
            AddModeTransition(machine, states[1], 1, true, false);
            AddModeTransition(machine, states[2], 2, true, false);
            AddModeTransition(machine, states[3], 3, false, false);
            AddModeTransition(machine, states[3], 1, true, true);
            AddModeTransition(machine, states[4], 4, false, false);
            AddModeTransition(machine, states[4], 2, true, true);
            machine.defaultState = states[1];
        }

        static void AddModeTransition(
            AnimatorStateMachine machine,
            AnimatorState state,
            int mode,
            bool requireGravity,
            bool gravityOn
        )
        {
            var transition = machine.AddAnyStateTransition(state);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.Equals, mode, "OpenOPPB_Mode");
            if (requireGravity)
            {
                transition.AddCondition(
                    gravityOn ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,
                    0f,
                    "OpenOPPB_Gravity"
                );
            }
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

        static void BuildDeformLayer(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath,
            Vector3 leftRestScale,
            Vector3 rightRestScale
        )
        {
            controller.AddLayer("OpenOPPB Deform");
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            layers[layers.Length - 1] = layer;
            controller.layers = layers;
            var machine = layer.stateMachine;
            var idle = machine.AddState("Idle");
            idle.motion = CreateScaleClip(
                folder,
                "OpenOPPB_Deform_Idle",
                leftBonePath,
                rightBonePath,
                leftRestScale,
                rightRestScale
            );
            idle.writeDefaultValues = true;
            var deform = machine.AddState("Deform");
            deform.motion = CreateDeformTree(
                controller,
                folder,
                settings,
                leftBonePath,
                rightBonePath,
                leftRestScale,
                rightRestScale,
                false,
                "OpenOPPB_DeformTree"
            );
            deform.writeDefaultValues = true;
            var grabbed = machine.AddState("Grabbed");
            grabbed.motion = CreateDeformTree(
                controller,
                folder,
                settings,
                leftBonePath,
                rightBonePath,
                leftRestScale,
                rightRestScale,
                true,
                "OpenOPPB_GrabTree"
            );
            grabbed.writeDefaultValues = true;
            machine.defaultState = deform;
            AddBoolTransition(deform, idle, "OpenOPPB_Squish", false);
            AddBoolTransition(grabbed, idle, "OpenOPPB_Squish", false);
            var idleToDeform = idle.AddTransition(deform);
            idleToDeform.hasExitTime = false;
            idleToDeform.duration = 0.05f;
            idleToDeform.AddCondition(AnimatorConditionMode.If, 0f, "OpenOPPB_Squish");
            idleToDeform.AddCondition(AnimatorConditionMode.IfNot, 0f, "OP_PB_L_IsGrabbed");
            idleToDeform.AddCondition(AnimatorConditionMode.IfNot, 0f, "OP_PB_R_IsGrabbed");
            var idleToGrab = idle.AddTransition(grabbed);
            idleToGrab.hasExitTime = false;
            idleToGrab.duration = 0.05f;
            idleToGrab.AddCondition(AnimatorConditionMode.If, 0f, "OpenOPPB_Squish");
            idleToGrab.AddCondition(AnimatorConditionMode.If, 0f, "OP_PB_L_IsGrabbed");
            var idleToGrabRight = idle.AddTransition(grabbed);
            idleToGrabRight.hasExitTime = false;
            idleToGrabRight.duration = 0.05f;
            idleToGrabRight.AddCondition(AnimatorConditionMode.If, 0f, "OpenOPPB_Squish");
            idleToGrabRight.AddCondition(AnimatorConditionMode.If, 0f, "OP_PB_R_IsGrabbed");
            var deformToGrab = deform.AddTransition(grabbed);
            deformToGrab.hasExitTime = false;
            deformToGrab.duration = 0.05f;
            deformToGrab.AddCondition(AnimatorConditionMode.If, 0f, "OP_PB_L_IsGrabbed");
            var deformToGrabRight = deform.AddTransition(grabbed);
            deformToGrabRight.hasExitTime = false;
            deformToGrabRight.duration = 0.05f;
            deformToGrabRight.AddCondition(AnimatorConditionMode.If, 0f, "OP_PB_R_IsGrabbed");
            var grabToDeform = grabbed.AddTransition(deform);
            grabToDeform.hasExitTime = false;
            grabToDeform.duration = 0.05f;
            grabToDeform.AddCondition(AnimatorConditionMode.IfNot, 0f, "OP_PB_L_IsGrabbed");
            grabToDeform.AddCondition(AnimatorConditionMode.IfNot, 0f, "OP_PB_R_IsGrabbed");
            grabToDeform.AddCondition(AnimatorConditionMode.If, 0f, "OpenOPPB_Squish");
        }

        static void AddBoolTransition(
            AnimatorState from,
            AnimatorState to,
            string parameter,
            bool expected
        )
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.05f;
            transition.AddCondition(
                expected ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,
                0f,
                parameter
            );
        }

        static Motion CreateDeformTree(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath,
            Vector3 leftRestScale,
            Vector3 rightRestScale,
            bool grabbed,
            string name
        )
        {
            var stretchTree = new BlendTree();
            stretchTree.name = name;
            stretchTree.blendType = BlendTreeType.Simple1D;
            stretchTree.blendParameter = "OP_PB_L_Stretch";
            stretchTree.useAutomaticThresholds = false;
            stretchTree.AddChild(
                CreateAngleTree(
                    controller,
                    folder,
                    settings,
                    leftBonePath,
                    rightBonePath,
                    leftRestScale,
                    rightRestScale,
                    grabbed,
                    0f,
                    name + "_S0"
                ),
                0f
            );
            stretchTree.AddChild(
                CreateAngleTree(
                    controller,
                    folder,
                    settings,
                    leftBonePath,
                    rightBonePath,
                    leftRestScale,
                    rightRestScale,
                    grabbed,
                    1f,
                    name + "_S1"
                ),
                1f
            );
            AssetDatabase.AddObjectToAsset(stretchTree, controller);
            return stretchTree;
        }

        static Motion CreateAngleTree(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath,
            Vector3 leftRestScale,
            Vector3 rightRestScale,
            bool grabbed,
            float stretch,
            string name
        )
        {
            var angleTree = new BlendTree();
            angleTree.name = name;
            angleTree.blendType = BlendTreeType.Simple1D;
            angleTree.blendParameter = "OP_PB_L_Angle";
            angleTree.useAutomaticThresholds = false;
            angleTree.AddChild(
                CreateSquishTree(
                    controller,
                    folder,
                    settings,
                    leftBonePath,
                    rightBonePath,
                    leftRestScale,
                    rightRestScale,
                    grabbed,
                    stretch,
                    0f,
                    name + "_A0"
                ),
                0f
            );
            angleTree.AddChild(
                CreateSquishTree(
                    controller,
                    folder,
                    settings,
                    leftBonePath,
                    rightBonePath,
                    leftRestScale,
                    rightRestScale,
                    grabbed,
                    stretch,
                    1f,
                    name + "_A1"
                ),
                1f
            );
            AssetDatabase.AddObjectToAsset(angleTree, controller);
            return angleTree;
        }

        static Motion CreateSquishTree(
            AnimatorController controller,
            string folder,
            OppbSettings settings,
            string leftBonePath,
            string rightBonePath,
            Vector3 leftRestScale,
            Vector3 rightRestScale,
            bool grabbed,
            float stretch,
            float angle,
            string name
        )
        {
            var tree = new BlendTree();
            tree.name = name;
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = "OP_PB_L_Squish";
            tree.blendParameterY = "OP_PB_R_Squish";
            tree.useAutomaticThresholds = false;
            var restLeft = ComposeScale(leftRestScale, 0f, stretch, grabbed, angle, settings);
            var restRight = ComposeScale(rightRestScale, 0f, stretch, grabbed, angle, settings);
            var squishLeft = ComposeScale(leftRestScale, 1f, stretch, grabbed, angle, settings);
            var squishRight = ComposeScale(rightRestScale, 1f, stretch, grabbed, angle, settings);
            tree.AddChild(
                CreateScaleClip(
                    folder,
                    name + "_Rest",
                    leftBonePath,
                    rightBonePath,
                    restLeft,
                    restRight
                ),
                new Vector2(0f, 0f)
            );
            tree.AddChild(
                CreateScaleClip(
                    folder,
                    name + "_Left",
                    leftBonePath,
                    rightBonePath,
                    squishLeft,
                    restRight
                ),
                new Vector2(1f, 0f)
            );
            tree.AddChild(
                CreateScaleClip(
                    folder,
                    name + "_Right",
                    leftBonePath,
                    rightBonePath,
                    restLeft,
                    squishRight
                ),
                new Vector2(0f, 1f)
            );
            tree.AddChild(
                CreateScaleClip(
                    folder,
                    name + "_Both",
                    leftBonePath,
                    rightBonePath,
                    squishLeft,
                    squishRight
                ),
                new Vector2(1f, 1f)
            );
            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        static Vector3 ComposeScale(
            Vector3 rest,
            float squish,
            float stretch,
            bool grabbed,
            float angle,
            OppbSettings settings
        )
        {
            var squishScale = SquishMapping.ScaleFromPhysBone(
                squish,
                stretch,
                grabbed,
                angle,
                settings.SquishAmount,
                settings.StretchAmount,
                settings.SideFlowAmount
            );
            var flatten = GravityPoseMapping.FlattenFromAngle(angle);
            var side = GravityPoseMapping.SideFlowFromAngle(angle, settings.SideFlowAmount);
            var droop = GravityPoseMapping.DroopFromAngle(angle);
            var gravity = new Vector3(
                1f + side,
                1f - flatten + droop * 0.25f,
                1f - flatten * 0.65f
            );
            return new Vector3(
                rest.x * squishScale.X * gravity.x,
                rest.y * squishScale.Y * gravity.y,
                rest.z * squishScale.Z * gravity.z
            );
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
    }
}
