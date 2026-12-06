// Advanced image recognition: compares screenshots with saved templates.
// You normally do not need to edit this file to change timers.
using OpenCvSharp;
using P=OpenCvSharp.Point;
using S=OpenCvSharp.Size;
record Hit(double Score,int X,int Y,int Size);
sealed class Recognition
{
    readonly Dictionary<int,Mat> icons=new();
    readonly List<Mat> messages=new();
    readonly List<(int n,float ratio,float[] a)> glyphs=new();
    readonly List<(int n,float[] a)> refresh=new();
    Hit? cached;
    Queue<int> pending=new();
    double lastFull=-100,lastWide=-100,lastSeen=-100;
    bool latched;
    public Recognition()
    {
        using var original=Cv2.ImRead(Path.Combine(AppContext.BaseDirectory,"Assets","crystal.png"));
        for(int s=22;s<=64;s++)
        {
            using var t=new Mat();
            Cv2.Resize(original,t,new S(s,s));
            icons[s]=new Mat(t,new Rect(0,0,s,(int)(s*.58))).Clone();
        }
        using var text=Cv2.ImRead(Path.Combine(AppContext.BaseDirectory,"Assets","flow_text.png"),ImreadModes.Grayscale);
        for(int i=11;i<=30;i++)
        {
            var t=new Mat();
            Cv2.Resize(text,t,new S(),i*.025,i*.025,InterpolationFlags.Area);
            messages.Add(t);
        }
        using var b=new BinaryReader(File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Assets","digits.bin")));
        int count=b.ReadInt32();
        for(int i=0;i<count;i++)
        {
            int n=b.ReadInt32();
            float r=b.ReadSingle();
            glyphs.Add((n,r,Read(b,432)));
        }
        count=b.ReadInt32();
        for(int i=0;i<count;i++)refresh.Add((b.ReadInt32(),Read(b,768)));
    }
    static float[] Read(BinaryReader b,int n)
    {
        var a=new float[n];
        for(int i=0;i<n;i++)a[i]=b.ReadSingle();
        return a;
    }
    public void Clear()
    {
        ClearBuffSearch();
        lastSeen=-100;
        latched=false;
    }
    public void ClearBuffSearch()
    {
        cached=null;
        pending.Clear();
        lastFull=lastWide=-100;
    }
    public Hit Find(Mat frame,double now)
    {
        Hit best=new(-1,0,0,0);
        void Probe(int s,Rect area)
        {
            var t=icons[s];
            if(area.Width<t.Width||area.Height<t.Height)return;
            using var roi=new Mat(frame,area);
            using var result=new Mat();
            Cv2.MatchTemplate(roi,t,result,TemplateMatchModes.CCoeffNormed);
            Cv2.MinMaxLoc(result,out _,out double score,out _,out P p);
            if(score>best.Score)best=new(score,p.X+area.X,p.Y+area.Y,s);
        }
        Hit Finish()
        {
            if(best.Score>.78)
            {
                cached=best;
                pending.Clear();
            }
            return best;
        }
        var whole=new Rect(0,0,frame.Width,frame.Height);
        int? wideSize = null;
        if (cached is Hit h)
        {
            int x = Math.Max(0, h.X - 80);
            int y = Math.Max(0, h.Y - 80);
            if (x < frame.Width && y < frame.Height)
            {
                Rect local = new Rect(x, y, Math.Min(frame.Width, h.X + h.Size + 84) - x,
                    Math.Min(frame.Height, h.Y + h.Size + 84) - y);
                Probe(h.Size, local);
                if (best.Score >= .85) return Finish();
                // A small HUD size change can be found cheaply near the old position.
                foreach (int offset in new int[] { -1, 1, -2, 2 })
                {
                    int size = h.Size + offset;
                    if (icons.ContainsKey(size)) Probe(size, local);
                }
                if (best.Score >= .85) return Finish();
            }
            // Buffs may move when other icons appear or expire.
            if (now - lastWide >= .5)
            {
                lastWide = now;
                wideSize = h.Size;
                Probe(h.Size, whole);
                if (best.Score >= .90) return Finish();
            }
            if (best.Score > .78) return Finish();
        }
        if (pending.Count == 0)
        {
            lastFull = now;
            // Start with the last known size, or the original 38px template.
            pending = new Queue<int>(icons.Keys.OrderBy(s => Math.Abs(s - (cached?.Size ?? 38))));
        }
        // Keep the existing six-wide-search budget, including the cached size.
        int budget = wideSize.HasValue ? 5 : 6;
        bool searchedBatch = pending.Count > 0;
        while (budget > 0 && pending.Count > 0)
        {
            int size = pending.Dequeue();
            if (size == wideSize) continue;
            Probe(size, whole);
            budget--;
            if (best.Score >= .97) return Finish();
        }
        if (searchedBatch && pending.Count == 0) lastFull = now;
        return Finish();
    }
    public bool Message(Mat frame,double now)
    {
        // Find thin strokes by their local contrast, not their colour.
        // Both light and dark letters are considered in every RGB channel.
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new S(5, 5));
        using var light = new Mat();
        using var dark = new Mat();
        using var contrast = new Mat();
        Cv2.MorphologyEx(frame, light, MorphTypes.TopHat, kernel);
        Cv2.MorphologyEx(frame, dark, MorphTypes.BlackHat, kernel);
        Cv2.Max(light, dark, contrast);
        using var blue = new Mat();
        using var green = new Mat();
        using var red = new Mat();
        Cv2.ExtractChannel(contrast, blue, 0);
        Cv2.ExtractChannel(contrast, green, 1);
        Cv2.ExtractChannel(contrast, red, 2);
        using var strongest = new Mat();
        Cv2.Max(blue, green, strongest);
        Cv2.Max(strongest, red, strongest);
        using var strokes = new Mat();
        Cv2.Threshold(strongest, strokes, 45, 255, ThresholdTypes.Binary);
        using var mask = new Mat();
        Cv2.Resize(strokes, mask, new S(), .5, .5, InterpolationFlags.Area);
        double best = 0;
        if (Cv2.CountNonZero(mask) >= 40)
        {
            foreach (Mat template in messages)
            {
                if (template.Width > mask.Width || template.Height > mask.Height)
                {
                    continue;
                }
                using var result = new Mat();
                // Mean-centred matching rejects busy backgrounds more effectively.
                Cv2.MatchTemplate(mask, template, result, TemplateMatchModes.CCoeffNormed);
                Cv2.MinMaxLoc(result, out _, out double score, out _, out P ignored);
                best = Math.Max(best, score);
            }
        }
        if(best>=.50)
        {
            lastSeen=now;
            if(!latched)
            {
                latched=true;
                return true;
            }
        }
        else if(now-lastSeen>=.65)latched=false;
        return false;
    }
    static float[] Resize(Mat a,int w,int h)
    {
        using var b=new Mat();
        Cv2.Resize(a,b,new S(w,h),0,0,InterpolationFlags.Linear);
        var v=new float[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)v[y*w+x]=b.At<float>(y,x);
        return v;
    }
    static double Loss(float[] a,float[] b)
    {
        double sum=0;
        for(int i=0;i<a.Length;i++)sum+=Math.Abs(a[i]-b[i]);
        return sum/a.Length;
    }
    public (int? normal,int? high) Digits(Mat icon)
    {
        int h=icon.Height,w=icon.Width;
        if(Math.Min(h,w)<20)return(null,null);
        int x0=(int)(w*.48),y0=(int)(h*.65),ww=w-2-x0,hh=h-2-y0;
        using var soft=new Mat(hh,ww,MatType.CV_32FC1);
        for(int y=0;y<hh;y++)for(int x=0;x<ww;x++)
        {
            var c=icon.At<Vec3b>(y+y0,x+x0);
            int lo=Math.Min(c.Item0,Math.Min(c.Item1,c.Item2)),hi=Math.Max(c.Item0,Math.Max(c.Item1,c.Item2));
            soft.Set(y,x,Math.Clamp((lo-85)/140f,0,1)*Math.Clamp((100-hi+lo)/60f,0,1));
        }
        var a=Resize(soft,32,24);
        var rr=refresh.Select(t=>(t.n,loss:Loss(t.a,a))).OrderBy(t=>t.loss).ToArray();
        int? high=rr[0].loss<.095&&rr[1].loss-rr[0].loss>.018?rr[0].n:null;
        var options=new List<(int n,double loss)>();
        foreach(int threshold in new[]
        {
            145,170,195
        })
        {
            using var mask=new Mat(hh,ww,MatType.CV_32FC1);
            var cols=new bool[ww];
            for(int y=0;y<hh;y++)for(int x=0;x<ww;x++)
            {
                var c=icon.At<Vec3b>(y+y0,x+x0);
                int lo=Math.Min(c.Item0,Math.Min(c.Item1,c.Item2)),hi=Math.Max(c.Item0,Math.Max(c.Item1,c.Item2));
                float v=lo>threshold&&hi-lo<65?1:0;
                mask.Set(y,x,v);
                if(v>0)cols[x]=true;
            }
            var runs=new List<(int l,int r)>();
            for(int x=0;x<ww;)
            {
                if(!cols[x])
                {
                    x++;
                    continue;
                }
                int l=x;
                while(x<ww&&cols[x])x++;
                runs.Add((l,x));
            }
            if(runs.Count<1||runs.Count>2||runs.Count==1&&runs[0].r-runs[0].l>hh*.85)continue;
            int n=0;
            double worst=0,margin=1;
            bool ok=true;
            foreach(var run in runs)
            {
                int top=hh,bottom=-1,count=0;
                for(int y=0;y<hh;y++)for(int x=run.l;x<run.r;x++)if(mask.At<float>(y,x)>0)
                {
                    top=Math.Min(top,y);
                    bottom=Math.Max(bottom,y);
                    count++;
                }
                if(count<4||bottom-top+1<4)
                {
                    ok=false;
                    break;
                }
                using var part=new Mat(mask,new Rect(run.l,top,run.r-run.l,bottom-top+1));
                var v=Resize(part,18,24);
                double ratio=part.Width/(double)part.Height;
                var scores=Enumerable.Repeat(double.PositiveInfinity,10).ToArray();
                foreach(var t in glyphs)scores[t.n]=Math.Min(scores[t.n],Loss(t.a,v)+.13*Math.Abs(t.ratio-ratio));
                var order=Enumerable.Range(0,10).OrderBy(i=>scores[i]).ToArray();
                if(runs.Count==2&&n==0&&order[0]==0)
                {
                    ok=false;
                    break;
                }
                n=n*10+order[0];
                worst=Math.Max(worst,scores[order[0]]);
                margin=Math.Min(margin,scores[order[1]]-scores[order[0]]);
            }
            if(ok&&n<=60&&worst<.23&&margin>.012)options.Add((n,worst));
        }
        return(options.Count==0?null:options.OrderBy(t=>t.loss+.045*options.Count(o=>o.n!=t.n)).First().n,high);
    }
}
