using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Cyber
{
    /// <summary>City-only animation graph. Authored lanes run beside the party's grid paths.</summary>
    internal sealed class StreetMotion : MonoBehaviour
    {
        readonly List<(Transform person, Vector3 a, Vector3 b, float offset, float speed)> walkers = new();
        PlayableGraph graph;
        Transform train;
        float time;

        void Awake() => graph = PlayableGraph.Create("Arrears Row");

        internal void Board(Transform cars) => train = cars;

        internal void Idle(Transform actor) => Animate(actor, false, 1);

        internal void Walk(Transform actor, Vector3 end, float offset, float speed)
        {
            walkers.Add((actor, actor.position, end, offset, speed));
            Animate(actor, true, speed / 1.46f);
        }

        void Animate(Transform actor, bool walking, float speed)
        {
            var rig = actor.GetComponentInChildren<Animator>();
            string suffix = actor.name.Contains("Female") ? "Femn" : "Masc";
            string file = (walking ? "A_Walk_F_" : "A_Idle_Standing_") + suffix;
            var clip = Resources.Load<AnimationClip>("LocalArt/" + file);
            rig.enabled = true;
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetTime(graph.GetOutputCount() * .317 % clip.length);
            motion.SetSpeed(speed);
            var output = AnimationPlayableOutput.Create(graph, actor.name, rig);
            output.SetSourcePlayable(motion);
            graph.Play();
        }

        void Update()
        {
            time += Time.deltaTime;
            foreach (var (person, a, b, offset, speed) in walkers)
            {
                float length = Vector3.Distance(a,b);
                float distance = (offset + time * speed) % (2*length);
                var heading = Quaternion.LookRotation(distance < length ? b-a : a-b);
                person.position = Vector3.Lerp(a,b,Mathf.PingPong(distance,length)/length);
                person.rotation = Quaternion.RotateTowards(person.rotation,heading,Time.deltaTime*405);
            }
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
