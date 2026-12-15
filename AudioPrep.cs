static class AudioPrep {
    // 16 kHz PCM16. Discard clicks, preserve quiet syllables around the active region.
    public static float[] Prepare(byte[] pcm){
        const int frame=320;
        int n=pcm.Length/2;
        if(n<3200)return [];
        float[] signal=new float[n];
        float previous=0, filtered=0, peak=0;
        double[] rms=new double[(n+frame-1)/frame];
        for(int i=0;i<n;i++){
            float x=BitConverter.ToInt16(pcm,i*2)/32768f;
            filtered=.98f*filtered+x-previous; previous=x;
            signal[i]=filtered;
            rms[i/frame]+=filtered*filtered;
            peak=Math.Max(peak,Math.Abs(filtered));
        }
        if(peak<.003)return [];
        for(int j=0;j<rms.Length;j++)rms[j]=Math.Sqrt(rms[j]/frame);
        double gate=Math.Max(.0009,rms.Max()*.035);
        if(rms.Count(x=>x>=gate)<5)return [];
        int start=Math.Max(0,Array.FindIndex(rms,x=>x>=gate)*frame-3200);
        int end=Math.Min(n,(Array.FindLastIndex(rms,x=>x>=gate)+1)*frame+4000);
        var result=new float[end-start+6400];
        float gain=Math.Clamp(.76f/peak,.8f,14f);
        for(int i=start;i<end;i++)result[1280+i-start]=Math.Clamp(signal[i]*gain,-1f,1f);
        return result;
    }
}
