using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    // One shared UI mesh draws all the moving details behind the island controls.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LagoonMotion : MaskableGraphic
    {
        [Range(.2f, 2f)] public float swimSpeed = 1;
        [Range(.5f, 1.5f)] public float fishSize = 1;
        [Range(0, 1)] public float rippleStrength = .54f;
        public bool Reduced { get; private set; }
        float seconds, nextFrame;
        Rect bounds;
        float unit;
        VertexHelper mesh;
        static readonly Color Foam = new Color(.86f, 1, 1);
        static readonly Color Amber = new Color(1,.51f,.07f);
        static readonly Color Coral = new Color(1,.29f,.19f);
        static readonly Color Blue = new Color(.07f,.45f,.83f);

        public void SetReduced(bool value)
        {
            if (Reduced == value) return;
            Reduced = value;
            SetVerticesDirty();
        }

        void Update()
        {
            if (!Application.isPlaying || Reduced || Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + 1f / 32f;
            seconds = Time.unscaledTime * swimSpeed;
            SetVerticesDirty();
        }

        Vector2 At(float x, float y) => new Vector2(bounds.xMin + x * bounds.width, bounds.yMin + y * bounds.height);

        void Point(Vector2 p, Color c) => mesh.AddVert(p, c * color, Vector2.zero);

        void Oval(Vector2 p, Vector2 axis, float length, float width, Color c, float alpha, bool fade = false)
        {
            int start = mesh.currentVertCount;
            c.a = alpha;
            Point(p, c);
            if (fade) c.a = 0;
            Vector2 side = Vector2.Perpendicular(axis);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8;
                Point(p + unit * (axis * (length * Mathf.Cos(a)) + side * (width * Mathf.Sin(a))), c);
                mesh.AddTriangle(start, start+1+i, start+1+(i+1)%16);
            }
        }

        // Perspective rings stay at the surface point where the disturbance began.
        void Ripple(Vector2 center, float age, float reach, float strength)
        {
            if (age <= 0 || age >= 1 || rippleStrength <= 0) return;
            float radius = (9 + reach * age) * unit;
            float opacity = rippleStrength * strength * Mathf.Sin(Mathf.PI * age);
            const int segments = 36;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (2 * Mathf.PI / segments);
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                var edge = center + new Vector2(x, .32f*y) * radius;
                var normal = new Vector2(.32f*x, y).normalized * (unit * 1.95f);
                Color highlight = Foam;
                highlight.a = opacity * (.25f + .75f*y*y);
                int k = mesh.currentVertCount;
                Point(edge-normal, highlight);
                Point(edge+normal, highlight);
                if (i == 0) continue;
                mesh.AddTriangle(k-2,k-1,k);
                mesh.AddTriangle(k,k-1,k+1);
            }
        }

        void Fish(float phase, float lane, float drift, float size, Color paint, bool left)
        {
            float t = seconds / 12f;
            float f = Mathf.Repeat(t + phase, 1);
            float a = (phase + t) * 4 * Mathf.PI;
            float dir = left ? -1 : 1;
            float x = Mathf.Lerp(-.12f,1.12f,left ? 1-f : f);
            Vector2 p = At(x,lane + drift * Mathf.Sin(a));
            Vector2 forward = new Vector2(dir * bounds.width * 1.24f, drift * 4 * Mathf.PI * bounds.height * Mathf.Cos(a)).normalized;
            Vector2 side = Vector2.Perpendicular(forward);
            float beat = 2 * Mathf.PI * (t * 18 + phase * 7);
            float s = size * fishSize;
            float scale = unit * s;
            if (!Reduced && size >= .85f)
            {
                float age = Mathf.Repeat(seconds / 1.5f + phase * 5, 1);
                float previous = f - age * 1.5f / 12;
                if (previous >= 0)
                {
                    float wakeX = Mathf.Lerp(-.12f,1.12f,left ? 1-previous : previous);
                    var wake = At(wakeX, lane + drift * Mathf.Sin(previous * 4 * Mathf.PI));
                    Ripple(wake - Vector2.right * (dir * 31 * scale), age, 66*s, .92f);
                }
            }
            var fin = Color.Lerp(paint, new Color(.06f,.24f,.48f),.37f);
            Oval(p + Vector2.down * scale * 10,forward,40*s,17*s,new Color(0,.28f,.41f),.32f,true);
            // The tail bends at the narrow end of the body. The paired fins paddle independently.
            Vector2 root = p - forward * (22 * scale);
            for (int i = -1; i <= 1; i+=2)
            {
                Vector2 tail = (-forward + side * (.48f*Mathf.Sin(beat) + i*.38f)).normalized;
                Oval(root + tail * (12*scale),tail,16*s,6*s,paint,.83f);
                Vector2 paddle = (-forward + side * (i*(.9f+.36f*Mathf.Cos(beat)))).normalized;
                Oval(p + side * (10*i*scale) + paddle * (5*scale),paddle,11*s,4.8f*s,fin,.72f);
            }
            Oval(p,forward,30*s,13*s,fin,.93f);
            Oval(p + forward*scale*3,forward,27*s,12*s,paint,.96f);
            Oval(p - forward*scale*8,side,12*s,4*s,Foam,.78f);
            Oval(p + forward*scale*7,side,11*s,3*s,Foam,.76f);
            Oval(p + Vector2.up*scale*5,forward,19*s,5*s,Color.white,.6f,true);
            for (int i=-1;i<=1;i+=2)
            {
                Vector2 eye = p + scale*(forward*20 + side*(i*6));
                Oval(eye,forward,2.6f*s,2.6f*s,new Color(.04f,.15f,.25f),1);
                Oval(eye+Vector2.up*scale,forward,s,s,Color.white,1);
            }
        }

        // Anchor the burst in open water, and let the bubbles drift up to it.
        void Bubbles(float x, float y, float phase, float reach, float period = 4)
        {
            float cycle = seconds / period + phase;
            float burst = Mathf.Repeat(cycle, 1) * 1.45f;
            var surface = At(x, y);
            Ripple(surface, burst, reach, 1.32f);
            Ripple(surface, burst - .23f, reach * .83f, .94f);
            for (int i=0; i<4; i++)
            {
                float f = Mathf.Repeat(cycle + i*.23f,1);
                float alpha = Mathf.Min(1, Mathf.Min(f,1-f)*6);
                float drift = .019f*Mathf.Sin(f*8+i+phase*6)*(1-f*f);
                Vector2 p = At(x + drift, y - .084f*(1-f));
                float r = (12 - i*2) * (.78f + .32f*f);
                Oval(p,Vector2.right,r,r,Foam,.86f*alpha);
                Oval(p,Vector2.right,r*.79f,r*.79f,new Color(.03f,.76f,.89f),.89f*alpha);
                Oval(p + new Vector2(-.32f,.4f)*r*unit,Vector2.right,r*.31f,r*.24f,Color.white,alpha);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            bounds = rectTransform.rect;
            unit = Mathf.Min(bounds.width, bounds.height*.62f)/1080;
            Fish(.43f,.089f,.019f,1.12f,Amber,false);
            Fish(.35f,.098f,.017f,.74f,Coral,false);
            Fish(.59f,.382f,.014f,1.08f,Blue,true);
            Fish(.52f,.394f,.018f,.78f,Amber,true);
            Fish(.15f,.576f,.013f,1f,Coral,false);
            Fish(.87f,.188f,.016f,.91f,Amber,true);
            if (!Reduced)
            {
                Bubbles(.056f,.692f,.27f,92);
                Bubbles(.945f,.675f,.71f,97,3);
                Bubbles(.25f,.578f,.52f,112);
                Bubbles(.768f,.578f,.03f,115,6);
                Bubbles(.048f,.466f,.88f,90,3);
                Bubbles(.949f,.478f,.39f,96);
                Bubbles(.488f,.377f,.19f,124);
                Bubbles(.951f,.357f,.81f,95,6);
                Bubbles(.061f,.328f,.46f,93);
                Bubbles(.19f,.184f,.11f,109,3);
                Bubbles(.79f,.187f,.61f,114);
                Bubbles(.46f,.071f,.32f,126,3);
                for(int i=0; i<18; i++)
                {
                    float f = Mathf.Repeat(seconds/3+i*.618f,1);
                    float alpha = Mathf.Sin(f*Mathf.PI);
                    var p = At(.055f + .89f*Mathf.Repeat(i*.38197f,1) + f*.03f, .11f + .625f*Mathf.Repeat(i*.729f,1));
                    Oval(p,Vector2.right,18+32*f,2.7f,Foam,.68f*alpha,true);
                    if(i%3==0) Oval(p,Vector2.up,9*alpha,2.8f,Color.white,alpha,true);
                }
            }
            mesh = null;
        }
    }
}
