using UnityEngine;
using static UnityEngine.Vector3;

namespace Cyber
{
    /// <summary>Rook's stripped industrial estate and the intact private registry beneath it.</summary>
    internal sealed partial class District
    {
        void Foreclosure(int cell,int dir,Vector3 p,Vector3 n)
        {
            float yaw=dir*90;
            Vector3 across=Cross(up,n), end=p+n*Bay;
            int style=(cell+dir)%4;
            var edge=end-across*Bay;
            if (style==0 || style==3)
            {
                kit.Prop(root,"Prop_Barricade_Military",end+up*.59f,new(5,1.18f,1.05f),yaw+180);
                kit.Prop(root,"Env_Junk_Pile_05",end+up*1.01f+n*1.14f,new(5,2.27f,2.62f),yaw);
                kit.Air(root,end+up*1.92f,new(5,4),"#FFB17B5B",AirEffect.Exhaust,yaw);
            }
            else
            {
                foreach (float x in new[]{0f,Bay})
                    Module("Bld_Base_Wall_01",edge+across*x,yaw+180);
                Module("Bld_Wall_Window_Old_01",edge+up*Storey,yaw+180);
                Module("Bld_Base_Pillar_01",edge,yaw+180);
                Module("Bld_Base_Pillar_01",edge+across*4.96f,yaw+180);
                if (style==2)
                {
                    kit.Prop(root,"Bld_Pipe_Large_Group",end+up*5.84f,new(5,.84f,.58f),yaw);
                    Marquee(end+up*3.28f-n*.4f,yaw,cell%2==0?Phrase.F("SOLD  /  LOT {0}",cell):"R & R   /   FINAL",accent);
                }
                else Module("Prop_Greebles_16",end+up*1.81f,yaw+180);
            }
            lighting.Shade(end,1.46f);
            if (cell%2==0) lighting.Lamp(end-n,4.86f,"#FF9963",.72f);
        }

        GameObject darkWard,liveWard;

        /// <summary>The breaker also powers the dialysis sign and the lift guide strips.</summary>
        GameObject WardCircuit(bool live)
        {
            var circuit=new GameObject(live?"Ward power":"Ward blackout").transform;
            circuit.SetParent(root,false);
            var face=Cell(45)+forward*4.38f+up*3.16f;
            string color=live?"#50FFC4":"#FF7046";
            kit.Panel(circuit,face,new(4.32f,1.02f,.18f),"#141729");
            kit.Sign(circuit,live?"DIALYSIS   /   ONLINE":"DIALYSIS   /   SOLD",face+back*.11f,0,3.9f,color,true,.67f);
            foreach (int side in new[]{-1,1})
            {
                var post=Cell(45)+forward*4.38f+right*side*2.04f;
                kit.Panel(circuit,post+up*1.34f,new(.11f,2.68f,.16f),color,live?2:.35f);
                kit.Panel(circuit,Cell(62)+right*side*2.1f+back*.52f+up*1.68f,new(.15f,3.36f,.12f),color,1.4f);
            }
            if (live) kit.Air(circuit,face+back*.2f,new(6,2.6f),"#56FFC94B",AirEffect.Halo);
            return circuit.gameObject;
        }

        void Auction()
        {
            kit.Panel(root,new(14,-.39f,17),new(85,.5f,85),"#4B3B40");
            foreach (int x in new[]{-1,1,3,5,7})
            {
                float h=11+Mathf.Abs(x*5%14);
                var tower=kit.Prop(root,"Bld_Background_Building_02",new(x*5,h*.42f,40),new(10,h,9));
                tower.Rotate(0,0,x*1.6f);
            }
            foreach (int z in new[]{1,3,5})
                foreach (int x in new[]{-1,7})
                    kit.Prop(root,"Bld_Background_Building_02",new(x*5,7,z*5),new(11,17+z,10),90);
            foreach (int cell in new[]{32,62})
            {
                Vector3 p=Cell(cell);
                foreach (int sign in new[]{-1,1})
                    Plant("Bld_Pillar_01",p+right*sign*2.26f+up*3.42f,new(.55f,6.84f,.71f));
                Marquee(p+up*4.33f,0,cell==32?"HOLLOW MILE":"BIRTH VAULT",cell==32?accent:"#76EEFF");
                Module("Prop_Wires_04",p+up*6.59f).localScale=new(4.74f,1.92f,1);
            }
            foreach (int cell in new[]{22,32,44,55})
            {
                var foot=Cell(cell)+right*1.87f+back*1.68f;
                kit.Prop(root,"Prop_Robot_Posed_Pile",foot+up*.39f,new(1.45f,.83f,1.32f),cell*17);
                kit.Air(root,foot+up*1.32f,new(2,3),"#EEB16880");
                lighting.Lamp(foot,3.55f,"#FF592E",1.05f);
            }
            darkWard=WardCircuit(false);
            liveWard=WardCircuit(true);
            Module("Prop_Antenna_03",Cell(52)+left*1.83f);
            var relay=Cell(52)+left*1.83f;
            kit.Prop(root,"Prop_Antenna_03",relay+up*5.1f,new(1.35f,6.4f,1.35f),90);
            kit.Air(root,relay+up*8.34f,new(1.35f,1.35f),"#FF463BAC",AirEffect.Halo);
            kit.Prop(root,"Bld_Pipe_Large_Group",Cell(43)+up*5.88f,new(18,1.48f,1.28f));
            Marquee(Cell(35)+up*3.9f,0,"R & R    /    100% DIVESTED",accent);
        }

        void PrepareVault()
        {
            lighting.Begin(root);
            PrepareResidue();
            warnings.Clear();
            ceiling=4.84f;
        }

        void ArchiveTile(int cell)
        {
            var p=Cell(cell);
            kit.Panel(root,p+down*.1f,new(3.6f,.2f,3.6f),"#728797");
            kit.Panel(root,p+up*ceiling,new(3.6f,.2f,3.6f),"#1D2D41");
            foreach (int sign in new[]{-1,1})
            {
                var strip=p+right*sign*1.32f;
                kit.Panel(root,strip+up*.009f,new(.054f,.014f,3.6f),accent,.85f);
                kit.Panel(root,strip+up*4.69f,new(.18f,.12f,3.6f),accent,2.6f);
            }
            if (cell%2==1) Plant("Prop_Pipe_Large_Bundle_01",p+up*4.24f,new(3.6f,.77f,.84f));
        }

        void ArchiveWall(int cell,int dir,Vector3 p,Vector3 n)
        {
            float yaw=dir*90;
            var end=p+n*1.8f;
            var side=Cross(up,n);
            kit.Panel(root,end+n*.18f+up*2.4f,new(3.61f,4.8f,.36f),"#7592A2",0,yaw);
            Plant("Bld_Pillar_01",end-side*1.65f+up*2.4f,new(.3f,4.8f,.41f),yaw);
            if (cell==22 || cell==41 || cell==45 || cell==54 || cell==52)
            {
                foreach (int i in new[]{-1,1})
                {
                    var pod=end+side*i*.79f;
                    Plant("Prop_Specimen_Tank_01",pod+up*1.62f,new(1.41f,3.24f,1.32f),yaw+180);
                    Plant("Prop_Alien_Specimen_01",pod+up*1.61f-n*.24f,new(.66f,1.55f,.57f),yaw+180);
                    string hue=i==1?"#34E5DC":"#FF4361";
                    lighting.Lamp(pod-n,2.81f,hue,.92f);
                    var plate=pod-n*.7f+up*1.82f;
                    kit.Panel(root,plate,new(1.1f,.31f,.06f),"#07182C",0,yaw);
                    kit.Sign(root,Phrase.F("LOT {0}",cell*10+dir*2+(i+1)/2),plate-n*.04f,yaw,.91f,hue,true,.23f);
                }
            }
            else Plant("Bld_Wall_Reactor_01",end+n*.31f+up*1.92f,new(3.15f,3.84f,.81f),yaw+180);
            WorkLight(end+up*3.45f-n*.32f,yaw,accent,2.26f);
        }

        void ArchiveDetails()
        {
            Signboard(Cell(22)+up*3.15f,"DUPLICATES",2.47f);
            Signboard(Cell(53)+up*3.03f,"ORIGINALS",2.46f);
            Signboard(Cell(41)+up*3.18f,"TITLE   OFFICE",3.24f);
            foreach (int cell in new[]{51,55})
                Plant("Prop_Cable_Pile_07",Cell(cell)+up*.04f+left*.64f,new(1.67f,.09f,1.84f));
        }
    }
}
