namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void Titan(bool molten,int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int dark=molten?0x442335:0x344055,stone=molten?0x733744:0x576a7a;
        int edge=molten?0xb75c47:0x99b0b3,shine=molten?Gleam:SteelFlash;
        int core=molten?0xff6419:0x52e6d3;
        March(15,pose,dark,stone);
        Box(8,18,15,6,dark,Abyss);
        Bar(9,20,13,2,stone);Bar(13,20,5,1,edge);
        Stamp(5,wind?1:2,[
            "...000000.....0000...",
            "..02332220000023210..",
            ".023211223322221110..",
            ".021122222112211110..",
            "01122110000000112210.",
            "01211004444444001210.",
            "01110044555544000110.",
            ".011000000000000110..",
            "..0111122221121110...",
            ".001344121142143100..",
            "01220144111444102210.",
            "01211014000041101210.",
            "01112100344300112110.",
            "00112103455430112100.",
            ".011110145541011110..",
            ".012210014410012210..",
            "..0111110000111110...",
            "...00011121111000....",
            "......00000000......."],[Abyss,dark,stone,edge,core,shine]);
        if(molten)
        {
            for(int i=0;i<3;i++){Bar(9+i*5,1+i%2,3,3,Roof);Bar(10+i*5,i%2,1,3,Sun);}
        }
        else
        {
            Bar(9,3,12,2,Deep);Bar(10,3,5,1,Leaf);Bar(12,2,2,2,Lime);
            Bar(20,5,1,3,Leaf);Bar(11,7,9,1,Brass);
        }
        for(int i=0;i<2;i++)
        {
            int u=i*21+1,v=i==1 && wind?1:i==1 && hit?13:i==0 && wind?12:9;
            int shoulder=i==0?7:19;
            Box(shoulder,10,5,6,dark,Abyss);
            Bar(shoulder+1,11,3,2,stone);
            Stamp(u,v,[
                "..00000..",
                ".0332220.",
                "032221110",
                "021112210",
                "001444100",
                "012141210",
                "010111010",
                "001000100",
                "033232320",
                "022121210",
                "011111110",
                ".0000000."],[Abyss,dark,stone,edge,core]);
            if(wind || hit)Bar(u+3,v+4,3,1,shine);
        }
    }

    private void Viper(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int x=wind?14:hit?19:16,y=wind?1:hit?8:4;
        int[] pal=[Abyss,0x23505b,0x33856b,0x9eca52,Gleam,Sun,Wine,0xc88641];
        Stamp(1,17,[
            "....0000000000.....00....",
            "..00122333321100000120...",
            ".0123200111122111232110..",
            "0122100111000111110100...",
            "012111223322000001100....",
            "0112122111222232211210...",
            ".001210000001111222210...",
            "...001222222223321110....",
            ".....000000000000000....."],pal);
        for(int i=0;i<8;i++)
        {
            int v=21-i,u=12+(x-12)*i/7;
            Bar(u-5,v,9,1,Abyss);Bar(u-4,v,7,1,Deep);Bar(u-3,v,3,1,Leaf);Bar(u,v,3,1,i%3==0?Honey:Cream);
        }
        Stamp(x-10,y,[
            ".....0000000000.....",
            "...00232222232200...",
            "..0232211111122320..",
            ".023210333333012320.",
            "01221032222223012210",
            "01210332111122301210",
            "02110300540045001210",
            "02110320540045232110",
            ".011112222332222210.",
            ".01211113114111000..",
            "..01211141414110....",
            "...0111100000110....",
            "....00113444310.....",
            "......01277410......",
            ".......001110.......",
            ".........000........"],pal);
        if(wind || hit)
        {
            Bar(x-1,y+9,9,3,Wine);Bar(x,y+9,2,3,Cream);Bar(x+6,y+9,2,3,Cream);
            Ray(x+3,y+11,8,hit?0:2,Ruby);Bar(x+11,y+10,1,3,Ruby);
        }
        if(pose is 1 or 2)Ray(4,21,pose==1?-3:1,-4,Lime,2);
    }

    private void Spirit(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int v=wind?1:hit?5:3;
        for(int k=-2;k<=2;k++)
        {
            int j=14+k*3;
            int shift=(pose+k+5)%3;
            Ray(j,16,k*2+shift-1,8-Math.Abs(k)-shift,0x483267,4);
            Ray(j+1,17,k*2+shift-1,7-Math.Abs(k)-shift,k<0?0x9165c6:MailLagoon,2);
            Bar(j+k*2+shift,26-Math.Abs(k)-shift,1,1,MailFoam);
        }
        Stamp(5,v,[
            ".......00.....00....",
            "......0310..0010....",
            "....001330001310....",
            "...01234333322100...",
            "..0122343211123210..",
            ".012341110001133210.",
            ".013310055555014210.",
            "01231055000005501210",
            "01210500000000501110",
            "01310506600066501210",
            "01310506600066501210",
            "01221050044005012210",
            ".012210504405012210.",
            "..0112105005012210..",
            "....011105501110....",
            "......00100100......",
            "........0000........"],[Abyss,0x44326c,0x67459b,0x9567b8,0xc0adf8,MailLagoon,MailFoam]);
        for(int s=-1;s<=1;s+=2)
        {
            int x=14+s*11+(hit?2:0),y=wind?8:hit?16:18;
            Ray(14+s*6,16,x-(14+s*6),y-16,Abyss,3);
            Oval(x+1,y,3,3,MailOcean);Oval(x+1,y,2,2,MailLagoon);
            Bar(x,y-1,2,2,MailFoam);
            if(wind)Bar(x+1,y-6,1,3,MailFoam);
        }
    }

    private void Fireling(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int x=hit?17:15,y=wind?1:4;
        Ray(x+2,15,6,wind?-9:2,Wine,4);
        Ray(x+3,16,6,wind?-9:2,Roof,2);
        for(int s=-1;s<=1;s+=2)
        {
            int u=14+s*7,v=wind?4:pose==1?10:7;
            Ray(u,16,s*6,v-16,Abyss,3);
            Ray(u+1,16,s*6,v-16,Brick,2);
            for(int j=0;j<3;j++)
            {
                Ray(u+1,18+j,s*(6-j),v-10+j,Wine,2);
                Ray(u+2,18+j,s*(5-j),v-10+j,Roof);
            }
        }
        Stamp(x-9,y,[
            "00..............00",
            "030.....00.....030",
            "032000002000000230",
            "012212233332212210",
            ".0113334433211110.",
            ".0122244433222210.",
            "012220000000022210",
            "012100550000550210",
            "012105450000545210",
            ".0100000220000010.",
            "..01055000055010..",
            "...010011110010...",
            "....0122222210....",
            "....0123443210....",
            "....0112332110....",
            "....0101111010....",
            "....00.0000.00...."],[Abyss,Wine,Roof,Sun,Honey,Gleam]);
        Ray(x-5,y+15,-6,5,Brick,2);Ray(x-11,y+20,-1,-5,Roof,2);
        Bar(x-13,y+15,4,3,Sun);Bar(x-12,y+14,2,3,Gleam);
        int a=wind?5:hit?15:19;
        Oval(25,a,4,4,Brick);Oval(25,a,3,3,Sun);Bar(24,a-1,3,3,Gleam);
    }

    private void Smuggler(int pose)
    {
        Actor("grocer",pose%3);
        // Coin purse on a strap, thrown forwards on contact.
        Ray(8,13,12,7,BrassDark,2);Ray(8,13,12,7,Honey);
        int x=pose==4?25:pose==3?21:23,y=pose==3?9:pose==4?15:19;
        Oval(x,y,6,6,Abyss);Oval(x,y,5,5,Wood);Oval(x-1,y-1,4,4,Oak);
        Bar(x-3,y-6,7,2,Brass);Emblem(x,y,Honey);
        Bar(9,10,5,4,Abyss);Bar(16,10,5,4,Abyss);Bar(13,11,4,1,Abyss);
        Bar(10,10,2,1,SteelFlash);Bar(17,10,2,1,SteelFlash);
    }
}
