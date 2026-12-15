using UnityEngine;
using System.Collections.Generic;

// This FBX uses centimetres with Z up in mesh space. Derive expression controls at
// import time so phones never have to read back or duplicate the skinned mesh.
static class FishExpressions
{
    public static void Build(Mesh mesh)
    {
        if(mesh.GetBlendShapeIndex("laugh")>=0)return;
        Vector3[] src=mesh.vertices;
        Vector3[] delta=new Vector3[src.Length],normal=new Vector3[src.Length],tangent=new Vector3[src.Length];
        // Position on the original skin is stable when the head turns and cheeks deform.
        var uv=new List<Vector2>(src.Length);
        foreach(var p in src)uv.Add(new Vector2(p.x*100,p.y<-.00065f?p.z*100:0));
        mesh.SetUVs(1,uv);
        void Shape(string name,string basis,float wide=1,float tall=1,float corners=0)
        {
            int index=mesh.GetBlendShapeIndex(basis);
            if(index<0)throw new System.InvalidOperationException("Missing fish expression "+basis);
            mesh.GetBlendShapeFrameVertices(index,0,delta,normal,tangent);
            for(int i=0;i<src.Length;i++){
                Vector3 p=src[i]*100;
                float region=Mathf.Clamp01((.065f-Mathf.Abs(p.x))/.021f)*Mathf.Clamp01((.518f-p.z)/.013f)
                    *Mathf.Clamp01((p.z-.435f)/.018f)*Mathf.Clamp01((-.067f-p.y)/.02f);
                float amount=name=="happyEyes"?1-region:region;
                if(region>0&&name!="happyEyes"){
                    Vector3 newP=p+100*delta[i];
                    float x=Mathf.Clamp(newP.x/.026f,-1,1);
                    float s=Mathf.Clamp01((.059f-Mathf.Abs(p.x))/.027f);
                    delta[i].x+=.01f*s*newP.x*(wide-1);
                    delta[i].z+=.01f*s*((newP.z-.481f)*(tall-1)+x*x*corners);
                }
                delta[i]*=amount;normal[i]*=amount;tangent[i]*=amount;
            }
            mesh.AddBlendShapeFrame(name,100,delta,normal,tangent);
        }
        Shape("happyEyes","happy");
        Shape("smirk","relaxed");
        Shape("grin","ee",1.29f,1.28f,.004f);
        Shape("laugh","happy",1.09f,1.27f,.003f);
        Shape("pout","sad",1.28f,1.02f,-.002f);
        Shape("surprised","oh",1.1f,1.18f);
    }
}
