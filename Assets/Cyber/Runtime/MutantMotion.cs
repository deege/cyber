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
        Vector3 anchor, destination;
        float step, strike, flinch, fall;
        int hp;
        bool primed;

        void Awake()
        {
            var rig = GetComponentInChildren<Animator>();
            rig.enabled = true;
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            graph = PlayableGraph.Create(name);
            mixer = AnimationMixerPlayable.Create(graph,3);
            AnimationPlayableOutput.Create(graph,name,rig).SetSourcePlayable(mixer);
            var idle = Clip("Idle_Standing",0);
            idle.SetTime(Mathf.Repeat(transform.position.z,.89f));
            idle.SetSpeed(name.Contains("Brute") ? .75 : 1.05);
            Clip("Walk_F",1).SetSpeed(1.78);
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
            destination = position;
            if (rebuild || !gameObject.activeSelf) anchor = destination;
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
            anchor = Vector3.MoveTowards(anchor,destination,dt*6);
            var direction = (eye-anchor);
            direction.y = 0;
            var forward = direction.normalized;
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
            var heading = anchor==destination ? forward : (destination-anchor).normalized;
            if (heading.sqrMagnitude>.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(heading),dt*560);
            transform.position = anchor + forward*(.59f*swing - .27f*recoil);
            Blend(dt);
            strike = Mathf.Max(0,strike-dt);
            flinch = Mathf.Max(0,flinch-dt);
        }

        void Blend(float dt)
        {
            step = Mathf.MoveTowards(step,anchor==destination ? 0 : 1,dt*9);
            float action = primed ? 1 : Mathf.Clamp01(strike*7);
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
