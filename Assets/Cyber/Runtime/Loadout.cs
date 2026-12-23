using UnityEngine;

namespace Cyber
{
    internal sealed partial class Kit
    {
        Camera scan;
        Transform subject;
        string outfit;

        internal void HideScan()
        {
            if (scan) scan.enabled=false;
        }

        internal void ReleaseScan()
        {
            if (!scan) return;
            Object.Destroy(scan.targetTexture);
            Object.Destroy(scan.gameObject);
            if (subject) Object.Destroy(subject.gameObject);
        }

        /// <summary>Keep one isolated ID booth. Rebuild only on gear or subject changes.</summary>
        internal Texture Loadout(Member member)
        {
            var pos=new Vector3(0,0,-90);
            if (!scan)
            {
                scan=new GameObject("Gear scanner").AddComponent<Camera>();
                scan.transform.position=pos+new Vector3(0,1,-3);
                scan.fieldOfView=42;
                scan.farClipPlane=5;
                scan.clearFlags=CameraClearFlags.SolidColor;
                scan.backgroundColor=ColorOf("#214055");
                scan.targetTexture=new RenderTexture(384,384,16);
            }
            scan.enabled=true;
            string key=Role(member)+":"+string.Join(",",member.gear);
            if (outfit==key) return scan.targetTexture;
            outfit=key;
            if (subject) { subject.gameObject.SetActive(false); Object.Destroy(subject.gameObject); }
            subject=Person(null,Role(member),pos,146,1.93f);
            foreach (string item in member.gear)
            {
                if (item=="plate") Attach(subject,"Prop_Shield",new(-.48f,.99f,.28f),new(.72f,1,.15f));
                if (item=="gun") Attach(subject,"Wep_Pistol",new(.48f,.92f,.36f),new(.12f,.25f,.5f));
                if (item=="bar") Attach(subject,"Wep_Shock_Stick",new(.52f,.96f,.27f),new(.09f,1.12f,.09f));
                if (item=="rifle") Attach(subject,"Wep_Rifle",new(.51f,.98f,.36f),new(.16f,.36f,1.25f));
                if (item=="vest") Attach(subject,"Chr_Attach_Backpack",new(0,1.31f,-.25f),new(.82f,.85f,.44f));
                if (item=="optic") Attach(subject,"Chr_Attach_Headset",new(.11f,1.76f,.08f),new(.23f,.19f,.22f));
            }
            return scan.targetTexture;
        }
    }
}
