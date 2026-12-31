using UnityEngine;

internal static class MemoryChecks
{
    internal static int Run()
    {
        int errors=0;
        void Check(bool ok,string label){
            if(!ok){errors++;Debug.LogError("[Memory] "+label);}
        }
        var m=ChatMemory.Load(null);
        ChatMemory.Change Change(string key,string value,int row=1,string op="set")=>
            new ChatMemory.Change{key=key,value=value,row=row,op=op,scope="shared"};
        bool Apply(ChatMemory.Batch batch,params ChatMemory.Change[] changes)=>
            m.ApplyAI(batch,"测试","本地情境",changes);
        m.Add("我喜欢芝麻糕","好");
        m.Add("假设我喜欢冰沙","好");
        m.Add("虚构故事临时舞台铜铃隧道","知道啦");
        var original=m.Pending("main",false);
        m.OpenTopic(null);
        string id=m.Current.id;
        m.Add("请叫我白砾","好呀");
        Check(Apply(original,Change("点心","芝麻糕"),Change("点心","冰沙",2),Change("地点","铜铃隧道",3),
              Change("名字","捏造"))&&m.Profile=="点心：芝麻糕","scope and evidence");
        Check(!Apply(original),"stale cursor");
        Check(Apply(m.Pending(id,false),Change("称呼","白砾")),"second topic");
        m.Add("你记得吗","芝麻糕");
        var stale=m.Pending(id,false);
        m.OpenTopic("main");
        m.Add("请忘记我喜欢的点心","好");
        Check(Apply(m.Pending("main",false),Change("点心","",1,"forget"))&&!m.Eligible(m.recent[0])&&
            !Apply(stale)&&m.Profile=="称呼：白砾","withdraw original and reject late result");
        m.OpenTopic(id);
        Check(!m.Eligible(m.recent[1]),"cross-topic echo");
        Check(m.DeleteTopic("main")&&m.Profile=="称呼：白砾","preserve unrelated topic");
        for(int i=0;i<9;i++)m.Add("第"+i+"轮","好");
        var first=m.Pending(id,false);
        Check(first.rows.Count==6&&Apply(first)&&m.Pending(id,false).rows.Count==3,"ordered backlog");
        Check(m.FactCount==1&&m.FactPage(0).Contains("请叫我白砾")&&m.ForgetFact(0)&&
            m.FactCount==0&&!m.Eligible(m.recent[0]),"individual withdrawal");
        m=ChatMemory.Load(null);
        m.Add("我最喜欢的颜色是海盐蓝","海盐蓝");
        Check(Apply(m.Pending("main",false),Change("颜色","海盐蓝")),"old color");
        m.OpenTopic(null);
        m.Add("更正，我喜欢松雾白","好");
        Check(Apply(m.Pending(m.Current.id,false),Change("颜色","松雾白"))&&m.Profile=="颜色：松雾白"&&
            m.DeleteTopic("main")&&m.Profile=="颜色：松雾白","correction survives deleting old source");
        var life=new PetLife{clock=PetLife.Now};
        // Legacy saves may contain a game in the daily event list. New sessions use MatchRecord.
        life.RememberDay("井字棋输了");
        life.Round(-1);
        var leaf=m.Pages(life)[0];
        const string plan="{\"quote\":\"松雾白\",\"events\":[2],\"mood\":\"我听到了贝壳的声音\"}";
        string diary=leaf.Compose(plan,true);
        Check(diary!=null&&diary.Contains("解锁")&&diary.Contains("井字棋输")&&!diary.Contains("听到")&&
              leaf.Compose(plan.Replace("松雾白","虚构"),true)==null,"grounded diary");
        m=ChatMemory.Load(null);
        m.Add("我爱红豆包","好");
        Check(Apply(m.Pending("main",false)),"unprofiled statement");
        m.Add("请忘记我的点心","好");
        Check(Apply(m.Pending("main",false),Change("点心","红豆包",1,"forget"))&&!m.Eligible(m.recent[0]),
            "withdraw transcript only");
        return errors;
    }
}
