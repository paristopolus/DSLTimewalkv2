using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

/// <summary>Authors ordinary editable Animation Tracks for the two existing footprint paths.</summary>
public static class FootprintTimelineSetup
{
    private const string Folder = "Assets/Animations/WalkingFootprints";
    private const string GroupName = "Synchronized Walking Footprints";

    [MenuItem("Tools/Walking Footprints/Add Synchronized Timeline Animation")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Scene1Baby.unity") throw new InvalidOperationException("Open Scene1Baby first.");
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "WalkingFootprints");
        if (root == null) throw new InvalidOperationException("WalkingFootprints was not found.");
        var sets = root.transform.Cast<Transform>().Where(t => t.GetComponentsInChildren<MeshRenderer>(true).Length > 0).ToArray();
        if (sets.Length != 2) throw new InvalidOperationException("Expected exactly two footprint sets.");
        var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>("Assets/Timelines/BabyTimeline.playable");
        var director = Object.FindObjectsOfType<PlayableDirector>(true).FirstOrDefault(d => d.gameObject.scene == scene && d.playableAsset == timeline);
        if (director == null) throw new InvalidOperationException("BabyTimeline director was not found.");
        var existingGroup = timeline.GetRootTracks().FirstOrDefault(t => t.name == GroupName) as GroupTrack;
        if (existingGroup != null && existingGroup.GetChildTracks().Any()) throw new InvalidOperationException("Footprint tracks already exist; edit those tracks instead.");
        var baby = Object.FindObjectsOfType<Transform>(true).First(t => t.gameObject.scene == scene && t.name == "baby_Eleanor");
        var ordered = sets.Select(s => s.GetComponentsInChildren<MeshRenderer>(true)
            .OrderByDescending(r => Vector3.ProjectOnPlane(r.transform.position - baby.position, Vector3.up).sqrMagnitude).ToArray()).ToArray();
        if (ordered[0].Length != ordered[1].Length) throw new InvalidOperationException("The paths need matching step counts.");
        foreach (var path in ordered)
            for (int i = 0; i < path.Length; i++)
                if (!path[i].name.StartsWith(i % 2 == 0 ? "LeftFoot" : "RightFoot", StringComparison.Ordinal))
                    throw new InvalidOperationException("Steps do not alternate left/right toward the baby: " + path[i].name);

        if (!AssetDatabase.IsValidFolder("Assets/Animations")) AssetDatabase.CreateFolder("Assets", "Animations");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Animations", "WalkingFootprints");
        double end = timeline.duration;
        float cycle = (ordered[0].Length - 1) * 0.5f + 0.08f + 1.5f + 0.8f + 2f;
        Undo.RegisterCompleteObjectUndo(timeline, "Add footprint animation tracks");
        Undo.RecordObject(director, "Bind footprint animation tracks");
        var group = existingGroup != null ? existingGroup : timeline.CreateTrack<GroupTrack>(null, GroupName);
        for (int p = 0; p < sets.Length; p++)
        {
            var set = sets[p];
            var animator = set.GetComponent<Animator>();
            if (animator == null) animator = Undo.AddComponent<Animator>(set.gameObject);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var animation = new AnimationClip { name = "FootprintPath" + (p + 1) + "_Synchronized", frameRate = 60f };
            for (int i = 0; i < ordered[p].Length; i++)
            {
                var renderer = ordered[p][i];
                string path = AnimationUtility.CalculateTransformPath(renderer.transform, set);
                float start = i * 0.5f;
                var curve = new AnimationCurve();
                if (start > 0f) curve.AddKey(0f, 0f);
                curve.AddKey(start, 0f);
                curve.AddKey(start + 0.08f, 1f);
                curve.AddKey(start + 1.58f, 1f);
                curve.AddKey(start + 2.38f, 0f);
                curve.AddKey(cycle, 0f);
                for (int k = 0; k < curve.length; k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(animation, EditorCurveBinding.FloatCurve(path, typeof(MeshRenderer), "material._BaseColor.a"), curve);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(animation);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(animation, settings);
            AssetDatabase.CreateAsset(animation, Folder + "/" + animation.name + ".anim");
            var track = timeline.CreateTrack<AnimationTrack>(group, "Path " + (p + 1) + " - " + set.name);
            track.trackOffset = TrackOffset.ApplySceneOffsets;
            var clip = track.CreateClip<AnimationPlayableAsset>();
            ((AnimationPlayableAsset)clip.asset).clip = animation;
            clip.displayName = "Walk toward baby (synchronized)";
            clip.start = 0;
            clip.duration = end;
            director.SetGenericBinding(track, animator);
        }
        foreach (var controller in root.GetComponentsInChildren<WalkingFootprintSequence>(true))
        {
            Undo.RecordObject(controller, "Use Timeline playback");
            controller.enabled = false;
        }
        EditorUtility.SetDirty(timeline);
        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = director.gameObject;
        Debug.Log("FOOTPRINT TIMELINE READY: two synchronized paths, " + ordered[0].Length + " steps each, start=0, cycle=" + cycle + "s, end=" + end + "s. Native alpha curves only; positions unchanged.");
    }
}
