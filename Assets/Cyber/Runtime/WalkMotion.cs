using UnityEngine;

namespace Cyber
{
    /// <summary>Apply only the forward travel of a retargeted walk to the authored lane or grid destination.</summary>
    internal sealed class WalkMotion : MonoBehaviour
    {
        Animator rig;
        Transform actor;
        internal Vector3 Anchor { get; private set; }
        internal Vector3 Destination { get; set; }
        internal bool Moving => Anchor!=Destination;

        internal static WalkMotion Attach(Animator rig,Transform actor)
        {
            rig.applyRootMotion=true;
            rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var walk=rig.gameObject.AddComponent<WalkMotion>();
            walk.rig=rig;
            walk.actor=actor;
            walk.Snap(actor.position);
            return walk;
        }

        internal void Snap(Vector3 position) => actor.position=Anchor=Destination=position;

        /// <summary>Turn before translating. Discard vertical bob and clamp the final stride at the exact endpoint.</summary>
        void OnAnimatorMove()
        {
            if (!Moving) return;
            var heading=Quaternion.LookRotation(Destination-Anchor);
            actor.rotation=Quaternion.RotateTowards(actor.rotation,heading,Time.deltaTime*480);
            if (Quaternion.Angle(actor.rotation,heading)>1) return;
            float distance=Mathf.Max(0,Vector3.Dot(rig.deltaPosition,actor.forward));
            actor.position=Anchor=Vector3.MoveTowards(Anchor,Destination,distance);
        }
    }
}
