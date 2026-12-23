using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Cyber
{
    /// <summary>Blend retargeted clips over turn results. Only the rules move enemies between cells.</summary>
    internal sealed class MutantMotion : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable swipe;
        WalkMotion walk;
        float step, strike, flinch, fall;
        int hp;
        bool primed;
        Transform head;
        internal Vector3 MarkerPoint => head ? head.position+Vector3.up*.34f : transform.position+Vector3.up*2.28f;

        void Awake()
        {
            var rig = GetComponentInChildren<Animator>();
            rig.enabled = true;
            if (rig.isHuman) head=rig.GetBoneTransform(HumanBodyBones.Head);
            walk=WalkMotion.Attach(rig,transform);
            graph = PlayableGraph.Create(name);
            mixer = AnimationMixerPlayable.Create(graph,3);
            AnimationPlayableOutput.Create(graph,name,rig).SetSourcePlayable(mixer);
            var idle = Clip("Idle_Standing",0);
            idle.SetTime(Mathf.Repeat(transform.position.z,.89f));
            idle.SetSpeed(name.Contains("Brute") ? .75 : 1.05);
            var stride=Clip("Walk_F_RM",1);
            stride.SetApplyFootIK(true);
            stride.SetSpeed(1.65);
            swipe = Clip("Idle_Fidget_Swipe",2);
            mixer.SetInputWeight(0,1);
            graph.Play();
        }

        AnimationClipPlayable Clip(string id,int index)
        {
            var clip = Resources.Load<AnimationClip>("LocalArt/A_POLY_GBL_"+id+"_Neut");
            var player = AnimationClipPlayable.Create(graph,clip);
            graph.Connect(player,0,mixer,index);
            return player;
        }

        internal void Sync(Vector3 position,Mutant enemy,bool attack,bool ready,bool rebuild)
        {
            if (rebuild || !gameObject.activeSelf) walk.Snap(position);
            else walk.Destination=enemy.hp>0?position:walk.Anchor;
            if (!rebuild && hp > enemy.hp)
            {
                flinch = .24f;
                if (enemy.hp==0) fall = .38f;
            }
            hp = enemy.hp;
            primed = ready;
            if (attack) strike = .56f;
            gameObject.SetActive(enemy.revealed && (hp>0 || fall>0));
        }

        internal void Tick(Vector3 eye,float dt)
        {
            if (!gameObject.activeSelf) return;
            if (walk.Moving)
            {
                Blend(dt);
                return;
            }
            var anchor=walk.Anchor;
            var direction = (eye-anchor);
            direction.y = 0;
            // The party can step onto this cell before the fall finishes.
            var forward = direction.sqrMagnitude>.001f ? direction.normalized : Vector3.forward;
            if (hp==0)
            {
                fall = Mathf.Max(0,fall-dt);
                transform.position = anchor + Vector3.down*(1-fall/.38f)*1.56f;
                transform.rotation = Quaternion.LookRotation(forward)*Quaternion.Euler((1-fall/.38f)*78,0,0);
                if (fall<=0) gameObject.SetActive(false);
                return;
            }
            float recoil = Mathf.Sin(Mathf.PI*flinch/.24f);
            float swing = Mathf.Sin(Mathf.PI*strike/.56f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(forward),dt*560);
            transform.position = anchor + forward*(.59f*swing - .27f*recoil);
            Blend(dt);
            strike = Mathf.Max(0,strike-dt);
            flinch = Mathf.Max(0,flinch-dt);
        }

        void Blend(float dt)
        {
            step = Mathf.MoveTowards(step,walk.Moving ? 1 : 0,dt*9);
            float action = walk.Moving ? 0 : primed ? 1 : Mathf.Clamp01(strike*7);
            if (action>0) swipe.SetTime(primed ? .56 : .56+(.56-strike)*2.8);
            mixer.SetInputWeight(0,(1-step)*(1-action));
            mixer.SetInputWeight(1,step*(1-action));
            mixer.SetInputWeight(2,action);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
