namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void Gauntlet(int x,int y,int dark,int mid,int lit,int eye)
    {
        Stamp(x,y,[
            "..000000..",
            ".05333350.",
            "0532222350",
            "0521441250",
            "0121441210",
            "0112222110",
            "0555555550",
            "0111111110",
            "0322322320",
            "0211211210",
            ".00000000."],[Abyss,dark,mid,lit,eye,Honey]);
    }

    private void BullKeeper(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int x=hit?21:19,y=wind?0:hit?5:3;
        for(int i=0;i<2;i++)
        {
            int u=10+i*11,v=26-(pose==i+1?2:0);
            Box(u,v,9,9,0x54283a,Abyss);
            Bar(u+1,v+2,7,2,Brass);Bar(u+1,v+6,3,2,SteelMid);Bar(u+5,v+6,3,2,SteelMid);
        }
        Stamp(x-12,13,[
            "....00000000000000000...",
            "..001112222332221111100.",
            ".01222333333333332222210",
            "012333112211111221133210",
            "012211112221112221111210",
            "011121122223222221121110",
            ".0112112223333222112110.",
            "..01121111222211112110..",
            "...011210011110012110...",
            "...013310012210013310...",
            "...011111222222111110...",
            "...015333313313333510...",
            "....0111111331111110....",
            "....0155555115555510....",
            ".....01111111111110.....",
            "......000000000000......"],[Abyss,0x50253a,0x973b3c,0xcf633b,Honey,Brass]);
        for(int s=-1;s<=1;s+=2)
        {
            // Alternating bands follow the curve of each ivory horn.
            for(int j=0;j<=10;j++)
            {
                int u=x+s*(9+(int)Math.Round(7*Math.Sin(j*.16)));
                int v=y+9-(int)Math.Round((wind?7:9)*(1-Math.Cos(j*.16)));
                int r=4-j/4;
                Oval(u,v,r,r,Abyss);Oval(u,v,r-1,r-1,j<4?Brass:0xcc9b70);
                Bar(u-1,v-r+1,r,1,j<4?Honey:Gleam);
                if(j>=4)Bar(u-1,v,2,2,0xf0d09a);
            }
            int u0=x+s*10;
            Bar(u0-2,y+7,5,7,Abyss);Bar(u0-1,y+7,3,7,Brass);Bar(u0,y+7,1,7,Gleam);
            Ray(u0-2,16,s*5,6,Abyss,6);Ray(u0-1,17,s*5,6,0x904137,4);
        }
        Stamp(x-11,y+2,[
            ".....0000.0000.00.....",
            "...0013320122202100...",
            "..012233212221122210..",
            ".01223322112111222110.",
            "0123222111521111222110",
            "0122111115551111112110",
            "0121100012521000012110",
            "0011005501111055001100",
            ".01100565000565500110.",
            ".01210005020500011210.",
            "..011110012100111110..",
            "...0012223333222200...",
            "....023333333333210...",
            "...02331003333001320..",
            "...02231002222001220..",
            "....012222222222210...",
            "....001111111111100...",
            "......00000000000....."],[Abyss,0x512335,0x904137,0xc8784a,0,wind?Ruby:Sun,Gleam]);
        Oval(x,y+18,4,4,Abyss);Oval(x,y+18,3,3,Brass);Oval(x,y+18,2,2,0x53263a);
        Bar(x-2,y+20,4,1,Gleam);
        Gauntlet(1,wind?14:21,Wine,0xa14a38,0xed9150,Sun);
        Gauntlet(29,wind?10:hit?24:20,Wine,0xa14a38,0xed9150,wind?Gleam:Sun);
        Emblem(x,27,Sun);
    }

    private void KennelKeeper(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        for(int i=0;i<4;i++)
        {
            int x=4+i*8,y=25-(pose==1+i%2?2:0);
            Box(x,y,7,10,SteelDeep,Abyss);Bar(x+1,y+4,5,2,Brick);
            for(int k=0;k<3;k++)Bar(x+1+k*2,y+7,1,2,SteelRim);
        }
        Oval(19,22,17,9,Abyss);Oval(19,21,16,8,0x5d354b);
        for(int s=-1;s<=1;s+=2)
        {
            int x=20+12*s;
            WolfMuzzle(x,wind?10:hit?17:14,pose,0x492739,0x934352,Sun);
            Box(x-5,21,11,5,Wine,Abyss);Bar(x-4,22,9,1,Brass);
            for(int k=0;k<4;k++)
            {
                int u=x-k*3*s,v=23+k;
                Oval(u,v,2,2,Abyss);Bar(u-1,v-1,3,2,Honey);Bar(u,v,1,1,BrassDark);
            }
        }
        int centre=hit?13:wind?7:9;
        // The middle muzzle sits in front, with enough air around the side ears.
        WolfMuzzle(20,centre,pose,0x352947,0x806070,0xffcf54);
        Box(13,centre+8,15,4,0xa13d39,Abyss);
        for(int j=0;j<4;j++)Bar(15+j*3,centre+9,2,1,Gleam);
        Oval(20,26,6,6,Abyss);Oval(20,26,5,5,BrassDark);Oval(20,26,4,4,Honey);
        Emblem(20,25,wind?Gleam:Ruby);
    }

    private void CoilKeeper(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int x=hit?21:19,y=wind?5:7;
        for(int k=0;k<3;k++)
        {
            int u=17+k*2+(pose==1?1:0),v=23+k*4;
            Oval(u,v,14,4,Abyss);Oval(u,v,13,3,MailOcean);
            Bar(u-10,v-2,18,2,MailLagoon);
            for(int i=-3;i<=3;i++)Bar(u+i*3,v-1+(i&1),2,1,i%3==0?Honey:MailFoam);
        }
        for(int s=-1;s<=1;s+=2)
        for(int j=0;j<3;j++)
        {
            int u=19+s*(6+j*4),v=wind?3+j*4:hit?5+j*7:5+j*5;
            Ray(18+s*8,19,u-19-s*8,v-18,Abyss,4);
            Ray(19+s*8,19,u-19-s*8,v-18,MailLagoon,2);
            Box(u-3,v-2,7,6,MailOcean,Abyss);Bar(u-2,v-1,5,2,Leaf);
            Bar(u+s,v,2,1,Gleam);Ray(u+s*2,v+2,s*2,2,Ruby);
        }
        Jerkin(x,y+9,MailOcean,MailLagoon,MailFoam);
        Stamp(x-10,y,[
            "....00...000...00....",
            "...054000454000450...",
            "...054455555554450...",
            "..01233444544333210..",
            ".0123322105012233210.",
            ".0123211440441123210.",
            "012321444444444112210",
            "012311411444411412210",
            "012311406044060412210",
            "012211400444400411210",
            ".0121144444444441120.",
            ".0122014441144410120.",
            "..01110144444410110..",
            "....0011000001100...."],[Abyss,MailOcean,MailLagoon,MailFoam,0xebc683,Honey,wind?Gleam:Ruby]);
        Emblem(x,y+3,MailFoam);
        for(int s=-1;s<=1;s+=2)
        {
            int u=19+s*12,v=hit?21:wind?13:24;
            Ray(18+s*6,y+14,u-18-s*6,v-y-14,Abyss,4);
            Ray(19+s*6,y+14,u-18-s*6,v-y-14,MailLagoon,2);
            Oval(u+1,v+1,3,3,Honey);Oval(u+1,v+1,2,2,MailOcean);Bar(u,v,2,2,MailFoam);
        }
    }

    private void TimeKeeper(int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int y=wind?2:hit?6:4;
        for(int j=0;j<20;j++)
        {
            int r=6+j/3;
            Bar(20-r,15+j,2*r+1,1,Abyss);
            Bar(21-r,15+j,2*r-1,1,j==18?Brass:0x493468);
            Bar(22-r,15+j,2,1,Lupine);Bar(17+r,15+j,2,1,0x73528f);
            Bar(19,15+j,3,1,SteelDeep);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int u=s<0?8:31,v=wind?8:hit?18:13;
            Ray(18+s*7,16,s*5,4,Abyss,5);
            Ray(19+s*7,17,s*5,4,0x775381,3);
            for(int i=0;i<8;i++)
            {
                int a=(int)Math.Round(6*Math.Cos(i*Math.PI/4)),b=(int)Math.Round(6*Math.Sin(i*Math.PI/4));
                Box(u+a-1,v+b-1,3,3,Brass,Abyss);
            }
            Oval(u,v,6,6,Abyss);Oval(u,v,5,5,Brass);Oval(u,v,4,4,0x34284f);
            Ray(u,v,s*(hit?3:1),wind?3:-3,Gleam);Ray(u,v,-s*3,wind?-1:1,MailFoam);Bar(u,v,1,1,SteelFlash);
            Gauntlet(u-4,wind?15:21,0x393053,0x775381,0xb5a6c8,MailFoam);
        }
        Stamp(10,y,[
            "....0....000....0...",
            "...050..05550..050..",
            "...055005333500550..",
            "..01555413331455510.",
            "..01144553335544110.",
            ".0111114455544111110",
            "01233221000001223321",
            "01222100000000012221",
            "01221006600660001221",
            ".0111006600660001110",
            ".0112100000000012110",
            "..01121222122212110.",
            "...011122222221110..",
            ".....00133333100....",
            ".......0011100......"],[Abyss,0x392547,0x795787,0xb09cc5,BrassDark,Brass,wind?Gleam:MailFoam]);
        Stamp(15,18,["00000000000","05555555550",".041333140.",".041131140.","..0411140..","...04140...","....030....","...04140...","..0413140..",".041333140.",".043333340.","05555555550","00000000000"],
            [Abyss,SteelDeep,0,hit?Sun:MailFoam,BrassDark,Honey]);
    }
}
