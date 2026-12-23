namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // A 48x48 design breaks cleanly into nine 16-pixel parts. The asymmetric
    // corner hardware also distinguishes otherwise similar parts of the frame.
    internal void PatternCard(string id,bool armour)
    {
        const int low=0x171728,deep=0x253144;
        var (main,shade,trim,gem)=id switch
        {
            "quilt"=>(0xD6A36B,0x854337,0xFFE7AF,0x589475),
            "guard"=>(0x91ABB9,0x435078,0xEFE8C8,0xC95A42),
            "sail"=>(0x59B6AE,0x275873,0xFFC068,0x80F3D2),
            "shell" or "crest"=>(0xA6ECE1,0x4A77A8,0xFFEBCC,0x925EB3),
            "ember" or "glow"=>(0xCC653B,0x643749,0xFFA74B,0xFBD75E),
            "mantle" or "atlas"=>(0x6773BE,0x403371,0xFDD582,0x85ECD3),
            "fleece" or "claw"=>(0xBE8256,0x674139,0xFEE6AC,0x6EAB86),
            "plate" or "bell"=>(0xDA9553,0x875143,0xFFE59B,0xC63445),
            "silk" or "leaves"=>(0x6BC994,0x2F696C,0xCEFEC6,0xFCDA76),
            "clouds" or "hourglass"=>(0xADCBF9,0x586CAC,0xFEF1CB,0xCB79BA),
            _=>(0x86BB66,0x366E5C,0xE2B55D,0xF2E2A3)
        };
        Box(0,0,48,48,deep,0xA8794B);
        Box(2,2,44,44,0x172636,0x594444);
        for(int i=0;i<4;i++)
        {
            int x=i%2==0?4:43,y=i/2==0?4:43;
            int dx=x==4?1:-1,dy=y==4?1:-1;
            Ray(x,y,dx*(5+i),0,trim);Ray(x,y,0,dy*(7-i),trim);
            Bar(x+dx*3,y+dy*3,2,2,gem);
        }
        if(armour)
        {
            bool cape=id is "mantle" or "clouds" or "silk";
            int hem=cape?42:37;
            for(int y=10;y<=hem;y++)
            {
                int side=cape?10+(y-10)/4:10+Math.Max(0,4-Math.Abs(y-15)/2)+Math.Max(0,y-30)/2;
                Bar(24-side,y,2*side,1,low);
                Bar(25-side,y,2*side-2,1,shade);
                Bar(27-side,y,side-3,1,main);
                if(cape || y>=32)Bar(24+side-3,y,1,1,trim);
                if(y==hem-1)Bar(25-side,y,2*side-2,1,trim);
            }
            if(id is "guard" or "quilt" or "shell")
                for(int row=0;row<4;row++)
                for(int i=0;i<4;i++)Bar(15+4*i+row%2,16+3*row,id=="quilt"?1:3,2,trim);
            foreach(int s in new[]{-1,1})
            {
                int x=s<0?6:30;
                Box(x,13,12,10,shade,low);Bar(x+1,14,10,4,main);
                Bar(x+1,14,10,1,trim);Bar(x+2,20,8,1,trim);
                if(id is "ember" or "plate" or "shell")Ray(x+4,15,4*s,-5,trim,2);
                if(id=="fleece" || cape)
                    for(int i=0;i<4;i++)Oval(24+s*(6+i*3),10+i,3,3,id=="fleece"?trim:main);
                Ray(23,22,s*8,-7,shade,2);Ray(23,21,s*8,-7,trim);
                Ray(23,25,s*7,-5,main,2);
            }
            Box(17,7,14,7,low,shade);Bar(18,8,12,2,trim);
            Ray(16,12,7,5,trim,2);Ray(30,12,-7,5,trim,2);
            Box(12,28,24,5,Wood,low);Box(21,27,6,6,trim,low);
            Bar(23,29,2,2,gem);
            if(cape){Ray(23,18,-6,20,shade,3);Ray(24,18,-6,20,trim);}
            Oval(24,17,3,3,low);Oval(24,17,2,2,gem);Bar(23,16,2,1,Cream);
        }
        else
        {
            foreach(int s in new[]{-1,1})
            {
                Ray(24,18,s*12,-12,low,2);
                for(int j=0;j<6;j++)Box(23+s*(j*2+2),16-j*2,3,3,trim,shade);
            }
            Oval(24,17,4,4,trim);Oval(24,17,2,2,low);
            switch(id)
            {
                case "bell":case "glow":
                    Oval(24,27,10,11,low);Oval(24,27,8,9,main);
                    Bar(18,23,3,10,trim);Box(12,32,25,5,trim,low);Oval(24,38,3,2,main);
                    if(id=="glow"){Oval(24,27,6,6,gem);Glow(24,27,12,0xFFDC66,.7);}
                    break;
                case "gather":case "leaves":
                    for(int s=0;s<(id=="leaves"?3:1);s++)
                    {
                        int cx=24+(s==1?-8:s==2?7:0);
                        Oval(cx,28,7,10,shade);Oval(cx+1,27,5,9,main);
                        Ray(cx,20,0,20,trim);Ray(cx,29,4,-5,trim);Ray(cx,34,-4,-5,trim);
                    }
                    break;
                case "hourglass":
                    Box(15,17,19,23,low,shade);
                    for(int y=19;y<38;y++)
                    {
                        int r=(int)(Math.Abs(y-28)*.78);
                        Bar(24-r,y,2*r+1,1,y<23?main:trim);
                    }
                    Box(13,15,23,5,main,low);Box(13,37,23,5,main,low);
                    break;
                case "claw":
                    for(int i=0;i<3;i++)
                    {
                        Oval(15+i*8,22,4,4,main);
                        for(int j=0;j<(i==1?16:12);j++)Bar(12+i*8+j/3,23+j,Math.Max(1,7-j/2),1,trim);
                    }
                    break;
                default:
                    foreach(var (r,c) in new[]{(13,low),(12,trim),(10,shade),(8,main),(6,deep)})Oval(24,28,r,r,c);
                    if(id=="coil")for(int i=0;i<3;i++)Ray(15,25+i*5,18,-4,trim,2);
                    else for(int i=0;i<4;i++)
                    {
                        double a=i*Math.PI/2+(id=="atlas"?.4:0);
                        Ray(23,27,(int)(Math.Cos(a)*11),(int)(Math.Sin(a)*11),trim,2);
                    }
                    Oval(24,28,4,4,low);Oval(24,28,3,3,gem);
                    break;
            }
        }
    }
}
