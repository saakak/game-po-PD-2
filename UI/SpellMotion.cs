using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Models;
using static LabyrinthOfAncients.UI.MotionInk;
using static LabyrinthOfAncients.UI.TurnMotion;

namespace LabyrinthOfAncients.UI;

// Both the guide and the live combat view sample these drawings.
// 'target' is the actual resolved cell (last cell of the ray for EEE).
internal static class SpellMotion
{
    internal static void Draw(DrawingContext dc,OracleSpell spell,Point from,Point target,double px,double t)
    {
        if(t is <0 or >=1)return;
        var ink=new MotionInk(dc,px);
        double wave=Arc(t),arrive=Smooth(t/.24),spread=Smooth((t-.18)/.68);
        var core=target-new Vector(0,px*8);
        var hand=from-new Vector(0,px*10);
        dc.PushOpacity(Math.Min(1,Math.Min(t*14,(1-t)*4)));
        switch(spell)
        {
            case OracleSpell.QQQ_FrostTouch:
                for(int i=0;i<6;i++)
                {
                    var v=Polar(i*Math.PI/3+t*.5);
                    var a=core+v*(px*(4+wave*8));
                    var b=a+v*px*4;
                    var side=new Vector(-v.Y,v.X)*px*2;
                    ink.Line(a,b,Frost);ink.Line(b-side-v*px*3,b-v*px,Frost);
                    ink.Line(b+side-v*px*3,b-v*px,Frost);ink.Dot(b,Snow,1.3);
                }
                ink.Ring(target,px*(5+spread*10),.41,Frost);
                break;
            case OracleSpell.WWW_VoidSphere:
                ink.Disc(core,(2+6*wave)*px,0x552877);
                ink.Disc(core,(1+5*wave)*px,0x20172e);
                for(int i=0;i<5;i++)
                {
                    var first=core;
                    for(int j=0;j<=9;j++)
                    {
                        double u=j/9d,theta=i*Math.Tau/5+t*5+u*1.25;
                        var r=px*(4+u*(8+(1-spread)*12));
                        var next=core+new Vector(Math.Cos(theta)*r,Math.Sin(theta)*r*.58);
                        if(j>0)ink.Line(first,next,j<4?Snow:Lilac,1.85-u*1.2);
                        first=next;
                    }
                }
                ink.Glint(core,0xb997ff,1.1);
                break;
            case OracleSpell.EEE_AbyssGaze:
                var rayEnd=hand+(core-hand)*arrive;
                ink.Line(hand,rayEnd,0x8c334f,4.2*wave+.2);
                ink.Line(hand,rayEnd,Lava,2.7*wave);
                ink.Line(hand,rayEnd,Snow,1.1*wave);
                ink.Glint(rayEnd,Lava,1.5);
                for(int i=1;i<=5;i++)
                    ink.Dot(hand+(rayEnd-hand)*((i*.2+t*1.7)%1),Snow,1.75);
                break;
            case OracleSpell.QQW_ShadowShroud:
                for(int i=0;i<4;i++)
                {
                    Point last=target;
                    for(int j=0;j<12;j++)
                    {
                        double u=j/12d,a=i*Math.PI*.5+u*2.7+t*4;
                        var p=target+new Vector(Math.Cos(a)*px*(11-u*5),px*(Math.Sin(a)*4-21*u*wave));
                        if(j>0)ink.Line(last,p,j>7?Lilac:0x643a9e,1.85-u);
                        last=p;
                    }
                    ink.Glint(last,Lilac,.58);
                }
                break;
            case OracleSpell.WEE_HeavenlyWrath:
                double fall=Unit(t/.355);
                var fireball=core+new Vector(17,-48)*(px*(1-fall*fall));
                if(fall<1)
                {
                    for(int i=5;i>=0;i--)
                        ink.Disc(fireball+new Vector(i,-3*i)*px,(5-i*.62)*px,i==0?Snow:i<3?Gold:Lava);
                }
                else
                {
                    ink.Spark(core,(t-.355)/.625,Lava,14,19);
                    ink.Ring(target,(4+spread*16)*px,.4,Gold,1.1);
                }
                break;
            case OracleSpell.QWE_TitanEye:
                var iris=target-new Vector(0,px*(9+6*wave));
                ink.Ring(target,(9+arrive*10)*px,.42,Mint,1);
                for(int i=-1;i<=1;i+=2)
                {
                    var a=iris-new Vector(12*px,0);
                    for(int j=-5;j<=6;j++)
                    {
                        var b=iris+new Vector(j*2,i*wave*6*(1-j*j/36d))*px;
                        ink.Line(a,b,Mint,1.4);a=b;
                    }
                }
                ink.Disc(iris,px*4*wave,0x17496c);ink.Glint(iris,Snow,wave);
                break;
            case OracleSpell.QQE_MoltenArmor:
                for(int i=0;i<7;i++)
                {
                    var v=Polar(i*Math.Tau/7+t*.85);
                    var center=core+v*px*(16-arrive*5);
                    var side=new Vector(-v.Y,v.X)*px*3;
                    ink.Line(center-side,center+side,0x963c37,3.8);
                    ink.Line(center-side+v*px,center+side+v*px,Gold,1.2);
                    ink.Dot(center,Lava,1.8);
                }
                break;
            case OracleSpell.QWW_PhantomDouble:
                for(int i=-1;i<=1;i++)
                {
                    var p=hand+(core-hand)*Smooth(t*1.7)+new Vector(i*6,7*i)*px*wave;
                    ink.Glint(p,i==0?Frost:Lilac,.88);
                }
                ink.Ring(target,px*(3+arrive*9),.48,Lilac);
                for(int i=-1;i<=1;i+=2)
                    ink.Line(target+new Vector(7*i,0)*px,target+new Vector(7*i,-22*wave)*px,Frost,.7);
                break;
            case OracleSpell.WWE_StormSurge:
                for(int i=0;i<7;i++)
                {
                    var axis=Polar(i*Math.Tau/7+.05);
                    var side=new Vector(-axis.Y,axis.X);
                    Point p=core;
                    for(int j=1;j<=6;j++)
                    {
                        var u=axis*(j*(2+5*spread))+side*(j%2==0?1:-1)*2.3;
                        var q=core+new Vector(u.X,u.Y*.52)*px;
                        ink.Line(p,q,j%2==0?Frost:Snow,1.35);p=q;
                    }
                    ink.Glint(p,Frost,.7);
                }
                break;
            case OracleSpell.QEE_LavaSeal:
                ink.Ring(target,px*(7+11*arrive),.5,Lava);
                for(int i=0;i<6;i++)
                {
                    double theta=i*Math.PI/3;
                    var v=Polar(theta);var end=Polar(theta+Math.PI*2/3);
                    var p=target+new Vector(v.X,v.Y*.5)*(px*16*arrive);
                    var q=target+new Vector(end.X,end.Y*.5)*(px*16*arrive);
                    ink.Line(p,q,0xff953e,.86);
                    var flame=p-new Vector(0,px*(4+8*wave)*(i%2==0?1:.6));
                    ink.Line(p,flame,Lava,2.3);
                    ink.Dot(flame,Gold,1.7);
                }
                break;
        }
        dc.Pop();
    }
}
