using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Cyber
{
    /// <summary>Two real Cyber City bays per street cell. The supplied negative-X pivot sits at the left jamb.</summary>
    internal sealed partial class District
    {
        const float Bay = 2.5f, Storey = 3;
        readonly Dictionary<string,GameObject> modules = new();

        readonly StreetLighting districtLighting = new();
        StreetLighting marketLighting;
        StreetLighting lighting => area=="city" ? marketLighting ??= new StreetLighting() : districtLighting;
        StreetMotion crowd;
        Transform market;
        readonly Dictionary<string,Transform> marketPeople = new();
        int marketDoors;

        /// <summary>Retain only Arrears Row. Its dormant root stops rendering, sound and street animation.</summary>
        void LeaveArea(string next)
        {
            if (!root) return;
            root.gameObject.SetActive(false);
            if (area=="city" && next!="city" && mutants.Count==0)
            {
                market=root;
                marketDoors=unlocked;
                foreach (var entry in actors) marketPeople.Add(entry.Key,entry.Value);
            }
            else Object.Destroy(root.gameObject);
        }

        /// <summary>Restore static scenery and signs. Sync still evaluates every resident against the live party.</summary>
        bool ReturnToMarket(Game game)
        {
            if (!market) return false;
            if (marketDoors!=unlocked || marketPeople.ContainsKey("SolCity") && !game.Has("rescued"))
            {
                DiscardMarket();
                return false;
            }
            root=market;
            market=null;
            crowd=root.GetComponent<StreetMotion>();
            foreach (var entry in marketPeople) actors.Add(entry.Key,entry.Value);
            marketPeople.Clear();
            root.gameObject.SetActive(true);
            if (game.Has("rescued") && !actors.ContainsKey("SolCity"))
            {
                Landmark(game.Data.Sites["SolCity"],game);
                lighting.Finish();
            }
            else lighting.Bind();
            return true;
        }

        /// <summary>Drop inactive scenery when memory is tight or its localized text is stale.</summary>
        void DiscardMarket()
        {
            if (!market) return;
            Object.Destroy(market.gameObject);
            market=null;
            marketPeople.Clear();
            marketLighting.Release();
            marketLighting=null;
        }

        Transform Module(string part, Vector3 pos, float yaw = 0)
        {
            if (!modules.TryGetValue(part, out var prefab))
            {
                prefab = Resources.Load<GameObject>("LocalArt/Modules/SM_" + part);
                modules.Add(part,prefab);
            }
            return Object.Instantiate(prefab, pos, Quaternion.Euler(0,yaw,0), root).transform;
        }

        void PrepareStreet()
        {
            lighting.Begin(root);
            crowd = root.gameObject.AddComponent<StreetMotion>();
            var glass = Resources.Load<Material>("LocalArt/Glass_01_A");
            glass.SetFloat("_Glass",1);
            glass.SetTexture("_Emission_Map", null);
            Resources.Load<Material>("LocalArt/Glass_Transparent_01").SetColor("_Tint", Kit.ColorOf("#142233"));
            var pavement = Resources.Load<Material>("LocalArt/Floor_02");
            pavement.SetColor("_Tint", Kit.ColorOf("#546782"));
            pavement.SetTexture("_Emission_Map", null);
            pavement.SetFloat("_Wet",1);
        }

        void Pavement(Vector3 p)
        {
            foreach (float x in new[]{0f,Bay})
                foreach (float z in new[]{0f,-Bay})
                    Module("Bld_Base_Floor_Combined_01",p + right*x + forward*z);
            foreach (int sign in new[]{-1,1})
            {
                var curb = p + right * (sign*1.73f) + up*.014f;
                kit.Panel(root, curb, new(.055f,.01f,4.88f), "#cf9335", .4f);
                kit.Panel(root, curb + right*.12f*sign, new(.035f,.01f,4.88f), "#ebad51", .4f);
            }
        }

        void Frontage(int cell, int dir, Vector3 p, Vector3 n)
        {
            float yaw = 90 * dir;
            var across = Cross(up,n);
            var centre = p + n * Bay;
            var jamb = centre - across * Bay;
            int style = (cell + dir * 3) % 5;
            string brand = Brand(cell,dir);
            bool shop = brand != null && cell!=62;
            string hue = cell==21 ? "#6DFFE3" : cell==33 ? "#FF577C" : "#FFB454";
            if (shop)
            {
                string bay = cell==21 ? "01" : cell==33 ? "04" : "03";
                Module("Bld_Wall_Shop_"+bay, jamb, yaw+180);
                foreach (float x in new[]{0f,Bay})
                {
                    var edge = jamb + across*x;
                    Module("Bld_Base_Floor_Combined_01",edge+across*Bay,yaw);
                    Module("Bld_Base_Wall_01",edge+n*2.34f,yaw+180);
                }
                if (cell==33 || cell==21)
                {
                    var clerk = centre + n*1.12f - across*(cell==33 ? 1.32f : .48f);
                    crowd.Idle(kit.Person(root,cell==33?"Caster":"Medic",clerk,180+yaw,1.82f));
                    lighting.Lamp(clerk,2.9f,hue,.75f);
                    kit.Prop(root,"Prop_Crate",centre+across*1.38f+n*.85f+up*.59f,new(.72f,1.18f,.68f),yaw);
                }
            }
            else
            {
                Module("Bld_Base_Wall_01", jamb, yaw+180);
                Module("Bld_Base_Wall_Door_01", centre, yaw+180);
                Module("Bld_Door_Single_01", centre+across*1.25f, yaw+180);
                Module(style%2==0 ? "Prop_Greebles_19" : "Prop_Greeble_Wall_02", centre-across*1.32f + up*(style%2==0 ? 0 : 1), yaw+180);
                Module("Prop_Street_Light_05",centre+across*1.25f+up*2.55f-n*.16f,yaw+180);
                lighting.Lamp(centre+across*1.25f-n*.6f,3.36f,style%2==0?"#6f72ed":"#16ffc9",.44f);
            }
            Module("Bld_Base_Pillar_01", jamb, yaw+180);
            Module("Bld_Base_Pillar_01", jamb+across*4.98f, yaw+180);
            if (brand!=null) Marquee(centre+up*3.04f-n*1.26f,yaw,brand,hue);
            else if (style==2) kit.Prop(root,"Prop_Trash_Bin",jamb+across*.7f-n*.6f+up*.53f,new(.65f,1.06f,.68f),yaw);
            lighting.Shade(centre,2.2f);
            Tenements(jamb,across,n,yaw,style);
        }

        static string Brand(int cell,int dir)
        {
            if (cell==21 && dir==3) return "CLOT CO   +";
            if (cell==33 && dir==0) return "PINK  SLIP";
            if (cell==51 && dir==3) return "SLEEP BANK";
            if (cell==55 && dir==1) return "FAREWELL";
            if (cell==62 && dir==0) return "INTAKE   01";
            if (cell==23 && dir==1) return "RENT A SKY";
            if (cell==31 && dir==3) return "PAWN  /  DNA";
            if (cell==44 && dir==3) return "NO VACANCY";
            return null;
        }

        void Tenements(Vector3 jamb, Vector3 across, Vector3 n, float yaw, int style)
        {
            int top = 3 + style%3;
            for (int storey=1; storey<=top; storey++)
            {
                var leftEdge = jamb + up * (storey*Storey);
                bool brick = (storey+style)%3 == 0;
                if (brick) Module("Bld_Wall_Window_Old_01",leftEdge,yaw+180);
                else
                {
                    Module("Bld_Base_Wall_Window_Double_01",leftEdge,yaw+180);
                    Module("Bld_Base_Wall_Window_01",leftEdge+across*Bay,yaw+180);
                }
                Module("Bld_Base_Pillar_01",leftEdge,yaw+180);
                if (storey==1 || brick)
                {
                    foreach (float x in new[]{0f,Bay})
                    {
                        var balcony = leftEdge+across*x-n*.87f;
                        Module("Bld_Railing_Straight_0"+(style%2+2),balcony,yaw+180);
                        Module("Bld_Base_Floor_Combined_01",balcony+across*Bay,yaw);
                        if (storey>1) Module("Bld_Railing_Rail_Straight_01",balcony+across*Bay-n*.25f,yaw);
                    }
                }
                if (storey==2 && style!=1)
                    Module(style==0?"Prop_Greebles_12":"Prop_Greebles_16",leftEdge+across*Bay+up*1.65f-n*.16f,yaw+180);
                if (storey==1 && style%2==0)
                    Module("Bld_Pipe_Small_01",leftEdge+up*2.36f-n*.42f,yaw+180);
            }
        }

        void Marquee(Vector3 p, float yaw, Phrase text, string hue)
        {
            var front = Quaternion.Euler(0,yaw,0)*back;
            lighting.Lamp(p+front*.58f,5.6f,hue,1.06f);
            kit.Panel(root,p,new(4.84f,1.03f,.35f),"#101124",0,yaw);
            kit.Panel(root,p+up*.48f+front*.18f,new(4.7f,.06f,.05f),hue,4.6f,yaw);
            kit.Sign(root,text,p+front*.24f,yaw,4.18f,hue,maxHeight:.94f);
            kit.Air(root,p+front*.28f,new(6.5f,2.36f),hue+"55",AirEffect.Halo,yaw);
        }

        static readonly int[] LampCells = { 22, 52 };
        Vector3 LampBase(int cell) => Cell(cell)+left*2.13f+forward*2.16f;

        void Skyline()
        {
            foreach (int x in new[] { -1, 7 })
                foreach (int z in new[] { 0, 3, 6, 9 })
                    kit.Prop(root,"Bld_Background_Building_02",new(x*Span,13,z*Span),new(8,32+z,13));
            foreach (float z in new[]{13.95f,27.5f})
            {
                Module("Bld_Train_Rail_Straight_01",new(27.5f,7.24f,z));
                Module("Bld_Train_Rail_Straight_01",new(27.5f,7.24f,z+2));
            }
            foreach (float x in new[]{3f,8f,13f,18f,23f,27f})
                Module("Bld_Train_Rail_Strut_01",new(x,7.04f,12.45f),90);
            Marquee(new(10,4.88f,13.18f),0,"LIFE™   /   980", "#ff5c89");
            foreach (int x in new[]{8,12})
                kit.Panel(root,new(x,6.26f,13.25f),new(.11f,1.84f,.14f),"#263449");
            Module("Prop_Billboard_Backing_Verticle_01",new(15,7.92f,17.33f),180);
            kit.Panel(root,new(15,7.92f,17.09f),new(3.49f,8.31f,.14f),"#9A194F",.68f);
            kit.Sign(root,"RENEW",new(15,4.72f,16.99f),0,3.15f,"#ffddbb");
            kit.Sign(root,"98%",new(15.21f,6.21f,16.99f),0,2.66f,"#ffffff");
            Module("Prop_Canopy_02",new(2.8f,2.92f,21.2f),90);
            foreach (int c in LampCells)
            {
                kit.Prop(root,"Prop_Street_Light_04",LampBase(c)+up*2.2f,new(.55f,4.4f,.42f));
                kit.Air(root,Cell(c)+left*2.13f+forward*1.97f+up*3.45f,new(2.35f,3.5f),"#FFA65877",AirEffect.Halo);
                Module("Prop_Cardboard_Box_01",Cell(c)+left*2.02f+forward*.72f,15);
            }
            // Enclose the utility block between the two walkable alleys.
            foreach (float z in new[]{17.5f,20f})
            {
                Module("Bld_Base_Wall_01",new(7.3f,0,z+Bay),270);
                Module("Bld_Base_Wall_01",new(7.7f,0,z),90);
                Module("Bld_Railing_Straight_03",new(7.5f,3,z),90);
            }
            foreach (float z in new[]{17.5f,22.5f})
                Module("Bld_Base_Pillar_01",new(7.5f,0,z));
            kit.Prop(root,"Prop_Canopy_04",Cell(55)+up*3.4f+right*1.8f,new(3.4f,.45f,1.6f),90);
            kit.Prop(root,"Env_Junk_Pile_03",Cell(41)+left+up*.47f,new(1.3f,.95f,2.6f));
            kit.Prop(root,"Prop_Vending_Machine",Cell(53)+right*1.83f+up*1.17f,new(1.1f,2.34f,.8f),-90);
            crowd.Idle(kit.Person(root,"Racer",Cell(35)+right,245,1.78f));
            crowd.Idle(kit.Person(root,"Fighter",Cell(51)+left,130,1.85f));
        }
    }
}
