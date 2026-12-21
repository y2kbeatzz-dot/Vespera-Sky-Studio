Shader "Vespera/Celestial Sky"
{
 Properties
 {
  _Zenith("Zenith",Color)=(.06,.03,.17,1)
  _Rim("Horizon",Color)=(.62,.28,.85,1)
  _Floor("Lower sky",Color)=(.04,.02,.08,1)
  [HDR] _LightTint("Moon and glow",Color)=(1,.82,.95,1)
  _Moon("Moon radius",Range(0,.34))=.09
  _Height("Moon elevation",Range(-.2,1.5))=.35
  _MoonPhase("Moon phase",Float)=0
  _MoonAzimuth("Moon direction",Range(0,360))=21
  _MoonGlow("Moon glow",Range(0,2))=.42
  _MoonTexture("Moon surface (optional)",2D)="white"{}
  _MoonDetail("Moon surface detail",Range(0,1))=.8
  _RainLength("Rain length",Range(.1,3))=1.5
  _Wind("Wind",Range(-1,1))=.2
  _RainSpeed("Rain speed",Range(.1,3))=1
  _SnowSpeed("Snow speed",Range(.1,3))=1
  _WeatherSize("Weather size",Range(.3,2))=1
  _Stars("Stars",Range(0,2))=1
  _Galaxy("Milky Way",Range(0,1))=.5
  _Clouds("Clouds",Range(0,1))=.4
  _Speed("Motion",Range(0,3))=1
  _Meteor("Shooting stars",Range(0,1))=.6
  _Rain("Rain",Range(0,1))=0
  _Snow("Snow",Range(0,1))=0
  _Cycle("Day cycle in minutes (0 off)",Range(0,60))=0
  _Yaw("Rotation",Range(0,360))=0
  _Gain("Exposure",Range(0,4))=1
  [NoScaleOffset] _Panorama("Panorama (2:1)",2D)="black"{}
  _Mix("Panorama blend",Range(0,1))=0
  [HideInInspector] _Bake("Bake",Float)=0
  [HideInInspector] _Clock("Preview time",Float)=-1
 }
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct InputV {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct OutV {float4 pos:SV_POSITION; float3 dir:TEXCOORD0; float2 uv:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
   OutV vert(InputV v){
    OutV o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.dir=v.vertex.xyz;
    o.uv=v.uv;
    return o;
   }
   float4 _Zenith,_Rim,_Floor,_LightTint;
   float _Moon,_Height,_Stars,_Galaxy,_Clouds,_Speed,_Meteor,_Rain,_Snow,_Cycle,_Yaw,_Gain,_Mix,_Bake,_Clock;
   float _MoonPhase,_MoonAzimuth,_MoonGlow,_RainSpeed,_SnowSpeed,_WeatherSize;
   sampler2D _Panorama, _MoonTexture;
   float _MoonDetail,_RainLength,_Wind;
   float rand3(float3 p){
    p=frac(p*.1031);
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
   }
   float mist(float3 p){
    float3 a=floor(p),b=frac(p);
    b=b*b*(3-2*b);
    float3 x=float3(1,0,0),y=x.zxy,z=x.yzx;
    return lerp(lerp(lerp(rand3(a),rand3(a+x),b.x),lerp(rand3(a+y),rand3(a+x+y),b.x),b.y),
                lerp(lerp(rand3(a+z),rand3(a+x+z),b.x),lerp(rand3(a+y+z),rand3(a+1),b.x),b.y),b.z);
   }
   float specks(float3 p,float threshold,float radius,float t){
    float seed=rand3(floor(p));
    float r=length(frac(p)-.5);
    float aa=clamp(length(fwidth(p))*.4,.01,.32);
    return step(threshold,seed)*(1-smoothstep(radius*.25,radius+aa,r))*(.74+.26*sin(seed*241+t*2));
   }
   float4 frag(OutV i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 d=normalize(i.dir);
    if(_Bake>.5){
     float2 a=(.5-i.uv)*float2(6.2831853,3.14159265);
     d=float3(cos(a.x)*cos(a.y),-sin(a.y),sin(a.x)*cos(a.y));
    }
    float s,c;
    sincos(radians(_Yaw),s,c);
    d.xz=float2(d.x*c-d.z*s,d.x*s+d.z*c);
    float t=(_Clock<0?_Time.y:_Clock)*_Speed;
    float day=_Cycle>0?.5-.5*cos(6.2831853*t/max(1,60*_Cycle)):0;
    float h=saturate(d.y);
    float3 sky=lerp(_Rim.rgb,_Zenith.rgb,pow(h,.55));
    sky=lerp(sky,lerp(float3(.84,.71,.55),float3(.09,.37,.8),sqrt(h)),day);
    sky=lerp(sky,_Floor.rgb,smoothstep(0,.42,-d.y));
    float up=smoothstep(-.02,.13,d.y);
    float3 q=d*5+float3(t*.009,0,0);
    float grain=mist(q)*.56+mist(q*2.3)*.28+mist(q*5)*.16;
    float band=dot(d,normalize(float3(.6,1,-.5)))+.14*(grain-.5);
    float nebula=exp(-38*band*band)*grain;
    float stars=specks(d*89,.93,.14,t)+.52*specks(d*172,.89,.09,t);
    sky+=up*(1-day)*(_Galaxy*nebula*(_Rim.rgb+.25)+_Stars*stars);
    float ma=radians(_MoonAzimuth);
    float3 moon=normalize(float3(sin(ma),_Height,cos(ma)));
    float3 right=float3(cos(ma),0,-sin(ma));
    float3 vertical=normalize(cross(moon,right));
    float2 mp=float2(dot(d,right),dot(d,vertical))/max(.001,_Moon);
    float r=length(mp);
    float disk=(1-smoothstep(.97,1.01,r))*step(0,dot(d,moon));
    float3 normal=float3(mp,sqrt(saturate(1-dot(mp,mp))));
    float angle=0;
    if(_MoonPhase>.5&&_MoonPhase<1.5) angle=2.25;
    else if(_MoonPhase>1.5&&_MoonPhase<2.5) angle=-2.25;
    else if(_MoonPhase>2.5&&_MoonPhase<3.5) angle=1.57;
    else if(_MoonPhase>3.5&&_MoonPhase<4.5) angle=3.14159;
    else if(_MoonPhase>4.5&&_MoonPhase<5.5) angle=.8;
    else if(_MoonPhase>5.5&&_MoonPhase<6.5) angle=-.8;
    else if(_MoonPhase>6.5) angle=-1.57;
    float lit=smoothstep(-.025,.04,dot(normal,float3(sin(angle),0,cos(angle))));
    float surface=mist(normal*7+13)*.65+mist(normal*24)*.35;
    float3 lunar=tex2D(_MoonTexture,mp*.5+.5).rgb*lerp(1,.45+surface*.65,_MoonDetail);
    if(_Moon>.001){sky+=_LightTint.rgb*_MoonGlow*exp(-2.2*r)*step(0,dot(d,moon))*(1-day);sky=lerp(sky,_LightTint.rgb*lunar*(.035+lit*1.35),disk*(1-day));}
    float phase=frac(t/8);
    float2 tail=float2(d.x+.66-phase*4,d.y-.72+phase*1.7);
    sky+=_Meteor*step(0,d.z)*exp(-abs(tail.y+.425*tail.x)*470-abs(tail.x)*13)*smoothstep(0,.04,phase)*(1-smoothstep(.23,.34,phase));
    float cloud=smoothstep(.68-.42*_Clouds,.93-.42*_Clouds,grain)*_Clouds*up;
    sky=lerp(sky,lerp(_Rim.rgb*.47,_LightTint.rgb,grain)*.65,cloud);
    float2 uv=float2(.5-atan2(d.z,d.x)/6.2831853,.5+asin(clamp(d.y,-1,1))/3.14159265);
    sky=lerp(sky,tex2D(_Panorama,uv).rgb,_Mix);
    // Layered angular precipitation; independent random positions and speeds.
    float rain=0,snow=0;
    float weatherTime=(_Clock<0?_Time.y:_Clock);
    if(_Rain>0.001||_Snow>0.001) for(int layer=0;layer<3;layer++){
     float k=1+layer*.67;
     float2 p=uv*float2(125,38)*k/max(.3,_WeatherSize);
     p.x+=p.y*_Wind*.25;
     p.y+=weatherTime*_RainSpeed*(12+layer*8);
     float2 cell=floor(p);float seed=rand3(float3(cell,31+layer));
     float2 f=frac(p)-float2(.15+.7*rand3(float3(cell,72+layer)),.2+.6*seed);
     float streak=(1-smoothstep(.025,.075,abs(f.x)))*(1-smoothstep(.04,max(.041,.17*_RainLength),abs(f.y)));
     rain+=step(1-_Rain*.78,seed)*streak/(1+layer*.5);
     p=uv*float2(85,42)*k/max(.3,_WeatherSize);
     p.y+=weatherTime*_SnowSpeed*(.65+layer*.55);
     p.x+=sin(p.y*.23+weatherTime*.8+layer)*.55+weatherTime*_Wind*.8;
     cell=floor(p);seed=rand3(float3(cell,17+layer));
     f=frac(p)-float2(.2+.6*rand3(float3(cell,91+layer)),.2+.6*seed);
     float flake=1-smoothstep(.07,.19,length(f*float2(1,1.15)));
     snow+=step(1-_Snow*.75,seed)*flake/(1+layer*.5);
    }
    sky=lerp(sky,float3(.66,.79,.95),saturate(rain*.85));
    sky=lerp(sky,float3(.96,.98,1),saturate(snow));
    return float4(max(0,sky*_Gain),1);
   }
   ENDCG
  }
 }
}
