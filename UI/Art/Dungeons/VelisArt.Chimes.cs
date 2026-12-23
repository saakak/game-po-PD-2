namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // 19 × 19. Three different hanging lengths and seals keep the notes
    // distinguishable without colour or sound.
    internal void Bell(int note,bool lit=true,int swing=0)
    {
        int gold=lit?0xffba4c:0xc58749, shine=lit?0xffec94:0xe9b666;
        int metal=lit?0xb55932:0x894637;
        int seal=note switch {0=>0xffd566,1=>0x65efac,_=>0xa6c8ff};
        int x=9+swing,y=note==0?0:1;
        Box(7,0,5,5,gold);
        Bar(9,2,1,1,Ink);
        Oval(x+swing,15,2,2,Ink);
        Oval(x+swing,15,1,1,metal);
        Bar(x+swing-1,15,2,1,shine);
        Bar(x-3,3,7,10,Ink);
        Bar(x-5,5,11,8,Ink);
        Bar(x-6,9,13,5,Ink);
        Bar(x-7,12-y,15,3,Ink);
        Bar(x-2,4,5,8,metal);
        Bar(x-4,6,9,6,metal);
        Bar(x-5,10,11,3,metal);
        Bar(x-2,4,4,4,shine);
        Bar(x-4,6,7,5,gold);
        Bar(x-3,5,5,6,gold);
        Bar(x-4,9,2,2,shine);
        Bar(x-3,6,2,3,shine);
        Bar(x-3,6,2,1,0xfff9d1);
        Bar(x-6,12-y,13,2,gold);
        Bar(x-5,12-y,9,1,shine);
        Bar(x-6,14-y,13,1,Ink);
        if(note==0)Bar(x-2,9,5,1,Ink);
        else if(note==1){Bar(x-2,8,5,1,Ink);Bar(x,6,1,5,Ink);}
        else {Bar(x-2,7,5,3,Ink);Bar(x-1,6,3,5,Ink);Bar(x-1,7,3,3,seal);}
        if(lit)
        {
            Bar(x,8,1,1,0xffffff);
            Bar(1,5,1,3,seal);Bar(0,6,3,1,seal);
            Bar(16,2,1,5,seal);Bar(15,4,3,1,seal);
        }
    }

    internal void BellBadge(int pitch,bool stars)
    {
        var bell=new VelisArt(19,19);
        bell.Bell(pitch);
        Blit(bell,4,stars?6:3);
        if(!stars)return;
        foreach(int x in new[]{3,13,23})
        {
            int y=x==13?2:6;
            Bar(x-2,y,5,1,0xffcf5a);
            Bar(x,y-2,1,5,0xffcf5a);
            Bar(x-1,y-1,3,3,0xffe994);
            Bar(x,y,1,1,0xfffbe0);
        }
    }

    internal void ChimeGlyph(int pattern,int voice)
    {
        int lit=voice switch {1=>0x85fac8,2=>0xbecbff,_=>0xffdc82};
        for(int x=-2;x<=2;x++)
        for(int y=-2;y<=2;y++)
        {
            bool cell=Engine.CaveEncounter.PatternOffset(Math.Abs(x),Math.Abs(y),pattern) ||
                voice==1 && Math.Abs(x)+Math.Abs(y)==1;
            int u=11+x*5,v=11+y*5;
            if(cell)Bar(u-1,v-1,4,4,x==0 && y==0?0xfffbea:lit);
            else Bar(u,v,2,2,0x59716a);
        }
    }

    // A crooked belfry above the old two-way trail sign. Its single stone
    // footing stays on the sign's existing blocked square.
    internal void Bellpost(bool copper,bool known,int frame)
    {
        int cloth=copper?0x278778:0x5366ad, edge=copper?0x90f4c0:0xc2cbff;
        Box(15,33,13,6,0x645665);
        Box(13,36,17,5,0xa18a80);
        Bar(14,37,8,1,0xd7b499);
        Box(19,8,5,28,Wood);
        Bar(20,11,1,23,Oak);
        Box(6,24,30,6,Oak);
        Bar(5,25,4,4,Ink);Bar(4,26,2,2,Ink);
        Bar(6,26,11,2,Honey);Bar(9,25,8,1,Honey);
        Ray(9,25,-2,2,Cream);Ray(7,27,2,1,Cream);
        Box(14,30,20,5,Wood);
        Bar(33,31,3,3,Ink);Bar(16,31,18,2,Oak);
        Bar(29,31,3,1,Cream);Bar(31,32,2,1,Cream);
        Box(4,7,35,5,Wood);
        Bar(6,8,31,1,Honey);
        Box(13,4,17,3,Roof);
        Bar(18,2,7,3,Ink);Bar(19,3,5,2,Honey);
        for(int i=0;i<3;i++)
        {
            int u=10+i*11,v=14+i,s=(frame+i)%4==1?1:(frame+i)%4==3?-1:0;
            Ray(u,11,s,4,Ink,2);
            int x=u+s;
            Box(x-3,v,7,6,Oak);
            Box(x-4,v+4,9,3,Honey);
            Bar(x-2,v+1,4,4,Honey);
            Bar(x-2,v+1,2,2,Cream);
            Bar(x-3,v+4,6,1,Cream);
            Bar(x,v+7,2,1,Ink);
            Bar(x,v+8,1,1,edge);
        }
        foreach(int s in new[]{-1,1})
        {
            int x=21+s*17;
            Bar(x-1,10,4,10,Ink);
            Bar(x,11,2,8,cloth);
            Bar(x,13,2,1,edge);
            Ray(x,18,s*(frame%2+1),4,cloth,2);
        }
        Bar(20,2,3,3,cloth);
        Bar(21,3,1,1,edge);
        if(known)return;
        int star=frame<2?11:30,top=frame%2==0?3:2;
        Bar(star-2,top,5,1,0xfff5ac);Bar(star,top-2,1,5,0xfff5ac);
    }
}
