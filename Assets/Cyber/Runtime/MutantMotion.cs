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
        bool primed, settled;
        float counterDelay;
        Transform head, spine, hips, elbowL, elbowR, thighL, thighR, shinL, shinR, armL, armR, contact;
        AudioSource breath;
        AudioClip voice;
        Quaternion resting;
        string source;
        const float Collapse=.85f;
        internal Transform Case, Tag;
        internal Vector3 HeadPoint => head ? head.position : transform.position+Vector3.up*1.94f;
        internal Vector3 MarkerPoint => HeadPoint+Vector3.up*.34f;

        void Awake()
        {
            var rig = GetComponentInChildren<Animator>();
            rig.enabled = true;
            if (rig.isHuman)
            {
                head=rig.GetBoneTransform(HumanBodyBones.Head);
                spine=rig.GetBoneTransform(HumanBodyBones.Spine);
                hips=rig.GetBoneTransform(HumanBodyBones.Hips);
                elbowL=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                elbowR=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
                thighL=rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                thighR=rig.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                shinL=rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                shinR=rig.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                armL=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                armR=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            bool machine=name.Contains("Robot");
            voice=Resources.Load<AudioClip>(machine?"Sound/Paging":"Sound/Snarl");
            contact=transform.Find("Contact");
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

        internal void Sync(Vector3 position,Mutant enemy,bool attack,bool ready,bool rebuild,string hit)
        {
            bool reset=rebuild || !gameObject.activeSelf || hp==0 && enemy.hp>0;
            if (reset)
            {
                if (settled) graph.Play();
                settled=false;
                walk.Snap(position);
                transform.rotation=Quaternion.Euler(0,180,0);
                strike=flinch=step=counterDelay=0;
            }
            else walk.Destination=enemy.hp>0?position:walk.Anchor;
            if (hit!=null)
            {
                source=hit;
                flinch=.38f;
            }
            hp=enemy.hp;
            bool charging=ready && !primed;
            primed=ready;
            if (attack)
            {
                strike=.56f;
                counterDelay=hit==null?0:.22f;
            }
            if (!breath) breath=GetComponent<AudioSource>();
            breath.enabled=hp>0;
            if (contact) contact.gameObject.SetActive(hp>0);
            if (Case && !enemy.unclaimed) Case.gameObject.SetActive(false);
            if (enemy.unclaimed && (reset || hit!=null))
            {
                if (Vector3.Distance(position,walk.Anchor)>1) walk.Snap(position);
                BeginFall(reset);
            }
            gameObject.SetActive(enemy.revealed && (hp>0 || enemy.unclaimed));
            // A hidden attacker can strike on the same turn its rig is first activated.
            if (breath.isActiveAndEnabled && (attack || charging)) breath.PlayOneShot(voice,charging?.72f:.54f);
        }

        internal void Tick(Vector3 eye,float dt)
        {
            if (!gameObject.activeSelf) return;
            if (hp==0)
            {
                if (!settled) CollapseBody(dt);
                var away=Tag.position-eye;
                away.y=0;
                if (away.sqrMagnitude>.01f) Tag.rotation=Quaternion.LookRotation(away);
                return;
            }
            flinch=Mathf.Max(0,flinch-dt);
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
            float recoil = Impact;
            counterDelay=Mathf.Max(0,counterDelay-dt);
            float swing = counterDelay>0?0:Mathf.Sin(Mathf.PI*strike/.56f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(forward),dt*560);
            transform.position = anchor + forward*(.59f*swing - (source=="rifle"?.42f:.22f)*recoil);
            Blend(dt);
            if (counterDelay<=0) strike = Mathf.Max(0,strike-dt);
        }

        float Impact => Mathf.Sin(Mathf.PI*Mathf.Clamp01((.38f-flinch-BattleFx.ContactTime(source))/.22f));

        void BeginFall(bool settled)
        {
            resting=Quaternion.Euler(0,transform.eulerAngles.y,0);
            fall=settled?Collapse:0;
            Case.SetPositionAndRotation(walk.Anchor+resting*new Vector3(-.93f,0,.23f),resting*Quaternion.Euler(0,180,0));
            Case.gameObject.SetActive(settled);
            mixer.SetInputWeight(0,1);
            mixer.SetInputWeight(1,0);
            mixer.SetInputWeight(2,0);
        }

        /// <summary>Fold at the knees, then pivot onto the back with the hips near the centre of the tile.</summary>
        void CollapseBody(float dt)
        {
            fall=Mathf.Min(Collapse,fall+dt);
            flinch=Mathf.Max(0,flinch-dt);
            float t=Mathf.InverseLerp(.15f,Collapse,fall);
            float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.92f,t));
            float bounce=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.84f,1,t));
            var offset=new Vector3(.08f*down,.22f*down+.04f*bounce-.18f*Mathf.Sin(t*Mathf.PI),.94f*down);
            transform.SetPositionAndRotation(walk.Anchor+resting*offset,resting*Quaternion.Euler(-90*down+4*bounce,0,0));
            if (!Case.gameObject.activeSelf && t>.68f) Case.gameObject.SetActive(true);
        }

        /// <summary>Apply recoil and knee flexion to the freshly sampled humanoid pose, in actor space.</summary>
        void LateUpdate()
        {
            if (settled || !spine) return;
            if (hp>0 && primed && !walk.Moving && flinch<=0 && !Preferences.ReducedMotion)
            {
                // Lean over the target while holding the swipe, without shifting the planted feet.
                float lean=8+3*Mathf.Sin(Time.time*4);
                spine.Rotate(transform.right,lean,Space.World);
                head.Rotate(transform.right,-lean*.7f,Space.World);
                armR.Rotate(transform.right,-lean,Space.World);
            }
            if (hp>0 && flinch<=0) return;
            float hit=Impact;
            bool electric=source=="nano" || source=="override";
            float twist=source=="bar" || source=="strike"?32:electric?18*Mathf.Sin(flinch*72):6;
            var right=transform.right;
            spine.Rotate(transform.up,twist*hit,Space.World);
            spine.Rotate(right,(electric?16:-19)*hit,Space.World);
            head.Rotate(right,-13*hit,Space.World);
            if (hp>0) return;
            float t=Mathf.InverseLerp(.15f,Collapse,fall);
            float bend=Mathf.Sin(t*Mathf.PI);
            thighL.Rotate(right,-56*bend-12*t,Space.World);
            thighR.Rotate(right,-39*bend-5*t,Space.World);
            shinL.Rotate(right,95*bend+26*t,Space.World);
            shinR.Rotate(right,78*bend+11*t,Space.World);
            spine.Rotate(right,14*bend,Space.World);
            if (t<.55f) return;
            // Level the torso independently of the idle clip's hunch. Let each arm settle beside it.
            float amount=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,t));
            Rest(spine,head,Vector3.back,amount);
            Rest(armL,elbowL,new(-.36f,0,1),amount);
            Rest(armR,elbowR,new(.56f,0,1),amount);
            transform.position+=Vector3.up*((.22f-hips.position.y)*amount);
            if (fall<Collapse) return;
            graph.Stop();
            settled=true;
        }

        void Rest(Transform joint,Transform tip,Vector3 direction,float weight)
        {
            var delta=Quaternion.FromToRotation(tip.position-joint.position,resting*direction);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,delta,weight)*joint.rotation;
        }

        void Blend(float dt)
        {
            step = Mathf.MoveTowards(step,walk.Moving ? 1 : 0,dt*9);
            float action = walk.Moving || counterDelay>0 ? 0 : primed ? 1 : Mathf.Clamp01(strike*7);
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
