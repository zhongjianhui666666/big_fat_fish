using UnityEngine;
using System.Collections.Generic;

// Rounded furniture and small props share one vertex-coloured material.
// Each movable group is a single mesh, independent of its ornament count.
public sealed class CabinMesh
{
    readonly Material mat;
    readonly List<Vector3> v=new List<Vector3>(), n=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> idx=new List<int>();
    readonly Dictionary<string,Color32> palette=new Dictionary<string,Color32>();
    public CabinMesh(Shader shader){mat=new Material(shader);}
    Color32 ColorOf(string hex)
    {
        if(palette.TryGetValue(hex,out var c))return c;
        var prefix=hex[0];
        if(!ColorUtility.TryParseHtmlString("#"+hex.TrimStart('!','~'),out var raw))throw new System.Exception(hex);
        c=raw;
        c.a=(byte)(prefix=='!'?22:prefix=='~'?170:255);
        palette.Add(hex,c);
        return c;
    }
    void Add(Vector3 p,Vector3 normal,Color32 c){v.Add(p);n.Add(normal);colors.Add(c);}
    void Quad(int a,int b,int c,int d)
    {
        idx.Add(a);idx.Add(b);idx.Add(c);
        idx.Add(c);idx.Add(b);idx.Add(d);
    }
    public void Box(string color,float x,float y,float z,float w,float h,float depth,float r=.01f,float roll=0,float pitch=0,float yaw=0)
    {
        var tint=ColorOf(color);
        var center=new Vector3(x,y,z);
        var rot=Quaternion.Euler(pitch,yaw,roll);
        var half=new Vector3(w,h,depth)*.5f;
        r=Mathf.Min(r,Mathf.Min(half.x,Mathf.Min(half.y,half.z))*.98f);
        int last=r<.003f?1:r<.018f?3:5;
        float Coord(int i,float m)
        {
            if(i==0)return -m;
            if(i==last)return m;
            float f=last==3?1:(i==1||i==4?.42f:1);
            return (i*2<last?-1:1)*(m-r*f);
        }
        for(int axis=0;axis<3;axis++)
        for(int s=-1;s<=1;s+=2)
        {
            int u=(axis+1)%3,t=(axis+2)%3;
            for(int j=0;j<=last;j++)
            for(int i=0;i<=last;i++)
            {
                Vector3 p=Vector3.zero;
                p[axis]=half[axis]*s;p[u]=Coord(i,half[u])*s;p[t]=Coord(j,half[t]);
                Vector3 normal=Vector3.zero;normal[axis]=s;
                if(last!=1)
                {
                    var ext=half-Vector3.one*r;
                    var inside=Vector3.Min(ext,Vector3.Max(-ext,p));
                    normal=(p-inside).normalized;
                    p=inside+normal*r;
                }
                int k=v.Count;
                Add(center+rot*p,rot*normal,tint);
                if(i>0&&j>0)Quad(k-last-2,k-last-1,k-1,k);
            }
        }
    }
    public void Ball(string c,float x,float y,float z,float w,float h,float depth,float tilt=0,float pitch=0)
    {
        var tint=ColorOf(c);
        var center=new Vector3(x,y,z);
        var rot=Quaternion.Euler(pitch,0,tilt);
        var size=new Vector3(w,h,depth)*.5f;
        int seg=Mathf.Max(w,depth)>.45f?48:16;
        int rings=seg/2;
        for(int j=0;j<=rings;j++)
        for(int i=0;i<=seg;i++)
        {
            float a=i*2*Mathf.PI/seg,b=(j/(float)rings-.5f)*Mathf.PI;
            var p=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Sin(a)*Mathf.Cos(b));
            int k=v.Count;
            Add(center+rot*Vector3.Scale(size,p),rot*new Vector3(p.x/w,p.y/h,p.z/depth).normalized,tint);
            if(i>0&&j>0)Quad(k-seg-2,k-seg-1,k-1,k);
        }
    }
    public void Star(string c,float x,float y,float z,float radius,float rot=0)
    {
        for(int i=0;i<5;i++)
        {
            float d=rot+i*72,a=d*Mathf.Deg2Rad;
            Ball(c,x-Mathf.Sin(a)*radius*.4f,y+Mathf.Cos(a)*radius*.4f,z,radius*.64f,radius*1.18f,radius*.38f,d);
        }
    }
    public void Line(string c,float x,float y,float z,float x2,float y2,float size)
    {
        Box(c,(x+x2)/2,(y+y2)/2,z,Vector2.Distance(new Vector2(x,y),new Vector2(x2,y2))+.0005f,size,size,0,Mathf.Atan2(y2-y,x2-x)*Mathf.Rad2Deg);
    }
    public void RiceBowl()
    {
        // A turned porcelain profile, with an indigo foot and a thin gilt rim.
        float[] radii={0,.054f,.054f,.062f,.092f,.119f,.135f,.141f,.143f,.142f,.137f,.133f,.126f,0};
        float[] heights={-.092f,-.092f,-.077f,-.073f,-.059f,-.035f,-.005f,.023f,.029f,.033f,.036f,.033f,.011f,-.062f};
        const int sides=48;
        for(int j=1;j<radii.Length;j++)
        for(int i=0;i<=sides;i++)
        {
            float angle=i*2*Mathf.PI/sides;
            var axis=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
            Vector3 normal=(axis*(heights[j]-heights[j-1])+Vector3.up*(radii[j-1]-radii[j])).normalized;
            string color=j<=2?"446AAF":j==8?"7199D8":j==9?"E7AA57":"FFF9EC";
            for(int k=j-1;k<=j;k++)Add(axis*radii[k]+Vector3.up*heights[k],normal,ColorOf(color));
            int end=v.Count;
            if(i>0)Quad(end-4,end-2,end-3,end-1);
        }
        Ball("~FFF4DC",0,.035f,0,.264f,.111f,.264f);
        // Rice grains on a shallow dome, spread with a golden angle.
        for(int i=0;i<106;i++){
            float r=Mathf.Sqrt((i+.5f)/106)*.125f,a=i*2.39996f;
            float y=.035f+.056f*Mathf.Sqrt(1-r*r/.0174f);
            Ball(i%3==1?"~FFECD1":"~FFFBF1",Mathf.Sin(a)*r,y,Mathf.Cos(a)*r,.019f,.01f,.012f,i%5*13,i%7*23);
        }
        Pendant("5984CC",0,-.016f,-.134f,.022f);
        for(int i=-1;i<=1;i+=2)Ball("~78ADE0",i*.041f,-.014f,-.126f,.012f,.012f,.009f);
    }
    public void Shade(float x,float y,float z)
    {
        for(int j=0;j<2;j++)
        for(int i=0;i<=40;i++)
        {
            float a=i*Mathf.PI/20;
            var radial=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
            var dir=Quaternion.Euler(0,i%2==0?-16:16,0)*radial;
            float r=(j==0?.127f:.077f)+(i%2==0?.007f:0);
            int k=v.Count;
            Add(new Vector3(x,y+.163f*j,z)+radial*r,(dir+.29f*Vector3.up).normalized,
                ColorOf(i%2==0?"FFE8A3":"F8B05B"));
            if(i>0&&j>0)Quad(k-42,k-41,k-1,k);
        }
        Ball("DF814A",x,y,z,.273f,.021f,.273f);
        Ball("FFF7CB",x,y+.163f,z,.172f,.018f,.172f);
        Ball("FCBE61",x,y+.18f,z,.045f,.041f,.045f);
    }
    // Filled five-point stars, with rounded buttons at the tips.
    public void Pendant(string c,float x,float y,float z,float r,float tilt=0)
    {
        int center=v.Count;
        var tint=ColorOf(c);
        Add(new Vector3(x,y,z-.23f*r),Vector3.back,tint);
        for(int i=0;i<=10;i++)
        {
            float a=(tilt+i*36)*Mathf.Deg2Rad;
            var spoke=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
            Add(new Vector3(x,y,z)+spoke*r*(i%2==0?1:.54f),(Vector3.back+.46f*spoke).normalized,tint);
            if(i==0)continue;
            idx.Add(center);idx.Add(center+i);idx.Add(center+i+1);
        }
    }
    // A printed surface gets its own UVs. Grid order runs left to right, top to bottom.
    public Transform Print(Transform parent,string name,string art,int cols,int rows,
        System.Func<float,float,Vector3> point,bool luminous=false)
    {
        for(int j=0;j<=rows;j++)
        for(int i=0;i<=cols;i++)
        {
            float x=(float)i/cols,y=(float)j/rows;
            Vector3 dx=point(x+.001f,y)-point(x-.001f,y);
            Vector3 dy=point(x,y+.001f)-point(x,y-.001f);
            int k=v.Count;
            Add(point(x,y),Vector3.Cross(dx.normalized,dy.normalized).normalized,ColorOf("~FFFFFF"));
            uv.Add(new Vector2(x,1-y));
            if(i>0&&j>0)Quad(k-cols-2,k-cols-1,k-1,k);
        }
        return Printed(parent,name,art,luminous);
    }
    public Transform Disk(Transform parent,string name,string art,Vector3 center,float rx,float ry,bool upright)
    {
        for(int i=-1;i<=96;i++)
        {
            float a=i*Mathf.PI/48;
            float x=i<0?0:Mathf.Cos(a),y=i<0?0:Mathf.Sin(a);
            Vector3 up=upright?Vector3.up:Vector3.forward;
            Add(center+Vector3.right*(rx*x)+up*(ry*y),upright?Vector3.back:Vector3.up,ColorOf("~FFFFFF"));
            uv.Add(new Vector2(.5f+.5f*x,.5f+.5f*y));
            if(i>0){idx.Add(0);idx.Add(i+1);idx.Add(i);}
        }
        return Printed(parent,name,art,upright);
    }
    Transform Printed(Transform parent,string name,string art,bool luminous)
    {
        Material printed=new Material(mat);
        var map=Resources.Load<Texture2D>("Harbor/"+art);
        map.wrapMode=TextureWrapMode.Clamp;
        printed.SetTexture("_MainTex",map);
        printed.SetFloat("_Luminous",luminous?1:0);
        return Group(parent,name,printed);
    }
    public Transform Group(Transform parent,string name,Material material=null)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        var m=new Mesh{name=name};
        if(v.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v);m.SetNormals(n);m.SetColors(colors);m.SetTriangles(idx,0);
        if(uv.Count!=0){m.SetUVs(0,uv);uv.Clear();}
        m.UploadMeshData(true);
        go.AddComponent<MeshFilter>().sharedMesh=m;
        go.AddComponent<MeshRenderer>().sharedMaterial=material?material:mat;
        v.Clear();n.Clear();colors.Clear();idx.Clear();
        return go.transform;
    }
}
