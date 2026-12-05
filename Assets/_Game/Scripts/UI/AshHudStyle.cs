using UnityEngine;

namespace ForgottenKhan
{
    internal static class AshHudStyle
    {
        public static readonly Color Accent = new(.25f, .95f, .91f);
        public static readonly Color Text = new(.92f, .99f, .96f);
        public static readonly Color Gold = new(.91f, .76f, .49f);
        public static readonly Color Ink = new(.018f,.035f,.055f,.94f);
        private static Texture2D frameArt;
        private static Texture2D architect;
        private static bool loaded;

        public static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1250f, Screen.height / 820f), .58f, 2.15f);

        private static void LoadArt()
        {
            if (loaded) return;
            loaded = true;
            frameArt = Resources.Load<Texture2D>("AshHud/Frame");
            architect = Resources.Load<Texture2D>("AshHud/Architect");
        }

        public static void Panel(Rect rect, float scale)
        {
            Fill(rect,Ink);
            float s=Mathf.Max(.8f,scale),c=Mathf.Min(15*s,rect.width*.22f);
            Color edge=new(.17f,.38f,.42f,.9f);
            Fill(new Rect(rect.x,rect.y,rect.width,s),edge);
            Fill(new Rect(rect.x,rect.yMax-s,rect.width,s),edge);
            Fill(new Rect(rect.x,rect.y,s,rect.height),edge);
            Fill(new Rect(rect.xMax-s,rect.y,s,rect.height),edge);
            Fill(new Rect(rect.x,rect.y,c,2*s),Accent);
            Fill(new Rect(rect.x,rect.y,2*s,c),Accent);
            Fill(new Rect(rect.xMax-c,rect.yMax-2*s,c,2*s),Gold);
            Fill(new Rect(rect.xMax-2*s,rect.yMax-c,2*s,c),Gold);
        }

        public static GUIStyle Label(int size, Color color, TextAnchor alignment=TextAnchor.MiddleLeft, bool bold=false)
        {
            return new GUIStyle(GUI.skin.label){fontSize=size,alignment=alignment,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
                normal={textColor=color},wordWrap=false,clipping=TextClipping.Clip};
        }

        public static void Meter(Rect rect,float fraction,Color fill)
        {
            Fill(rect,new Color(.07f,.11f,.15f,.95f));
            Fill(new Rect(rect.x,rect.y,rect.width*Mathf.Clamp01(fraction),rect.height),fill);
            Fill(new Rect(rect.x,rect.y,rect.width,1),new Color(1,1,1,.15f));
        }

        public static void BossBar(string name,int hp,int max,string hint,Color accent)
        {
            float s=Scale,w=Mathf.Min(Screen.width*.49f,600*s),h=54*s;
            Rect r=new((Screen.width-w)*.5f,Screen.height-h-13*s,w,h);
            Panel(r,s);
            GUI.Label(new Rect(r.x+10*s,r.y+2*s,r.width-20*s,20*s),
                name.ToUpperInvariant(),Label(Mathf.RoundToInt(17*s),Text,TextAnchor.MiddleCenter,true));
            GUI.Label(new Rect(r.x+10*s,r.y+2*s,r.width-20*s,20*s),$"{hp}/{max}",
                Label(Mathf.RoundToInt(12*s),Gold,TextAnchor.MiddleRight));
            Meter(new Rect(r.x+10*s,r.y+24*s,r.width-20*s,8*s),(float)hp/Mathf.Max(1,max),accent);
            GUI.Label(new Rect(r.x+6*s,r.y+33*s,r.width-12*s,18*s),hint,
                Label(Mathf.RoundToInt(12*s),Text,TextAnchor.MiddleCenter));
        }

        public static void MenuRow(Rect r,string title,string detail,bool selected)
        {
            Fill(r,selected?new Color(.08f,.22f,.26f,.97f):new Color(.04f,.08f,.11f,.9f));
            if(selected)Fill(new Rect(r.x,r.y,3,r.height),Accent);
            GUI.Label(new Rect(r.x+13,r.y+2,r.width-26,r.height),title,Label(18,selected?Accent:Text,TextAnchor.MiddleLeft,true));
            GUI.Label(new Rect(r.x+13,r.y+2,r.width-26,r.height),detail,Label(15,Gold,TextAnchor.MiddleRight));
        }

        public static void Icon(Rect r,string kind,Color color)
        {
            Vector2 P(float x,float y)=>new(r.x+r.width*x,r.y+r.height*y);
            float thickness=Mathf.Max(2,r.width*.065f);
            void Line(float ax,float ay,float bx,float by)
            {
                Vector2 a=P(ax,ay),b=P(bx,by),d=b-a;
                var old=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
                Fill(new Rect(a.x,a.y-thickness*.5f,d.magnitude,thickness),color);
                GUI.matrix=old;
            }
            void Box(float x,float y,float w,float h)
            { Fill(new Rect(r.x+r.width*x,r.y+r.height*y,r.width*w,r.height*h),color); }
            switch(kind)
            {
                case "hammer": Line(.30f,.82f,.66f,.39f); Box(.48f,.16f,.39f,.25f); Box(.61f,.12f,.13f,.33f); break;
                case "sword": Line(.20f,.83f,.82f,.16f); Line(.13f,.63f,.38f,.87f); Line(.65f,.16f,.82f,.16f); Line(.82f,.16f,.82f,.34f); break;
                case "shield": Line(.22f,.17f,.78f,.17f);Line(.22f,.17f,.26f,.60f);Line(.78f,.17f,.74f,.60f);Line(.26f,.60f,.50f,.85f);Line(.74f,.60f,.50f,.85f);Line(.50f,.29f,.50f,.68f);break;
                case "pull": Line(.20f,.20f,.44f,.44f);Line(.20f,.20f,.20f,.37f);Line(.20f,.20f,.38f,.20f);Line(.80f,.20f,.56f,.44f);Line(.80f,.20f,.80f,.37f);Line(.80f,.20f,.62f,.20f);Box(.40f,.47f,.20f,.23f);Line(.50f,.70f,.50f,.87f);break;
                case "dash": Line(.22f,.24f,.55f,.50f);Line(.55f,.50f,.22f,.76f);Line(.48f,.24f,.80f,.50f);Line(.80f,.50f,.48f,.76f);break;
                case "flask": Line(.39f,.18f,.61f,.18f);Line(.42f,.18f,.42f,.38f);Line(.58f,.18f,.58f,.38f);Line(.42f,.38f,.24f,.57f);Line(.58f,.38f,.76f,.57f);Line(.24f,.57f,.29f,.83f);Line(.76f,.57f,.71f,.83f);Line(.29f,.83f,.71f,.83f);Box(.36f,.60f,.28f,.15f);break;
                case "gold": Line(.25f,.24f,.75f,.24f);Line(.75f,.24f,.86f,.50f);Line(.86f,.50f,.75f,.76f);Line(.75f,.76f,.25f,.76f);Line(.25f,.76f,.14f,.50f);Line(.14f,.50f,.25f,.24f);Line(.50f,.35f,.50f,.65f);break;
                case "time": Line(.22f,.16f,.78f,.16f);Line(.22f,.84f,.78f,.84f);Line(.26f,.18f,.74f,.82f);Line(.74f,.18f,.26f,.82f);break;
                case "summon": Line(.28f,.24f,.72f,.24f);Line(.28f,.24f,.19f,.48f);Line(.72f,.24f,.81f,.48f);Line(.19f,.48f,.28f,.68f);Line(.81f,.48f,.72f,.68f);Line(.28f,.68f,.72f,.68f);Box(.27f,.39f,.16f,.14f);Box(.57f,.39f,.16f,.14f);Line(.36f,.68f,.36f,.82f);Line(.50f,.68f,.50f,.82f);Line(.64f,.68f,.64f,.82f);break;
            }
        }

        public static void Portrait(Rect rect, float opacity = .68f)
        {
            LoadArt();
            if (!architect) return;
            Color saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, saved.a * opacity);
            GUI.DrawTexture(rect, architect, ScaleMode.ScaleToFit, true);
            GUI.color = saved;
        }

        public static void Fill(Rect rect, Color color)
        {
            Color saved = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * saved.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }
    }
}
