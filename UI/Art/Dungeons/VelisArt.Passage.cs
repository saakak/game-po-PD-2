using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private static Inlay PassageStone(SealRoom room)=>room switch
    {
        SealRoom.Prism=>new(AbyssBlue,Reef,Marine,0x88BCB5,Patina,Phosphor),
        SealRoom.None=>new(0x19162d,0x332c4b,0x544e70,0xb09cc7,0x816284,0x91f5fd),
        _=>Glaze(room)
    };

    internal void PassageTile(SealRoom room,int kind,bool solid,bool pillar,int mark)
    {
        var g=PassageStone(room);
        if(mark!=0)
        {
            // An inlaid slab replaces the patterned tile. Never stack a
            // direction mark on top of a crest, vent, wave, or broken stone.
            Bar(0,0,w,h,g.Dark);
            Bar(0,0,w-1,h-1,g.Face);
            Bar(1,0,w-3,1,g.Top);Bar(0,1,1,h-3,g.Top);
            if(mark==2)
            {
                Ray(5,3,5,4,g.Edge,2);Ray(5,11,5,-4,g.Edge,2);
                Ray(6,4,4,3,g.Accent);Ray(6,10,4,-3,g.Accent);
            }
            else
            {
                int light=mark<0?0x8cdfeb:0xffd18a;
                for(int y=1;y<11;y+=5)
                {
                    Bar(0,y,16,5,g.Edge);Bar(1,y,14,3,g.Trim);
                    Bar(1,y,14,1,g.Top);Bar(4,y,8,1,light);
                }
                for(int x=1;x<16;x+=12)Bar(x,12,2,2,light);
            }
            return;
        }
        // The beam and quartz patterns in the shaft use native 20 px panels.
        // Sample their texels once when creating this sprite, never per frame.
        if(room==SealRoom.None || room==SealRoom.Prism && solid && pillar)
        {
            var a=new VelisArt(20,20);
            if(room==SealRoom.Prism)a.TideMasonry(kind,true,true);
            else if(solid)a.ShaftWall(pillar,kind);
            else a.MineStone(kind,false);
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                pixels[y*16+x]=a.pixels[((y*20+10)/16)*20+(x*20+10)/16];
            return;
        }
        if(room==SealRoom.Prism)TideMasonry(kind,solid,pillar);
        else VaultTile(room,kind,solid,pillar);
    }

    // This is the wall itself, with two recessed jambs and an unobstructed
    // opening down to the sill. The bottom row is exactly the collision edge.
    internal void PassageArch(SealRoom room,bool open,bool back)
    {
        var g=PassageStone(room);
        int light=back?0x8edafd:g.Accent,night=back?0x314866:g.Dark;
        int far=back?0x518ca1:room==SealRoom.Prism?0x287a7d:room==SealRoom.None?0x554775:0x9e5633;
        Bar(0,0,48,32,g.Edge);
        for(int row=0;row<5;row++)
        for(int col=-1;col<5;col++)
        {
            int x=col*11+(row%2)*5,y=3+row*6;
            Bar(x,y,10,5,g.Dark);Bar(x,y,10,1,g.Face);
            Bar(x+1,y+1,3,1,g.Trim);
        }
        Bar(0,0,48,3,g.Trim);Bar(0,0,48,1,g.Top);
        // Arch ring and dark tunnel. Recessed steps meet the single sill
        // tile on the path side. No grass/stone slab behind the threshold.
        for(int x=6;x<42;x++)
        {
            double dx=x-23.5;
            int y=(int)Math.Round(20-Math.Sqrt(Math.Max(0,17*17-dx*dx)));
            Bar(x,y,1,32-y,g.Edge);
            if(y<16)
            {
                Bar(x,y+1,1,5,g.Trim);
                Bar(x,y+1,1,1,g.Top);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            int x=s<0?7:34;
            for(int y=16;y<32;y+=6)
            {
                Box(x,y,7,6,g.Face,g.Edge);
                Bar(x+1,y+1,5,1,g.Trim);Bar(x+(s<0?5:1),y+1,1,4,g.Top);
            }
            Box(x-1,13,9,5,g.Trim,g.Edge);Bar(x,14,7,1,g.Top);
            Box(x-1,27,9,5,g.Trim,g.Edge);Bar(x,28,7,1,g.Top);
            int k=s<0?23:24;
            Ray(k+s*6,4,s*-2,5,g.Edge);
            Ray(k+s*12,8,s*-3,4,g.Edge);
            Box(s<0?2:42,18,4,9,g.Face,g.Edge);Bar(s<0?3:43,19,2,5,open?light:g.Trim);
        }
        Box(20,1,8,8,g.Trim,g.Edge);Bar(21,2,6,1,g.Top);
        Box(22,3,4,5,open?light:g.Face,g.Edge);
        if(open)
        {
            Oval(24,18,8,7,night);Bar(16,18,16,10,night);
            Oval(24,19,6,6,far);Bar(18,19,12,7,far);
            Bar(21,16,6,9,light);Bar(22,15,4,1,light);
            Bar(22,19,4,6,back?0xe5faff:0xfff0b2);
            for(int i=0;i<3;i++)
            {
                int x=18-i*2;
                Bar(x,24+i*3,48-2*x,2,g.Face);Bar(x,24+i*3,48-2*x,1,i==0?light:g.Top);
            }
        }
        else
        {
            for(int x=16;x<=32;x+=4)Bar(x,14,2,18,g.Face);
            Box(14,20,20,5,g.Trim,g.Edge);Box(21,19,6,8,Honey,g.Edge);
            Bar(23,21,2,4,Wood);
        }
    }
}
