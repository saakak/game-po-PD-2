namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void Stamp(int x,int y,string[] rows,int[] colors)
    {
        for(int j=0;j<rows.Length;j++)
        for(int i=0;i<rows[j].Length;i++)
            if(rows[j][i]!='.') Bar(x+i,y+j,1,1,colors[rows[j][i]-'0']);
    }

    internal void CampaignActor(string name,int step,int stage,bool torso=false)
    {
        Actor(name,step,torso);
        if(name is "harbour" or "pier")
        {
            int bob=step==0?1:0;
            Box(7,1+bob,17,5,Chalk);Box(5,5+bob,18,3,SeaShade);
            Bar(12,4+bob,4,2,Honey);Bar(13,3+bob,2,4,Cream);
        }
        if(name=="masters")
        {
            Box(9,4,13,4,0x437565);Bar(10,6,11,1,Honey);
            Box(19,3,4,5,0xffd294);Bar(20,4,2,2,Cream);
            Box(10,10,5,4,0x536e87);Box(16,10,5,4,0x536e87);
            Bar(11,11,2,1,Cream);Bar(17,11,2,1,Cream);Bar(15,11,1,1,Ink);
            Box(4,16,6,6,Wood);Bar(5,17,4,2,Sun);
        }
        if(name=="chart"){Bar(5,6,2,5,SeaLight);Bar(4,7,4,2,Cream);}
        if(name is "hall.shop" or "wanderer")
        {
            int t=step==0?1:0;
            Box(9,1+t,14,4,0x3f9189);
            Box(6,4+t,19,3,SeaShade);
            Bar(12,2+t,8,2,SeaLight);
            Oval(19,5+t,2,2,Honey);
            Bar(19,4+t,1,2,Cream);
            Box(21,13+t,6,8,Wood);Bar(22,14+t,4,2,Honey);
        }
        if(name=="shells"){Box(9,1,13,5,Honey);Box(4,4,22,3,Cream);Bar(10,3,11,1,Brick);}
        if (name!="Мечник" || stage==0) return;
        int y=step==0 ? 1:0;
        Bar(14,15+y,3,2,Honey);
        if(stage>=2) { Box(7,14+y,6,4,0xbd7345); Bar(8,15+y,4,1,Cream); }
        if(stage>=3) { Box(17,14+y,5,4,0xbd7345); Bar(18,15+y,3,1,Cream); }
        if(stage>=4)
        {
            Bar(9,6+y,12,2,Honey);
            Box(13,5+y,4,4,SeaLight);
            Bar(14,6+y,1,1,Chalk);
        }
    }

    internal void PunchBag()
    {
        Box(5,0,5,33,Wood);
        Box(4,0,26,5,Oak);
        Ray(10,11,7,-7,Ink,2);
        Ray(23,3,-4,8,Ink,2);Ray(23,3,4,8,Ink,2);
        Box(15,9,16,22,Brick);
        Bar(17,10,3,20,Roof);Bar(16,12,14,2,Honey);Bar(16,26,14,2,Honey);
        Box(1,30,13,3,Oak);
    }

    internal void Actor(string name,int step,bool torso=false,int? descentPose=null)
    {
        bool smith=name=="forge", mentor=name=="mentor", druid=name=="Друид", hook=name=="Крюкарь";
        int coat=smith?0x9d4732:mentor?0x15766a:druid?Leaf:hook?0x755579:0x335579;
        int scarf=smith?Oak:mentor?Honey:druid?0x79b54a:hook?0x319caa:0xe83229;
        int glint=smith?Honey:mentor?Cream:druid?Lime:hook?0x79e8cf:0xff7441;
        int dark=smith?0x6d362a:mentor?0x8c362b:druid?Deep:hook?0x615263:0x673732;
        int hair=smith?0xa14827:mentor?0xce542f:druid?0x5a9446:hook?0xab9ca2:0x904533;
        int shine=smith?Oak:mentor?Sun:druid?Lime:hook?0xf9d58a:0xd7793a;
        if(name=="archive") { hair=0xc49264; dark=Wood;shine=Cream;coat=0x465b86;scarf=0x489a80;glint=0x80e7c7;mentor=true; }
        if(name=="guild") { hair=0xb39c89; dark=Slate;shine=Cream;coat=0x30677d;scarf=Honey;glint=Cream;smith=true; }
        if(name=="masters"){hair=0xc08142;dark=Wood;shine=Honey;coat=0x457569;scarf=0x852f35;glint=Sun;mentor=true;}
        if(name=="tutor") { hair=Lupine;dark=Granite;shine=Chalk;coat=Cornflower;scarf=Turquoise;glint=SeaLight;mentor=true; }
        if(name=="nera") { hair=0x5d4164;dark=0x312c44;shine=0xa5778b;coat=0x8c3544;scarf=SeaLight;glint=Cream;mentor=true; }
        if(name=="oren") { hair=0x917363;dark=0x3c2a43;shine=0xeed4ab;coat=0x48415b;scarf=0xb45130;glint=Honey;smith=true; }
        if(name=="atelier"){hair=0x9caab1;dark=0x3e344e;shine=Chalk;coat=0x734339;scarf=Turquoise;glint=Honey;smith=true;}
        if(name is "grocer" or "courier" or "hall.shop" or "wanderer")
        {
            mentor=true;
            hair=name=="grocer"?0x512d4c:0xedba62;dark=Wood;shine=name=="grocer"?0x874765:Cream;
            coat=name=="grocer"?Brick:SeaShade;scarf=name=="grocer"?Sun:SeaLight;glint=Cream;
        }
        if(name=="tessa"){hair=Honey;dark=Wood;shine=Cream;coat=0xac5746;scarf=0x346ab0;glint=SeaLight;mentor=true;}
        if(name is "harbour" or "pier"){hair=0x354763;dark=0x26223e;shine=0x5986a0;coat=0x12697d;scarf=Sun;glint=Cream;mentor=true;}
        if(name=="chart"){hair=0xa83445;dark=0x58273b;shine=0xff8050;coat=0x355884;scarf=SeaLight;glint=Chalk;mentor=true;}
        if(name=="salter"){hair=0xd4cab0;dark=0x66505c;shine=Chalk;coat=0xa85439;scarf=0x218fa2;glint=SeaLight;smith=true;}
        if(name=="shells"){hair=0x885246;dark=0x3e3341;shine=Honey;coat=0x575591;scarf=Sun;glint=Cream;smith=true;}
        int[] palette=[0x322434,dark,hair,shine,0xffd294,0xed9866,0xff8a66,coat,scarf,glint];
        int y=step==0?1:0;
        if(mentor || druid)
        {
            Oval(15,13,9,7,Ink);Oval(15,13,8,6,dark);
            Oval(8,9,4,4,Ink);Oval(8,9,3,3,hair);
        }
        if(!torso && !mentor && !smith && !druid)
        {
            // The two tails lift on alternating footfalls.
            Stamp(0,12+y+(step==2?2:0),[
                "00...000000","09000889990",".0888888800","..0088880..",".0888000...","00000......"],palette);
        }
        if(!torso)for(int i=0;i<2;i++)
        {
            int foot=step==i+1?2:0;
            Box(10+6*i,19-foot,5,5,Wood,0x322434);
            Bar(11+6*i,20-foot,3,1,Oak);
        }
        Stamp(8,12+y,[
            "...0000000....",
            "..088888880...",
            ".07777977770..",
            "0770709070770.",
            torso?"...0779770....":"0400779770040.",
            torso?"...0119110....":"0500119110050.",
            ".00777777700..",
            "..000000000..."],palette);
        Stamp(7,1+y,[
            ".....00...00....",
            "...0022000200...",
            "..023322222200..",
            ".02332233222220.",
            "002222222222120.",
            ".022122212212100",
            ".02151155511510.",
            ".01544444444510.",
            "0544400444004450",
            "0544400444004450",
            ".056644444446650",
            "..055444444550..",
            "...0000000000..."],palette);
        Stamp(9,13+y,[".0000000000.","089999888880","008888888800","..00000000.."],palette);
        if(name is "grocer" or "courier" or "hall.shop" or "wanderer")
        {
            Box(7,y+3,16,5,coat);Bar(8,y+4,14,1,scarf);
            Box(4,y+6,21,3,Honey);Bar(5,y+7,19,1,Cream);
        }
        // A brass clasp, sleeve piping and hair highlights.
        Bar(11,15+y,2,2,Honey);Bar(11,15+y,1,1,Cream);
        Bar(14,19+y,3,2,Honey);Bar(15,19+y,1,1,Wood);
        Bar(10,17+y,2,1,glint);Bar(19,17+y,2,1,glint);
        Bar(12,3+y,2,1,shine);
        if(mentor || druid)
        {
            Flower(10,6+y,druid?Cream:0xffdd59);
            if(mentor) { Bar(23,11,1,4,Ink);Bar(22,13,3,2,Honey); }
            if(druid && !torso && descentPose==null)HeldSickle(20,17+y,2,-10,"starter");
        }
        else if(smith)
        {
            Stamp(8,12+y,[".0111222221110.","..01222112210..","..01211111210..","...011222110...","....0011100....","......000......"],palette);
            Box(8,y+4,15,3,0x656274);Box(12,y+3,7,5,Honey);
        }
        else if(!torso && name=="Мечник")
        {
            var (dx,dy)=descentPose switch {3=>(2,-15),>=4=>(10,-3),_=>(9,-13)};
            HeldSword(20,17+y,dx,dy,"starter");
        }
        else if(!torso && hook)HeldHook(20,17+y,"starter",0,true);
        else if(!torso)
        {
            Ray(19,20+y,7,-8,Ink,4);Ray(20,20+y,7,-8,0x96b2c2,2);
            Ray(20,19+y,7,-8,0xf6fff1);Ray(19,16+y,4,4,Ink,2);Ray(19,16+y,4,4,Honey);
            Bar(20,17+y,2,2,Cream);Bar(24,14+y,1,1,Cream);
        }
    }

    internal void Cub()
    {
        Stamp(0,0,[
            ".000....000.", "021000001120", "012222222210", ".0222222220.",
            ".0202332020.",".0223003220.", "..01233210..","..02211220..","..000..000.."],[Ink,Wood,Oak,Cream]);
    }

    internal void Ripple(int frame)
    {
        Bar(1+frame,3,6,1,0x90e6ca);Bar(7+frame,2,4,1,0x90e6ca);
        Bar(6-frame,6,5,1,0x5acdbd);Bar(0,8,2,1,Cream);
    }
}
