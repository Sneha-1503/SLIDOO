using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    // Coordinates are percentages of the illustration, measured from its upper left.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldTileAmbient : MaskableGraphic
    {
        public enum Kind { Falls, Current, Lake, Smoke, Fountain, Petals, Rotor, Lantern, Fireflies, Star }
        public Kind effect;
        public Vector2 origin;
        [Range(.1f, 3f)] public float speed = 1;
        public float phase;
        bool reduced;
        float seconds, nextFrame;
        VertexHelper mesh;
        Rect bounds;
        static readonly Color Gold = new Color(1,.65f,.09f);
        static readonly Color Foam = new Color(.82f,1,1);

        public void SetReduced(bool value)
        {
            reduced = value;
            seconds = 0;
            SetVerticesDirty();
        }

        void Update()
        {
            if (!Application.isPlaying || reduced || Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + 1f / 32;
            seconds = Time.unscaledTime;
            SetVerticesDirty();
        }

        void Point(Vector2 p, Color c)
        {
            mesh.AddVert(new Vector3(bounds.xMin + p.x * bounds.width * .01f,
                bounds.yMax - p.y * bounds.height * .01f, 0), c * color, Vector2.zero);
        }

        void Oval(Vector2 p, float w, float h, Color c, float opacity, bool soft = false)
        {
            int k = mesh.currentVertCount;
            c.a = opacity;
            Point(p, c);
            if (soft) c.a = 0;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8;
                Point(p + new Vector2(w * Mathf.Cos(a), h * Mathf.Sin(a)), c);
                mesh.AddTriangle(k, k + 1 + i, k + 1 + (i + 1) % 16);
            }
        }

        void Beam(Vector2 a, Vector2 b, float width, Color c, float opacity = 1)
        {
            var d = Vector2.Perpendicular(b-a).normalized * (width * .5f);
            int k = mesh.currentVertCount;
            c.a = opacity;
            Point(a-d,c); Point(b-d,c); Point(b+d,c); Point(a+d,c);
            mesh.AddTriangle(k,k+1,k+2); mesh.AddTriangle(k,k+2,k+3);
        }

        void Windmill(float time)
        {
            var dark = new Color(.35f,.13f,.05f);
            var wood = new Color(.76f,.36f,.12f);
            for (int i = 0; i < 4; i++)
            {
                float angle = time * Mathf.PI / 4 + Mathf.PI * (.25f + .5f*i);
                var axis = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var side = Vector2.Perpendicular(axis);
                var start = origin + axis * 13;
                var tip = origin + axis * 40;
                Beam(start+Vector2.down,tip+Vector2.down,13,Color.black,.26f);
                Beam(origin,tip,3.8f,dark);
                Beam(origin,tip,2,wood);
                Beam(start,tip,12.5f,dark);
                Beam(start+axis,tip-axis,11,wood);
                Beam(start+axis*1.5f,tip-axis*1.5f,9.5f,new Color(1,.94f,.78f));
                Beam(start,tip,.7f,wood);
                for (int n=1; n<=3; n++)
                {
                    Vector2 p = start + axis * (n*6.75f);
                    Beam(p-side*5,p+side*5,.8f,wood);
                }
            }
            Oval(origin,6,6,dark,1);
            Oval(origin,4.8f,4.8f,wood,1);
            Oval(origin,3,3,Gold,1);
            Oval(origin-Vector2.one,1.3f,1.3f,Color.white,.85f);
        }

        void Glow(Vector2 p, float t, float size)
        {
            float pulse = .5f + .5f*Mathf.Sin(t*2.7f);
            float radius = size * (.72f + .35f*pulse);
            Oval(p,radius,radius,Gold,.14f+.56f*pulse,true);
            Oval(p,radius*.38f,radius*.38f,Color.yellow,.18f+.55f*pulse,true);
            Oval(p,2,2,Color.white,pulse,true);
        }

        void Spray(float t)
        {
            for (int i=0; i<22; i++)
            {
                float f = Mathf.Repeat(t*1.35f + i*.38197f,1);
                float side = (i%2==0 ? -1 : 1)*(12+i%6);
                var p = origin + new Vector2(side*f, 24*f*f - 24*f*(1-f));
                Oval(p,.83f,1.38f,Foam,.9f*Mathf.Sin(Mathf.PI*f));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (reduced && effect != Kind.Rotor) return;
            mesh = vh;
            bounds = rectTransform.rect;
            float t = seconds * speed + phase;
            switch (effect)
            {
                case Kind.Rotor: Windmill(t); break;
                case Kind.Lantern: Glow(origin,t,17); break;
                case Kind.Fountain: Spray(t); break;
                case Kind.Star:
                    Glow(origin,t,24);
                    for (int i=0; i<7; i++)
                    {
                        float a=i*2.4f;
                        var p=origin+new Vector2(Mathf.Cos(a)*22,Mathf.Sin(a)*15);
                        float r=Mathf.Pow(Mathf.Max(0,Mathf.Sin(3*t+i*1.7f)),4)*5;
                        if (r<.25f) continue;
                        Oval(p,r,.8f,Color.white,1); Oval(p,.8f,r,Color.white,1);
                    }
                    break;
                case Kind.Falls:
                    for (int i=0;i<23;i++)
                    {
                        float f=Mathf.Repeat(t*1.5f+i*.618f,1);
                        var p=origin+new Vector2((i%9-4)*1.95f+6*f,34*f*f);
                        Beam(p,p+new Vector2(.6f,3+6*f),1.55f,Foam,.88f*Mathf.Sin(Mathf.PI*f));
                        Oval(origin+new Vector2((i%11-5)*2+6,43-6*Mathf.Sin(Mathf.PI*f)),1.7f,1.4f,Foam,1-f,true);
                    }
                    break;
                case Kind.Lake:
                case Kind.Current:
                    for (int i=0;i<14;i++)
                    {
                        float f=Mathf.Repeat(t*.5f+i*.618f,1);
                        float y=origin.y+(i%5-2)*2.1f+Mathf.Sin(t*4+i);
                        float x=origin.x+f*(effect==Kind.Lake ? 39 : 88);
                        Oval(new Vector2(x,y),4+i%3,1.35f,Foam,Mathf.Sin(f*Mathf.PI),true);
                    }
                    break;
                case Kind.Smoke:
                    for (int i=0;i<6;i++)
                    {
                        float f=Mathf.Repeat(t*.55f+i/6f,1);
                        float r=2+5*f;
                        Oval(origin+new Vector2(12*f*f, -12*f),r,r,Color.white,.88f*(1-f),true);
                    }
                    break;
                case Kind.Petals:
                case Kind.Fireflies:
                    for(int i=0;i<11;i++)
                    {
                        float f=Mathf.Repeat(t*(.19f+.024f*(i%4))+i*.618f,1);
                        float x=13+(i*23)%74+6*Mathf.Sin(8*f+i);
                        float alpha=Mathf.Sin(Mathf.PI*f);
                        if(effect==Kind.Petals)
                        {
                            var p=new Vector2(x,14+77*f);
                            Beam(p,p+new Vector2(3*Mathf.Cos(i+f*12),2),2.2f,new Color(1,.68f,.81f),alpha);
                            Oval(p,1,1,Color.white,alpha);
                        }
                        else
                        {
                            var p=new Vector2(x,85-f*64);
                            Oval(p,5,5,Gold,alpha*.82f,true); Oval(p,1,1,Color.white,alpha);
                        }
                    }
                    break;
            }
            mesh = null;
        }
    }
}
