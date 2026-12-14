using UnityEngine;
public sealed class FloraChannelProfile : ScriptableObject
{
    [System.Serializable] public sealed class Channel
    {
        public bool enabled = true;
        [Range(0,24)] public float gain = 5f;
        [Range(0,4)] public float sensitivity = 1f;
        [Range(0,0.95f)] public float threshold = .022f;
        [Range(0,3)] public float responseIntensity = 1f;
        [Range(.001f,1)] public float attackSeconds = .045f;
        [Range(.001f,2)] public float releaseSeconds = .19f;
        [Range(0,1)] public float smoothingSeconds = .04f;
        [Range(0,1)] public float minimum = 0f;
        [Range(0,1)] public float maximum = 1f;
        [Range(.1f,4)] public float responseExponent = .86f;
        public bool invert;
        [Range(14,11800)] public float fromHz = 20;
        [Range(14,11800)] public float toHz = 60;
        [Range(.01f,1)] public float cooldownSeconds = .165f;
        [Range(.01f,1)] public float decaySeconds = .115f;
    }
    public static readonly string[] Labels = { "Sub Bass","Bass","Low Mid","Mid","High Mid","High","Treble","Kick","Snare","Hi-Hat","Volume","Beat" };
    public Channel[] channels;


    public void Defaults()
    {
        float[] low  = { 20,60,250,500,2000,4000,8000,40,250,5100,0,0 };
        float[] high = { 60,250,500,2000,4000,8000,11800,155,2200,11000,0,0 };
        channels = new Channel[12];
        for (int i = 0; i < 12; i++)
        {
            var c = channels[i] = new Channel();
            c.fromHz = low[i]; c.toHz = high[i];
            if (i >= 7 && i != 10)
            {
                c.attackSeconds = .008f; c.releaseSeconds = .035f; c.threshold = .07f;
                c.smoothingSeconds = .013f; c.cooldownSeconds = i == 9 ? .065f : .165f;
            }
            if (i >= 10) c.gain = 1.65f;
        }
    }
}
