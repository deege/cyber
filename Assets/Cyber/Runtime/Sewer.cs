using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Cyber
{
    /// <summary>Flooded bays surround the authored route. Only map cells receive a walkable deck.</summary>
    internal sealed partial class District
    {
        readonly List<Transform> fans = new();
        readonly HashSet<int> hall = new();
        readonly Dictionary<Site, GameObject> warnings = new();
        GameObject cage;
        float ceiling;
        Texture2D residue;

        void PrepareResidue()
        {
            if (residue) return;
            const int side=128;
            residue = new Texture2D(side,side,TextureFormat.R8,true,true);
            var pixels = new byte[side*side];
            new System.Random(17).NextBytes(pixels);
            residue.SetPixelData(pixels,0);
            residue.Apply(true,true);
            Shader.SetGlobalTexture("_Residue",residue);
        }

        string FogColor => area == "3" ? "#50222b" : area == "1B" ? "#405644" :
            area == "2B" ? "#382748" : area == "2A" ? "#1D3857" : "#144049";

        /// <summary>Extra cells are open water or machinery alcoves, never added to the navigation map.</summary>
        void PrepareSewer(Area map)
        {
            PrepareResidue();
            lighting.Begin(root);
            hall.Clear();
            warnings.Clear();
            ceiling = area == "3" ? 8.4f : area == "2A" ? 4.4f : area=="1B" ? 6.8f : 5.7f;
            hall.UnionWith(Enumerable.Range(0,map.rows.Length*10).Where(map.Walk));
            if (area=="1A") hall.UnionWith(new[]{3,21,23,31,34,41,53,61,62,63});
            if (area=="2A") hall.UnionWith(new[]{21,23,31,41,53,61,63,71});
            if (area=="3") hall.UnionWith(new[]{3,6,21,23,26,28,31,34,35,38,51,52,54,55,57,58});
            if (area=="2B") hall.UnionWith(new[]{8,16,26,38,44,46,54,56,66,68,76,78});
            if (area=="1B") hall.UnionWith(new[]{8,16,26,28,35,38,44,48,57,64,67});
            foreach (int cell in hall)
            {
                var p = Cell(cell);
                kit.Panel(root,p+down*.86f,new(3.6f,.12f,3.6f),"#0E2429",-1);
                kit.Panel(root,p+up*ceiling,new(3.6f,.18f,3.6f),"#344555");
                for (int d=0; d<4; d++)
                    if (!hall.Contains(cell+Catalog.Steps[d])) Bulkhead(cell,d,p);
            }
        }

        Transform Plant(string part, Vector3 p, Vector3 size, float yaw=0) =>
            kit.Prop(root,"Sewer/SM_"+part,p,size,yaw);

        void Bulkhead(int cell, int dir, Vector3 p)
        {
            float yaw=90*dir;
            var n = Quaternion.Euler(0,yaw,0)*forward;
            var side = Cross(up,n);
            var end=p+n*1.8f;
            int style=(cell+dir)%4;
            kit.Panel(root,end+n*.14f+up*(ceiling*.5f-.5f),new(3.62f,ceiling+1,.28f),"#54606A",0,yaw);
            Plant("Bld_Pillar_01",end+side*1.6f+up*(ceiling*.5f-.45f),new(.46f,ceiling+.9f,.62f),yaw);
            if (style==1 || style==3)
                Plant("Bld_Wall_Reactor_01",end+up*1.38f-n*.28f,new(3.1f,3.96f,.77f),yaw+180);
            else if (!(area=="2A" && cell==32 && dir==0))
                kit.Prop(root,"Bld_Pipe_Large_Group",end+up*(ceiling-1)-n*.41f,new(3.64f,1.18f,.87f),yaw);
            if (style==0 && !(area=="2A" && cell==32 && dir==0) && !(area=="3" && cell==17 && dir==3))
                kit.Prop(root,"Bld_Pipe_Large_Hatch",end-n*.27f+up*1.37f,new(.63f,2.26f,2.26f),yaw-90);
            if (style==2)
                WorkLight(end-n*.08f+up*2.39f,yaw,accent,1.86f);
            if (style==3)
                Spill(end-n*.86f,ceiling-.55f,.42f);
        }

        void Catwalk(Area map,int cell)
        {
            var p=Cell(cell);
            bool north=map.Walk(cell+10), south=map.Walk(cell-10);
            bool east=map.Walk(cell+1), west=map.Walk(cell-1);
            float depth=2.38f+(north ? .61f : 0)+(south ? .61f : 0);
            var centre=p+forward*((north ? .305f : 0)-(south ? .305f : 0));
            Deck(centre,2.38f,depth);
            if (east) Deck(p+right*1.495f,.61f,2.38f);
            if (west) Deck(p+left*1.495f,.61f,2.38f);
            if (cell%2==0 && cell/10%2==0 && area!="2A")
            {
                var crossbar=p+up*(ceiling-.71f);
                Plant("Prop_Pipe_Large_Bundle_01",crossbar,new(3.6f,.87f,.91f));
                foreach (int sign in new[]{-1,1})
                    kit.Panel(root,crossbar+up*.49f+right*sign*1.35f,new(.18f,.65f,.34f),"#384252");
                WorkLight(crossbar+down*.53f,0,area=="3" ? "#FFAF55" : "#FFD59A",1.25f);
            }
        }

        void Deck(Vector3 p,float width,float length)
        {
            kit.Prop(root,"Bld_Floor_Grating",p+down*.095f,new(width,.19f,length));
            kit.Panel(root,p+down*.22f,new(width,.12f,length),"#3C4C50");
        }

        void GuardRail(Game game,int cell,int dir,Vector3 p,Vector3 n)
        {
            float yaw=dir*90;
            var edge=p+n*1.13f;
            kit.Panel(root,edge+up*.019f,new(2.38f,.04f,.13f),"#EBAD3D",.23f,yaw);
            // Leave access only on the edge occupied by a ladder, bin or the holding cage.
            var site=game.Data.Sites.Values.FirstOrDefault(s=>s.area==area && s.cell==cell);
            bool access=site!=null && site.kind!="hazard" &&
                dir==System.Array.FindIndex(Catalog.Steps,d=>!game.Open(cell,cell+d));
            if (!access)
            {
                var map=game.Data.Areas[area];
                bool a=map.Walk(cell+Catalog.Steps[(dir+3)%4]);
                bool b=map.Walk(cell+Catalog.Steps[(dir+1)%4]);
                float span=2.38f+(a ? .61f : 0)+(b ? .61f : 0);
                var rail=edge+Cross(up,n)*((b ? .305f : 0)-(a ? .305f : 0));
                Plant("Bld_Railing_01",rail+up*.47f,new(span,.94f,.1f),yaw);
            }
            if (cell%3==0) WorkLight(edge+up*.06f-n*.09f,yaw,accent,.56f);
        }

        void WorkLight(Vector3 p,float yaw,string hue,float width)
        {
            var front=Quaternion.Euler(0,yaw,0)*back;
            lighting.Lamp(p+front*.69f,3.72f,hue,p.y<1 ? .5f : .98f);
            kit.Panel(root,p,new(width,.112f,.16f),hue,3.8f,yaw);
            kit.Air(root,p+Quaternion.Euler(0,yaw,0)*back*.11f,new(width*2.3f,1.38f),hue+"73",AirEffect.Halo,yaw);
        }

        void Spill(Vector3 p,float height,float width)
        {
            kit.Air(root,p+up*(height*.5f-.4f),new(width,height+.8f),"#A1DAD5A9",AirEffect.Leak);
            kit.Air(root,p+up*.56f,new(2.65f,2.85f),accent+"89");
        }

        void Warning(Site s,Vector3 p)
        {
            var marker = new GameObject(s.name);
            marker.transform.SetParent(root,false);
            warnings.Add(s,marker);
            foreach (int i in new[]{-1,1})
            {
                kit.Panel(marker.transform,p+forward*i*.96f+up*.031f,new(2.1f,.035f,.1f),"#FF541C",3);
                kit.Panel(marker.transform,p+right*i*.96f+up*.031f,new(.1f,.035f,2.1f),"#FF541C",3);
                kit.Air(marker.transform,p+right*i*.77f+up*.84f,new(1.68f,1.85f),s.id=="thaw"?"#96EBFFDF":"#FFA553C4");
            }
        }

        void RescueCage(Vector3 p,float yaw)
        {
            cage=Plant("Prop_Cage_01",p+up*1.17f,new(2.48f,2.52f,1.22f),yaw+180).gameObject;
            kit.Panel(root,p+down*.12f,new(2.5f,.24f,1.42f),"#515562",0,yaw);
        }

        void SyncWarnings(Game g)
        {
            if (city) return;
            if (cage) cage.SetActive(!g.Has("rescued"));
            foreach (var pair in warnings)
                pair.Value.SetActive(!g.S.seen.Contains(area+"/"+pair.Key.cell));
        }
    }
}
