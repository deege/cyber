using UnityEngine;
using static UnityEngine.Vector3;

namespace Cyber
{
    internal sealed partial class District
    {
        void StreetLife()
        {
            Railway();
            UpperWalk();
            StreetFurniture();
            Lighting();
            kit.Air(root,new(5.51f,1.45f,12.7f),new(2.35f,3),"#8FE9E6BC");
            kit.Air(root,new(16.87f,1.88f,13.35f),new(2.86f,3.9f),"#FF87ABC3");
            kit.Air(root,new(9.1f,2.23f,28.6f),new(3.6f,4.6f),"#FFA96B9F");
            kit.Air(root,new(21.1f,1.6f,25.3f),new(2.36f,3.2f),"#B98AE290");
            Pedestrian("Racer", new(6.45f,0,4.1f), new(6.45f,0,16), 2, 1.26f);
            Pedestrian("Porter", new(12.9f,0,13.51f), new(24.6f,0,13.51f), 6, 1.11f);
            Pedestrian("Guard", new(11.37f,0,8), new(11.37f,0,24), 5, 1.51f);
            Pedestrian("Tech", new(4,0,23.55f), new(21,0,23.55f), 4.7f, 1.42f);
            Pedestrian("Medic", new(23.86f,0,16), new(23.86f,0,34), 7, 1.18f);
        }

        void Pedestrian(string role, Vector3 start, Vector3 end, float phase, float speed)
        {
            var actor = kit.Person(root,role,start,Quaternion.LookRotation(end-start).eulerAngles.y,1.8f);
            crowd.Walk(actor,end,phase,speed);
        }

        void Railway()
        {
            var train = new GameObject("FareWell / express").transform;
            train.SetParent(root,false);
            Module("Veh_Train_Cockpit_01",zero,90).SetParent(train);
            foreach (float x in new[]{-12.65f,-25.12f})
                Module("Veh_Train_Middle_01",right*x,-90).SetParent(train);
            Soundscape.Source(train,"Express",.47f,24);
            crowd.Board(train);
            foreach (float x in new[]{7.6f,17.36f,22.5f})
            {
                var support = new Vector3(x,.04f,13.18f);
                Module("Prop_Canopy_Pole_01", support);
                lighting.Shade(support,1.1f);
                kit.Panel(root,support+up*4.42f,new(.27f,.82f,.27f),"#FA5F37",3);
            }
        }

        void UpperWalk()
        {
            // Walkway above Intake 01 links the tenements at the third landing.
            foreach (float x in new[]{7.5f,10f,12.5f,15f,17.5f})
            {
                var p = new Vector3(x,6,26);
                Module("Bld_Base_Floor_Combined_01",p);
                Module("Bld_Railing_Straight_02",p);
                Module("Bld_Railing_Rail_Straight_01",p);
                Module("Bld_Pipe_Small_01",p+down*.42f+forward*.41f);
            }
            Module("Prop_Billboard_Backing_Small_01",new(10,10.1f,32.14f),180);
            kit.Sign(root,"YOUR SKY",new(10,11,31.85f),0,7,"#7ffee2");
            kit.Sign(root,"PLAN EXPIRED",new(10,9,31.85f),0,6.6f,"#ff4e73");
            foreach (var p in new[]{new Vector3(1,10,11), new Vector3(15,12,18), new Vector3(25,10,38)})
            {
                var antenna = Module("Prop_Antenna_03",p);
                antenna.localScale = one*.6f;
            }
            foreach (var p in new[]{new Vector3(10,5.24f,24),new Vector3(10,6.85f,7.2f),new Vector3(20,8.46f,21)})
            {
                var cable = Module("Prop_Wires_04",p);
                cable.localScale = new(23,2.7f,1);
            }
        }

        void StreetFurniture()
        {
            Module("Prop_Canopy_Pole_01",new(4.68f,-3.7f,21));
            Module("Prop_Canopy_Pole_01",new(4.68f,-3.7f,14.32f));
            Module("Prop_Wires_01",new(4.66f,3.13f,18.78f));
            Module("Prop_Food_Shelf_01_Insert_01",new(3.8f,.06f,19.25f),90);
            Module("Prop_Trash_Skip_01",new(3.36f,.03f,4.43f),90);
            Module("Prop_Trash_Skip_01",new(26.49f,.03f,29.23f),-90);
            Module("Prop_Bench_Seat_01",new(23,.02f,16.72f),180);
            Module("Prop_Bench_Seat_01",new(15,.02f,31.67f),180);
            foreach (var p in new[]{new Vector3(7.1f,.03f,6.17f),new Vector3(16,.03f,12.05f),
                new Vector3(8.61f,.03f,21.35f),new Vector3(4.7f,.03f,27.16f),new Vector3(23.97f,.03f,29)})
            {
                Module("Prop_Cardboard_Junk_02",p,p.z*9);
                lighting.Shade(p,1.7f);
            }
            foreach (float x in new[]{4.35f,14,19,24})
                Module("Prop_Hover_Light_07",new(x,5.68f,13.62f));
        }

        void Lighting()
        {
            lighting.Lamp(new(10,0,5),5.2f,"#417ddc",.31f);
            lighting.Lamp(new(14.92f,0,15.5f),5.5f,"#ff164a",1.18f);
            lighting.Lamp(new(10,0,27),5.74f,"#ff6317",.93f);
            foreach (int c in new[]{22,52})
            {
                var p = Cell(c)+left*2.13f+forward*2.16f;
                lighting.Lamp(p,4.35f,"#ff9135",1.1f);
                lighting.Shade(p,.87f);
            }
            foreach (var p in new[]{new Vector3(5,0,5),new Vector3(15,0,12),
                new Vector3(24,0,15),new Vector3(20,0,28),new Vector3(5,0,27)})
                lighting.Lamp(p,4.16f,"#0bd5c7",.68f);
        }
    }
}
