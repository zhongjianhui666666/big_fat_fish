using UnityEngine;
using System.Collections.Generic;

// Build the room once; bake static decorations to a single vertex-coloured mesh.
public static class Harbor
{
    public static Transform Build(Transform parent, Shader shader)
    {
        var items=new List<CombineInstance>();
        var colors=new List<Color32>();
        var meshes=new Dictionary<PrimitiveType,Mesh>();
        foreach(var type in new[]{PrimitiveType.Cube,PrimitiveType.Sphere,PrimitiveType.Cylinder})
        {
            var probe=GameObject.CreatePrimitive(type);
            meshes[type]=probe.GetComponent<MeshFilter>().sharedMesh;
            probe.SetActive(false);
            if(Application.isPlaying)Object.Destroy(probe);else Object.DestroyImmediate(probe);
        }
        Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        void Part(PrimitiveType t,string hex,Vector3 position,Vector3 size,Quaternion rotation)
        {
            var m=meshes[t];
            items.Add(new CombineInstance{mesh=m,transform=Matrix4x4.TRS(position,rotation,size)});
            var c=(Color32)ColorOf(hex);
            for(int i=0;i<m.vertexCount;i++) colors.Add(c);
        }
        void Box(string c,float x,float y,float z,float w,float h,float d,float tilt=0)
            =>Part(PrimitiveType.Cube,c,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,tilt));
        void Ball(string c,float x,float y,float z,float w,float h,float d,float tilt=0)
            =>Part(PrimitiveType.Sphere,c,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,tilt));
        void Disk(string c,float y,float w,float depth,float thick=.003f)
            =>Part(PrimitiveType.Cylinder,c,new Vector3(0,y-thick*.5f,0),new Vector3(w,thick*.5f,depth),Quaternion.identity);
        void Port(string c,float z,float diameter)
            =>Part(PrimitiveType.Cylinder,c,new Vector3(0,1.028f,z),new Vector3(diameter,.008f,diameter),Quaternion.Euler(90,0,0));

        // Painted wall, wainscot and honey-coloured floor.
        Box("FCEFD9",0,1,1.18f,6,3,.08f);
        for(int i=-12;i<=12;i++)
        {
            Box(i%2==0?"C0E0E4":"C8E6E7",i*.14f,.21f,1.11f,.138f,.42f,.055f);
            Box(i%2==0?"FFE0B5":"FAD6A9",0,-.033f,i*.22f,6,.04f,.217f);
            Box("E4B789",i%2==0?.35f:-.31f,-.0129f,i*.22f,.003f,.0001f,.22f);
        }
        Box("DEB689",0,-.045f,0,6,.05f,6);
        Box("7FB8C8",0,.414f,1.065f,6,.05f,.05f);
        Box("FFFEF2",0,.449f,1.055f,6,.04f,.08f);
        Box("FDF7E7",0,.025f,1.048f,6,.07f,.1f);

        // Round cabin window, brass rivets, sky, sea and clouds.
        Port("D6B995",1.112f,.558f);
        Port("5794AE",1.09f,.545f);
        Port("87C6D5",1.07f,.514f);
        Port("FFFEF3",1.05f,.455f);
        Port("95DFF6",1.032f,.426f);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            Ball("FFE0A2",.242f*Mathf.Cos(a),1.028f+.242f*Mathf.Sin(a),1.044f,.018f,.018f,.016f);
        }
        Ball("FFE49C",.096f,1.114f,1.009f,.089f,.089f,.015f);
        void Cloud(float x,float y,float size)
        {
            Ball("FFFEFA",x,y,1.001f,.15f*size,.038f*size,.01f);
            Ball("FFFEFA",x-.015f*size,y+.019f*size,1,.07f*size,.057f*size,.01f);
            Ball("FFFEFA",x+.021f*size,y+.014f*size,1,.052f*size,.038f*size,.01f);
        }
        Cloud(-.095f,1.069f,1);
        Cloud(.098f,1.034f,.8f);
        void Sea(float y,float z,string color)
        {
            const int steps=48;
            var v=new Vector3[(steps+1)*2];
            var n=new Vector3[v.Length];
            var indices=new int[steps*6];
            float span=Mathf.Sqrt(.212f*.212f-(1.028f-y)*(1.028f-y));
            for(int i=0;i<=steps;i++)
            {
                float x=span*(2f*i/steps-1);
                int k=2*i;
                v[k]=new Vector3(x,1.028f-Mathf.Sqrt(.212f*.212f-x*x),z);
                v[k+1]=new Vector3(x,y+.007f*Mathf.Sin(x*39+10*y)*Mathf.Sin(i*Mathf.PI/steps),z);
                n[k]=n[k+1]=Vector3.back;
                if(i==steps)break;
                int j=i*6;
                indices[j]=k;indices[j+1]=k+1;indices[j+2]=k+2;
                indices[j+3]=k+2;indices[j+4]=k+1;indices[j+5]=k+3;
            }
            var water=new Mesh{vertices=v,triangles=indices,normals=n};
            items.Add(new CombineInstance{mesh=water,transform=Matrix4x4.identity});
            for(int i=0;i<v.Length;i++)colors.Add(ColorOf(color));
        }
        Sea(1.007f,1.013f,"55B9D6");
        Sea(.949f,.999f,"77D4E0");
        Box("D9FCFB",-.089f,.961f,.981f,.062f,.005f,.006f);
        Box("D9FCFB",.052f,.99f,.981f,.084f,.006f,.006f);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*.384f,y=side==1?.919f:1.032f;
            Box("DCA670",x,(1.55f+y)/2,1.042f,.004f,1.55f-y,.005f);
            Ball("F19C79",x,y+.103f,1.039f,.027f,.027f,.027f);
            // Five round-tipped rays.
            for(int j=0;j<5;j++)
            {
                float a=j*72*Mathf.Deg2Rad;
                Ball("FFC766",x-Mathf.Sin(a)*.024f,y+Mathf.Cos(a)*.024f,1.03f,.042f,.079f,.031f,j*72);
            }
        }

        // Reading corner and plant.
        for(int i=0;i<3;i++)
        {
            float x=.448f+.011f*i,y=.021f+i*.069f;
            string c=new[]{"659CB6","EF967E","F8BC58"}[i];
            Box(c,x,y,.54f,.258f,.065f,.23f);
            Box("FFF2D8",x-.006f,y,.42f,.226f,.04f,.024f);
            Box(c,x-.118f,y,.417f,.018f,.059f,.035f);
        }
        Ball("EB9574",-.44f,.106f,.45f,.249f,.235f,.229f);
        Ball("FFC0A0",-.44f,.188f,.45f,.28f,.054f,.251f);
        for(int i=-2;i<=2;i++)
            Ball(i%2==0?"67B6A3":"96CE90",-.44f+.043f*i,.345f-.044f*Mathf.Abs(i),.45f-.018f*i,.096f,.322f,.081f,-30*i);

        // Woven round rug. All horizontal surfaces stay under the foot plane.
        Disk("DDB68D",-.01f,1.32f,1.84f);
        Disk("FFF9E7",-.008f,1.29f,1.81f);
        Disk("69B5CC",-.006f,1.23f,1.74f);
        Disk("B5E5E7",-.004f,1.17f,1.67f);
        Disk("91D1DB",-.002f,1.12f,1.61f);
        var room=new GameObject("Cabin");
        room.transform.SetParent(parent,false);
        var combined=new Mesh{name="Cabin geometry",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        combined.CombineMeshes(items.ToArray());
        combined.SetColors(colors);
        combined.UploadMeshData(true);
        room.AddComponent<MeshFilter>().sharedMesh=combined;
        var mat=new Material(shader);
        mat.SetFloat("_Shade",.16f);
        mat.EnableKeyword("CABIN_COLOR");
        room.AddComponent<MeshRenderer>().sharedMaterial=mat;
        var shadow=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        if(shadow.TryGetComponent<Collider>(out var collider))collider.enabled=false;
        shadow.name="Contact shadow";
        shadow.transform.SetParent(parent,false);
        shadow.transform.localScale=new Vector3(.51f,.002f,.34f);
        var sm=new Material(shader){color=ColorOf("73B8C8")};
        sm.SetFloat("_Shade",0);
        shadow.GetComponent<Renderer>().sharedMaterial=sm;
        return shadow.transform;
    }
}
