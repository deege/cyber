using UnityEngine;
using static UnityEngine.Vector3;

namespace Cyber
{
    internal sealed partial class District
    {
        void SewerDetails(Game game)
        {
            if (area=="1A") Intake();
            if (area=="2A") ColdStorage(game);
            if (area=="3") Wash();
            if (area=="2B") Backwash(game);
            if (area=="1B") Outfall();
        }

        void Signboard(Vector3 p,string label,float width,float yaw=0)
        {
            var front=Quaternion.Euler(0,yaw,0)*back;
            float height=width*.185f;
            kit.Panel(root,p,new(width,height,.16f),"#09161B",.15f,yaw);
            foreach (int side in new[]{-1,1})
            {
                var post=p+Cross(front,up)*side*width*.38f;
                float length=ceiling-p.y;
                kit.Panel(root,post+up*length*.5f-front*.11f,new(.065f,length,.09f),"#394354",0,yaw);
            }
            kit.Sign(root,label,p+front*.11f,yaw,width*.9f,accent,maxHeight:height);
            WorkLight(p+up*height*.53f,yaw,accent,width*.89f);
        }

        void Extractor(int cell,float size,float height)
        {
            var p=Cell(cell)+up*height+forward*.47f;
            var vent=Plant("Prop_Extractor_Fan_01",p,new(size,size,size*.4f),180);
            foreach (var blade in vent.GetComponentsInChildren<Transform>())
                if (blade.name.Contains("_Blades_")) fans.Add(blade);
            lighting.Lamp(p+back*1.8f,size,accent,1.12f);
            kit.Panel(root,p+forward*(size*.21f),new(size*.73f,size*.73f,.09f),accent,1.68f);
            kit.Air(root,p+back*(size*.22f),new(size*1.36f,size*1.36f),accent+"4E",AirEffect.Halo);
        }

        void PipeRun(int cell,float x,float y,float length)
        {
            var p=Cell(cell)+right*x+up*y;
            Plant("Prop_Pipe_Large_Bundle_01",p,new(length,1.07f,1.1f),90);
            foreach (int i in new[]{-1,1})
                kit.Panel(root,p+forward*(length*.33f*i)+up*((ceiling-y)*.5f),new(.23f,ceiling-y,.3f),"#3F4751");
            kit.Air(root,p+down*1.25f,new(2.3f,3.27f),accent+"7F");
        }

        void Gantry(int cell,float width,float height)
        {
            var top=Cell(cell)+up*height;
            Plant("Prop_Pipe_Large_Bundle_01",top,new(width,.73f,.98f));
            foreach (int i in new[]{-1,1})
            {
                var foot=Cell(cell)+right*i*(width*.5f-.23f);
                Plant("Bld_Pillar_01",foot+up*(height*.5f-.35f),new(.55f,height+1,.78f));
                WorkLight(foot+up*2.61f+back*.48f,0,"#FF852C",.44f);
            }
            Module("Prop_Wires_04",top+back*.42f).localScale=new(width,2.42f,1);
        }

        void Intake()
        {
            Gantry(32,6.76f,4.02f);
            Signboard(Cell(32)+up*3.58f+back*.73f,"01   /   INTAKE",4.6f);
            Extractor(62,5.16f,2.31f);
            PipeRun(31,-.3f,2.52f,12);
            PipeRun(33,.39f,3.84f,9);
            foreach (int cell in new[]{21,23,53})
            {
                var p=Cell(cell)+up*1.54f;
                Plant("Bld_Pillar_01",Cell(cell)+up*2.42f+forward*.79f,new(1.51f,6.5f,1.27f));
                Plant("Prop_Pipe_Damaged_01",p,new(1.66f,1.4f,2.2f),180);
                Spill(Cell(cell)+back*1.1f,1.58f,.76f);
            }
            kit.Prop(root,"Env_Junk_Pile_03",Cell(31)+down*.13f,new(2.73f,1.41f,3.5f));
            Plant("Prop_Cable_Pile_07",Cell(22)+left*.72f+up*.08f,new(.75f,.16f,1.65f));
            Signboard(Cell(44)+right*1.95f+up*1.98f,"WASTE IN   /   LIFE OUT",3.05f,90);
        }

        void ColdStorage(Game game)
        {
            Signboard(Cell(32)+up*2.72f+forward*.35f,"TRIAL 17   /   THAW",3.51f);
            foreach (int i in new[]{-1,1})
            {
                PipeRun(22,i*2.19f,3.78f,10.6f);
                WorkLight(Cell(22)+up*3.19f+right*i*2.15f,90,"#61DFFF",5.92f);
            }
            foreach (int cell in new[]{21,23,61,63})
            {
                int side=cell%10==1 ? -1 : 1;
                var p=Cell(cell)-right*side*.7f;
                kit.Panel(root,p+down*.25f,new(2.6f,.52f,3.57f),"#425369");
                Plant("Prop_Specimen_Chamber_01",p+up*1.45f,new(1.91f,2.9f,1.94f),-90*side);
                Plant("Prop_Alien_Specimen_01",p+up*1.18f,new(1.1f,.73f,1.02f));
                kit.Panel(root,p+up*2.89f,new(1.98f,.13f,1.94f),"#303E52");
                WorkLight(p+up*2.86f-right*side*1.02f,90*side,"#70F3FF",1.26f);
                kit.Air(root,p-right*side*1.02f+up*.96f,new(2.67f,2.81f),"#A6F9FFC2");
            }
            var bed=Cell(32)+forward*1.25f;
            kit.Prop(root,"Prop_Hospital_Bed",bed+up*.58f,new(1.06f,1.16f,2.65f),90);
            Plant("Prop_Body_Bag_01",bed+up*1.23f,new(.72f,.32f,2.11f),90);
            Plant("Prop_Cryopod_Broken_01",Cell(24)+up*.36f+right*.76f,new(.84f,.72f,2.47f),5);
            Plant("Prop_Console_02",Cell(34)+right*1.25f+up*.58f,new(1.78f,1.16f,.77f),-90);
            Plant("Prop_Cable_Pile_07",Cell(33)+back*.69f+up*.06f,new(.92f,.12f,1.9f),90);
            Spill(Cell(44)+left*1.28f,3.9f,.18f);
            WestWalk(game);
        }

        /// <summary>Trace the feed line across the specimen bay, leaving the shortcut clear at eye height.</summary>
        void WestWalk(Game game)
        {
            var pipe=Cell(21)+left*.77f+up*3.38f;
            Plant("Prop_Pipe_Large_Bundle_01",pipe,new(8.7f,.64f,.82f),90);
            kit.Panel(root,pipe+right*.43f+down*.24f,new(.09f,.12f,8.7f),"#FF991F",2);
            Signboard(Cell(51)+forward*.77f+up*2.76f,"STAFF EXIT   >",2.85f);
            for (int i=-1;i<=1;i++)
            {
                var tank=Cell(41)+left*1.46f+forward*i*.93f;
                kit.Prop(root,"Prop_Propane_Tank",tank+up*1.49f,new(.76f,3.41f,.76f));
                WorkLight(tank+right*.43f+up*1.89f,-90,"#FF991F",.58f);
            }
            if (!game.Open(31,41)) FloodDoor(31);
        }

        void ControlPanel(Site site,Vector3 p,Vector3 n,float yaw)
        {
            var edge=p+n*1.38f;
            Plant("Prop_Console_02",edge+up*.58f,new(1.13f,1.16f,.68f),yaw+180);
            var board=edge+up*1.64f;
            kit.Panel(root,board,new(1.67f,.76f,.14f),"#0C1620",.12f,yaw);
            kit.Sign(root,site.name,board-n*.09f+up*.14f,yaw,1.31f,Portal.Gold,true,.29f);
            if (site.id=="primer")
                kit.Sign(root,"3 x 20 L/s",board-n*.09f+down*.16f,yaw,.89f,"#9CF8FF");
            else
                kit.Panel(root,board-n*.09f+down*.16f,new(.94f,.05f,.03f),accent,1.2f,yaw);
            WorkLight(edge+up*2.06f,yaw,"#FF9A22",1.54f);
        }

        void FloodDoor(int cell)
        {
            var p=Cell(cell)+forward*1.47f;
            kit.Panel(root,p+up*1.79f,new(2.18f,.55f,.1f),"#371518",.1f);
            kit.Sign(root,"FLOOD LOCK",p+up*1.79f+back*.07f,0,1.71f,"#FFBC51");
            WorkLight(p+up*2.18f,0,"#FF570E",2.43f);
            foreach (int i in new[]{-1,1}) Spill(p+right*i*1.22f+back*.13f,2.74f,.32f);
        }

        void Wash()
        {
            Gantry(32,6.1f,5.36f);
            Gantry(37,6.1f,5.36f);
            Signboard(Cell(27)+up*3.56f,"02 B   /   ASCENT",3.94f,180);
            foreach (int cell in new[]{21,23,26,28,54})
            {
                var p=Cell(cell);
                Plant("Prop_Generator_01",p+up*1.87f,new(3.59f,5.17f,3.56f));
                Plant("Bld_Pillar_01",p+up*6.1f,new(1.23f,4.62f,1.63f));
                lighting.Lamp(p+back*1.95f,4.1f,"#FF3F19",1.8f);
                Spill(p+back*1.69f,3.92f,.39f);
                WorkLight(p+up*2.76f+back*1.76f,0,"#FF3D10",1.53f);
            }
            Extractor(52,5.24f,3.3f);
            Extractor(57,5.24f,3.3f);
            Signboard(Cell(32)+up*4.21f+back*.44f,"03   /   RECLAMATION",5.4f);
            Signboard(Cell(37)+up*4.21f+forward*.44f,"03   /   RETURN",4.76f,180);
            Signboard(Cell(44)+up*3.47f+forward*1.62f,"ASSETS   /   HELD",3.54f);
            kit.Prop(root,"Prop_Robot_Posed_Pile",Cell(31)+right*.67f+up*.03f,new(2.8f,1.76f,2.65f));
            kit.Prop(root,"Prop_Robot_Posed_Pile",Cell(38)+left*.65f+up*.03f,new(2.8f,1.76f,2.65f),130);
            Plant("Prop_Console_02",Cell(46)+back*1.18f+up*.58f,new(1.74f,1.16f,.73f));
            Plant("Prop_Body_Bag_01",Cell(37)+right*.84f+up*.16f,new(.65f,.32f,1.94f));
        }

        void Backwash(Game game)
        {
            if (!game.Open(35,45)) FloodDoor(35);
            CrewWalk();
            PipeRun(26,0,2.24f,10.8f);
            PipeRun(28,0,3.72f,13.7f);
            foreach (int cell in new[]{16,28,46,54,56,68})
            {
                var p=Cell(cell);
                kit.Prop(root,"Prop_Propane_Tank",p+up*1.39f,new(2.24f,4.38f,2.29f));
                kit.Prop(root,"Bld_Pipe_Large_Hatch",p+back*1.13f+up*1.75f,new(.57f,1.65f,1.65f),-90);
                WorkLight(p+up*3.53f,0,"#FF9342",1.64f);
            }
            Signboard(Cell(37)+forward*.48f+up*4.05f,"AIR   /   8 CR PER LITRE",4.49f);
            Extractor(37,3.45f,1.65f);
            Spill(Cell(27)+right*1.6f,4.7f,.32f);
            Plant("Prop_Barrel_01",Cell(35)+right*.75f+up*.61f,new(.7f,1.22f,.7f));
            Plant("Prop_Cable_Pile_07",Cell(27)+left*.74f+up*.06f,new(.85f,.12f,1.72f));
        }

        /// <summary>The deductions on the board are the clue to the time clock below it.</summary>
        void CrewWalk()
        {
            Signboard(Cell(25)+up*2.83f+back*.87f,"CREW WALK   >",2.9f,180);
            var board=Cell(33)+up*2.99f;
            kit.Panel(root,board,new(3.17f,1.19f,.17f),"#180F21",.1f);
            foreach (int yaw in new[]{0,180})
            {
                var face=board+(yaw==0?back:forward)*.1f;
                kit.Sign(root,"SHIFT   /   12 h",face+up*.25f,yaw,2.21f,"#FFCD75");
                kit.Sign(root,"UNPAID BREAK   /   12 h",face+down*.22f,yaw,2.86f,"#FF827C");
            }
            WorkLight(board+up*.65f,0,"#FF9228",3.1f);
            foreach (int sign in new[]{-1,1})
            {
                kit.Panel(root,board+right*sign*1.36f+up*1.44f,new(.08f,2.84f,.08f),"#435061");
                WorkLight(Cell(24)+right*sign*.8f+up*.06f,0,"#FF992B",.73f);
            }
            Plant("Prop_Body_Bag_01",Cell(31)+forward*1.06f+up*.18f,new(.63f,.38f,1.9f),90);
            Plant("Prop_Cable_Pile_07",Cell(32)+back*.86f+up*.07f,new(1.36f,.15f,.63f));
            WorkLight(Cell(31)+left*1.25f+up*2.67f,-90,"#F7A438",1.96f);
        }

        void Outfall()
        {
            Gantry(37,7.1f,4.72f);
            Signboard(Cell(37)+up*3.85f+back*.65f,"OUTFALL   /   01",4.67f);
            Extractor(57,4.7f,2.88f);
            foreach (int cell in new[]{16,26,28,38,48,64})
            {
                var p=Cell(cell);
                kit.Prop(root,"Env_Junk_Pile_03",p+up*.07f,new(3.45f,1.9f,3.25f),cell*19);
                Plant("Prop_Barrel_01",p+up*1.26f,new(.93f,1.32f,.94f),70);
            }
            PipeRun(26,-.24f,4.06f,10.8f);
            foreach (int cell in new[]{28,35,48})
                Spill(Cell(cell)+left*1.47f,6.6f,.94f);
            Signboard(Cell(55)+left*1.54f+up*2.16f,"POTABLE AFTER REBRANDING",3.26f,-90);
        }
    }
}
