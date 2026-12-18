namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void NoticeSign(string id,int phase)
    {
        if(id is "markWest" or "markEast")
        {
            Box(2,22,22,7,Slate);Box(5,9,16,15,Stone);Box(6,5,14,7,Stone);
            Bar(7,6,12,2,Chalk);Bar(6,9,14,5,Stone);Bar(6,11,2,11,Slate);
            Bar(9,17,9,2,SeaShade);Bar(10,18,7,2,SeaLight);Bar(12,13,3,3,SeaLight);
            Ray(id=="markWest"?15:10,17,id=="markWest"?5:-5,-4,SeaLight,2);
            return;
        }
        Box(8,3,5,24,Wood);Bar(10,5,2,19,Honey);Box(6,25,9,4,Slate);
        if(id=="tracks")
        {
            Ray(2,6,18,5,Ink,6);Ray(3,7,17,5,Oak,4);Ray(14,11,4,1,Cream,2);
            Bar(4,10,3,6,SailBlue);Bar(5,15,3,4,SeaLight);
        }
        else if(id=="warnEast")SailFlag(9,2,phase);
        else
        {
            Box(1,2,22,5,Oak);Box(13,6,4,5,Wood);
            Oval(15,14,6,5,Ink);Oval(15,14,5,4,Honey);Box(7,16,17,4,Honey);
            Bar(13,19,4,3,Ink);Bar(14,19,2,2,Cream);Bar(17,11,2,4,Shell);
        }
    }
}
