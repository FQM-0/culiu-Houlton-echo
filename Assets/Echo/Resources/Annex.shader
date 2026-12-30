Shader "Echo/Annex"
{
    Properties
    {
        _Grain ("Grain", 2D) = "gray" {}
        _Tint ("Albedo", Color) = (1,1,1,1)
        _Kind ("Finish", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Kind;
            CBUFFER_END
            float _EchoTorch;
            float _EchoReduced;
            struct Surface { float4 clip:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; };
            Surface vert(float3 pos:POSITION,float3 normal:NORMAL)
            {
                Surface o;
                o.p=TransformObjectToWorld(pos);
                o.n=TransformObjectToWorldNormal(normal);
                o.clip=TransformWorldToHClip(o.p);
                return o;
            }
            float noise(float2 uv, float frequency)
            {
                return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*frequency/512).r-.5;
            }
            float grid(float2 uv,float width)
            {
                float2 edge=abs(frac(uv+.5)-.5);
                float2 aa=max(.0001,fwidth(uv));
                float2 masks=1-smoothstep(width-aa*.5,width+aa*.5,edge);
                masks*=1-smoothstep(.18,.62,aa);
                return max(masks.x,masks.y);
            }
            float hash21(float2 p)
            {
                p=frac(p*float2(123.34,456.21));
                p+=dot(p,p+45.32);
                return frac(p.x*p.y);
            }
            // A handful of rooms carry a faint fluorescent shimmer. Reduced intensity disables it.
            float flicker(float2 room)
            {
                float r=hash21(room+7.0);
                float shimmer=.988+.012*sin(_Time.y*(5.0+r*4.0)+r*40.0);
                float tick=floor(_Time.y*13.0+r*9.0);
                float dip=step(.972,hash21(float2(tick,r)))*step(.86,r);
                return lerp(shimmer*(1.0-dip*.42),1.0,_EchoReduced);
            }
            half4 frag(Surface i):SV_Target
            {
                float3 p=i.p;
                float3 n=normalize(i.n);
                float2 uv=abs(n.y)>.6?p.xz:(abs(n.z)>.6?p.xy:p.zy);
                // Match the texture phase across identical eight-metre corridor bays.
                bool arcade=abs(p.x)>4 && abs(p.x)<44 && abs(p.z)<11;
                if(arcade && abs(n.x)<.6) uv.x=frac(p.x/8)*8;
                float grain=noise(uv,360);
                float dirt=noise(uv,1.8)*.5+noise(uv,7)*.29+noise(uv,31)*.18+grain*.19;
                float3 base=_Tint.rgb;
                int kind=(int)_Kind;
                float2 cell=abs(frac(p.xz/8+.5)-.5)*8;
                float2 fixture=abs(cell-4)-2;
                float falloff=dot(fixture,fixture);
                float height=saturate(p.y/3);
                float roomFlicker=arcade ? 1 : flicker(floor(p.xz/8));
                // Four ceiling fixtures per office bay, each casting an equal pool of light.
                float3 light=float3(.82,.97,.76)*(.36+.58*exp(-falloff*.40)+.14*height)*roomFlicker;
                float joints=min(abs(p.y),abs(3-p.y));

                float3 eye=float3(_WorldSpaceCameraPos.x,_WorldSpaceCameraPos.y,_WorldSpaceCameraPos.z);
                float3 delta=p-eye;
                float distanceToEye=length(delta);
                float haze=1-exp(-.00065*distanceToEye*distanceToEye);
                float3 hazeColor=float3(.108,.149,.145);

                if(kind==4) // louvered light and phosphor accents
                {
                    float3 glow=base*(1.42+.36*roomFlicker)+float3(.08,.10,.07)*roomFlicker;
                    return half4(lerp(glow,hazeColor,haze*.6),1);
                }

                if(kind==1) // worn pile
                {
                    base*=1+dirt*.95+grain*.48+noise(uv*float2(1,3),73)*.26;
                    float stains=smoothstep(.42,.78,noise(uv*float2(.8,1.1),3)+.22*noise(uv,11));
                    base=lerp(base,base*float3(.58,.60,.52),stains*.55);
                    base*=1-.12*smoothstep(1.6,4.6,length(cell-4));
                    light*=.58+.42*smoothstep(0,.78,min(4-cell.x,4-cell.y));
                }
                else if(kind==2) // wall paint
                {
                    float lateral=abs(n.x)>.5?cell.y:cell.x;
                    light*=.72+.58*exp(-pow(abs(lateral-4),2)*.26);
                    light*=.46+.54*smoothstep(0,.42,joints);
                    light*=.65+.35*smoothstep(0,.56,4-lateral);
                    float streak=noise(float2(p.x+p.z,p.y*.4),11);
                    float scuff=smoothstep(1.15,.05,p.y);
                    float patch=smoothstep(.48,.72,noise(uv*1.4,4)+.2*streak);
                    base*=1+grain*.22+dirt*.22+streak*.12*(1-height);
                    base=lerp(base,base*float3(.90,.86,.74),patch*.35);
                    base*=1-.14*scuff*(.5+streak);
                    light*=1-.22*smoothstep(1.8,2.9,p.y)*(.3+streak);
                }
                else if(kind==3) // suspended ceiling
                {
                    float2 tile=floor(uv/float2(1,.5));
                    float variation=.92+.12*hash21(tile);
                    float stain=smoothstep(.6,.9,noise(uv*1.3,5)+.15*noise(tile,9));
                    base*=variation*(1+grain*.5+dirt*.3);
                    base=lerp(base,base*float3(.72,.70,.58),stain*.45);
                    base*=1-grid(uv/float2(1,.5),.012)*.46;
                    light*=.56+.74*exp(-falloff*.55);
                    light+=float3(.05,.07,.06);
                }
                else base*=1+dirt*.30+grain*.16;

                if(abs(p.z)>12.01)
                {
                    // Mirror the windows and their projected shadows with the hall.
                    p.x*=sign(p.z);
                    float3 mirroredEye=eye;
                    mirroredEye.x*=sign(p.z);
                    float lengthwise=abs(p.z)-12;
                    float2 rays=float2(lengthwise+.41*(8-p.x),p.y+.46*(8-p.x));
                    float sun=smoothstep(.42,.67,rays.y)*(1-smoothstep(6,6.3,rays.y));
                    sun*=1-.78*grid(rays/float2(1,1.45),.045);
                    sun*=smoothstep(.15,1.4,lengthwise)*(1-smoothstep(22,23.9,lengthwise));
                    light=float3(.20,.34,.40)*(.56+.50*saturate((p.x+7)/14));
                    light+=float3(.10,.17,.18)*saturate((p.y+2.2)/4.0);
                    light+=float3(1.72,1.50,.98)*sun*(.44+.56*saturate((p.x+7)/13));

                    base*=max(.17,1+dirt*1.28+noise(uv*float2(6,.7),5)*.36);
                    base*=1-.35*smoothstep(.52,.78,noise(uv*float2(2.1,1.4),8)+.16*noise(uv,21));

                    if(kind==5) // glazed porcelain tiles
                    {
                        base*=1-.55*grid(uv*6,.027);
                        base*=1+noise(floor(uv*6),1)*.24;
                        float seam=grid(uv*6,.03);
                        float algae=smoothstep(-.55,-1.75,p.y)*(.35+.65*smoothstep(.35,.7,noise(uv*float2(3,1.1),7)));
                        base=lerp(base,float3(.23,.31,.22),algae*.55);
                        base*=1-.35*seam*(.4+algae);
                        if(p.y<-.12 && abs(n.y)>.9 && abs(frac((p.x+1)/2)-.5)<.055) base*=.18;
                    }
                    else if(kind==6) // frosted glazing
                    {
                        float frost=noise(uv*float2(12,.5),6);
                        float2 pane=uv/float2(1,1.45);
                        float2 f=abs(frac(pane)-.5);
                        float border=smoothstep(.32,.5,max(f.x,f.y));
                        float streaks=noise(float2(uv.x*14,uv.y*.8),5);
                        float3 sky=float3(1.02,.95,.78)*(1.12+.34*smoothstep(.8,4.8,p.y));
                        sky+=float3(.16,.24,.26)*smoothstep(3.2,6.5,p.y);
                        sky*=1-.30*border-.16*smoothstep(.15,.6,streaks);
                        sky*=max(.10,.78+.44*dirt+.30*frost);
                        float poolHaze=1-exp(-.00078*distanceToEye*distanceToEye);
                        return half4(lerp(sky,hazeColor,poolHaze*.55),1);
                    }
                    else if(kind==7) // standing water
                    {
                        float3 view=normalize(p-mirroredEye);
                        float2 ripple=float2(sin(p.x*2.7+_Time.y*.35)+sin(p.z*1.9-_Time.y*.28),
                                             cos(p.z*2.1+_Time.y*.31)+sin(p.x*1.3+_Time.y*.23))*.006;
                        float3 reflected=reflect(normalize(view+float3(ripple.x,0,ripple.y)),float3(0,1,0));
                        float3 hit=p+reflected*(7.8-p.x)/max(.001,reflected.x);
                        float2 pane=float2(abs(hit.z)-12,hit.y-.5)+dirt*.12;
                        float reflection=step(0,pane.y)*step(pane.y,5.8)*step(0,pane.x)*step(pane.x,24);
                        float3 murk=lerp(base,float3(.035,.10,.095),.55+.25*smoothstep(.3,.75,noise(p.xz*2.3,6)));
                        base=lerp(murk,float3(.70,.86,.82),reflection*(1-grid(pane/float2(1,1.45),.045))*.74);
                    }
                    else
                    {
                        // Peeling plaster and rust runs on the hall envelope.
                        float peel=smoothstep(.5,.72,noise(float2(p.z*1.2,p.y*2.4),6)+.24*noise(uv,17));
                        base=lerp(base,base*float3(.72,.67,.57),peel*.45);
                        float rust=smoothstep(.55,.8,noise(float2(p.z*2.0,p.y*.25),9))*smoothstep(1.2,3.2,p.y);
                        base=lerp(base,base*float3(1.1,.62,.36),rust*.40);
                    }

                    float towardWindows=saturate(normalize(p-mirroredEye).x);
                    hazeColor=lerp(float3(.09,.14,.15),float3(.46,.46,.36),pow(towardWindows,3.0));
                    haze=1-exp(-.00078*distanceToEye*distanceToEye);
                }

                float beam=smoothstep(.867,.969,dot(normalize(delta),-UNITY_MATRIX_V[2].xyz));
                float3 result=base*light;
                result+=_EchoTorch*beam*float3(1.5,1.41,1.12)/(1+.13*distanceToEye*distanceToEye);
                result=lerp(result,hazeColor,saturate(haze));
                return half4(result,1);
            }
            ENDHLSL
        }
    }
}
