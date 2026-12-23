using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

// 32 x 28. Local right is the aim direction. Both strides keep a boot
// planted at y=26. The contact pose releases the arrow to MotionInk.
internal sealed partial class VelisArt
{
    private const int BrassDark=0x875035, Brass=0xe79b43, Gleam=0xffefad,
        SteelDeep=0x39415b, SteelMid=0x667898, SteelRim=0xb9d8db, SteelFlash=0xf5fae7,
        Ruby=0xef5341, Wine=0x7d2c43, MailOcean=0x19536a, MailLagoon=0x309799, MailFoam=0x8befd6;

    private void March(int x,int pose,int leather=SteelDeep,int toe=SteelMid)
    {
        for(int i=1;i<=2;i++)
        {
            int side=i==1?-1:1;
            int u=x+(side<0?-7:1)+(pose==4?side:0);
            int v=21-(pose==i?2:0);
            Box(u,v,6,6,leather,Abyss);
            Bar(u+1,v+2,4,1,BrassDark);
            Bar(u+1,v+3,6,3,Abyss);
            Bar(u+2,v+3,4,2,toe);
            Bar(u+2,v+3,2,1,SteelRim);
        }
    }

    private void Jerkin(int x,int y,int dark,int mid,int lit)
    {
        Stamp(x-8,y,[
            "...0000000000...",
            ".00112222221100.",
            "0123322122232210",
            "0123211411123210",
            ".01211454211310.",
            "..011661166110..",
            "..061145541160..",
            ".01220044002210.",
            ".01231011013210.",
            "0112210110122110",
            "0000000..0000000"],[Abyss,dark,mid,lit,Brass,Gleam,BrassDark]);
    }

    private void Emblem(int x,int y,int stone,int shade=BrassDark)
    {
        Stamp(x-3,y-3,["..000..",".05450.","0544450","0143410",".01410.","..010..","...0..."],
            [Abyss,shade,0,Gleam,stone,Brass]);
    }

    private void Crest(int x,int y,int baseTone,int lit)
    {
        Stamp(x,y,[
            "...00000000....",
            ".001222222100..",
            "01122111112210.",
            "011100000012210",
            ".010......01110",
            ".00........000."],[Abyss,baseTone,lit]);
    }

    private void Pinion(int x,int y,int side,int dark,int mid,int lit,int spread)
    {
        for(int i=3;i>=0;i--)
        {
            int length=7-i,dy=-8+2*i-spread;
            Ray(x,y+i,side*length,dy,Abyss,3);
            Ray(x+1,y+i+1,side*length,dy,dark,2);
            Ray(x+1,y+i,side*length,dy,mid,2);
            Ray(x+1,y+i,side*length,dy,lit);
        }
    }

    private void Legionary(EnemyType kind,int pose)
    {
        bool fallen=kind==EnemyType.FallenSentinel,cursed=kind==EnemyType.CursedKnight;
        bool wind=pose==3,hit=pose==4;
        int x=hit?16:wind?13:14, y=wind?4:5;
        int dark=fallen?MailOcean:cursed?0x352343:0x63333b;
        int mid=fallen?SteelMid:cursed?0x574069:0xa64e33;
        int lit=fallen?SteelRim:cursed?0x9775a8:0xee9841;
        int trim=fallen?Gleam:cursed?0xe4c6ff:0xffe6a3;
        int eyes=fallen?MailFoam:cursed?0xff3659:0xffc15c;
        March(14,pose,dark,mid);
        if(fallen)Pinion(7,14,-1,MailOcean,MailFoam,SteelFlash,wind?3:0);
        else
        {
            // Split cloak trails behind the weight of the weapon.
            for(int j=0;j<9;j++)
            {
                int row=13+j+(pose==1?1:0);
                Bar(x-9-j/2,row,9,1,Abyss);
                if(j is >0 and <8)Bar(x-8-j/2,row,7,1,j<4?Wine:Brick);
            }
        }
        Jerkin(x,y+9,dark,mid,lit);
        // Link the forward gauntlet to the shoulder through a mail sleeve.
        Ray(x+5,y+11,wind?4:6,wind?-3:2,Abyss,4);
        Ray(x+6,y+12,wind?4:6,wind?-3:2,mid,2);
        if(fallen)
        {
            Oval(x+1,3,9,3,BrassDark);Oval(x+1,2,8,2,Gleam);
            Oval(x+1,2,5,1,MailOcean);Bar(x-3,2,6,1,MailFoam);
        }
        else
        {
            Box(x-3,y-2,6,5,BrassDark,Abyss);Bar(x-2,y-1,4,2,Brass);
            Crest(x-10,y-4,cursed?Wine:Brick,cursed?Ruby:Sun);
        }
        Stamp(x-9,y,[
            "......0000000.....",
            "....00122552200...",
            "...0133325522320..",
            "..013322255222210.",
            ".01222112552112210",
            ".01211112552111110",
            "001333335555333330",
            "011122200550022210",
            ".01100000550000000",
            ".01210770550770210",
            ".01210000550001210",
            ".01221110550112210",
            "..012230055032210.",
            "...01120.00.2110..",
            "....000......00..."],[Abyss,dark,mid,lit,Brass,trim,SteelFlash,eyes]);
        Bar(x,6+y,2,2,Brass);Bar(x,6+y,1,1,Gleam);
        if(cursed)
        {
            Ray(x-6,y+3,-5,-3,Abyss,3);Ray(x-6,y+3,-4,-2,lit);
            Ray(x+7,y+3,4,-3,Abyss,3);Ray(x+8,y+3,3,-2,lit);
            Bar(x+1,y+10,1,4,0xf2628d);
        }
        int sx=wind?3:hit?2:1,sy=wind?12:14;
        if(!fallen && !cursed)
        {
            // Bronze rim, boss and red lacquer of a round hoplon.
            Oval(sx+6,sy+6,6,6,Abyss);Oval(sx+6,sy+6,5,5,Brass);
            Oval(sx+6,sy+6,4,4,Wine);Oval(sx+5,sy+5,3,3,Roof);
            Ray(sx+2,sy+3,3,-2,Gleam);Ray(sx+8,sy+10,2,-2,BrassDark);
            Emblem(sx+6,sy+6,Honey);
        }
        else
        {
            Stamp(sx,sy-1,[
                "...00000...",
                "00034443000",
                "03411211430",
                "04122222140",
                "04123232240",
                "04125452240",
                ".042353240.",
                ".041252140.",
                "..0412140..",
                "...04140...",
                "....040....",
                ".....0....."],[Abyss,dark,mid,lit,cursed?SteelRim:Honey,eyes]);
        }
        int u=hit?21:wind?22:24,v=wind?12:hit?17:18;
        if(hit)
        {
            Bar(18,16,12,3,Abyss);Bar(18,17,13,1,cursed?Ruby:Honey);
            Ray(27,14,4,3,SteelRim);Ray(27,20,4,-3,SteelRim);
            Bar(27,16,4,1,SteelFlash);Bar(27,18,4,1,SteelMid);
        }
        else if(cursed)
        {
            Stamp(u-3,v-11,[
                "....0...", "...030..", "..03430.", "..03420.", "..03420.", "..03420.",
                "..03220.", "..03220.", ".001100.", "05555550", ".000100.", "...010.."],
                [Abyss,SteelDeep,mid,SteelRim,eyes,Honey]);
        }
        else
        {
            int offset=wind?3:0;
            Ray(u,v+6,offset,-v-1,Abyss,3);Ray(u+1,v+6,offset,-v-1,Oak);
            Stamp(u-2+offset,wind?0:1,["...0...","..030..",".03320.",".03320.","0323120","0112110",".00500.","..050.."],
                [Abyss,SteelDeep,fallen?MailFoam:SteelMid,SteelFlash,SteelFlash,Honey]);
            if(fallen){Bar(u-2,v-5,8,2,Brass);Bar(u-1,v-5,5,1,Gleam);}
        }
        if(hit)Bar(19,16,6,3,dark);
        Box(u-2,v-1,6,6,dark,Abyss);
        Bar(u-1,v,4,2,lit);Bar(u-1,v,2,1,trim);Bar(u-1,v+3,4,1,Brass);
    }

    private void Quiver(int x,int y,int feather)
    {
        Stamp(x,y,[
            "...00..",
            "00.020.",
            "0200320",
            "0320420",
            ".040400",
            ".044400",
            "0055500",
            "0155510",
            "0114110",
            "0011110",
            ".015510",
            ".001110",
            "..00000"],[Abyss,Wood,feather,Cream,Oak,Honey]);
    }

    private void Longbow(int pose,int accent,int rim)
    {
        bool draw=pose==3,loosed=pose==4;
        int x=draw?25:loosed?24:23, y=draw?14:15;
        int nock=draw?13:loosed?24:19;
        // A drawn string and a level shaft are visible for the full warning.
        foreach(int s in new[]{-1,1})
        {
            Ray(x,y+s*10,nock-x,-s*10,SteelRim);
            Ray(x,y+s*10,3,-s*4,Abyss,3);
            Ray(x+3,y+s*6,1,-s*6,Abyss,3);
            Ray(x+1,y+s*10,3,-s*4,rim,1);
            Ray(x+4,y+s*6,1,-s*6,accent,1);
            Bar(x,y+s*10,2,2,accent);
            Bar(x+3,y+s*6,2,2,Gleam);
        }
        Bar(18,y+1,x-16,4,Abyss);Bar(18,y+2,x-15,2,SteelMid);
        Box(x-3,y+1,7,5,BrassDark,Abyss);
        Bar(x-1,y+2,4,1,Brass);
        Bar(x+1,y+3,2,1,Gleam);
        if(!loosed)
        {
            Bar(nock,y-1,31-nock,3,Abyss);
            Bar(nock,y,32-nock,1,draw?Gleam:SteelRim);
            for(int s=-1;s<=1;s+=2)
            {
                Ray(31,y,-3,s*2,draw?Gleam:SteelRim);
                Bar(nock,y+s,3,1,draw?Sun:Ruby);
            }
        }
        int hand=loosed?9:nock-1;
        Box(hand-2,y+1,6,5,SteelDeep,Abyss);
        Bar(hand-1,y+2,4,1,SteelRim);
        Bar(hand-1,y+3,2,1,SteelMid);
    }

    private void Marksman(bool sky,int pose)
    {
        int x=pose==3?12:pose==4?14:13, y=pose==3?0:1;
        int shade=sky?MailOcean:0x492c42, baseTone=sky?MailLagoon:0x814343, light=sky?MailFoam:0xc56a3e;
        int eye=sky?0x81fffa:0xff9f37;
        March(13,pose);
        Jerkin(x,13+y,shade,baseTone,light);
        Quiver(1,5+y,sky?MailFoam:Ruby);
        Stamp(x-9,y+1,[
            "....0000000........",
            "..001122332000.....",
            ".011122222333200...",
            ".0122223111233220..",
            "..0122300000123220.",
            "..0123005555400320.",
            ".01130554444454020.",
            ".01204500045000450.",
            ".01205406604066040.",
            "012204500004000450.",
            "01211054440304440..",
            "0111110044040400...",
            ".0111200000000110..",
            "..001277777777710..",
            "....0122877722110..",
            "......0011110000..."],[Abyss,shade,baseTone,light,sky?SteelRim:0xc9a887,SteelFlash,eye,sky?MailOcean:0x235465,sky?Brass:MailLagoon]);
        if(sky)
        {
            Stamp(x-8,y,["...000000000000...","..05544444444450..","..040........040..","...055444444450...","......000000......"],
                [Abyss,MailOcean,MailLagoon,MailFoam,Brass,Gleam]);
            for(int k=0;k<3;k++)Ray(6,12+k*2,-5+k,-4+k,SteelFlash,2);
            Bar(x,6+y,3,3,Brass);Bar(x+1,6+y,1,2,Gleam);
        }
        else
        {
            // Copper clips on a patched hood, turquoise scarf below the jaw.
            Bar(x-4,5+y,2,2,Brass);Bar(x-4,5+y,1,1,Gleam);
            Bar(x-5,16+y,6,1,MailLagoon);Bar(x+1,15+y,4,1,MailFoam);
        }
        if(pose==3){Bar(x-1,9,2,1,Gleam);Bar(x+5,9,2,1,Gleam);}
        Longbow(pose,sky?MailLagoon:Brass,sky?SteelFlash:Honey);
    }
}
