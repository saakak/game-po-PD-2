using System.Windows;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.TurnMotion;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private static readonly Lazy<VelisArt> BrassTarget=new(()=>
    {
        var tile=new VelisArt(32,32);
        tile.TargetTile(4);
        return tile;
    });

    internal void StudyFrame(WriteableBitmap board,Chronicle pupil,ChimeStudy study,TurnMotion? m,double ms)
    {
        YardBase.Value.CopyTo(pixels,0);
        var room=study.Room;
        const int teal=0x75fff1, scarlet=0xff4a34;
        bool dodging=m is {Act:HeroAct.Walk};
        bool prior=dodging && ms<m!.ReturnHit;
        int colour=study.Tune switch {ChimeVoice.Hush=>0xb3c6ff,ChimeVoice.Roll=>teal,_=>Cream};
        var chosen=room.ChimePreview??m?.Chime;
        var picks=study.Picks;
        for(int j=EiraLesson.Top;j<EiraLesson.Top+EiraLesson.Rows;j++)
        for(int i=EiraLesson.Left;i<EiraLesson.Left+EiraLesson.Columns;i++)
        {
            var p=new GridPosition(i,j);
            int x=YardX(p)-14,y=YardY(p)-14;
            bool warning=prior?study.InitialThreats.Contains(p):room.Marked(p) && !study.Won;
            bool marked=chosen?.Cells.Contains(p)==true;
            if(warning || marked)
            {
                int rim=marked?0x1e6158:0x9e3325;
                Box(x,y,27,20,marked?0x318d74:scarlet,rim);
                Box(x+2,y+2,23,16,marked?0x318d74:0xe4583d,marked?colour:Cream);
            }
            if(m==null && picks.Contains(p) && room.OpponentAt(p)==null)
            {
                int u=x+13,v=y+10;
                if(room.ChimeAim)
                {
                    Oval(u,v,4,4,Deep);Oval(u,v,3,3,colour);Oval(u,v,2,2,Deep);
                }
                else
                {
                    for(int d=-1;d<=1;d+=2)
                    {
                        int k=u+d*3,l=v+d*2;
                        Box(k-2,l-3,5,6,Cream,Wood);Bar(k-2,l+4,5,2,Wood);
                    }
                }
            }
        }
        foreach(var foe in room.Foes.OrderBy(unit=>unit.GridY))
        {
            int x=YardX(foe.Position),y=YardY(foe.Position);
            bool struck=chosen?.Targets.Contains(foe)==true;
            int recoil=m==null?0:(int)Math.Round(m.Recoil(foe,ms)*4);
            Oval(x,y,9,2,0x79503b);Blit(BrassTarget.Value,x-14+recoil,y-29);
            if(struck)
            {
                int r=12+recoil;
                foreach(int d in new[]{-1,1})
                {
                    Bar(x+d*r-1,y-20,2,12,Deep);Bar(x+d*r,y-19,1,10,colour);
                    Ray(x+d*r,y-21,-d*4,-4,colour,2);
                    Ray(x+d*r,y-8,-d*4,4,colour,2);
                }
            }
            if(room.Intent(foe).Strike!=null && !prior && !study.Won)
            {
                Box(x+6,y-29,6,11,Brick);
                Bar(x+8,y-28,2,5,Cream);Bar(x+8,y-22,2,2,Cream);
            }
        }
        var hero=m?.Hero.At(ms)??Cell(room.Player);
        int hx=28+(int)Math.Round((hero.X-EiraLesson.Left)*28),hy=36+(int)Math.Round((hero.Y-EiraLesson.Top)*21);
        var (act,frame)=m?.HeroPose(ms)??(HeroAct.Rest,0);
        var actor=new VelisArt(PoseWidth,PoseHeight);
        actor.JointPose(pupil.Name,pupil.TrainingStage,act,frame,false,pupil.WeaponArt);
        Oval(hx,hy,10,2,0x80503b);Blit(actor,hx-FootX,hy-FootY);
        if(dodging || room.ChimeReady && m==null)
        {
            int sx=YardX(ChimeStudy.Start),sy=YardY(ChimeStudy.Start)-5;
            if(dodging)
            {
                double drop=Unit(ms/m!.ReturnHit);
                int ox=sx+10;
                Ray(ox,sy-31,-9,(int)(drop*30),Brick,2);
                if(drop<1)Bar(sx,sy-32+(int)(drop*30),4,3,Cream);
            }
            if(!prior && room.ChimeReady)
            {
                double u=m==null?1:Smooth((ms-m.ReturnHit)/257);
                var bell=new VelisArt(19,19);
                bell.Bell((int)study.Tune,true,0);
                Blit(bell,(int)(sx+(hx-sx-13)*u)-9,(int)(sy+(hy-sy-29)*u-10*Arc(u))-9);
            }
        }
        if(m?.Chime is {} cast)
        {
            int cx=YardX(cast.Centre),cy=YardY(cast.Centre)-11;
            if(ms<m.Contact)
            {
                double t=ms/m.Contact;
                int x=(int)(hx+(cx-hx)*t),y=(int)(hy-10+(cy-hy+10)*t-13*Arc(t));
                Ray(x-7,y+2,6,-2,Deep,2);Oval(x,y,4,4,colour);Oval(x,y,2,2,0xffffff);
            }
            else
            {
                double u=Unit((ms-m.Contact)/271);
                foreach(var target in cast.Targets)
                {
                    int tx=YardX(target.Position),ty=YardY(target.Position)-15;
                    int r=(int)(4+11*u);
                    for(int i=0;i<8;i++)
                    {
                        double a=i*Math.PI/4;
                        if(u<1)Bar(tx+(int)(Math.Cos(a)*r),ty+(int)(Math.Sin(a)*r),2,2,i%2==0?colour:0xffffff);
                    }
                }
            }
        }
        board.WritePixels(new Int32Rect(0,0,w,h),pixels,w*4,0);
    }
}
