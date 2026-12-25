namespace LumaDesk;

public static class Rotation
{
    public static Entry? Advance(Playlist list,DateTime now,int direction=1,Random? random=null)
    {
        random??=Random.Shared;
        int n=list.Items.Count;
        if(n==0)return null;
        if(list.Order=="Shuffle"){
            list.Bag.RemoveAll(i=>i<0||i>=n);
            if(list.Bag.Count==0){
                if(!list.Repeat && list.Index>=0)return null;
                list.Bag=Enumerable.Range(0,n).ToList();
                random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list.Bag));
                if(n>1&&list.Bag[0]==list.Index)(list.Bag[0],list.Bag[1])=(list.Bag[1],list.Bag[0]);
            }
            list.Index=list.Bag[0];list.Bag.RemoveAt(0);
        }
        else if(list.Order=="Random"){
            if(!list.Repeat && list.Bag.Count>=n)return null;
            list.Index=random.Next(n);
            if(!list.Repeat)list.Bag.Add(list.Index);
        }
        else {
            int next=list.Index+direction;
            if(next>=n&&!list.Repeat)return null;
            list.Index=(next+n)%n;
        }
        Entry current=list.Items[list.Index];
        list.Next=now.AddSeconds(Math.Clamp(current.Seconds,5,604800));
        return current;
    }

    // Approximate solar declination and equation of time, for local civil dates.
    public static TimeOnly? Solar(DateTime day,double latitude,double longitude,bool sunrise,TimeSpan offset)
    {
        double r=Math.PI/180,angle=2*Math.PI*(day.DayOfYear-1)/365;
        double declination=.006918-.399912*Math.Cos(angle)+.070257*Math.Sin(angle)
            -.006758*Math.Cos(2*angle)+.000907*Math.Sin(2*angle)-.002697*Math.Cos(3*angle)+.00148*Math.Sin(3*angle);
        double e=229.18*(.000075+.001868*Math.Cos(angle)-.032077*Math.Sin(angle)-.014615*Math.Cos(2*angle)-.040849*Math.Sin(2*angle));
        double cos=Math.Cos(90.833*r)/(Math.Cos(latitude*r)*Math.Cos(declination))-Math.Tan(latitude*r)*Math.Tan(declination);
        if(Math.Abs(cos)>1)return null;
        double local=720-4*longitude-e+offset.TotalMinutes+(sunrise?-4:4)*Math.Acos(cos)/r;
        return TimeOnly.MinValue.AddMinutes(Math.Round(local));
    }
    public static Rule? Current(IEnumerable<Rule> rules,DateTime now,bool light)
    {
        Rule? chosen=null;
        DateTime latest=DateTime.MinValue;
        foreach(var rule in rules){
            if(rule.Type is "Light" or "Dark"){
                if(light==(rule.Type=="Light"))return rule;
                continue;
            }
            foreach(var day in new[]{now.Date.AddDays(-1),now.Date}){
                TimeOnly? at=rule.Type is "Sunrise" or "Sunset"
                    ?Solar(day,rule.Latitude,rule.Longitude,rule.Type=="Sunrise",TimeZoneInfo.Local.GetUtcOffset(day.AddHours(12)))
                    :TimeOnly.TryParseExact(rule.Time,"HH:mm",out var clock)?clock:null;
                if(at==null)continue;
                DateTime stamp=day+at.Value.ToTimeSpan();
                if(stamp<=now&&stamp>=latest){latest=stamp;chosen=rule;}
            }
        }
        return chosen;
    }
}
