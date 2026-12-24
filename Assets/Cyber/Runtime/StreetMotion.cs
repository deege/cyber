using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Cyber
{
    /// <summary>City-only animation graph. Authored lanes run beside the party's grid paths.</summary>
    internal sealed class StreetMotion : MonoBehaviour
    {
        readonly List<(WalkMotion walk, Vector3 a, Vector3 b)> walkers = new();
        PlayableGraph graph;
        Transform train;
        float time;

        void Awake() => graph = PlayableGraph.Create("Arrears Row");

        void OnDisable()
        {
            if (graph.IsValid()) graph.Stop();
        }

        void OnEnable()
        {
            if (graph.IsValid() && graph.GetOutputCount()>0) graph.Play();
        }

        internal void Board(Transform cars) => train = cars;

        internal void Idle(Transform actor) => Animate(actor, false, 1);

        internal void Walk(Transform actor, Vector3 end, float offset, float speed)
        {
            var start=actor.position;
            var walk=Animate(actor,true,speed);
            walk.Snap(start+(end-start).normalized*offset);
            walk.Destination=end;
            walkers.Add((walk,start,end));
        }

        WalkMotion Animate(Transform actor, bool walking, float speed)
        {
            var rig = actor.GetComponentInChildren<Animator>();
            string suffix = actor.name.Contains("Female") ? "Femn" : "Masc";
            string file = (walking ? "A_Walk_F_RootMotion_" : "A_Idle_Standing_") + suffix;
            var clip = Resources.Load<AnimationClip>("LocalArt/" + file);
            rig.enabled = true;
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var walk=walking?WalkMotion.Attach(rig,actor):null;
            var motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetTime(graph.GetOutputCount() * .317 % clip.length);
            if (walking)
            {
                motion.SetApplyFootIK(true);
                float pace=clip.averageSpeed.magnitude*rig.humanScale;
                motion.SetSpeed(speed/(pace>.1f?pace:1.46f));
            }
            var output = AnimationPlayableOutput.Create(graph, actor.name, rig);
            output.SetSourcePlayable(motion);
            graph.Play();
            return walk;
        }

        void Update()
        {
            time += Time.deltaTime;
            foreach (var (walk,a,b) in walkers)
                if (!walk.Moving) walk.Destination=walk.Anchor==a?b:a;
            if (train)
            {
                float x = -36 + (time * 11.5f + 20) % 163;
                train.localPosition = new Vector3(x,8.52f,14.95f);
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
