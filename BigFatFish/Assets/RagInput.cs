using System.Collections.Generic;
using UnityEngine;

// Each finger owns its original lane until release. Multiple fingers may own one lane.
public sealed class RagInput
{
    struct Edge { public int id,lane; public float age; }
    readonly List<Edge> pending=new List<Edge>(32);
    readonly Dictionary<int,int> fingers=new Dictionary<int,int>(12);
    public readonly int[] Counts=new int[4];
    public int LastDelay,Presses,Cancels;
    float cursor=float.NegativeInfinity;

    // Negative lane releases one finger. Negative id cancels all touch contacts.
    public void Add(int id,int lane,float age=0)
    {
        pending.Add(new Edge{id=id,lane=lane,age=age});
    }
    public void Reset()
    {
        pending.Clear();fingers.Clear();
        System.Array.Clear(Counts,0,4);
        cursor=float.NegativeInfinity;
        LastDelay=Presses=Cancels=0;
    }
    public void Advance(RagRound round,float now,bool[] down,float resumeUntil=-1)
    {
        foreach(var edge in pending){
            float at=Mathf.Clamp(now-edge.age,cursor,now);
            cursor=at;
            round.Tick(at);
            if(edge.id<0){
                Cancels++;
                fingers.Clear();
                for(int i=0;i<4;i++){
                    if(Counts[i]>0)round.Release(i,at);
                    Counts[i]=0;
                }
            }else if(edge.lane>=0){
                if(fingers.ContainsKey(edge.id))continue;
                fingers.Add(edge.id,edge.lane);
                Counts[edge.lane]++;
                LastDelay=Mathf.RoundToInt(edge.age*1000);
                Presses++;
                round.Press(edge.lane,at);
            }else if(fingers.TryGetValue(edge.id,out int lane)){
                fingers.Remove(edge.id);
                if(--Counts[lane]==0)round.Release(lane,at);
            }
        }
        pending.Clear();
        cursor=now;
        round.Tick(now);
        for(int lane=0;lane<4;lane++){
            down[lane]=Counts[lane]>0;
            if(!down[lane]&&round.Holding(lane)&&now>resumeUntil)round.Release(lane,now);
        }
    }
}
