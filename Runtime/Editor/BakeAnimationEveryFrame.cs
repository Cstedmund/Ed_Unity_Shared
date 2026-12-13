// Last edited: 2026-12-13
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Porkychopie {
    /// <summary>
    /// Bakes the selected AnimationClip(s) so that every curve has a key on every frame.
    /// Right-click one or more clips in the Project window:
    ///   Assets > CustomizeTools > Bake Animation Every Frame
    /// A new clip named "ClipNameBaked" is created next to the source clip.
    /// </summary>
    public static class BakeAnimationEveryFrame
    {
        private const string MenuPath = "Assets/CustomizeTools/Bake Animation Every Frame";

        [MenuItem(MenuPath, true)]
        private static bool ValidateBake()
        {
            return Selection.GetFiltered<AnimationClip>(SelectionMode.Assets).Length > 0;
        }

        [MenuItem(MenuPath, false, 15)]
        private static void BakeSelectedClips()
        {
            AnimationClip[] clips = Selection.GetFiltered<AnimationClip>(SelectionMode.Assets);
            if (clips.Length == 0) return;

            var created = new List<AnimationClip>();

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Baking Animations", clips[i].name, (float)i / clips.Length);
                    AnimationClip baked = BakeClip(clips[i]);
                    if (baked != null) created.Add(baked);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (created.Count > 0)
            {
                Selection.objects = created.ToArray();
                EditorGUIUtility.PingObject(created[created.Count - 1]);
                Debug.Log($"[Bake] Baked {created.Count} clip(s).");
            }
        }

        private static AnimationClip BakeClip(AnimationClip source)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(sourcePath))
            {
                Debug.LogWarning($"[Bake] Cannot find an asset path for clip '{source.name}'.");
                return null;
            }

            float frameRate = source.frameRate > 0f ? source.frameRate : 30f;
            float[] sampleTimes = BuildSampleTimes(source.length, frameRate);

            var baked = new AnimationClip
            {
                name = source.name + "Baked",
                frameRate = frameRate,
                wrapMode = source.wrapMode,
                legacy = source.legacy
            };

            // Keep loop time, cycle offset, bounds, etc.
            AnimationUtility.SetAnimationClipSettings(baked, AnimationUtility.GetAnimationClipSettings(source));

            // Float / transform curves.
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                if (curve == null || curve.length == 0) continue;

                baked.SetCurve(binding.path, binding.type, binding.propertyName, BakeCurve(curve, sampleTimes));
            }

            // Sprite / object reference curves.
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
            {
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
                if (keys == null || keys.Length == 0) continue;

                AnimationUtility.SetObjectReferenceCurve(baked, binding, BakeObjectReferenceCurve(keys, sampleTimes));
            }

            // Animation events are not covered by curves, so copy them as-is.
            AnimationUtility.SetAnimationEvents(baked, AnimationUtility.GetAnimationEvents(source));

            string folder = Path.GetDirectoryName(sourcePath);
            if (string.IsNullOrEmpty(folder)) folder = "Assets";
            folder = folder.Replace('\\', '/');
            string desiredPath = $"{folder}/{baked.name}.anim";
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(desiredPath);

            AssetDatabase.CreateAsset(baked, assetPath);
            Debug.Log($"[Bake] Created '{assetPath}' ({sampleTimes.Length} keys @ {frameRate} fps).", baked);

            return baked;
        }

        /// <summary>
        /// Builds one sample time per frame, plus a final key at the exact clip length.
        /// </summary>
        private static float[] BuildSampleTimes(float length, float frameRate)
        {
            var times = new List<float>();
            int frameCount = Mathf.Max(1, Mathf.CeilToInt(length * frameRate));

            for (int i = 0; i <= frameCount; i++)
            {
                float time = i / frameRate;
                if (time > length) break;
                times.Add(time);
            }

            if (times.Count == 0 || length - times[times.Count - 1] > 1e-4f)
            {
                times.Add(length);
            }

            return times.ToArray();
        }

        private static AnimationCurve BakeCurve(AnimationCurve source, float[] sampleTimes)
        {
            var keys = new Keyframe[sampleTimes.Length];
            for (int i = 0; i < sampleTimes.Length; i++)
            {
                keys[i] = new Keyframe(sampleTimes[i], source.Evaluate(sampleTimes[i]));
            }

            var baked = new AnimationCurve(keys);

            // Linear tangents keep the per-frame samples exact instead of overshooting.
            if (baked.length > 1)
            {
                for (int i = 0; i < baked.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(baked, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(baked, i, AnimationUtility.TangentMode.Linear);
                }
            }

            return baked;
        }

        private static ObjectReferenceKeyframe[] BakeObjectReferenceCurve(ObjectReferenceKeyframe[] source, float[] sampleTimes)
        {
            var baked = new ObjectReferenceKeyframe[sampleTimes.Length];
            int sourceIndex = 0;

            for (int i = 0; i < sampleTimes.Length; i++)
            {
                float time = sampleTimes[i];
                while (sourceIndex + 1 < source.Length && source[sourceIndex + 1].time <= time)
                {
                    sourceIndex++;
                }

                baked[i] = new ObjectReferenceKeyframe
                {
                    time = time,
                    value = source[sourceIndex].value
                };
            }

            return baked;
        }
    }
}
