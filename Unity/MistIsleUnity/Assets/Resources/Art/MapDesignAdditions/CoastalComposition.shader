Shader "MistIsle/Coastal Camp Composition"
{
    Properties
    {
        _GrassTex("Approved grass",2D)="white" {} _SandTex("Approved sand",2D)="white" {}
        _GrassDetailTex("Alternate grass artwork",2D)="white" {}
        _SandDetailTex("Approved sparse beach stones",2D)="white" {}
        _CampPavingTex("Approved camp paving",2D)="white" {}
        _ShallowTex("Approved tidal water",2D)="white" {} _DeepTex("Approved offshore water",2D)="white" {}
        _RockTex("Approved cliff",2D)="white" {} _SurfaceData("Authored footprint data",2D)="black" {}
        _MapSize("Map size",Vector)=(64,48,0,0) _SurfaceMode("Coastal surface",Float)=0
        _WestCliffWidth("Width of the solid western wall",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half2 lightingUV:TEXCOORD1; float2 local:TEXCOORD2; half4 color:COLOR; };
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_GrassDetailTex); SAMPLER(sampler_GrassDetailTex);
            TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            TEXTURE2D(_SandDetailTex); SAMPLER(sampler_SandDetailTex);
            TEXTURE2D(_CampPavingTex); SAMPLER(sampler_CampPavingTex);
            TEXTURE2D(_ShallowTex); SAMPLER(sampler_ShallowTex);
            TEXTURE2D(_DeepTex); SAMPLER(sampler_DeepTex);
            TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
            TEXTURE2D(_SurfaceData); SAMPLER(sampler_SurfaceData);
            CBUFFER_START(UnityPerMaterial)
                float4 _MapSize;
                half _SurfaceMode;
                float _WestCliffWidth;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.uv=input.uv; output.local=input.positionOS.xy; output.color=input.color;
                output.lightingUV=half2(ComputeScreenPos(output.positionCS/output.positionCS.w).xy);
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), blend=frac(p); blend=blend*blend*(3-2*blend);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),blend.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),blend.x),blend.y);
            }
            half WaterAbove(float2 p,float distance)
            {
                return SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,(p+float2(0,distance))/_MapSize.xy).g;
            }
            half3 CampShortTurf(float2 local,out half turfValue)
            {
                float2 turfUv=float2(local.x+.13*local.y,local.y-.08*local.x)/11.5
                    + .019*float2(sin(local.y*.37),sin(local.x*.29));
                half3 turfArt=SAMPLE_TEXTURE2D(_GrassTex,sampler_GrassTex,turfUv).rgb;
                turfValue=dot(turfArt,half3(.25,.68,.07))-.576;
                return half3(.383,.537,.255)+turfValue*half3(1.02,1.18,.66)
                    + (turfArt.r-turfArt.g+.045)*half3(.15,.02,0);
            }
            half3 CampWalkingGround(float2 local)
            {
                half turfValue;
                half3 grass=CampShortTurf(local,turfValue);
                // Vary the spacing and contrast of the painted pebble groups across open sand.
                float2 drift=float2(Noise(local*.35+float2(7.1,1.9)),Noise(local*.32+float2(3.2,5.7)));
                float2 sandUv=(float2(local.x-.11*local.y,local.y+.07*local.x)+(drift-.5)*.82)/15
                    + float2(.217,.391);
                half3 sandArt=SAMPLE_TEXTURE2D(_SandTex,sampler_SandTex,sandUv).rgb;
                half3 sandGrain=sandArt-half3(.988,.818,.561);
                half grainValue=dot(sandGrain,half3(.24,.66,.10));
                half pebble=smoothstep(.022,.095,-grainValue);
                half contrast=lerp(1,lerp(.39,.76,drift.x),pebble);
                half3 sand=half3(.877,.751,.555)+(sandGrain*.50+grainValue*1.30)*contrast;

                // All three boundaries read the same original footprints as the camp paths and beach.
                // Only the last few pixels of the edge follow the individual painted blades.
                float2 p=(floor(local*44)+.5)/44;
                float path=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).r-.51;
                float shoreDepth=1.2+Noise(float2(p.x*.23,2))*2;
                float beach=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,(p-float2(0,shoreDepth))/_MapSize.xy).g-.515;
                float2 court=p-float2(32,24);
                float plaza=(5.75-length(court*float2(1,.9)))*.56;
                float edge=max(path,max(plaza,beach)) + (Noise(p*.83)-.5)*.12
                    + (Noise(p*3.1)-.5)*.045 - clamp(turfValue*1.26,-.15,.15);
                float sandCoverage=smoothstep(-.024,.024,edge);
                grass*=lerp(half3(1,1,1),half3(1.055,1.01,.94),smoothstep(-.14,0,edge));

                float plazaWear=1-smoothstep(.63,1.02,length(court/float2(5.15,3.85)));
                float laneWear=smoothstep(46.4,50.3,p.x)*smoothstep(22.2,23.8,p.y)
                    *(1-smoothstep(26.5,28.05,p.y))*.43;
                float wear=max(plazaWear,laneWear);
                float exposed=smoothstep(.43,.76,Noise(p*.77));
                half3 cobbles=SAMPLE_TEXTURE2D(_CampPavingTex,sampler_CampPavingTex,frac(p*.96)).rgb;
                half3 pressedSand=sand*half3(.92,.91,.88);
                half3 courtSand=lerp(pressedSand,lerp(cobbles,pressedSand,.46),exposed*.66);
                return lerp(grass,lerp(sand,courtSand,wear*.83),sandCoverage);
            }
            half3 CompanionCourtyardGround(float2 local,half3 coverage)
            {
                half turfValue;
                half3 turf=CampShortTurf(local+float2(3.2,1.7),turfValue);
                float wear=Noise(local*.73);
                float edge=coverage.r-.5+(wear-.5)*.16+(Noise(local*3.4)-.5)*.075
                    -clamp(turfValue*1.06,-.13,.13);
                float trail=smoothstep(-.035,.045,edge);
                float2 sandUV=float2(local.x-.12*local.y,local.y+.08*local.x)/13.5+float2(.12,.36);
                half3 sandArt=SAMPLE_TEXTURE2D(_SandTex,sampler_SandTex,sandUV).rgb;
                half sandGrain=dot(sandArt-half3(.988,.818,.561),half3(.24,.66,.10));
                half3 pressedSoil=half3(.746,.645,.467)+sandGrain*(.9+wear*.33);

                // Use different stone scales for the terrace slabs and the smaller rocks packed into its foot.
                float2 terraceUV=(local-float2(4,2.7))/float2(24,16);
                float2 landingUV=(local-float2(10.6,5))/float2(11.8,7.87);
                half3 slate=SAMPLE_TEXTURE2D(_CampPavingTex,sampler_CampPavingTex,terraceUV).rgb;
                half3 apronStone=SAMPLE_TEXTURE2D(_CampPavingTex,sampler_CampPavingTex,landingUV).rgb;
                slate=slate*half3(.96,.98,1.035)+half3(.064,.064,.057);
                apronStone=lerp(apronStone,pressedSoil,.18);
                float underRoof=(1-smoothstep(1.45,1.85,abs(local.x-16)))*smoothstep(16.05,18.2,local.y);
                slate*=lerp(half3(1,1,1),half3(.50,.52,.59),underRoof);
                float terrace=smoothstep(.37,.78,coverage.g+(wear-.5)*.18);
                half stoneFace=dot(apronStone,half3(.24,.66,.10));
                float exposedStone=smoothstep(.25,.75,coverage.b+(wear-.5)*.28+(stoneFace-.5)*.54);
                half3 path=lerp(lerp(pressedSoil,apronStone,exposedStone),slate,terrace);
                return lerp(turf,path,trail);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 terrainPosition=floor(input.local*16)/16;
                half4 data=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,terrainPosition/_MapSize.xy);
                float stripEnd=smoothstep(.004,.39,min(input.uv.x,1-input.uv.x));
                half3 albedo; half alpha=1;
                if (_SurfaceMode>10.5)
                {
                    // The elevated hut lawn uses map-local vertices, matching the grass beside its stairs.
                    half turfValue;
                    albedo=CampShortTurf(input.local,turfValue);
                    alpha=input.color.a;
                }
                else if (_SurfaceMode>7.5)
                {
                    bool fascia=_SurfaceMode>9.5;
                    bool alongRamp=_SurfaceMode>8.5 && !fascia;
                    float2 axial=alongRamp ? input.local.yx : input.local;
                    float course=floor(axial.y*3.33);
                    float along=(axial.x+Hash(float2(course,2.83))*2.1)*.47;
                    float joint=frac(along);
                    float width=frac(axial.y*3.33);
                    float2 timberUv=float2(lerp(.13,.89,joint),lerp(.15,.34,width));
                    half3 timber=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,timberUv).rgb;
                    float gain=.81+Hash(float2(floor(along),course))*.25+Noise(axial*.55)*.12;
                    float bevel=smoothstep(.03,.22,width)*(1-.23*smoothstep(.75,1,width));
                    float endGrain=smoothstep(.0,.04,min(joint,1-joint));
                    albedo=timber*gain*(.61+.39*bevel)*(.70+.30*endGrain);
                    if (fascia)
                    {
                        float2 sideUv=float2(lerp(.12,.89,frac(axial.x*.46)),lerp(.13,.34,input.uv.y));
                        albedo=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,sideUv).rgb;
                        albedo*=lerp(.46,.76,input.uv.y)*half3(.83,.91,1.02);
                    }
                }
                else if (_SurfaceMode>6.5)
                {
                    clip(data.g-.43);
                    float radius=length((input.uv-.5)*2);
                    float pulse=sin(_Time.y*1.85+terrainPosition.x*.91)*.5+.5;
                    float breaker=1-smoothstep(.02,.135,abs(radius-(.63+pulse*.15)));
                    float fringe=1-smoothstep(.015,.07,abs(radius-(.87+pulse*.056)));
                    float streaks=smoothstep(.29,.67,Noise(terrainPosition*3.7+float2(_Time.y*.32,0)));
                    albedo=half3(.82,.96,.94);
                    alpha=streaks*(breaker*.63+fringe*.29);
                }
                else if (_SurfaceMode>5.5)
                {
                    clip(data.g-.43);
                    float depth=WaterAbove(terrainPosition,.46)*.19+WaterAbove(terrainPosition,1.02)*.26
                        +WaterAbove(terrainPosition,1.72)*.25+WaterAbove(terrainPosition,2.72)*.3;
                    float wading=data.b*(1-smoothstep(.83,1,depth));
                    float shore=saturate(1-depth+wading*.34);
                    float time=_Time.y;
                    float warp=Noise(terrainPosition*.64+float2(time*.15,-time*.07));
                    float2 drift=float2(time*.075+warp*.11,-time*.048);
                    half3 sea=SAMPLE_TEXTURE2D(_DeepTex,sampler_DeepTex,frac(terrainPosition*float2(.84,.72)+drift)).rgb;
                    half3 shallows=SAMPLE_TEXTURE2D(_ShallowTex,sampler_ShallowTex,frac(terrainPosition*float2(.68,.89)-drift)).rgb;
                    sea=lerp(half3(.045,.255,.49),sea,.5);
                    shallows=lerp(half3(.15,.66,.69),shallows,.44);
                    float sparkle=sin(terrainPosition.x*2.9+terrainPosition.y*5.8-time*1.57+warp*4.4)*.5+.5;
                    float caustic=smoothstep(.76,.98,sparkle)*smoothstep(.35,.72,warp);
                    albedo=lerp(sea,shallows,shore)+caustic*half3(.065,.095,.092);
                    float crest=sin(depth*17.3+time*1.6+warp*3.9)*.5+.5;
                    float broken=smoothstep(.25,.70,Noise(terrainPosition*float2(1.67,2.43)+float2(time*.28,0)));
                    float surf=smoothstep(.75,.98,crest)*broken*(1-smoothstep(.45,.91,depth));
                    float wash=(1-smoothstep(.65,1,data.g))*.43;
                    albedo=lerp(albedo,half3(.82,.97,.94),saturate(surf*.62+wash));
                    alpha=smoothstep(.43,.61,data.g);
                }
                else if (_SurfaceMode<.5)
                {
                    albedo=CampWalkingGround(input.local);
                    alpha=data.a;
                }
                else if (_SurfaceMode>4.5)
                {
                    half3 yard=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,input.local/_MapSize.xy).rgb;
                    albedo=CompanionCourtyardGround(input.local,yard);
                    alpha=data.a;
                }
                else if (_SurfaceMode<1.5)
                {
                    float inWestWall=1-step(_WestCliffWidth,input.local.x);
                    clip(max(data.g-.5,inWestWall-.5));
                    float rockU=frac(terrainPosition.x*.154);
                    half4 face=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,float2(lerp(.055,.945,rockU),lerp(.16,.88,input.uv.y)));
                    half4 join=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,float2(frac(rockU+.5),lerp(.16,.88,input.uv.y)));
                    face=lerp(face,join,1-smoothstep(.03,.16,min(rockU,1-rockU)));
                    // Fill gaps in the western face with another course of the same stone.
                    float rearU=.15+.72*(1-abs(frac(rockU+.19)*2-1));
                    half3 shoulder=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,float2(rearU,lerp(.22,.58,input.uv.y))).rgb;
                    float cornerWeight=(1-smoothstep(_WestCliffWidth+.8,_WestCliffWidth+2.2,input.local.x))*step(.1,_WestCliffWidth);
                    half3 backing=lerp(half3(.27,.33,.39),shoulder*half3(.80,.87,.95),cornerWeight);
                    albedo=lerp(backing,face.rgb,face.a)*( .90+Noise(terrainPosition*.47)*.19 );
                    float softFoot=smoothstep(.015,.17,input.uv.y+(Noise(terrainPosition*5.4)-.5)*.13);
                    alpha=stripEnd*softFoot*input.color.a;
                }
                else if (_SurfaceMode<2.5)
                {
                    half3 source=SAMPLE_TEXTURE2D(_SandTex,sampler_SandTex,frac(terrainPosition)).rgb;
                    albedo=lerp(source,half3(.51,.50,.43),.60);
                    alpha=stripEnd*smoothstep(0,.18,input.uv.y)*(1-smoothstep(.65,1,input.uv.y))*.86*input.color.a;
                }
                else if (_SurfaceMode<3.5)
                {
                    clip(data.g-.5);
                    float wave=sin(terrainPosition.x*1.7+_Time.y*1.15)*.5+.5;
                    albedo=half3(.71,.88,.84);
                    alpha=stripEnd*(1-abs(input.uv.y*2-1))*(.19+wave*.29);
                }
                else
                {
                    half4 source=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,input.uv);
                    half luminance=dot(source.rgb,half3(.3,.5,.2));
                    albedo=source.rgb*.16+luminance*half3(.64,.72,.82);
                    alpha=source.a;
                }
                SurfaceData2D surface; InputData2D lighting;
                InitializeSurfaceData(albedo,alpha,half4(1,1,1,1),half3(0,0,1),surface);
                InitializeInputData(input.uv,input.lightingUV,lighting);
                return CombinedShapeLightShared(surface,lighting);
            }
            ENDHLSL
        }
    }
}
