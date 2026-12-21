using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void Magus(EnemyType kind,int pose)
    {
        bool priest=kind==EnemyType.TartarusPriest,shade=kind==EnemyType.OssuaryCaller;
        bool fire=kind==EnemyType.CinderMage,angel=kind==EnemyType.DuskSeraph;
        bool wind=pose==3,hit=pose==4;
        int x=hit?15:13, y=wind?2:3;
        int dark=fire?0x5d223a:priest?0x213753:angel?0x49365f:0x332753;
        int mid=fire?0xb33a40:priest?0x257383:angel?0x736085:0x594499;
        int lit=fire?0xf37934:priest?0x60bba7:angel?0xffbe88:0x9681dc;
        int gem=fire?0xffb52c:angel?0xff769d:priest?MailFoam:0xc2a0ff;
        if(angel)
        {
            for(int i=-1;i<=1;i+=2)
            {
                Pinion(x+i*6,14,i,mid,lit,SteelFlash,wind?4:0);
                Pinion(x+i*6,19,i,mid,lit,0xffdbbb,0);
            }
            Oval(x,3,9,3,Brass);Oval(x,2,8,2,Gleam);Oval(x,2,6,1,dark);
        }
        // Tapered layered vestment with separate, moving coat tails.
        int sway=pose==1?-1:pose==2?1:0;
        for(int j=0;j<13;j++)
        {
            int r=5+j/3,u=x+(j>6?sway:0);
            Bar(u-r,j+13,r*2+1,1,Abyss);
            Bar(u-r+1,j+13,r*2-1,1,j>=11?BrassDark:dark);
            Bar(u-r+2,j+13,3,1,j==11?Gleam:mid);
            Bar(u+2,j+13,2,1,j==11?Honey:mid);
            Bar(u-1,j+13,2,1,j>9?Brass:lit);
        }
        Bar(x+sway-9,26,19,1,Abyss);
        Stamp(x-9,y+1,[
            "......0000000.....",
            "....00122332100...",
            "...0133222122210..",
            "..013322111122210.",
            ".0123220000011220.",
            ".01221004444001210",
            "012210000000000120",
            "012100550000550020",
            "012100650000650010",
            "012110000440000110",
            "011211004114001210",
            ".01132000110002310",
            ".0111334444443310.",
            "..01111222222110..",
            "....00000000000..."],[Abyss,dark,mid,lit,Brass,gem,Gleam]);
        if(priest)
        {
            // An enamel mitre and low bronze censer.
            Stamp(x-6,0,[".....000.....","....05450....","...0542450...","..054232450..",".05422322450.","0542113112450","0444445444440","..033333330.."],
                [Abyss,dark,mid,gem,Brass,Gleam]);
            for(int i=0;i<3;i++){Bar(x-3+i*3,11,1,5,Brass);Bar(x-3+i*3,13,1,1,gem);}
        }
        if(shade)
        {
            Stamp(x-10,y,["00...............00","040..00000000...040","044003445544300440.","..004333443330400..","....00004400000....",".......0440........"],
                [Abyss,mid,lit,Stone,0xd7bd97,SteelFlash]);
            for(int i=-1;i<=1;i++)Bar(x+1+i*2,13,1,3,SteelRim);
        }
        if(fire)
        {
            Stamp(x-5,y-2,["...00...00...","..0210.020...","..023101210..",".0122323210..","012234232210.","001223321100."],
                [Abyss,mid,lit,gem,Gleam]);
            Bar(x-5,13,13,2,Roof);Bar(x-1,13,4,1,Gleam);
        }
        Emblem(x,17,gem);
        int hand=wind?11:hit?16:19;
        Ray(x-5,16,-3,hand-17,Abyss,4);Ray(x-4,17,-3,hand-17,dark,2);
        Ray(x+4,15,4,3,Abyss,5);Ray(x+5,16,4,3,mid,3);
        Box(x-10,hand-2,6,6,mid,Abyss);Bar(x-9,hand-1,4,1,lit);
        if(angel || shade)
        {
            // Open grimoire, two pages and a glowing clasp.
            int v=hand-4;
            Ray(x-12,v,5,2,Abyss,5);Ray(x-6,v+2,3,-2,Abyss,5);
            Ray(x-11,v+1,5,2,0xeaca9b,3);Ray(x-6,v+3,4,-2,SteelFlash,2);
            Bar(x-5,v+3,1,4,BrassDark);Bar(x-9,v+2,3,1,Wood);
        }
        int sx=wind?23:hit?26:24,sy=wind?5:hit?14:10;
        if(!angel)
        {
            Ray(sx-3,24,3,sy-23,Abyss,3);Ray(sx-2,24,3,sy-23,Brass);
            Box(sx-4,17,6,5,dark,Abyss);Bar(sx-3,18,4,1,Brass);
        }
        if(shade)
        {
            Stamp(sx-4,sy-4,["..00000..",".0333430.","034443330","030030030","030030030",".0330330.","..03030..","..00000.."],
                [Abyss,dark,mid,0xceae8d,SteelFlash]);
            Bar(sx-2,sy,1,1,gem);Bar(sx+2,sy,1,1,gem);
        }
        else
        {
            int r=wind?5:4;
            Oval(sx,sy,r,r,Abyss);Oval(sx,sy,r-1,r-1,mid);Oval(sx,sy,r-2,r-2,gem);
            Bar(sx-1,sy-2,2,3,SteelFlash);
            if(fire){Ray(sx-2,sy,-2,-4,Sun,2);Ray(sx+1,sy-1,2,-4,gem,2);}
            else {Bar(sx-3,sy+3,7,1,Brass);Bar(sx-1,sy+4,3,1,Gleam);}
        }
        if(wind || hit)
            for(int i=0;i<3;i++)Bar(sx+(hit?3:4)+i,sy-4+4*i,1,2,i==1?SteelFlash:gem);
    }

    private void Breaker(bool axe,int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int x=hit?15:13,y=wind?4:5;
        int metal=axe?0x9c4842:SteelMid, edge=axe?0xff914a:SteelRim;
        March(14,pose);
        Jerkin(x,y+9,axe?Wine:0x51384b,metal,edge);
        Stamp(x-10,y,[
            "......00000000......",
            "....001233232200....",
            "...01233232122210...",
            "..0123322321222210..",
            ".01222111311112210..",
            ".01111111211111110..",
            "0112333333333332210.",
            "00000000000000000000",
            ".01100550000055010..",
            ".01210540000045020..",
            ".01210001111000120..",
            "..0121012222101210..",
            "...01101233210110...",
            ".....0011111100....."],[Abyss,SteelDeep,metal,edge,SteelFlash,axe?Sun:Honey]);
        if(axe)
        {
            Crest(x-9,0,Brick,Ruby);
            Bar(x-3,14,7,3,Abyss);
            for(int i=0;i<3;i++)Bar(x-2+2*i,14,1,3,Sun);
        }
        else
        {
            Box(x-3,5,8,7,BrassDark,Abyss);Box(x-2,6,6,5,Honey,Brass);
            Bar(x-1,7,4,3,Gleam);Bar(x-1,7,2,2,SteelFlash);
        }
        Box(x-9,16,6,6,SteelDeep,Abyss);Bar(x-8,17,4,2,metal);Bar(x-8,17,3,1,edge);
        int u=hit?24:wind?20:24,v=wind?3:hit?17:9;
        Ray(17,23,u-17,v-23,Abyss,3);Ray(18,23,u-17,v-23,Oak);
        if(axe)
        {
            Stamp(u-6,v-3,[".00.......00.","0310000000130","0322111112230","0322100012230","03210...01230","03210...01230",".0210...0120.","..010...010..","...0.....0..."],
                [Abyss,metal,edge,SteelFlash]);
        }
        else
        {
            Stamp(u-7,v-2,["....0000000....","..00334433300..",".0322211122230.","032110000011230","01000.....00010","0.............0"],
                [Abyss,SteelDeep,SteelMid,SteelRim,SteelFlash]);
        }
        Bar(u,v-1,3,3,Brass);Bar(u+1,v,1,1,Gleam);
        Bar(x+3,17,6,5,SteelDeep);
        Box(18,17,6,5,SteelDeep,Abyss);Bar(19,18,4,1,edge);
    }
}
